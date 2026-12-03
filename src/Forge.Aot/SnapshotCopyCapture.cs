using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        public bool UseSnapshotImages { get; set; } = true;
        public bool ExplainSnapshotFallbacks { get; set; }
        public bool UseDeferredSnapshotImages { get; set; } = true;
        public bool WatchSnapshotMemberWrites { get; set; } = true;
        public bool UseBufferedFirstSnapshot { get; set; } = true;
        public bool GuardSnapshotStaticWrites { get; set; } = true;
        public bool AuditSnapshotTableAndCounterReads { get; set; } = true;
        public int BufferedFirstSnapshotHits { get; private set; }
        public int SnapshotImageHits { get; private set; }
        public int SnapshotImagesBuilt { get; private set; }
        public int SnapshotMaterializations { get; private set; }
        private JField? snapshotZoneField,snapshotViewField,snapshotTrackerField,snapshotViewConsumers;
        public Dictionary<string,int> SnapshotImageRejections { get; } = new Dictionary<string,int>();
        public Dictionary<string,int> SnapshotImageMisses { get; } = new Dictionary<string,int>();
        public Dictionary<string,int> SnapshotHydrationSites { get; } = new Dictionary<string,int>();
        private SnapshotObservation? observation;
        private long snapshotStaticRevision;
        private JFrame? snapshotObservationFrame;
        private JFrame? snapshotBreadcrumbFrame;
        private JFrame? snapshotBreadcrumbOwner;
        private bool snapshotBreadcrumbComplete;
        private readonly ConditionalWeakTable<JObject,SnapshotCacheEntry> copyImages = new ConditionalWeakTable<JObject,SnapshotCacheEntry>();

        private void MarkSnapshotBreadcrumbComplete()
        {
            if (snapshotBreadcrumbFrame != null && frames.Count != 0 &&
                ReferenceEquals(frames[frames.Count - 1],snapshotBreadcrumbFrame))
                snapshotBreadcrumbComplete = true;
        }

        private void ClearSnapshotBreadcrumbFrame()
        {
            snapshotBreadcrumbFrame = null;
            snapshotBreadcrumbOwner = null;
            snapshotBreadcrumbComplete = false;
        }

        private void UnwindSnapshotCapture(JFrame frame)
        {
            if (ReferenceEquals(snapshotBreadcrumbOwner,frame)) ClearSnapshotBreadcrumbFrame();
            if (ReferenceEquals(snapshotObservationFrame,frame))
            {
                observation = null;
                snapshotObservationFrame = null;
            }
        }

        private sealed class SnapshotCacheEntry
        {
            internal const int MaxVersions = 4;
            internal readonly List<SnapshotCacheVersion> Recent = new List<SnapshotCacheVersion>(MaxVersions);
        }
        private sealed class SnapshotCacheVersion
        {
            internal SnapshotObservation? Proof;
            internal SnapshotImage? Image;
            internal bool CanDefer;
        }

        private sealed class SnapshotObservation : ISnapshotMemberSubscriber, ISnapshotActivationSubscriber
        {
            internal readonly int FirstIdentity;
            internal JObject? Cache;
            internal readonly int MapStart;
            internal readonly int LinkVersion;
            internal readonly HashSet<string>? AdditionalFailures;
            internal readonly Dictionary<(JObject,JField),JValue> MemberReads = new Dictionary<(JObject,JField),JValue>();
            internal readonly Dictionary<string,JValue> StaticReads = new Dictionary<string,JValue>();
            internal readonly Dictionary<object,Func<bool>> PayloadReads = new Dictionary<object,Func<bool>>();
            internal string? Failure;
            private bool dirtyMembers, escapedMembers, dirtyActivators;
            private long checkedStaticRevision;
            private List<KeyValuePair<(JObject,JField),JValue>>? unwatchedMembers;
            private List<KeyValuePair<(JObject,JField),JValue>>? activationReads;
            private Dictionary<JObject,JValue[]>? clonedFieldBlocks;
            internal SnapshotObservation(int first, JObject cache, int start, int linkVersion, long staticRevision, bool explain)
            {
                FirstIdentity = first; Cache = cache; MapStart = start; LinkVersion = linkVersion;
                checkedStaticRevision = staticRevision;
                AdditionalFailures = explain ? new HashSet<string>(StringComparer.Ordinal) : null;
            }

            internal void Reject(string reason)
            { Failure ??= reason; AdditionalFailures?.Add(reason); }
            internal bool Stop => Failure != null && AdditionalFailures == null;

            internal bool Valid(JRuntime runtime)
            {
                if (LinkVersion != runtime.linkVersion) return Miss("binding epoch");
                if (clonedFieldBlocks != null)
                    foreach (var pair in clonedFieldBlocks)
                        if (!pair.Key.UsesIndexedFields(pair.Value) || pair.Key.ExistingFields is { Count: > 0 })
                            return Miss("cloned spell ability variables changed");
                if ((dirtyMembers || dirtyActivators || escapedMembers || !runtime.WatchSnapshotMemberWrites) && activationReads != null)
                    foreach (var pair in activationReads)
                        if (!runtime.TryGetInstanceField(pair.Key.Item1,pair.Key.Item2,out var current) || !Equal(current,pair.Value))
                            return Miss(pair.Key.Item2.StorageKey);
                IEnumerable<KeyValuePair<(JObject,JField),JValue>> checks = !dirtyMembers && !escapedMembers &&
                    unwatchedMembers != null && runtime.WatchSnapshotMemberWrites ? unwatchedMembers : MemberReads;
                foreach (var pair in checks)
                    if (!runtime.TryGetInstanceField(pair.Key.Item1,pair.Key.Item2,out var now) ||
                        !Equal(now,pair.Value)&&!runtime.SameFrozenTableMember(pair.Key.Item2,now,pair.Value))
                        return Miss(pair.Key.Item2.StorageKey);
                dirtyMembers = false;
                dirtyActivators = false;
                long staticRevision = runtime.snapshotStaticRevision;
                if (!runtime.GuardSnapshotStaticWrites || checkedStaticRevision != staticRevision)
                {
                    foreach (var pair in StaticReads)
                        if (!runtime.statics.TryGetValue(pair.Key,out var now) || !Equal(now,pair.Value))
                            return Miss(pair.Key);
                    checkedStaticRevision = staticRevision;
                }
                foreach (var pair in PayloadReads) if (!pair.Value()) return Miss(pair.Key.GetType().Name);
                return true;
                bool Miss(string name)
                {
                    SnapshotCount(runtime.SnapshotImageMisses,name);
                    return false;
                }
            }

            private static bool Equal(JValue a, JValue b) =>
                a.Kind == b.Kind && a.Bits == b.Bits && ReferenceEquals(a.Reference,b.Reference);

            void ISnapshotActivationSubscriber.InvalidateActivatingPlayer() => dirtyActivators = true;

            void ISnapshotMemberSubscriber.InvalidateMemberReads(bool escaped)
            {
                dirtyMembers = true;
                escapedMembers |= escaped;
            }

            internal void WatchMembers()
            {
                var byObject = new Dictionary<JObject,ObservedSlots>();
                unwatchedMembers = new List<KeyValuePair<(JObject,JField),JValue>>();
                foreach (var pair in MemberReads)
                {
                    var (target, field) = pair.Key;
                    if (field.StorageKey == "forge/game/spellability/SpellAbility.activatingPlayer:Lforge/game/player/Player;")
                        (activationReads ??= new List<KeyValuePair<(JObject,JField),JValue>>()).Add(pair);
                    int slot = target.InstanceLayout?.Slot(field) ?? -1;
                    if (slot < 0 || target.SnapshotProjection != null ||
                        field.StorageKey == "forge/util/collect/FCollection.liveIterators:I")
                    {
                        unwatchedMembers.Add(pair);
                        continue;
                    }
                    // The original proof is in terms of the values read at
                    // call time, including old values restored during learning.
                    if (!Equal(target.IndexedField(slot),pair.Value))
                        dirtyMembers = true;
                    byObject.TryGetValue(target,out var slots);
                    slots.Add(slot);
                    byObject[target]=slots;
                }
                if(byObject.Count==0)return;
                // All these read sets expire together. A single GC handle lets the
                // collector retire the proof without tracing a handle per object.
                var reader=new WeakReference<ISnapshotMemberSubscriber>(this);
                foreach (var entry in byObject){
                    var slots=entry.Value;
                    var watch=entry.Key.SnapshotMemberWatch??=new SnapshotMemberWatch();
                    if(slots.Multiple!=null)watch.Add(reader,slots.Multiple);
                    else watch.Add(reader,slots.First,slots.Count==1?-1:slots.Second,null);
                }
            }

            private struct ObservedSlots
            {
                internal int Count,First,Second;
                internal List<int>? Multiple;
                internal void Add(int slot)
                {
                    switch(Count++){
                        case 0:First=slot;return;
                        case 1:Second=slot;return;
                        case 2:Multiple=new List<int>{First,Second,slot};return;
                        default:Multiple!.Add(slot);return;
                    }
                }
            }

            internal void Record(JObject target, JField field, JValue found)
            {
                if (target.Identity >= FirstIdentity || Stop) return;
                MemberReads.TryAdd((target,field),found);
            }

            internal void RecordClonedFieldBlock(JObject source)
            {
                // Java Object.clone reads every field of its source. Writes to a
                // frozen block detach it, including writes through another clone.
                var block = source.FreezeIndexedFields();
                clonedFieldBlocks ??= new Dictionary<JObject,JValue[]>();
                if (!clonedFieldBlocks.TryAdd(source,block) && !ReferenceEquals(clonedFieldBlocks[source],block))
                    Reject("ability variables changed within one clone observation");
            }

            internal void CheckWrites(JRuntime runtime)
            {
                foreach (var item in MemberReads)
                    if (item.Key.Item2.StorageKey == "forge/util/collect/FCollection.liveIterators:I" &&
                        (!runtime.TryGetInstanceField(item.Key.Item1,item.Key.Item2,out var value) || !Equal(value,item.Value)))
                        Reject("unbalanced iterators");
            }

            internal void RecordPayload(JObject? target)
            {
                if (target == null || Stop || target.Identity >= FirstIdentity ||
                    ReferenceEquals(target,Cache) || target.Payload is JavaEnumInfo)
                    return;
                if (target is JArray array)
                {
                    CaptureValues(array.Items);
                    return;
                }
                switch (target.Payload)
                {
                    case null: return;
                    case PatternValue pattern:
                        if (!PayloadReads.ContainsKey(target))
                            PayloadReads.Add(target, () => ReferenceEquals(target.Payload,pattern));
                        return;
                    case JavaOptional optional:
                        // The contained reference cannot change without replacing this payload.
                        // Reads through that reference are observed separately.
                        if (!PayloadReads.ContainsKey(target))
                            PayloadReads.Add(target, () => ReferenceEquals(target.Payload, optional));
                        return;
                    case JavaPair pair:
                        if (!PayloadReads.ContainsKey(pair))
                        {
                            var left = pair.Left;
                            var right = pair.Right;
                            PayloadReads.Add(pair,() => ReferenceEquals(target.Payload,pair) &&
                                Equal(left,pair.Left) && Equal(right,pair.Right));
                        }
                        return;
                    case TripleValue tuple:
                        if (!PayloadReads.ContainsKey(tuple))
                            PayloadReads.Add(tuple, () => ReferenceEquals(target.Payload,tuple));
                        return;
                    case MemoizedSupplier memo:
                        if (!PayloadReads.ContainsKey(memo))
                        {
                            bool computed = memo.Computed;
                            var supplier = memo.Supplier;
                            var value = memo.Value;
                            PayloadReads.Add(memo, () => ReferenceEquals(target.Payload,memo) &&
                                memo.Computed == computed && Equal(memo.Supplier,supplier) && Equal(memo.Value,value));
                        }
                        return;
                    case JavaIterator iterator when iterator.List.Immutable && iterator.List.Values.Count == 0:
                        if (!PayloadReads.ContainsKey(iterator))
                            PayloadReads.Add(iterator, () => ReferenceEquals(target.Payload,iterator) &&
                                iterator.List.Immutable && iterator.List.Values.Count == 0 &&
                                iterator.List.Version == iterator.Version);
                        return;
                    case JavaList list when list.Storage.ExternalVersion == null && list.Values is List<JValue> values:
                        if (!PayloadReads.ContainsKey(list))
                            PayloadReads.Add(list, () => ReferenceEquals(target.Payload,list) &&
                                ReferenceEquals(list.Values,values) && list.Storage.ExternalVersion == null);
                        CaptureValues(values);
                        return;
                    case JavaMap map when map.Inverse == null:
                        RecordMap(target,map);
                        return;
                    case JavaMultimap multi:
                        var pairs = multi.Entries;
                        if (!PayloadReads.ContainsKey(pairs))
                        {
                            if (pairs.Count > 256) { Reject("large consumed multimap"); return; }
                            var saved = pairs.ToArray();
                            PayloadReads.Add(pairs, () =>
                            {
                                if (!ReferenceEquals(target.Payload,multi) || pairs.Count != saved.Length) return false;
                                for (int i = 0; i < saved.Length; i++)
                                    if (!Equal(pairs[i].Key,saved[i].Key) || !Equal(pairs[i].Value,saved[i].Value))
                                        return false;
                                return true;
                            });
                        }
                        return;
                    case JavaTable table:
                        RecordTable(target,table);
                        return;
                    default:
                        Reject("borrowed payload " + target.ClassName);
                        return;
                }
            }

            internal void RecordMap(JObject target,JavaMap map)
            {
                var entries = map.Entries;
                if (Stop || PayloadReads.ContainsKey(entries)) return;
                if (entries.Count > 256 || map.Inverse != null) { Reject("unexpected consumed map"); return; }
                var saved = entries.ToArray();
                PayloadReads.Add(entries, () =>
                {
                    if (!ReferenceEquals(target.Payload,map) || !ReferenceEquals(map.Entries,entries) ||
                        entries.Count != saved.Length) return false;
                    for (int i = 0; i < saved.Length; i++)
                        if (!Equal(entries[i].Key,saved[i].Key) || !Equal(entries[i].Value,saved[i].Value)) return false;
                    return true;
                });
            }

            internal void RecordTable(JObject target,JavaTable table)
            {
                var rows = table.Entries;
                if (Stop || PayloadReads.ContainsKey(rows)) return;
                if (rows.Count > 256) { Reject("large consumed table"); return; }
                var saved = rows.ToArray();
                PayloadReads.Add(rows, () =>
                {
                    if (!ReferenceEquals(target.Payload,table) || rows.Count != saved.Length) return false;
                    for (int i = 0; i < saved.Length; i++)
                        if (!Equal(rows[i].Row,saved[i].Row) || !Equal(rows[i].Column,saved[i].Column) ||
                            !Equal(rows[i].Value,saved[i].Value)) return false;
                    return true;
                });
            }

            private void CaptureValues(IList<JValue> values)
            {
                if (PayloadReads.ContainsKey(values)) return;
                if (values.Count > 256) { Reject("large consumed list"); return; }
                var saved = values.Count==0?Array.Empty<JValue>():new JValue[values.Count];
                values.CopyTo(saved,0);
                PayloadReads.Add(values,() =>
                {
                    if (values.Count != saved.Length) return false;
                    for (int i = 0; i < saved.Length; i++) if (!Equal(values[i],saved[i])) return false;
                    return true;
                });
            }
        }

        private void ObserveSnapshotField(JObject target, JField field, JValue result, bool native)
        {
            if (observation is not { } current || current.Stop) return;
            current.Record(target,field,result);
            if (native) current.RecordPayload(result.Reference);
        }

        private void ObserveSnapshotWrite(JObject target, JField field, JValue newValue)
        {
            if (target.SnapshotMemberWatch is { } watch && target.InstanceLayout?.Slot(field) is int slot && slot >= 0)
            {
                var previous = target.IndexedField(slot);
                if (previous.Kind != newValue.Kind || previous.Bits != newValue.Bits ||
                    !ReferenceEquals(previous.Reference,newValue.Reference))
                    watch.BeforeWrite(slot, field.StorageKey == "forge/game/spellability/SpellAbility.activatingPlayer:Lforge/game/player/Player;");
            }
            if (observation is not { } current || current.Stop || target.Identity >= current.FirstIdentity)
                return;
            bool hasOldValue = TryGetInstanceField(target,field,out var old);
            if (hasOldValue && old.Kind == newValue.Kind && old.Bits == newValue.Bits &&
                ReferenceEquals(old.Reference,newValue.Reference))
            {
                current.Record(target,field,old);
                return;
            }
            // Generated collection iterators can borrow a live list. Preserve
            // exact fast-path behavior only if all temporary increments balance.
            if (field.StorageKey != "forge/util/collect/FCollection.liveIterators:I")
                current.Reject("borrowed write " + field.StorageKey);
            else if (hasOldValue)
                current.Record(target,field,old);
        }

        private void ObserveSnapshotCall(string key, JValue receiver, JValue[] args)
        {
            if (observation is not { } current || current.Stop) return;
            if(key=="java/util/regex/Matcher.appendReplacement(Ljava/lang/StringBuffer;Ljava/lang/String;)Ljava/util/regex/Matcher;"){
                if(receiver.Reference is not { Payload:MatcherValue } matcher || matcher.Identity<current.FirstIdentity ||
                   args[0].Reference is not { Payload:System.Text.StringBuilder } buffer || buffer.Identity<current.FirstIdentity ||
                   args[1].Reference is not { ClassName:"java/lang/String", Text:not null }){
                    current.Reject("borrowed regex replacement state");
                }
                return;
            }
            // The empty-effect adapters schedule the original methods while
            // recording a snapshot. Their generated reads remain observable.
            if (key is "forge/game/card/Card.getStaticAbilities()Lforge/util/collect/FCollectionView;" or
                "forge/game/card/Card.getReplacementEffects()Lforge/util/collect/FCollectionView;" or
                "forge/game/staticability/StaticAbilityDevotion.getDevotionMod(Lforge/game/player/Player;)I") return;
            const string forwardingPut = "com/google/common/collect/ForwardingTable.put(Ljava/lang/Object;Ljava/lang/Object;Ljava/lang/Object;)Ljava/lang/Object;";
            const string counterIterator = "com/google/common/collect/HashMultiset.iterator()Ljava/util/Iterator;";
            const string tableSize = "forge/util/collect/FSnapshotTable.size()I";
            if (AuditSnapshotTableAndCounterReads && key == "java/util/AbstractSet.<init>()V")
                return; // The pinned standard binding is an empty base constructor.
            if (AuditSnapshotTableAndCounterReads && key == "java/lang/System.arraycopy(Ljava/lang/Object;ILjava/lang/Object;II)V")
            {
                if (args[2].Reference is not JArray destinationArray || destinationArray.Identity < current.FirstIdentity)
                { current.Reject("array copy into historical storage"); return; }
                current.RecordPayload(args[0].Reference);
                return;
            }
            if (AuditSnapshotTableAndCounterReads && key is "java/util/AbstractList.<init>()V" or
                "java/util/stream/Stream.anyMatch(Ljava/util/function/Predicate;)Z")
            {
                if (receiver.Reference is not { } local || local.Identity < current.FirstIdentity)
                { current.Reject("nonprivate collection operation " + key); return; }
                foreach (var argument in args) current.RecordPayload(argument.Reference);
                return;
            }
            if (AuditSnapshotTableAndCounterReads && key == "java/util/HashMap.putAll(Ljava/util/Map;)V")
            {
                if (receiver.Reference is not { ClassName: "java/util/HashMap", Payload: JavaMap
                        { Immutable: false, Sorted: false, Concurrent: false, Inverse: null, CaseInsensitive: false } destination } owner ||
                    owner.Identity < current.FirstIdentity || ReferenceEquals(current.Cache,owner) ||
                    args[0].Reference?.Payload is not JavaMap { Inverse: null } source ||
                    ReferenceEquals(source.Storage,destination.Storage))
                { current.Reject("nonprivate map copy"); return; }
                current.RecordPayload(args[0].Reference);
                return;
            }
            if (AuditSnapshotTableAndCounterReads && key == "java/lang/StringBuilder.append(Ljava/lang/CharSequence;II)Ljava/lang/StringBuilder;")
            {
                if (receiver.Reference is not { ClassName: "java/lang/StringBuilder", Payload: System.Text.StringBuilder } builder ||
                    builder.Identity < current.FirstIdentity ||
                    args[0].Reference is not (null or { ClassName: "java/lang/String", Text: not null }))
                    current.Reject("nonprivate builder append");
                return;
            }
            if (key == "aot/MemoizedSupplier.get()Ljava/lang/Object;")
            {
                if (receiver.Reference?.Payload is not MemoizedSupplier { Computed: true } memo)
                { current.Reject("uncached supplier evaluation"); return; }
                current.RecordPayload(receiver.Reference);
                current.RecordPayload(memo.Value.Reference);
                return;
            }
            bool additional = AuditSnapshotTableAndCounterReads && (key == forwardingPut || key == counterIterator || key == tableSize ||
                key is "com/google/common/collect/Tables.immutableCell(Ljava/lang/Object;Ljava/lang/Object;Ljava/lang/Object;)Lcom/google/common/collect/Table$Cell;" or
                "java/util/Arrays.copyOf([Ljava/lang/Object;I)[Ljava/lang/Object;" or
                "com/google/common/collect/HashMultiset.contains(Ljava/lang/Object;)Z" or
                "com/google/common/collect/HashMultiset.elementSet()Ljava/util/Set;" or
                "java/util/HashSet.stream()Ljava/util/stream/Stream;" or
                "org/apache/commons/lang3/tuple/Pair.getLeft()Ljava/lang/Object;" or
                "org/apache/commons/lang3/tuple/Pair.getRight()Ljava/lang/Object;");
            if (!additional && !SnapshotAuditedCalls.Contains(key)) { current.Reject("unobserved binding " + key); return; }
            var target = receiver.Reference;
            if (target != null && target.Identity < current.FirstIdentity &&
                !ReferenceEquals(target,current.Cache) && (key == forwardingPut || SnapshotMutatingCalls.Contains(key)))
            {
                current.Reject("borrowed call " + key);
                return;
            }
            current.RecordPayload(target);
            foreach(var argument in args) current.RecordPayload(argument.Reference);
        }

        private void ObserveSnapshotTableStorage(JObject holder,JavaTable table,bool mutation)
        {
            if (!AuditSnapshotTableAndCounterReads || observation is not { } current || current.Stop ||
                table.BornAt >= current.FirstIdentity)
                return;
            if (mutation) current.Reject("borrowed concrete table storage");
            else current.RecordTable(holder,table);
        }

        private void ObserveSnapshotCounterIterator(JObject holder,JavaMap counts)
        {
            // The canonical iterator only reads this backing map. Mutable
            // iterator operations are not audited and an escaping iterator
            // is rejected when freezing the owned copy graph.
            if (AuditSnapshotTableAndCounterReads && observation is { } current && !current.Stop)
                current.RecordMap(holder,counts);
        }

        private void InstallSnapshotCopyImages()
        {
            const string service = "forge/game/card/CardCopyService";
            const string signature = "(Ljava/util/Map;)Lforge/game/card/Card;";
            if (!Program.Classes.TryGetValue(service,out var type) ||
                !type.Methods.TryGetValue("getLKICopy" + signature,out var original) ||
                !type.Fields.TryGetValue("copyFrom:Lforge/game/card/Card;",out var copyFrom) ||
                !Program.Classes.TryGetValue("forge/game/GameEntity",out var entity) ||
                !entity.Fields.TryGetValue("id:I",out var id))
                return;

            if (Program.Classes.TryGetValue("forge/game/card/Card",out var cardType) &&
                cardType.Methods.TryGetValue("setZone(Lforge/game/zone/Zone;)V",out var setZone) &&
                cardType.Fields.TryGetValue("currentZone:Lforge/game/zone/Zone;",out snapshotZoneField) &&
                cardType.Fields.TryGetValue("view:Lforge/game/card/CardView;",out snapshotViewField) &&
                Program.Classes.TryGetValue("forge/trackable/TrackableObject",out var trackable) &&
                trackable.Fields.TryGetValue("tracker:Lforge/trackable/Tracker;",out snapshotTrackerField) &&
                trackable.Fields.TryGetValue("consumers:Ljava/util/Map;",out snapshotViewConsumers))
            {
                Bind("forge/game/card/Card","setZone","(Lforge/game/zone/Zone;)V",(_,receiver,args) =>
                {
                    if(receiver.Reference?.SnapshotProjection is { } projected)
                    {
                        if(frames.Count > 0 && frames[frames.Count-1].Method is
                            { Owner: "forge/game/zone/Zone", Name: "setCards" } &&
                            args[0].Reference?.ClassName == "forge/game/zone/Zone")
                        {
                            projected.SetInitialZone(args[0]);
                            return JHostResult.Complete();
                        }
                        projected.Materialize();
                    }
                    return JHostResult.Schedule(new JFrame(setZone,receiver,args));
                });
            }
            Bind(service,"getLKICopy",signature,(_,receiver,args) =>
            {
                JHostResult Stock() => JHostResult.Schedule(new JFrame(original,receiver,args));
                if (!UseSnapshotImages || !CanReuseCallFrames || !TryGetInstanceField(receiver.Reference!,copyFrom,out var src))
                    return Stock();
                if (src.Reference == null) return JHostResult.Complete(JValue.R(null));
                if (observation != null)
                {
                    observation.Reject("recursive card");
                    return Stock();
                }
                if (src.Reference.ClassName != "forge/game/card/Card" ||
                    args[0].Reference is not { ClassName: "java/util/HashMap", Payload: JavaMap map } mapHandle ||
                    map.Identity || map.Concurrent || map.Immutable || map.Sorted ||
                    map.EnumClass != null || map.Inverse != null)
                    return Stock();
                bool first = map.Entries.Count == 0;
                if (first && (!UseBufferedFirstSnapshot || !UseBufferedSnapshotCapture || snapshotBreadcrumbFrame != null ||
                    frames.Count < 2 || frames[frames.Count - 2].Method.Name != "bufferSnapshotList" || original.Body == null))
                    return Stock();
                if (!TryGetInstanceField(src.Reference,id,out var cardId))
                    return Stock();
                var lookup = JValue.R(new JObject("java/lang/Integer",0) { HostStorage = true, Boxed = cardId });
                if (MapIndex(map,lookup) >= 0) return Stock();
                var entry = copyImages.GetValue(src.Reference, _ => new SnapshotCacheEntry());

                bool TryReplay(out JValue copied)
                {
                    copied = default;
                    if (!TryReuseSnapshotImage(src.Reference,out var selected)) return false;
                    var image = selected.Image!;
                    var value = UseDeferredSnapshotImages && selected.CanDefer ? image.Defer(this) : image.Instantiate(this);
                    AppendMapEntry(map,new KeyValuePair<JValue,JValue>(value.Key,value.Card));
                    SnapshotImageHits++;
                    copied = value.Card;
                    return true;
                }

                JFrame? captureFrame = null;
                void BeginCapture()
                {
                    snapshotObservationFrame = captureFrame;
                    observation = new SnapshotObservation(identity + 1,mapHandle,map.Entries.Count,
                        linkVersion,snapshotStaticRevision,ExplainSnapshotFallbacks);
                }

                if (!first && TryReplay(out var reused)) return JHostResult.Complete(reused);

                // Let Forge run the real prefix and emit its real diagnostic.
                // Its generated body returns at every call boundary. The
                // adapter signals this exact frame only after its sink returns.
                // An uncached copy continues from its existing Java PC.
                JMethod? prefix = first ? new JMethod(original.Id,original.Owner,original.Name,original.Descriptor,
                    original.Access,original.MaxLocals,original.MaxStack,original.Handlers,(r,f) =>
                    {
                        if (ReferenceEquals(snapshotBreadcrumbFrame,f) && snapshotBreadcrumbComplete)
                        {
                            ClearSnapshotBreadcrumbFrame();
                            CheckLinkCaches();
                            if (map.Entries.Count == 0 && observation == null)
                            {
                                if (TryReplay(out var projected))
                                {
                                    BufferedFirstSnapshotHits++;
                                    return JStep.Return(projected);
                                }
                                BeginCapture();
                            }
                        }

                        var step = original.Body!(r,f);
                        if (step.Kind == JStepKind.Return && ReferenceEquals(snapshotBreadcrumbFrame,f))
                            ClearSnapshotBreadcrumbFrame();
                        return step;
                    }) : null;

                var wrapper = new JMethod(-99902,service,"captureCopy","()Lforge/game/card/Card;",8,0,1,
                    Array.Empty<JHandler>(), (r,f) =>
                    {
                        if (f.Pc == 0)
                        {
                            captureFrame = f;
                            var frame = new JFrame(prefix ?? original,receiver,args);
                            if (first)
                            {
                                snapshotBreadcrumbFrame = frame;
                                snapshotBreadcrumbOwner = f;
                            }
                            else BeginCapture();
                            f.Pc = 1;
                            frames.Add(frame);
                            return JStep.Continue;
                        }
                        var result = f.Pop();
                        var captured = observation;
                        observation = null;
                        snapshotObservationFrame = null;
                        if (captured == null) return JStep.Return(result);
                        captured.Cache = null;
                        captured.CheckWrites(r);
                        if (captured.Failure == null && map.Entries.Count == captured.MapStart + 1 &&
                            ReferenceEquals(result.Reference,map.Entries[captured.MapStart].Value.Reference))
                        {
                            var next = new SnapshotImage(captured.FirstIdentity,identity - captured.FirstIdentity + 1,
                                result,map.Entries[captured.MapStart].Key);
                            if (next.Valid)
                            {
                                if (WatchSnapshotMemberWrites)
                                    captured.WatchMembers();
                                next.ExcludesLookback = UseSnapshotLookbackSummary && snapshotExcludesLookback?.Invoke(result.Reference!,next) == true;
                                next.ExcludesReplacements = UseSnapshotReplacementSummary &&
                                    SnapshotHasNoReplacements(result.Reference!,next);
                                if (entry.Recent.Count == SnapshotCacheEntry.MaxVersions)
                                    entry.Recent.RemoveAt(entry.Recent.Count - 1);
                                entry.Recent.Insert(0,new SnapshotCacheVersion
                                { Image = next, Proof = captured, CanDefer = next.CanDefer(this) });
                                SnapshotImagesBuilt++;
                            }
                            else captured.Reject(next.Rejection ?? "unhandled image shape");
                        }
                        else if (captured.Failure == null) captured.Reject("unexpected map effects");
                        if (captured.Failure is { } failure)
                        {
                            if(captured.AdditionalFailures is { } details)
                                foreach(var reason in details) CountFallback(reason);
                            else CountFallback(failure);
                        }
                        return JStep.Return(result);
                    });
                return JHostResult.Schedule(new JFrame(wrapper,default,Array.Empty<JValue>()));
            });
        }

        private void CountFallback(string reason)
        {
            SnapshotCount(SnapshotImageRejections,reason);
        }
        private static void SnapshotCount(Dictionary<string,int> counts,string reason)
        { counts.TryGetValue(reason,out int prior);counts[reason] = prior + 1; }

        private void ObserveSnapshotObjectClone(JObject original)
        {
            if (observation is not { } current || original.Identity >= current.FirstIdentity)
                return;
            if (original.InstanceLayout is not { } layout ||
                original.ExistingFields is { Count: > 0 })
            {
                current.Reject("borrowed dynamic clone");
                return;
            }
            if (UseFrozenCloneFields && original.ClassName is "forge/game/spellability/SpellAbilityCondition" or
                "forge/game/spellability/SpellAbilityRestriction" or "forge/game/spellability/SpellAbilityVariables")
            {
                if (!current.Stop) current.RecordClonedFieldBlock(original);
                return;
            }
            for (int i = 0; i < original.IndexedFieldCount; i++) current.Record(original,layout.Fields[i],original.IndexedField(i));
        }
    }
}
