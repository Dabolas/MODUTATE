using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private const string staticSourceAction = "forge/game/GameAction";
        private const string staticSourceCollection = "forge/game/card/CardCollection";
        private const string staticCollector = "lambda$checkStaticAbilities$0";
        private const string collectorSignature = "(Lforge/game/card/CardCollectionView;Lforge/util/collect/FCollection;Lforge/game/card/CardCollection;Lforge/game/card/Card;)Z";
        private StaticSourceIndex? staticSourceIndex;
        public bool UseVersionedStaticSourceIndex { get; set; } = true;
        public long StaticSourceIndexHits { get; private set; }
        public long StaticSourceIndexBuilds { get; private set; }
        public long StaticSourceIndexSkipped { get; private set; }
        public long ReplacementSourceIndexHits { get; private set; }
        public long ReplacementSourceIndexBuilds { get; private set; }
        public long ReplacementSourceIndexSkipped { get; private set; }
        public long SparseReplacementSourcesSkipped { get; private set; }
        public long TriggerSourceIndexHits { get; private set; }
        public long TriggerSourceIndexBuilds { get; private set; }
        public long TriggerSourceIndexSkipped { get; private set; }
        public long TriggerSourceIndexVisited { get; private set; }

        private sealed class StaticSourceIndex : ISnapshotMemberSubscriber
        {
            internal long StateVersion;
            internal readonly Action Changed;
            internal readonly ConditionalWeakTable<JObject,ZoneSources> Zones = new();
            internal readonly ConditionalWeakTable<JObject,ZoneSources> ReplacementZones = new();
            internal readonly ConditionalWeakTable<JObject,ZoneSources> TriggerZones = new();
            internal StaticSourceIndex() => Changed = () => StateVersion++;
            public void InvalidateMemberReads(bool escaped) => Changed();

            internal bool Watch(JObject? owner,JField? field)
            {
                if (owner?.InstanceLayout == null || field == null) return false;
                int slot = owner.InstanceLayout.Slot(field);
                if (slot < 0) return false;
                (owner.SnapshotMemberWatch ??= new SnapshotMemberWatch()).WatchStaticSource(this,slot);
                return true;
            }

            internal sealed class ZoneSources
            {
                internal long StateVersion = -1;
                internal JavaList? Backing;
                internal int ModCount,ContentVersion,ListVersion;
                internal int[] Candidates = Array.Empty<int>();
            }
        }

        private bool TryStaticSourceVisit(JLambdaValue lambda,JValue iterable,JMethod collector,out JHostResult result)
        {
            result = default;
            if (!UseVersionedStaticSourceIndex || !CanReuseCallFrames || observation != null ||
                lambda.Site.Owner != staticSourceAction || lambda.Site.Method != staticCollector ||
                lambda.Site.ImplementationDescriptor != collectorSignature || lambda.Site.ReferenceKind != 6 ||
                lambda.Captures.Length != 3 || iterable.Reference is not { ClassName: staticSourceCollection } zone ||
                !statics.TryGetValue(staticSourceCollection+".EMPTY:Lforge/game/card/CardCollectionView;",out var empty) ||
                !ReferenceEquals(lambda.Captures[0].Reference,empty.Reference)) return false;

            return TryIndexedRuleVisit(zone,false,value =>
                new JFrame(collector,default,new[]{lambda.Captures[0],lambda.Captures[1],lambda.Captures[2],value})
                    { InitializeOnEntry = true },out result);
        }

        private bool TryIndexedReplacementVisit(JValue receiver,JValue iterable,JMethod collector,out JHostResult result)
        {
            result = default;
            if (!UseVersionedStaticSourceIndex || !CanReuseCallFrames || observation != null ||
                watchEmptyReplacementSource == null || receiver.Reference?.ClassName != replacementCandidateCollector ||
                iterable.Reference is not { ClassName: staticSourceCollection } zone) return false;
            return TryIndexedRuleVisit(zone,true,value => new JFrame(collector,receiver,new[]{value}),out result);
        }

        private bool TryIndexedReplacementListVisit(JLambdaValue lambda,JValue iterable,JMethod collector,out JHostResult result)
        {
            result = default;
            const string eventType = "forge/game/replacement/ReplacementType";
            if (!UseVersionedStaticSourceIndex || !CanReuseCallFrames || observation != null ||
                watchEmptyReplacementSource == null ||
                lambda.Site.Owner != replacementHandler || lambda.Site.Method != replacementListVisitor ||
                lambda.Site.ImplementationDescriptor != replacementListVisitorSignature || lambda.Site.ReferenceKind != 5 ||
                lambda.Captures.Length != 6 || lambda.Captures[0].Reference?.ClassName != replacementHandler ||
                lambda.Captures[1].Reference != null || lambda.Captures[2].Reference?.ClassName != eventType ||
                !statics.TryGetValue(eventType+".Moved:L"+eventType+";",out var moved) || moved.Reference == null ||
                iterable.Reference is not { ClassName: staticSourceCollection } zone)
                return false;

            var captured = lambda.Captures;
            SparseReplacementLookback? lookback = null;
            if (ReferenceEquals(captured[2].Reference,moved.Reference) &&
                !TryReadNonEtbReplacementLookback(captured[3],out lookback))
                return false;
            return TryIndexedRuleVisit(zone,true,value => new JFrame(collector,captured[0],
                new[]{captured[1],captured[2],captured[3],captured[4],captured[5],value}),out result,lookback:lookback);
        }

        public long StableLiveMoveScans { get; private set; }

        private void UseSingleLiveMoveScan(JFrame caller)
        {
            // Without an entering permanent or last-known battlefield, Moved
            // reads the same live sources as the existing stable-layer collector.
            if (!CanReuseCallFrames || observation != null || InspectEnumName(caller.Locals[1]) != "Moved" ||
                !TryReadNonEtbReplacementLookback(caller.Locals[2],out var lookback) || lookback is null || lookback.Battle != null ||
                !statics.TryGetValue("forge/game/ability/AbilityKey.CounterMap:Lforge/game/ability/AbilityKey;",out var counters) ||
                MapIndex(lookback.Parameters,counters)>=0) return;
            caller.Locals[5]=JValue.I(1);
            StableLiveMoveScans++;
        }

        private sealed class SparseReplacementLookback
        {
            internal readonly HashSet<int> CandidateIds = new();
            internal readonly List<(JObject Card,ISnapshotCardProjection Projection)> DeferredEmpty = new();
            internal readonly JObject? Battle;
            internal readonly JavaList? Rows;
            internal readonly JavaMap Parameters;
            internal readonly JField? Id;
            internal readonly JObject Destination;
            internal readonly int ListVersion, ModCount, ContentVersion, MapVersion;
            internal readonly int HistoryIndex, DestinationIndex;

            internal SparseReplacementLookback(JObject? battle,JavaList? rows,JavaMap parameters,JField? id,int mod,int content,
                int historyIndex,int destinationIndex,JObject destination)
            {
                Battle = battle;
                Rows = rows;
                Parameters = parameters;
                Id = id;
                ListVersion = rows?.Version ?? 0;
                ModCount = mod;
                ContentVersion = content;
                MapVersion = parameters.Storage.Version;
                HistoryIndex = historyIndex;
                DestinationIndex = destinationIndex;
                Destination = destination;
            }
        }

        private bool TryReadNonEtbReplacementLookback(JValue parameters,out SparseReplacementLookback? lookback)
        {
            lookback = null;
            const string key = "forge/game/ability/AbilityKey";
            const string zoneType = "forge/game/zone/ZoneType";
            if (parameters.Reference?.Payload is not JavaMap { EnumClass: key } map ||
                !statics.TryGetValue(key+".Destination:L"+key+";",out var destination) ||
                !statics.TryGetValue(key+".LastStateBattlefield:L"+key+";",out var history) ||
                !statics.TryGetValue(zoneType+".Battlefield:L"+zoneType+";",out var battlefield) ||
                destination.Reference == null || history.Reference == null || battlefield.Reference == null)
                return false;
            int destinationIndex = MapIndex(map,destination);
            if (destinationIndex < 0 || map.Entries[destinationIndex].Value.Reference is not { ClassName: zoneType } zone ||
                ReferenceEquals(zone,battlefield.Reference))
                return false;
            int historyIndex = MapIndex(map,history);
            if (historyIndex < 0 || map.Entries[historyIndex].Value.Reference == null)
            {
                lookback = new SparseReplacementLookback(null,null,map,null,0,0,historyIndex,destinationIndex,zone);
                return true;
            }

            var lastBattlefield = map.Entries[historyIndex].Value.Reference!;
            var fields = priorityCardFields ??= new PriorityCardFields(Program);
            if (lastBattlefield.ClassName != staticSourceCollection ||
                ReadPriority(lastBattlefield,fields.CollectionList).Reference?.Payload is not JavaList
                    { Storage.ExternalVersion: null, Values: List<JValue> cards } rows ||
                !Program.Classes["forge/game/GameEntity"].Fields.TryGetValue("id:I",out var id))
                return false;
            var candidate = new SparseReplacementLookback(lastBattlefield,rows,map,id,
                ReadPriority(lastBattlefield,fields.CollectionMod).Int,ReadPriority(lastBattlefield,fields.CollectionContent).Int,
                historyIndex,destinationIndex,zone);
            var index = staticSourceIndex ??= new StaticSourceIndex();
            foreach (var item in cards)
            {
                if (item.Reference is not { ClassName: priorityCard } card) return false;
                if (card.SnapshotProjection is { ExcludesReplacements: true } projection)
                    candidate.DeferredEmpty.Add((card,projection));
                else if (card.SnapshotProjection != null || !watchEmptyReplacementSource!(card,index))
                {
                    if (!TryGetInstanceField(card,id,out var identity) || identity.Kind != JKind.Int) return false;
                    candidate.CandidateIds.Add(identity.Int);
                }
            }
            lookback = candidate;
            return true;
        }

        private bool TryIndexedRuleVisit(JObject zone,bool replacement,Func<JValue,JFrame> invoke,out JHostResult result,
            Func<JValue,StaticSourceIndex,bool>? watchEmptyTriggerSource = null,SparseReplacementLookback? lookback = null)
        {
            result = default;
            var proof = priorityCardFields ??= new PriorityCardFields(Program);
            JavaList? GetRows() => ReadPriority(zone,proof.CollectionList).Reference?.Payload as JavaList;
            var rows = GetRows();
            if (rows is not { Storage.ExternalVersion: null, Values: List<JValue> } ||
                proof.CollectionMod == null || proof.CollectionContent == null) return false;
            var index = staticSourceIndex ??= new StaticSourceIndex();
            var collectionIndex = watchEmptyTriggerSource != null ? index.TriggerZones : replacement ? index.ReplacementZones : index.Zones;
            var cached = collectionIndex.GetValue(zone,_ => new StaticSourceIndex.ZoneSources());
            int mod = ReadPriority(zone,proof.CollectionMod).Int;
            int content = ReadPriority(zone,proof.CollectionContent).Int;
            if (cached.StateVersion != index.StateVersion || !ReferenceEquals(cached.Backing,rows) ||
                cached.ModCount != mod || cached.ContentVersion != content || cached.ListVersion != rows.Version)
            {
                var filtered = new List<int>();
                for (int i = 0; i < rows.Values.Count; i++)
                {
                    var value = rows.Values[i];
                    bool empty = watchEmptyTriggerSource != null
                        ? watchEmptyTriggerSource(value,index) : replacement
                        ? value.Reference is { ClassName: priorityCard, SnapshotProjection: null } card &&
                          watchEmptyReplacementSource!(card,index)
                        : TrackNoContinuousStaticSource(value,proof,index);
                    if (!empty) filtered.Add(i);
                }
                cached.Candidates = filtered.ToArray();
                cached.StateVersion = index.StateVersion;
                cached.Backing = rows;
                cached.ModCount = mod;
                cached.ContentVersion = content;
                cached.ListVersion = rows.Version;
                if (watchEmptyTriggerSource != null) TriggerSourceIndexBuilds++;
                else if (replacement) ReplacementSourceIndexBuilds++;
                else StaticSourceIndexBuilds++;
            }
            else if (watchEmptyTriggerSource != null) TriggerSourceIndexHits++;
            else if (replacement) ReplacementSourceIndexHits++;
            else StaticSourceIndexHits++;

            // Static collection callbacks normally read the board and only
            // append to their local result lists. If a hook mutates a watched
            // source mid-pass, continue from the original index with no filter.
            var candidates = cached.Candidates;
            if (lookback is { CandidateIds.Count: > 0 })
            {
                // The Java visitor looks up a historical Card by class and id.
                // Keep each candidate at its live index to preserve traversal order.
                var combined = new List<int>(candidates.Length + lookback.CandidateIds.Count);
                int cachedPosition = 0;
                for (int i = 0; i < rows.Values.Count; i++)
                {
                    if (cachedPosition < candidates.Length && candidates[cachedPosition] == i)
                    {
                        combined.Add(i);
                        cachedPosition++;
                        continue;
                    }
                    if (rows.Values[i].Reference is not { ClassName: priorityCard } card ||
                        !TryGetInstanceField(card,lookback.Id!,out var id) || id.Kind != JKind.Int) return false;
                    if (lookback.CandidateIds.Contains(id.Int)) combined.Add(i);
                }
                candidates = combined.ToArray();
            }
            long version = cached.StateVersion;
            int listVersion = cached.ListVersion;
            int next = 0, cursor = 0;
            if (!ValidLookback()) return false;
            if (candidates.Length == 0)
            {
                CountSkipped(rows.Values.Count);
                result = Done(JValue.I(1));
                return true;
            }
            bool filteredScan = true;
            var resume = new JMethod(-99919,staticSourceAction,watchEmptyTriggerSource != null ? "visitIndexedTriggerSources" : "visitIndexedStaticSources","()Z",8,0,1,Array.Empty<JHandler>(),(runtime,frame) =>
            {
                if (frame.Pc == 1 && frame.Pop().Int == 0) return JStep.Return(JValue.I(0));
                if (!runtime.Tick()) { frame.Pc = 0; return JStep.Yield; }
                var current = GetRows() ?? throw new PortGap("The static source collection changed backing shape during its own scan.");
                if (filteredScan && (version != index.StateVersion || listVersion != rows.Version ||
                    mod != ReadPriority(zone,proof.CollectionMod).Int || content != ReadPriority(zone,proof.CollectionContent).Int ||
                    !ReferenceEquals(current,rows) || !ValidLookback())) filteredScan = false;
                if (filteredScan)
                {
                    if (next == candidates.Length)
                    {
                        CountSkipped(current.Values.Count - cursor);
                        return JStep.Return(JValue.I(1));
                    }
                    int candidate = candidates[next++];
                    CountSkipped(candidate - cursor);
                    cursor = candidate;
                }
                if (cursor >= current.Values.Count) return JStep.Return(JValue.I(1));
                frame.Pc = 1;
                if (watchEmptyTriggerSource != null) TriggerSourceIndexVisited++;
                frames.Add(invoke(current.Values[cursor++]));
                return JStep.Continue;
            });
            result = JHostResult.Schedule(new JFrame(resume,default,Array.Empty<JValue>()));
            return true;

            void CountSkipped(int count)
            {
                if (watchEmptyTriggerSource != null) TriggerSourceIndexSkipped += count;
                else if (replacement)
                {
                    ReplacementSourceIndexSkipped += count;
                    if (lookback != null) SparseReplacementSourcesSkipped += count;
                }
                else StaticSourceIndexSkipped += count;
            }

            bool ValidLookback()
            {
                if (lookback == null) return true;
                if (lookback.MapVersion != lookback.Parameters.Storage.Version ||
                    !ReferenceEquals(lookback.Destination,lookback.Parameters.Entries[lookback.DestinationIndex].Value.Reference) ||
                    lookback.HistoryIndex >= 0 && !ReferenceEquals(lookback.Battle,
                        lookback.Parameters.Entries[lookback.HistoryIndex].Value.Reference)) return false;
                if (lookback.Rows == null) return true;
                if (lookback.ListVersion != lookback.Rows.Version ||
                    lookback.ModCount != ReadPriority(lookback.Battle,proof.CollectionMod).Int ||
                    lookback.ContentVersion != ReadPriority(lookback.Battle,proof.CollectionContent).Int ||
                    !ReferenceEquals(lookback.Rows,ReadPriority(lookback.Battle,proof.CollectionList).Reference?.Payload)) return false;
                foreach (var (card,projection) in lookback.DeferredEmpty)
                    if (!ReferenceEquals(card.SnapshotProjection,projection)) return false;
                return true;
            }
        }

        public bool IsPlainCardWithoutContinuousEffects(JValue card) => CanReuseCallFrames && observation == null &&
            TrackNoContinuousStaticSource(card,priorityCardFields ??= new PriorityCardFields(Program),
                staticSourceIndex ??= new StaticSourceIndex());

        public long StaticSourceRevision => staticSourceIndex?.StateVersion ?? -1;

        public bool IsPlainCardWithoutReplacements(JValue value) => CanReuseCallFrames && observation == null &&
            value.Reference is { ClassName: priorityCard } card && (card.SnapshotProjection is { ExcludesReplacements: true } ||
            card.SnapshotProjection==null&&snapshotExcludesReplacements?.Invoke(card,null)==true);

        private bool TrackNoContinuousStaticSource(JValue card,PriorityCardFields proof,StaticSourceIndex index)
        {
            var state = PlainPriorityState(card,proof);
            if (state == null) return false;
            var source = card.Reference!;
            var abilities = ReadPriority(state,proof.StaticAbilities).Reference;
            var keywordCollection = ReadPriority(state,proof.CachedKeywords).Reference;
            var traits = ReadPriority(source,proof.Changed).Reference;
            var text = ReadPriority(source,proof.ChangedText).Reference;
            if (!ReferenceEquals(ReadPriority(state,proof.StateOwner).Reference,source) ||
                proof.Suspected == null || ReadPriority(source,proof.Suspected).Reference != null ||
                ReadPriority(source,proof.CounterStatics).Reference?.Payload is not JavaMap
                    { Entries.Count: 0, Inverse: null } counters ||
                ReadPriority(source,proof.StaticCommands).Reference?.Payload is not JavaList
                    { Values.Count: 0, Storage.ExternalVersion: null } commands ||
                ReadPriority(source,proof.States).Reference?.Payload is not JavaMap { Inverse: null } states ||
                ReadPriority(source,proof.Cloned).Reference?.Payload is not JavaMap { Inverse: null } cloned ||
                ReadPriority(abilities,proof.CollectionList).Reference?.Payload is not JavaList
                    { Storage.ExternalVersion: null } intrinsic ||
                !ExcludeContinuous(intrinsic) ||
                ReadPriority(keywordCollection,proof.KeywordMap).Reference?.Payload is not JavaMultimap keywords)
                return false;
            var landTraits = ReadPriority(state,proof.LandTraits).Reference;
            if (landTraits?.Payload is not JavaList { Values.Count: 1, Storage.ExternalVersion: null } land ||
                land.Values[0].Reference is not { ClassName: priorityState+"$LandTraitChanges" } landTrait ||
                !ReferenceEquals(ReadPriority(landTrait,proof.LandTraitState).Reference,state) ||
                !index.Watch(state,proof.LandTraits) || !index.Watch(landTrait,proof.LandTraitState)) return false;
            land.Storage.StaticSourceChanged = index.Changed;
            foreach (var entry in keywords.Entries)
            {
                var keyword = entry.Value.Reference;
                if (keyword == null ||
                    Resolve(keyword.ClassName,"applyStaticAbility","(Ljava/util/List;)Ljava/util/List;")?.Owner != priorityKeyword ||
                    ReadPriority(keyword,proof.KeywordStatics).Reference?.Payload is not JavaList
                        { Storage.ExternalVersion: null } granted ||
                    !ExcludeContinuous(granted) || !index.Watch(keyword,proof.KeywordStatics)) return false;
                granted.Storage.StaticSourceChanged = index.Changed;
            }

            if (!index.Watch(source,proof.Current) || !index.Watch(source,proof.States) || !index.Watch(source,proof.Cloned) ||
                !index.Watch(source,proof.Changed) || !index.Watch(source,proof.ChangedText) || !index.Watch(source,proof.Suspected) ||
                !index.Watch(source,proof.CounterStatics) || !index.Watch(source,proof.StaticCommands) ||
                !index.Watch(state,proof.StateOwner) || !index.Watch(state,proof.StaticAbilities) || !index.Watch(state,proof.CachedKeywords) ||
                !index.Watch(abilities,proof.CollectionList) || !index.Watch(keywordCollection,proof.KeywordMap) ||
                !index.Watch(traits,proof.Snap) || !index.Watch(text,proof.Snap)) return false;

            counters.Storage.StaticSourceChanged = index.Changed;
            commands.Storage.StaticSourceChanged = index.Changed;
            states.Storage.StaticSourceChanged = index.Changed;
            cloned.Storage.StaticSourceChanged = index.Changed;
            intrinsic.Storage.StaticSourceChanged = index.Changed;
            keywords.StaticSourceChanged = index.Changed;
            return true;

            bool ExcludeContinuous(JavaList sourceAbilities)
            {
                foreach (var item in sourceAbilities.Values)
                {
                    var ability = item.Reference;
                    if (ability?.ClassName != "forge/game/staticability/StaticAbility" ||
                        ReadPriority(ability,proof.StaticModes).Reference?.Payload is not JavaList
                            { Storage.ExternalVersion: null } modes ||
                        !index.Watch(ability,proof.StaticModes)) return false;
                    foreach (var mode in modes.Values)
                        if (InspectEnumName(mode) is null or "Continuous") return false;
                    modes.Storage.StaticSourceChanged = index.Changed;
                }
                return true;
            }
        }
    }
}
