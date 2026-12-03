using System;
using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        public bool NativeTriggerRegistration { get; set; } = true;
        public bool UseVersionedTriggerSourceIndex { get; set; } = true;
        public int NativeTriggerRegistrationCards { get; private set; }
        public long TriggerSourceIndexInactive { get; private set; }

        private void InstallNativeTriggerRegistration()
        {
            const string visitor = "forge/util/Visitor";
            const string scan = "(Ljava/lang/Iterable;)Z";
            const string handler = "forge/game/trigger/TriggerHandler";
            const string trigger = "forge/game/trigger/Trigger";
            const string card = "forge/game/card/Card";
            const string state = "forge/game/card/CardState";
            const string collection = "forge/util/collect/FCollection";
            const string keyword = "forge/game/keyword/KeywordInstance";
            const string keywords = "forge/game/keyword/KeywordCollection";
            const string baseTrait = "forge/game/CardTraitBase";
            const string triggerBase = "forge/game/TriggerReplacementBase";
            const string zone = "forge/game/zone/Zone";
            const string zoneType = "forge/game/zone/ZoneType";
            const string snapshot = "forge/util/collect/FSnapshotTable";
            const string table = "Lcom/google/common/collect/Table;";
            const string list = "Ljava/util/List;";
            const string map = "Ljava/util/Map;";

            JField? Field(string name, string key, string signature) =>
                Program.Classes.TryGetValue(name, out var c) &&
                c.Fields.TryGetValue(key + ":" + signature, out var field) ? field : null;

            if (!Program.Classes.TryGetValue(visitor, out var visitorClass) ||
                !visitorClass.Methods.TryGetValue("visitAll" + scan, out var original))
                return;
            JMethod? staticCollectorMethod = Program.Classes.TryGetValue(staticSourceAction,out var gameAction) &&
                gameAction.Methods.TryGetValue(staticCollector + collectorSignature,out var body) ? body : null;
            JMethod? replacementCollectorMethod = Program.Classes.TryGetValue(replacementCandidateCollector,out var replacements) &&
                replacements.Methods.TryGetValue("visit(Lforge/game/card/Card;)Z",out var replacementBody) ? replacementBody : null;
            JMethod? replacementListMethod = Program.Classes.TryGetValue(replacementHandler,out var handlerClass) &&
                handlerClass.Methods.TryGetValue(replacementListVisitor + replacementListVisitorSignature,out var listBody) ? listBody : null;
            const string register = "lambda$resetActiveTriggers$0";
            const string registerSignature = "(Lforge/game/card/CardCollectionView;Lforge/game/card/Card;)Z";
            JMethod? registerMethod = Program.Classes.TryGetValue(handler,out var triggerHandler) &&
                triggerHandler.Methods.TryGetValue(register+registerSignature,out var registerBody) ? registerBody : null;

            var active = Field(handler,"activeTriggers",list);
            var listField = Field(collection,"list","Ljava/util/ArrayList;");
            var current = Field(card,"currentState","L" + state + ";");
            var stateOwner = Field(state,"card","L" + card + ";");
            var states = Field(card,"states",map);
            var templates = Field(card,"clonedStates","Ljava/util/NavigableMap;");
            var changed = Field(card,"changedCardTraits",table);
            var changedText = Field(card,"changedCardTraitsByText",table);
            var changedTypes = Field(card,"changedCardTypes",table);
            var snap = Field(snapshot,"snap","L" + snapshot + "$Snap;");
            var snapCount = Field(snapshot + "$SortedSnap","n","I");
            var stateTriggers = Field(state,"triggers","L" + collection + ";");
            var cachedKeywords = Field(state,"cachedKeywords","L" + keywords + ";");
            var keywordMap = Field(keywords,"map","Lcom/google/common/collect/Multimap;");
            var keywordTriggers = Field(keyword,"triggers",list);
            var landTraits = Field(state,"landTraitChanges",list);
            var landTraitCard = Field(state + "$LandTraitChanges","state","L" + state + ";");
            var id = Field(trigger,"id","I");
            var mode = Field(trigger,"mode","Lforge/game/trigger/TriggerType;");
            var deferred = Field(trigger,"spawningAbility","Lforge/game/spellability/SpellAbility;");
            var validPhases = Field(trigger,"validPhases","Ljava/util/Set;");
            var validZones = Field(triggerBase,"validHostZones","Ljava/util/EnumSet;");
            var parameters = Field(baseTrait,"mapParams",map);
            var suppressed = Field(baseTrait,"suppressed","Z");
            var hostCard = Field(baseTrait,"hostCard","L" + card + ";");
            var phased = Field(card,"phasedOut","Lforge/game/player/Player;");
            var historical = Field(card,"savedLastKnownZone","L" + zone + ";");
            var liveZone = Field(card,"currentZone","L" + zone + ";");
            var zoneKind = Field(zone,"zoneType","L" + zoneType + ";");

            var keywordTypes = new Dictionary<string,bool>(StringComparer.Ordinal);
            var triggerTypes = new Dictionary<string,bool>(StringComparer.Ordinal);
            var discoveredIds = new HashSet<int>();
            var pending = new List<JValue>();
            int approvedBindingCount = bindings.Count;

            JValue Read(JObject? obj, JField? field) => obj != null && field != null &&
                TryGetInstanceField(obj,field,out var value) ? value : default;

            bool EmptySortedTable(JObject source, JField? field) =>
                Read(Read(source,field).Reference,snap).Reference is { ClassName: snapshot + "$SortedSnap" } head &&
                Read(head,snapCount) is { Kind: JKind.Int, Int: 0 };

            bool UsesImplementation(JObject obj,string method,string descriptor,string owner) =>
                Resolve(obj.ClassName,method,descriptor)?.Owner == owner && !bindings.ContainsKey(owner + "." + method + descriptor);

            bool KeywordHasNoTrigger(JObject value)
            {
                if (!keywordTypes.TryGetValue(value.ClassName,out bool compatible))
                    keywordTypes[value.ClassName] = compatible =
                        UsesImplementation(value,"applyTrigger","(" + list + ")" + list,keyword) &&
                        UsesImplementation(value,"getTriggers","()Ljava/util/Collection;",keyword);
                return compatible && Read(value,keywordTriggers).Reference?.Payload is JavaList { Values.Count: 0 };
            }

            JavaList? PrintedTriggers(JObject? source)
            {
                if (source?.ClassName != card ||
                    Read(source,current).Reference is not { ClassName: state } face ||
                    !ReferenceEquals(Read(face,stateOwner).Reference,source) ||
                    Read(source,templates).Reference?.Payload is not JavaMap { Entries.Count: 0 } ||
                    Read(source,states).Reference?.Payload is not JavaMap { Entries.Count: 1 } faces ||
                    InspectEnumName(faces.Entries[0].Key) != "Original" ||
                    !ReferenceEquals(faces.Entries[0].Value.Reference,face) ||
                    !EmptySortedTable(source,changed) || !EmptySortedTable(source,changedText) ||
                    !EmptySortedTable(source,changedTypes) ||
                    Read(face,landTraits).Reference?.Payload is not JavaList { Values.Count: 1 } land ||
                    Read(land.Values[0].Reference,landTraitCard).Reference != face ||
                    Read(Read(face,cachedKeywords).Reference,keywordMap).Reference?.Payload is not JavaMultimap bucket ||
                    Read(Read(face,stateTriggers).Reference,listField).Reference?.Payload is not JavaList printed)
                    return null;

                foreach (var row in bucket.Entries)
                    if (row.Value.Reference is not { } instance || !KeywordHasNoTrigger(instance))
                        return null;
                return printed;
            }

            bool TrackTriggerlessCard(JValue value, StaticSourceIndex index)
            {
                var source = value.Reference;
                if (source?.SnapshotProjection != null || PrintedTriggers(source) is not
                    { Storage.ExternalVersion: null } printed) return false;

                foreach (var entry in printed.Values)
                {
                    var candidate = entry.Reference;
                    if (!TryTriggerId(candidate,out _) || Eligible(candidate!) != false || !TrackInactive(candidate!,index))
                        return false;
                }

                var face = Read(source,current).Reference!;
                var printedCollection = Read(face,stateTriggers).Reference;
                var keywordCollection = Read(face,cachedKeywords).Reference;
                var keywords = (JavaMultimap)Read(keywordCollection,keywordMap).Reference!.Payload!;
                var faces = (JavaMap)Read(source,states).Reference!.Payload!;
                var clones = (JavaMap)Read(source,templates).Reference!.Payload!;
                var land = (JavaList)Read(face,landTraits).Reference!.Payload!;
                if (faces.Inverse != null || clones.Inverse != null || land.Storage.ExternalVersion != null ||
                    !index.Watch(source,current) || !index.Watch(source,states) || !index.Watch(source,templates) ||
                    !index.Watch(source,changed) || !index.Watch(source,changedText) || !index.Watch(source,changedTypes) ||
                    !index.Watch(Read(source,changed).Reference,snap) || !index.Watch(Read(source,changedText).Reference,snap) ||
                    !index.Watch(Read(source,changedTypes).Reference,snap) ||
                    !index.Watch(face,stateOwner) || !index.Watch(face,stateTriggers) || !index.Watch(face,cachedKeywords) ||
                    !index.Watch(face,landTraits) || !index.Watch(land.Values[0].Reference,landTraitCard) ||
                    !index.Watch(printedCollection,listField) || !index.Watch(keywordCollection,keywordMap)) return false;

                foreach (var row in keywords.Entries)
                {
                    var instance = row.Value.Reference;
                    if (Read(instance,keywordTriggers).Reference?.Payload is not JavaList { Storage.ExternalVersion: null } granted ||
                        !index.Watch(instance,keywordTriggers)) return false;
                    granted.Storage.StaticSourceChanged = index.Changed;
                }
                printed.Storage.StaticSourceChanged = index.Changed;
                faces.Storage.StaticSourceChanged = index.Changed;
                clones.Storage.StaticSourceChanged = index.Changed;
                land.Storage.StaticSourceChanged = index.Changed;
                keywords.StaticSourceChanged = index.Changed;
                TriggerSourceIndexInactive += printed.Values.Count;
                return true;
            }

            bool TrackInactive(JObject candidate, StaticSourceIndex index)
            {
                // Eligible returns false only for a suppressed trigger or a
                // zone mismatch. A phase change cannot activate either one.
                if (!index.Watch(candidate,suppressed)) return false;
                if (Read(candidate,suppressed).Int != 0) return true;
                var source = Read(candidate,hostCard).Reference;
                if (!index.Watch(candidate,hostCard) || !index.Watch(candidate,validZones) ||
                    !index.Watch(candidate,deferred) || !index.Watch(source,phased) ||
                    !index.Watch(source,historical) || !index.Watch(source,liveZone)) return false;

                if (Read(candidate,validZones).Reference?.Payload is JavaList zones)
                {
                    if (zones.Storage.ExternalVersion != null) return false;
                    zones.Storage.StaticSourceChanged = index.Changed;
                }
                var actual = Read(source,historical).Reference ?? Read(source,liveZone).Reference;
                return actual == null || index.Watch(actual,zoneKind);
            }

            bool TryTriggerId(JObject? item,out int identity)
            {
                identity=0;
                if (item == null || Read(item,id) is not { Kind:JKind.Int } identifier)
                    return false;
                if (!triggerTypes.TryGetValue(item.ClassName,out bool compatible))
                    triggerTypes[item.ClassName] = compatible =
                        UsesImplementation(item,"getId","()I",trigger) &&
                        UsesImplementation(item,"getMode","()Lforge/game/trigger/TriggerType;",trigger) &&
                        UsesImplementation(item,"getSpawningAbility","()Lforge/game/spellability/SpellAbility;",trigger) &&
                        UsesImplementation(item,"hasParam","(Ljava/lang/String;)Z",baseTrait) &&
                        UsesImplementation(item,"getHostCard","()Lforge/game/card/Card;",baseTrait);
                identity=identifier.Int;
                return compatible;
            }

            bool? Eligible(JObject item)
            {
                if (Read(item,validPhases) is not { Kind:JKind.Reference, Reference:null } ||
                    Read(item,parameters).Reference?.Payload is not JavaMap values ||
                    Read(item,mode).Reference is not { ClassName:"forge/game/trigger/TriggerType" } modeValue ||
                    InspectEnumName(JValue.R(modeValue)) == "Always" ||
                    Read(item,suppressed) is not { Kind:JKind.Int } suppressedValue)
                    return null;

                foreach (var pair in values.Entries)
                    if (pair.Key.Reference?.Text is not string name || name is "PlayerTurn" or "NotPlayerTurn" or
                        "OpponentTurn" or "FirstUpkeep" or "FirstUpkeepThisGame" or "FirstCombat" or "TurnCount")
                        return null;
                if (suppressedValue.Int != 0)
                    return false;
                if (Read(item,deferred) is not { Kind:JKind.Reference } spawning)
                    return null;
                if (spawning.Reference != null)
                    return true;

                if (Read(item,hostCard).Reference is not { ClassName:card } source ||
                    Read(source,phased) is not { Kind:JKind.Reference } phasedValue ||
                    Read(item,validZones) is not { Kind:JKind.Reference } permitted)
                    return null;
                if (phasedValue.Reference != null)
                    return false;
                if (permitted.Reference == null)
                    return true;
                if (permitted.Reference.Payload is not JavaList { EnumClass:zoneType } zones)
                    return null;
                if (zones.Values.Count == 0)
                    return true;

                if (Read(source,historical) is not { Kind:JKind.Reference } before ||
                    Read(source,liveZone) is not { Kind:JKind.Reference } now)
                    return null;
                var actual = before.Reference ?? now.Reference;
                if (actual == null)
                    return false;
                if (Read(actual,zoneKind).Reference is not { ClassName:zoneType } actualType)
                    return null;
                foreach (var value in zones.Values)
                    if (ReferenceEquals(value.Reference,actualType))
                        return true;
                return false;
            }

            JHostResult ScanMixedTriggerSources(JValue receiver, JValue[] args, JLambdaValue lambda)
            {
                if (registerMethod == null || lambda.Site.ImplementationDescriptor != registerSignature ||
                    lambda.Site.ReferenceKind != 5 || observation != null ||
                    Read(args[0].Reference,listField).Reference?.Payload is not JavaList { Storage.ExternalVersion: null })
                    return JHostResult.Schedule(new JFrame(original,receiver,args));

                // A zone may contain a single granted or conditional trigger
                // among many cards with none. Preserve Forge's original visitor
                // for every possible source, in order, without visiting empty cards.
                int next = 0;
                var scanMixed = new JMethod(-99920, handler, "scanMixedTriggerSources", "()Z", 8, 0, 1,
                    Array.Empty<JHandler>(), (runtime,frame) =>
                    {
                        if (frame.Pc == 1 && frame.Pop().Int == 0) return JStep.Return(JValue.I(0));
                        frame.Pc = 0;
                        while (Read(args[0].Reference,listField).Reference?.Payload is JavaList live && next < live.Values.Count)
                        {
                            if (!runtime.Tick()) return JStep.Yield;
                            var value = live.Values[next++];
                            if (PrintedTriggers(value.Reference)?.Values.Count == 0) continue;
                            frame.Pc = 1;
                            frames.Add(new JFrame(registerMethod,lambda.Captures[0],new[]{lambda.Captures[1],value}));
                            return JStep.Continue;
                        }
                        return JStep.Return(JValue.I(1));
                    });
                return JHostResult.Schedule(new JFrame(scanMixed,default,Array.Empty<JValue>()));
            }

            Bind(visitor,"visitAll",scan,(_,receiver,args) =>
            {
                if (replacementCollectorMethod != null && receiver.Reference?.ClassName == replacementCandidateCollector &&
                    TryIndexedReplacementVisit(receiver,args[0],replacementCollectorMethod,out var indexedReplacements))
                    return indexedReplacements;
                if (replacementListMethod != null && receiver.Reference?.Lambda is { } replacementList &&
                    TryIndexedReplacementListVisit(replacementList,args[0],replacementListMethod,out var indexedList))
                    return indexedList;
                if (staticCollectorMethod != null && receiver.Reference?.Lambda is { } collector &&
                    TryStaticSourceVisit(collector,args[0],staticCollectorMethod,out var indexed))
                    return indexed;
                if (!NativeTriggerRegistration || !CanReuseCallFrames || receiver.Reference?.Lambda is not { } lambda ||
                    lambda.Site.Owner != handler || lambda.Site.Method != register ||
                    lambda.Captures.Length != 2 || lambda.Captures[1].Reference != null ||
                    lambda.Captures[0].Reference is not { ClassName:handler } source ||
                    args[0].Reference?.ClassName != "forge/game/card/CardCollection" ||
                    Read(args[0].Reference,listField).Reference?.Payload is not JavaList cards ||
                    Read(source,active).Reference is not { ClassName:"java/util/ArrayList", Payload:JavaList registered } ||
                    registered.Immutable || registered.FixedSize || registered.Unique || registered.Sorted)
                    return JHostResult.Schedule(new JFrame(original,receiver,args));

                if (approvedBindingCount != bindings.Count)
                {
                    keywordTypes.Clear();
                    triggerTypes.Clear();
                    approvedBindingCount = bindings.Count;
                    if (staticSourceIndex != null) staticSourceIndex.StateVersion++;
                }

                if (UseVersionedTriggerSourceIndex && UseVersionedStaticSourceIndex && registerMethod != null &&
                    lambda.Site.ImplementationDescriptor == registerSignature && lambda.Site.ReferenceKind == 5 && observation == null &&
                    TryIndexedRuleVisit(args[0].Reference!,false,value => new JFrame(registerMethod,lambda.Captures[0],
                        new[]{lambda.Captures[1],value}),out var indexedTriggers,TrackTriggerlessCard)) return indexedTriggers;
                pending.Clear();
                discoveredIds.Clear();
                foreach (var entry in registered.Values)
                    if (!TryTriggerId(entry.Reference,out int number))
                        return ScanMixedTriggerSources(receiver,args,lambda);
                    else
                        discoveredIds.Add(number);

                foreach (var value in cards.Values)
                {
                    if (PrintedTriggers(value.Reference) is not { } natural)
                        return ScanMixedTriggerSources(receiver,args,lambda);
                    foreach (var candidate in natural.Values)
                    {
                        if (!TryTriggerId(candidate.Reference,out int number) || Eligible(candidate.Reference!) is not bool valid)
                            return ScanMixedTriggerSources(receiver,args,lambda);
                        if (valid && discoveredIds.Add(number))
                            pending.Add(candidate);
                    }
                }

                // The original lambda never stops its scan. Use the same ordered
                // list append and leave all unusual shapes to that implementation.
                foreach (var entry in pending)
                    AddNative(registered,entry);
                NativeTriggerRegistrationCards += cards.Values.Count;
                pending.Clear();
                return JHostResult.Complete(JValue.I(1));
            });
        }
    }
}
