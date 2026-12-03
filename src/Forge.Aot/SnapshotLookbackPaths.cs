using System;
using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        public bool UseSnapshotLookbackSummary { get; set; } = true;
        public int SnapshotLookbackSummaryHits { get; private set; }
        private Func<JObject,SnapshotImage,bool>? snapshotExcludesLookback;

        private void InstallSnapshotLookbackSummary()
        {
            const string card = "forge/game/card/Card";
            const string cardState = "forge/game/card/CardState";
            const string collection = "forge/util/collect/FCollection";
            const string table = "forge/util/collect/FSnapshotTable";
            const string sortedSnap = table + "$SortedSnap";
            const string trigger = "forge/game/trigger/Trigger";
            const string type = "forge/game/trigger/TriggerType";
            const string handler = "forge/game/trigger/TriggerHandler";
            const string keywords = "forge/game/keyword/KeywordCollection";
            const string keyword = "forge/game/keyword/KeywordInstance";
            const string signature = "(L" + card + ";)V";

            JField? Field(string owner,string name,string descriptor) =>
                Program.Classes.TryGetValue(owner,out var cls) &&
                cls.Fields.TryGetValue(name + ":" + descriptor,out var value) ? value : null;
            var states = Field(card,"states","Ljava/util/Map;");
            var current = Field(card,"currentState","L" + cardState + ";");
            var cloned = Field(card,"clonedStates","Ljava/util/NavigableMap;");
            var changedTraits = Field(card,"changedCardTraits","Lcom/google/common/collect/Table;");
            var changedByText = Field(card,"changedCardTraitsByText","Lcom/google/common/collect/Table;");
            var snap = Field(table,"snap","L" + table + "$Snap;");
            var size = Field(sortedSnap,"n","I");
            var landTraits = Field(cardState,"landTraitChanges","Ljava/util/List;");
            var stateTriggers = Field(cardState,"triggers","L" + collection + ";");
            var stateKeywords = Field(cardState,"cachedKeywords","L" + keywords + ";");
            var keywordMap = Field(keywords,"map","Lcom/google/common/collect/Multimap;");
            var keywordTriggers = Field(keyword,"triggers","Ljava/util/List;");
            var mode = Field(trigger,"mode","L" + type + ";");
            var list = Field(collection,"list","Ljava/util/ArrayList;");
            if (states == null || current == null || cloned == null || changedTraits == null || changedByText == null ||
                snap == null || size == null || landTraits == null || stateTriggers == null || stateKeywords == null ||
                keywordMap == null || keywordTriggers == null || mode == null || list == null ||
                !Program.Classes.TryGetValue(handler,out var handlers) ||
                !handlers.Methods.TryGetValue("registerActiveLTBTrigger" + signature,out var original))
                return;
            JValue Read(JObject? value,JField field) =>
                value != null && TryGetInstanceField(value,field,out var result) ? result : default;
            bool Empty(JObject? value,SnapshotImage image) => value?.ClassName == table && image.IsPrivateAtCapture(value) &&
                Read(value,snap).Reference is { ClassName: sortedSnap } inner &&
                Read(inner,size) is { Kind: JKind.Int, Int: 0 };

            bool ForwardOnly(JValue value,SnapshotImage image)
            {
                if (value.Reference is not { } t || !image.IsPrivateAtCapture(t) ||
                    Resolve(t.ClassName,"looksBackInTime","()Z")?.Owner != trigger ||
                    Resolve(t.ClassName,"getMode","()L" + type + ";")?.Owner != trigger ||
                    InspectEnumName(Read(t,mode)) is not string name)
                    return false;
                return name is not ("Exploited" or "Destroyed" or "Sacrificed" or "SacrificedOnce" or
                    "ChangesZone" or "ChangesZoneAll");
            }

            bool AllForward(JObject? holder,SnapshotImage image)
            {
                if (!image.IsPrivateAtCapture(holder) || holder?.Payload is not JavaList
                    { Storage.ExternalVersion: null, Values: List<JValue> rows })
                    return false;
                foreach (var value in rows) if (!ForwardOnly(value,image)) return false;
                return true;
            }

            // The shared image already preserves the exact copied trait state.
            // Certify only absent history registrations. Complex face/state or
            // keyword changes hydrate and retain the generated source behavior.
            snapshotExcludesLookback = (value,image) =>
            {
                var faces = Read(value,states).Reference;
                var copies = Read(value,cloned).Reference;
                if (value.ClassName != card || Read(value,current).Reference is not { ClassName: cardState } state ||
                    !image.IsPrivateAtCapture(state) || !image.IsPrivateAtCapture(faces) || !image.IsPrivateAtCapture(copies) ||
                    faces?.Payload is not JavaMap { Entries.Count: 1 } stateMap ||
                    !ReferenceEquals(stateMap.Entries[0].Value.Reference,state) ||
                    InspectEnumName(stateMap.Entries[0].Key) != "Original" ||
                    copies?.Payload is not JavaMap { Entries.Count: 0 } ||
                    !Empty(Read(value,changedTraits).Reference,image) || !Empty(Read(value,changedByText).Reference,image))
                    return false;
                var land = Read(state,landTraits).Reference;
                var triggers = Read(state,stateTriggers).Reference;
                var collection = Read(state,stateKeywords).Reference;
                var map = Read(collection,keywordMap).Reference;
                if (land?.Payload is not JavaList { Immutable: true, Storage.ExternalVersion: null, Values: List<JValue> landRows } ||
                    !image.IsPrivateAtCapture(land) || !image.IsPrivateAtCapture(triggers) ||
                    !AllForward(Read(triggers,list).Reference,image) || !image.IsPrivateAtCapture(collection) ||
                    !image.IsPrivateAtCapture(map) || map?.Payload is not JavaMultimap active) return false;
                foreach (var row in landRows)
                    if (row.Reference?.ClassName != "forge/game/card/CardState$LandTraitChanges") return false;
                foreach (var row in active.Entries)
                {
                    if (row.Value.Reference is not { } entry || !image.IsPrivateAtCapture(entry) ||
                        Resolve(entry.ClassName,"applyTrigger","(Ljava/util/List;)Ljava/util/List;")?.Owner != keyword ||
                        Resolve(entry.ClassName,"getTriggers","()Ljava/util/Collection;")?.Owner != keyword ||
                        !AllForward(Read(entry,keywordTriggers).Reference,image))
                        return false;
                }
                return true;
            };
            Bind(handler,"registerActiveLTBTrigger",signature,(_,receiver,args) =>
            {
                if (CanReuseCallFrames && observation == null && UseSnapshotLookbackSummary &&
                    args[0].Reference?.SnapshotProjection is { ExcludesLookback: true })
                {
                    SnapshotLookbackSummaryHits++;
                    return JHostResult.Complete();
                }
                return JHostResult.Schedule(new JFrame(original,receiver,args));
            });
        }
    }
}
