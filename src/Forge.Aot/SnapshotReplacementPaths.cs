using System;
using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        public bool UseSnapshotReplacementSummary { get; set; } = true;
        public int SnapshotReplacementSummaryHits { get; private set; }
        public long NativeEmptyLiveReplacementSources { get; private set; }
        public long NativeZeroReplacementFlags { get; private set; }
        private const string replacementCandidateCollector = "forge/game/replacement/ReplacementHandler$LayerCandidateCollector";
        private const string replacementHandler = "forge/game/replacement/ReplacementHandler";
        private const string replacementListVisitor = "lambda$getReplacementList$0";
        private const string replacementListVisitorSignature =
            "(Lforge/game/card/CardCollection;Lforge/game/replacement/ReplacementType;Ljava/util/Map;Lforge/game/replacement/ReplacementLayer;Ljava/util/List;Lforge/game/card/Card;)Z";
        private Func<JObject,StaticSourceIndex,bool>? watchEmptyReplacementSource;
        private Func<JObject,SnapshotImage?,bool>? snapshotExcludesReplacements;
        private bool SnapshotHasNoReplacements(JObject card,SnapshotImage image) =>
            snapshotExcludesReplacements?.Invoke(card,image) == true;

        private void InstallSnapshotReplacementSummary()
        {
            const string card = "forge/game/card/Card";
            const string stateType = "forge/game/card/CardState";
            const string collection = "forge/util/collect/FCollection";
            const string table = "forge/util/collect/FSnapshotTable";
            const string sorted = table + "$SortedSnap";
            const string keywords = "forge/game/keyword/KeywordCollection";
            const string keyword = "forge/game/keyword/KeywordInstance";
            const string cardType = "forge/card/CardType";
            const string typeView = "Lforge/card/CardTypeView;";
            const string signature = "()Lforge/util/collect/FCollectionView;";
            const string emptyKey = collection + ".EMPTY:L" + collection + ";";

            JField? Field(string owner,string name,string descriptor) =>
                Program.Classes.TryGetValue(owner,out var cls) &&
                cls.Fields.TryGetValue(name + ":" + descriptor,out var value) ? value : null;

            var states = Field(card,"states","Ljava/util/Map;");
            var current = Field(card,"currentState","L" + stateType + ";");
            var cloned = Field(card,"clonedStates","Ljava/util/NavigableMap;");
            var changes = Field(card,"changedCardTraits","Lcom/google/common/collect/Table;");
            var text = Field(card,"changedCardTraitsByText","Lcom/google/common/collect/Table;");
            var changedTypes = Field(card,"changedCardTypes","Lcom/google/common/collect/Table;");
            var stateOwner = Field(stateType,"card","L"+card+";");
            var snap = Field(table,"snap","L" + table + "$Snap;");
            var size = Field(sorted,"n","I");
            var land = Field(stateType,"landTraitChanges","Ljava/util/List;");
            var intrinsic = Field(stateType,"replacementEffects","L" + collection + ";");
            var keyCache = Field(stateType,"cachedKeywords","L" + keywords + ";");
            var keyMap = Field(keywords,"map","Lcom/google/common/collect/Multimap;");
            var keyEffects = Field(keyword,"replacements","Ljava/util/List;");
            var printed = Field(stateType,"type","L"+cardType+";");
            var adjusted = Field(stateType,"changedType",typeView);
            var core = Field(cardType,"coreTypes","Ljava/util/Set;");
            var subs = Field(cardType,"subtypes","Ljava/util/Set;");
            var all = Field(cardType,"allCreatureTypes","Z");
            var incomplete = Field(cardType,"incomplete","Z");
            var counters = Field("forge/game/GameEntity","counters","Lcom/google/common/collect/Multiset;");
            var contents = Field(collection,"list","Ljava/util/ArrayList;");
            if (states == null || current == null || cloned == null || changes == null || text == null ||
                snap == null || size == null || land == null || intrinsic == null || keyCache == null ||
                keyMap == null || keyEffects == null || printed == null || adjusted == null ||
                core == null || subs == null || all == null || incomplete == null || counters == null || contents == null ||
                !Program.Classes.TryGetValue(card,out var cardClass) ||
                !cardClass.Methods.TryGetValue("getReplacementEffects" + signature,out var original))
                return;
            JValue Read(JObject? value,JField field) =>
                value != null && TryGetInstanceField(value,field,out var result) ? result : default;
            bool IsOwned(JObject? value,SnapshotImage? image) =>
                value != null && (image == null || image.IsPrivateAtCapture(value));
            bool NoTraitTable(JObject value,JField field,SnapshotImage? image)
            {
                var holder = Read(value,field).Reference;
                return holder?.ClassName == table && IsOwned(holder,image) &&
                    Read(holder,snap).Reference is { ClassName: sorted } inner &&
                    Read(inner,size) is { Kind: JKind.Int, Int: 0 };
            }
            bool SafeType(JObject? type,SnapshotImage? image)
            {
                if (type?.ClassName != cardType || !IsOwned(type,image) ||
                    Read(type,all) is not { Kind: JKind.Int, Int: 0 } ||
                    Read(type,incomplete) is not { Kind: JKind.Int, Int: 0 })
                    return false;
                var coreList = Read(type,core).Reference;
                var subList = Read(type,subs).Reference;
                if (!IsOwned(coreList,image) || !IsOwned(subList,image) ||
                    coreList?.Payload is not JavaList { Values: List<JValue> front } ||
                    subList?.Payload is not JavaList { Values: List<JValue> back })
                    return false;
                foreach (var value in front)
                    if (InspectEnumName(value) is null or "Planeswalker" or "Battle") return false;
                foreach (var value in back)
                    if (value.Reference?.Text is null or "Saga" or "Adventure" or "Omen" or "Vengeance") return false;
                return true;
            }
            bool EmptyIntrinsic(JObject state,SnapshotImage? image)
            {
                var owner = Read(state,intrinsic).Reference;
                var rows = Read(owner,contents).Reference;
                return IsOwned(owner,image) && IsOwned(rows,image) &&
                    rows?.Payload is JavaList { Values: List<JValue> { Count: 0 } };
            }

            // Only empty results may be supplied from a dormant image, and only
            // to the resolver that consumes them as a read-only sequence.
            snapshotExcludesReplacements = (source,image) =>
            {
                var state = Read(source,current).Reference;
                var stateList = Read(source,states).Reference;
                var cloneList = Read(source,cloned).Reference;
                if (state?.ClassName != stateType || !IsOwned(state,image) ||
                    !IsOwned(stateList,image) || !IsOwned(cloneList,image) ||
                    stateList?.Payload is not JavaMap { Entries.Count: 1 } faces ||
                    InspectEnumName(faces.Entries[0].Key) != "Original" ||
                    !ReferenceEquals(faces.Entries[0].Value.Reference,state) ||
                    cloneList?.Payload is not JavaMap { Entries.Count: 0 } ||
                    !NoTraitTable(source,changes,image) || !NoTraitTable(source,text,image) ||
                    !EmptyIntrinsic(state,image))
                    return false;
                var landList = Read(state,land).Reference;
                var initial = Read(state,printed).Reference;
                if (landList?.Payload is not JavaList { Immutable: true, Values: List<JValue> landRows } ||
                    !IsOwned(landList,image) ||
                    !SafeType(initial,image) || !SafeType(Read(state,adjusted).Reference ?? initial,image))
                    return false;
                foreach (var row in landRows)
                    if (row.Reference?.ClassName != "forge/game/card/CardState$LandTraitChanges") return false;
                var liveCounters = Read(source,counters).Reference;
                if (!IsOwned(liveCounters,image) || liveCounters?.Payload is not JavaMap bag)
                    return false;
                foreach (var item in bag.Entries)
                    if (InspectEnumName(item.Key) is null or "SHIELD" or "STUN" or "FINALITY") return false;
                var collectionObject = Read(state,keyCache).Reference;
                var mapObject = Read(collectionObject,keyMap).Reference;
                if (!IsOwned(collectionObject,image) || !IsOwned(mapObject,image) ||
                    mapObject?.Payload is not JavaMultimap effects)
                    return false;
                foreach (var effect in effects.Entries)
                {
                    var entry = effect.Value.Reference;
                    if (entry == null || !IsOwned(entry,image) ||
                        (image == null && entry.ClassName != "forge/game/keyword/SimpleKeyword") ||
                        Resolve(entry.ClassName,"getReplacements","()Ljava/util/Collection;")?.Owner != keyword ||
                        Resolve(entry.ClassName,"applyReplacementEffect","(Ljava/util/List;)Ljava/util/List;")?.Owner != keyword)
                        return false;
                    var result = Read(entry,keyEffects).Reference;
                    if (!IsOwned(result,image) ||
                        result?.Payload is not JavaList { Values: List<JValue> { Count: 0 } })
                        return false;
                }
                return true;
            };
            watchEmptyReplacementSource = (source,index) =>
            {
                if (!snapshotExcludesReplacements(source,null)) return false;
                var state = Read(source,current).Reference!;
                var flags = Read(state,land).Reference!;
                var traits = Read(source,changes).Reference;
                var textTraits = Read(source,text).Reference;
                var own = Read(state,intrinsic).Reference;
                var cache = Read(state,keyCache).Reference;
                if (!index.Watch(source,current) || !index.Watch(source,states) || !index.Watch(source,cloned) ||
                    !index.Watch(source,changes) || !index.Watch(source,text) || !index.Watch(source,counters) ||
                    !index.Watch(state,land) || !index.Watch(state,intrinsic) || !index.Watch(state,keyCache) ||
                    !index.Watch(state,printed) || !index.Watch(state,adjusted) || !index.Watch(traits,snap) ||
                    !index.Watch(textTraits,snap) || !index.Watch(own,contents) || !index.Watch(cache,keyMap) ||
                    !TrackType(Read(state,printed).Reference,index) ||
                    Read(state,adjusted).Reference is { } changed && !TrackType(changed,index) ||
                    !TrackList(Read(own,contents).Reference,index) || !TrackList(flags,index) ||
                    !TrackMap(Read(source,states).Reference,index) || !TrackMap(Read(source,cloned).Reference,index) ||
                    !TrackMap(Read(source,counters).Reference,index) ||
                    Read(cache,keyMap).Reference?.Payload is not JavaMultimap keywordMap)
                    return false;
                foreach (var row in keywordMap.Entries)
                    if (!index.Watch(row.Value.Reference,keyEffects) ||
                        !TrackList(Read(row.Value.Reference,keyEffects).Reference,index)) return false;
                keywordMap.StaticSourceChanged = index.Changed;
                return true;
            };

            bool TrackType(JObject? type,StaticSourceIndex index) =>
                index.Watch(type,core) && index.Watch(type,subs) && index.Watch(type,all) && index.Watch(type,incomplete) &&
                TrackList(Read(type,core).Reference,index) && TrackList(Read(type,subs).Reference,index);
            bool TrackList(JObject? owner,StaticSourceIndex index)
            {
                if (owner?.Payload is not JavaList { Storage.ExternalVersion: null } list) return false;
                list.Storage.StaticSourceChanged = index.Changed;
                return true;
            }
            bool TrackMap(JObject? owner,StaticSourceIndex index)
            {
                if (owner?.Payload is not JavaMap { Inverse: null } map) return false;
                map.Storage.StaticSourceChanged = index.Changed;
                return true;
            }
            if (changedTypes != null && stateOwner != null &&
                Program.Classes.TryGetValue(stateType,out var cardState) &&
                cardState.Methods.TryGetValue("replacementFlags(Z)I",out var replacementFlags))
            {
                Bind(stateType,"replacementFlags","(Z)I",(_,receiver,args) =>
                {
                    if (CanReuseCallFrames && observation == null &&
                        receiver.Reference is { ClassName: stateType } state &&
                        Read(state,stateOwner).Reference is { ClassName: card } source &&
                        NoTraitTable(source,changedTypes,null) &&
                        Read(state,printed).Reference is { } printedType &&
                        SafeType(printedType,null) &&
                        (Read(state,adjusted).Reference is not { } changedType ||
                            ReferenceEquals(printedType,changedType) || SafeType(changedType,null)) &&
                        (args[0].Int == 0 || Read(source,counters).Reference is
                            { ClassName: "com/google/common/collect/HashMultiset", Payload: JavaMap { Entries.Count: 0 } }))
                    {
                        NativeZeroReplacementFlags++;
                        return Done(JValue.I(0));
                    }
                    return JHostResult.Schedule(new JFrame(replacementFlags,receiver,args));
                });
            }
            Bind(card,"getReplacementEffects",signature,(_,receiver,args) =>
            {
                if (CanReuseCallFrames && observation == null &&
                    receiver.Reference is { ClassName: card, SnapshotProjection: null } live &&
                    frames.Count > 0 && frames[frames.Count-1].Method.Owner == replacementHandler &&
                    frames[frames.Count-1].Method.Name == replacementListVisitor &&
                    statics.TryGetValue(emptyKey,out var empty) &&
                    empty.Reference is { ClassName: collection+"$EmptyFCollection" } &&
                    snapshotExcludesReplacements(live,null))
                {
                    NativeEmptyLiveReplacementSources++;
                    return JHostResult.Complete(empty);
                }
                if (CanReuseCallFrames && observation == null && UseSnapshotReplacementSummary &&
                    receiver.Reference?.SnapshotProjection is { ExcludesReplacements: true } &&
                    frames.Count > 0 && frames[frames.Count-1].Method.Owner == replacementHandler &&
                    frames[frames.Count-1].Method.Name == replacementListVisitor &&
                    statics.TryGetValue(emptyKey,out var snapshotEmpty) &&
                    snapshotEmpty.Reference is { ClassName: collection+"$EmptyFCollection" })
                {
                    SnapshotReplacementSummaryHits++;
                    return JHostResult.Complete(snapshotEmpty);
                }
                return JHostResult.Schedule(new JFrame(original,receiver,args));
            });
        }
    }
}
