using System;
using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        public bool UseBufferedSnapshotCapture { get; set; } = true;
        public int BufferedSnapshotRows { get; private set; }
        public int BufferedSnapshotZones { get; private set; }
        public int BufferedSnapshotAppends { get; private set; }

        private void InstallBufferedSnapshots()
        {
            const string card = "forge/game/card/Card";
            const string collection = "forge/util/collect/FCollection";
            const string cardCollection = "forge/game/card/CardCollection";
            const string zone = "forge/game/zone/Zone";
            const string zoneDesc = "L" + zone + ";";
            const string zoneType = "forge/game/zone/ZoneType";
            const string game = "forge/game/Game";
            const string service = "forge/game/card/CardCopyService";
            const string eventType = "forge/game/event/GameEventZone";
            const string eventMode = "forge/game/event/EventValueChangeType";
            const string iterable = "Ljava/lang/Iterable;";
            const string copyList = "(" + iterable + "Ljava/util/Map;)Ljava/util/List;";
            const string copyCard = "(L" + card + ";Ljava/util/Map;)L" + card + ";";
            const string setCards = "(" + iterable + ")V";
            const string addAll = "(Ljava/util/Collection;)Z";
            const string setZone = "(" + zoneDesc + ")V";
            const string getPlayer = "()Lforge/game/player/Player;";
            const string eventCtor = "(L" + zoneType + ";Lforge/game/player/Player;L" + eventMode +
                ";L" + card + ";)V";

            JField? Field(string type,string member) =>
                Program.Classes.TryGetValue(type,out var cls) && cls.Fields.TryGetValue(member,out var value) ? value : null;
            JMethod? Method(string type,string member) =>
                Program.Classes.TryGetValue(type,out var cls) && cls.Methods.TryGetValue(member,out var value) ? value : null;
            var cardId = Field("forge/game/GameEntity","id:I");
            var cardsField = Field(zone,"cardList:L" + cardCollection + ";");
            var typeField = Field(zone,"zoneType:L" + zoneType + ";");
            var gameField = Field(zone,"game:L" + game + ";");
            var listField = Field(collection,"list:Ljava/util/ArrayList;");
            var sharedField = Field(collection,"sharedList:Z");
            var iteratorField = Field(collection,"liveIterators:I");
            var modField = Field(collection,"modCount:I");
            var hashTable = Field(collection,"hashTable:[Ljava/lang/Object;");
            var hashSize = Field(collection,"hashSize:I");
            var hashMask = Field(collection,"hashMask:I");
            var counter = Field(eventMode,"ComplexUpdate:L" + eventMode + ";");
            var originalCopyList = Method(service,"getLKICopyList" + copyList);
            var originalSetCards = Method(zone,"setCards" + setCards);
            var originalAddAll = Method(collection,"addAllUnique" + addAll);
            var originalCopy = Method(service,"getLKICopy" + copyCard);
            if (cardId == null || cardsField == null || typeField == null || gameField == null ||
                listField == null || sharedField == null || iteratorField == null || modField == null ||
                hashTable == null || hashSize == null || hashMask == null || counter == null ||
                originalCopyList == null || originalSetCards == null || originalAddAll == null || originalCopy == null)
                return;

            JValue Read(JObject value,JField field) =>
                TryGetInstanceField(value,field,out var result) ? result : default;
            bool Eligible() => UseBufferedSnapshotCapture && UseSnapshotImages && UseDeferredSnapshotImages &&
                CanReuseCallFrames && observation == null;
            bool CalledFrom(string owner,string name) =>
                frames.Count > 0 && frames[frames.Count-1].Method.Owner == owner &&
                frames[frames.Count-1].Method.Name == name;
            JavaList? ListData(JObject value) => Read(value,listField).Reference?.Payload as JavaList;
            bool MutableRows(JavaList? list) => list is
                { Immutable: false, FixedSize: false, Unique: false, Sorted: false, Storage.ExternalVersion: null,
                    Values: List<JValue> };
            bool Detached(JObject cardObject)
            {
                if (cardObject.SnapshotProjection != null) return true;
                return snapshotViewField is { } viewField && snapshotTrackerField is { } trackerField &&
                    snapshotViewConsumers is { } consumersField &&
                    Read(cardObject,viewField).Reference is { ClassName: "forge/game/card/DummyCardView" } view &&
                    Read(view,trackerField) is { Kind: JKind.Reference, Reference: null } &&
                    Read(view,consumersField) is { Kind: JKind.Reference, Reference: null };
            }

            Bind(service,"getLKICopyList",copyList,(_,receiver,args) =>
            {
                JHostResult Stock() => JHostResult.Schedule(new JFrame(originalCopyList,receiver,args) { InitializeOnEntry = true });
                if (!Eligible() || !CalledFrom(zone,"getLKICopy") ||
                    args[0].Reference is not { ClassName: cardCollection } source ||
                    args[1].Reference is not { ClassName: "java/util/HashMap", Payload: JavaMap map } ||
                    map.Identity || map.Immutable || map.Concurrent || map.Inverse != null || map.EnumClass != null ||
                    map.Sorted || !MutableRows(ListData(source)))
                    return Stock();
                var values = (List<JValue>)ListData(source)!.Values;
                // Incoming list order is frozen for this copy, like Forge's
                // snapshot iterator. Unknown card subclasses use the real copy.
                var input = values.ToArray();
                var result = new JavaList { Storage = new ListStorage { Values = new List<JValue>(input.Length) } };
                var output = JValue.R(HostObject("java/util/ArrayList",result));
                var cacheIds = new HashSet<int>();
                int synchronized = 0, position = 0;
                bool knownMap = true;
                bool SynchronizeExistingCopies()
                {
                    if (synchronized > map.Entries.Count) return false;
                    for (; synchronized < map.Entries.Count; synchronized++)
                    {
                        if (!TryBoxedInt(map.Entries[synchronized].Key,out int id)) return false;
                        cacheIds.Add(id);
                    }
                    return true;
                }
                var step = new JMethod(-99910,service,"bufferSnapshotList","()Ljava/util/List;",8,0,1,
                    Array.Empty<JHandler>(),(r,f) =>
                    {
                        if (f.Pc == 1)
                        {
                            // Stock may recurse through unusual cards or calls. Recheck
                            // keys before any further direct inserts, without retaining
                            // assumptions about what its callbacks have put in the map.
                            cacheIds.Clear();
                            synchronized = 0;
                            knownMap = SynchronizeExistingCopies();
                            result.Values.Add(f.Pop());
                            result.Version++;
                            f.Pc = 0;
                        }
                        while (position < input.Length)
                        {
                            if (!r.Tick()) return JStep.Yield;
                            var value = input[position++];
                            if (knownMap && value.Reference is { ClassName: card } live && map.Entries.Count > 0 &&
                                SynchronizeExistingCopies() &&
                                Read(live,cardId) is { Kind: JKind.Int } number && !cacheIds.Contains(number.Int) &&
                                TryReuseSnapshotImage(live,out var selected) && selected.CanDefer)
                            {
                                var copy = selected.Image!.Defer(r);
                                AppendMapEntry(map,new KeyValuePair<JValue,JValue>(copy.Key,copy.Card));
                                cacheIds.Add(number.Int);
                                synchronized++;
                                result.Values.Add(copy.Card);
                                result.Version++;
                                SnapshotImageHits++;
                                BufferedSnapshotRows++;
                                continue;
                            }
                            f.Pc = 1;
                            r.frames.Add(new JFrame(originalCopy,default,new[]{value,args[1]}) { InitializeOnEntry = true });
                            return JStep.Continue;
                        }
                        return JStep.Return(output);
                    });
                return JHostResult.Schedule(new JFrame(step,default,Array.Empty<JValue>()));
            });

            Bind(zone,"setCards",setCards,(runtime,receiver,args) =>
            {
                JHostResult Stock() => JHostResult.Schedule(new JFrame(originalSetCards,receiver,args));
                if (!Eligible() || !CalledFrom(zone,"getLKICopy") ||
                    receiver.Reference is not { ClassName: zone } objectZone ||
                    args[0].Reference is not { ClassName: "java/util/ArrayList", Payload: JavaList source } ||
                    !MutableRows(source) || source.Values.Count == 0 ||
                    Read(objectZone,cardsField).Reference is not { ClassName: cardCollection } destination ||
                    ListData(destination) is not { Values: List<JValue> rows } backing ||
                    !MutableRows(backing) || rows.Count != 0 || Read(destination,hashTable).Reference != null ||
                    Read(destination,sharedField).Int != 0 || Read(destination,iteratorField).Int != 0 ||
                    FindVirtualBinding(zone,"onChanged","()V",out _,out _) ||
                    FindVirtualBinding(zone,"getPlayer",getPlayer,out _,out _) ||
                    FindVirtualBinding(card,"hashCode","()I",out var hashOwner,out _) &&
                        hashOwner is not "java/lang/Object" ||
                    FindVirtualBinding(card,"equals","(Ljava/lang/Object;)Z",out var equalOwner,out _) &&
                        equalOwner is not ("java/lang/Object" or "forge/game/GameEntity") ||
                    FindVirtualBinding("forge/game/card/DummyCardView","updateZone","(Lforge/game/card/Card;)V",out _,out _) ||
                    !statics.TryGetValue(counter.StorageKey,out var updateMode))
                    return Stock();

                var ids = new HashSet<int>();
                var orderedIds = new List<int>(source.Values.Count);
                foreach (var value in source.Values)
                {
                    if (value.Reference is not { ClassName: card } entry || !Detached(entry) ||
                        Read(entry,cardId) is not { Kind: JKind.Int } id ||
                        !ids.Add(id.Int))
                        return Stock();
                    orderedIds.Add(id.Int);
                }
                // Plain snapshots have a detached view. Retain actual setZone
                // for any copy that lacks an installed deferred header.
                var step = new JMethod(-99911,zone,"bufferSnapshotZone","()V",8,0,2,Array.Empty<JHandler>(),(r,f) =>
                {
                    if (f.Pc == 0)
                    {
                        foreach (var value in source.Values)
                        {
                            if (value.Reference!.SnapshotProjection is { } projected)
                                projected.SetInitialZone(receiver);
                            else
                                r.InvokeSynchronous(card,"setZone",setZone,value,new[]{receiver});
                            rows.Add(value);
                        }
                        backing.Version = unchecked(backing.Version + rows.Count);
                        TrySetDeclaredInstanceField(destination,modField,
                            JValue.I(unchecked(Read(destination,modField).Int + rows.Count)));
                        if (rows.Count > 8)
                        {
                            int capacity = 32;
                            while (rows.Count > capacity - (capacity >> 2)) capacity <<= 1;
                            var table = NewArray("Ljava/lang/Object;",capacity);
                            int mask = capacity - 1;
                            for (int i = 0; i < rows.Count; i++)
                            {
                                int key = orderedIds[i];
                                int slot = (key ^ (int)((uint)key >> 16)) & mask;
                                while (table.Items[slot].Reference != null) slot = (slot + 1) & mask;
                                table.Items[slot] = rows[i];
                            }
                            TrySetDeclaredInstanceField(destination,hashTable,JValue.R(table));
                            TrySetDeclaredInstanceField(destination,hashMask,JValue.I(mask));
                            TrySetDeclaredInstanceField(destination,hashSize,JValue.I(rows.Count));
                        }
                        BufferedSnapshotZones++;
                        f.Pc = 2;
                    }
                    if (f.Pc == 2)
                    {
                        if (!r.EnsureInitialized(f,eventType)) return JStep.Continue;
                        var evt = JValue.R(r.Allocate(eventType));
                        r.InvokeSynchronous(eventType,"<init>",eventCtor,evt,
                            new[]{Read(objectZone,typeField),JValue.R(null),updateMode,JValue.R(null)},"invokespecial");
                        f.Push(Read(objectZone,gameField));
                        f.Push(evt);
                        return r.Call(f,game,"fireEvent","(Lforge/game/event/Event;)V","invokevirtual",1);
                    }
                    return JStep.ReturnVoid;
                });
                return JHostResult.Schedule(new JFrame(step,default,Array.Empty<JValue>()));
            });

            Bind(collection,"addAllUnique",addAll,(_,receiver,args) =>
            {
                JHostResult Stock() => JHostResult.Schedule(new JFrame(originalAddAll,receiver,args));
                if (!Eligible() || !CalledFrom(game,"copyLastState") ||
                    receiver.Reference is not { ClassName: cardCollection } target ||
                    args[0].Reference is not { ClassName: cardCollection } source ||
                    ReferenceEquals(target,source) || Read(target,hashTable).Reference != null ||
                    Read(target,sharedField).Int != 0 || Read(target,iteratorField).Int != 0)
                    return Stock();
                var backing = ListData(target);
                var incoming = ListData(source);
                if (!MutableRows(backing) || !MutableRows(incoming) ||
                    ReferenceEquals(backing!.Storage,incoming!.Storage))
                    return Stock();
                var rows = (List<JValue>)backing.Values;
                var insert = (List<JValue>)incoming.Values;
                if (insert.Count == 0) return Done(JValue.I(0));
                if (insert.Exists(c => c.Reference == null)) return Stock();
                int size = checked(rows.Count + insert.Count);
                if (rows.Capacity < size)
                {
                    rows.Capacity = size;
                    backing.Version++;
                }
                rows.AddRange(insert);
                backing.Version = unchecked(backing.Version + insert.Count);
                TrySetDeclaredInstanceField(target,modField,JValue.I(unchecked(Read(target,modField).Int + 1)));
                BufferedSnapshotAppends++;
                return Done(JValue.I(1));
            });
        }

        private bool TryReuseSnapshotImage(JObject card,out SnapshotCacheVersion selected)
        {
            selected = null!;
            if (!copyImages.TryGetValue(card,out var entry)) return false;
            for(int i=0;i<entry.Recent.Count;i++){
                var version=entry.Recent[i];
                if(version.Proof?.Valid(this)!=true)continue;
                selected=version;
                if(i!=0){
                    entry.Recent.RemoveAt(i);
                    entry.Recent.Insert(0,version);
                }
                return selected.Image!=null;
            }
            return false;
        }
    }
}
