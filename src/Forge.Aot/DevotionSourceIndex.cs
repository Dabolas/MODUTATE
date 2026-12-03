using System;
using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        public long DevotionAbsenceHits { get; private set; }
        public long DevotionAbsenceScans { get; private set; }
        public long StaticModeSourceQueries { get; private set; }
        public long StaticModeSourceRebuilds { get; private set; }
        public long StaticModeIterators { get; private set; }
        public long CombatModeSourceQueries { get; private set; }
        private Func<JObject,StaticModeQuery,JValue?>? readStaticModeSources;

        public JValue[]? PossibleRaiseCostSources(JValue game) =>
            PossibleStaticSources(game, new StaticModeQuery("RaiseCost"));
        public JValue[]? PossibleActivationModifierSources(JValue game) =>
            PossibleStaticSources(game, new StaticModeQuery("RaiseCost", "CantBeActivated", "AlternativeCost"));
        public JValue[]? PossibleAlternativeCostSources(JValue game) =>
            PossibleStaticSources(game, new StaticModeQuery("AlternativeCost"));

        private JValue[]? PossibleStaticSources(JValue game, StaticModeQuery query)
        {
            if(!UseVersionedStaticSourceIndex||!CanReuseCallFrames||observation!=null||
               game.Reference is not { ClassName:"forge/game/Game" } match||
               readStaticModeSources?.Invoke(match,query)?.Reference is not {} source||
               ReadPriority(source,priorityCardFields?.CollectionList).Reference?.Payload is not JavaList rows)return null;
            var cards=new JValue[rows.Values.Count];
            rows.Values.CopyTo(cards,0);
            return cards;
        }

        private readonly struct StaticModeQuery : IEquatable<StaticModeQuery>
        {
            internal readonly string? First;
            internal readonly string? Second, Third;
            internal StaticModeQuery(string? first,string? second = null,string? third = null)
            { First = first; Second = second; Third = third; }
            public bool Equals(StaticModeQuery other) => (First,Second,Third) == (other.First,other.Second,other.Third);
            public override bool Equals(object? other) => other is StaticModeQuery query && Equals(query);
            public override int GetHashCode() => (First,Second,Third).GetHashCode();
        }

        private readonly struct StaticModeSource
        {
            internal readonly JValue Card;
            internal readonly HashSet<string>? Modes;
            internal StaticModeSource(JValue card,HashSet<string>? modes) { Card = card; Modes = modes; }
        }

        private bool TryIndexedStaticSources(JFrame caller,JValue game,JValue zoneTypes,out JValue result)
        {
            result = default;
            if (!UseVersionedStaticSourceIndex || !CanReuseCallFrames || observation != null ||
                game.Reference is not { ClassName: "forge/game/Game" } match ||
                !statics.TryGetValue("forge/game/zone/ZoneType.STATIC_ABILITIES_SOURCE_ZONES:Ljava/util/EnumSet;",out var canonical) ||
                !ReferenceEquals(canonical.Reference,zoneTypes.Reference)) return false;
            var combat = CombatStaticMode(caller.Method.Owner,caller.Method.Name);
            StaticModeQuery? query = combat ?? ((caller.Method.Owner,caller.Method.Name) switch
            {
                ("forge/game/staticability/StaticAbilityAlternativeCost","alternativeCosts") => new("AlternativeCost"),
                ("forge/game/staticability/StaticAbilityDevotion","getDevotionMod") => new("Devotion"),
                ("forge/game/staticability/StaticAbilityIgnoreLegendRule","ignoreLegendRule") => new("IgnoreLegendRule"),
                ("forge/game/GameActionUtil","getOptionalCostValues") => new("OptionalCost"),
                ("forge/game/staticability/StaticAbilityCantTarget","cantTarget" or "collectTargetRestrictions") => new("CantTarget"),
                ("forge/game/staticability/StaticAbilityTurnPhaseReversed","anyTurnPhaseReversed") =>
                    InspectEnumName(caller.Locals[1]) is { } mode ? new(mode) : null,
                ("forge/game/GameAction","hasStaticAbilityAffectingZone") => new("Continuous"),
                ("forge/game/staticability/StaticAbilityManaConvert","manaConvert") => new("ManaConvert"),
                ("forge/game/staticability/StaticAbilityCantGainLosePayLife","anyCantGainLife") => new("CantGainLife","CantChangeLife"),
                ("forge/game/staticability/StaticAbilityCantGainLosePayLife","anyCantLoseLife") => new("CantLoseLife","CantChangeLife"),
                ("forge/game/staticability/StaticAbilityCantGainLosePayLife","anyCantPayLife") => new("CantPayLife","CantLoseLife","CantChangeLife"),
                ("forge/game/staticability/StaticAbilityCantBeCast","cantBeActivatedAbility") => new("CantBeActivated"),
                ("forge/game/staticability/StaticAbilityCantBeCast","cantPlayLandAbility") => new("CantPlayLand"),
                ("forge/game/staticability/StaticAbilityCantPutCounter","anyCantPutCounter") => new("CantPutCounter"),
                ("forge/game/staticability/StaticAbilityMustTarget","getAllRestrictions") => new("MustTarget"),
                ("forge/game/staticability/StaticAbilityCantDraw","canDrawAmount") => new("CantDraw"),
                ("forge/game/card/Card","getAbilityText") => new("aot/OtherCardsBlockingText","aot/BlockingTextConditions"),
                ("forge/game/staticability/StaticAbilityUnspentMana","hasManaBurn") => new("ManaBurn"),
                _ => null
            });
            if (!query.HasValue || readStaticModeSources?.Invoke(match,query.Value) is not { } sources) return false;
            result = sources;
            StaticModeSourceQueries++;
            if (combat.HasValue) CombatModeSourceQueries++;
            return true;
        }

        // The selected cards stay in Forge's original source order. In cantBlock
        // and cantBlockBy, the engine still prepends the exact attacker/blocker
        // objects (which can be LKI) and retains its original deduplication.
        // Damage checks that append an explicit source after that deduplication
        // keep the full source list because dropping a live card can admit an LKI
        // copy with the same id.
        private static StaticModeQuery? CombatStaticMode(string owner,string method) => (owner,method) switch
        {
            ("forge/game/staticability/StaticAbilityCantAttackBlock","cantAttack") => new("CantAttack"),
            ("forge/game/staticability/StaticAbilityCantAttackBlock","canAttackDefender") => new("CanAttackDefender"),
            ("forge/game/staticability/StaticAbilityCantAttackBlock","canAttackHaste") => new("CanAttackIfHaste"),
            ("forge/game/staticability/StaticAbilityCantAttackBlock","attackVigilance") => new("AttackVigilance"),
            ("forge/game/staticability/StaticAbilityCantAttackBlock","cantBlock") => new("CantBlock"),
            ("forge/game/staticability/StaticAbilityCantAttackBlock","cantBlockBy") => new("CantBlockBy"),
            ("forge/game/staticability/StaticAbilityCantAttackBlock","canBlockTapped") => new("BlockTapped"),
            ("forge/game/staticability/StaticAbilityCantAttackBlock","canBlockIfReach") => new("CanBlockIfReach"),
            ("forge/game/staticability/StaticAbilityCantAttackBlock","canBlockIfShadow") => new("CanBlockIfShadow"),
            ("forge/game/staticability/StaticAbilityCantAttackBlock","getMinMaxBlocker") => new("MinMaxBlocker"),
            ("forge/game/staticability/StaticAbilityMustAttack","entitiesMustAttack") => new("MustAttack"),
            ("forge/game/staticability/StaticAbilityMustAttack","mustAttackSpecific") => new("PlayerMustAttack"),
            ("forge/game/staticability/StaticAbilityMustAttack","getAttackRequirements") => new("AttackRequirement"),
            ("forge/game/staticability/StaticAbilityAttackRestrict","globalAttackRestrict" or "attackRestrictNum") => new("AttackRestrict"),
            ("forge/game/staticability/StaticAbilityBlockRestrict","blockRestrictNum") => new("BlockRestrict"),
            ("forge/game/staticability/StaticAbilityMustBlock","blocksEachCombatIfAble") => new("MustBlock"),
            ("forge/game/staticability/StaticAbilityIgnoreLandwalk","ignoreLandWalk") => new("IgnoreLandwalk"),
            ("forge/game/combat/CombatUtil","getAttackCost") => new("CantAttackUnless","OptionalAttackCost"),
            ("forge/game/combat/CombatUtil","getBlockCost") => new("CantBlockUnless"),
            ("forge/game/staticability/StaticAbilityAssignCombatDamageAsUnblocked","assignCombatDamageAsUnblocked") => new("AssignCombatDamageAsUnblocked"),
            ("forge/game/staticability/StaticAbilityCombatDamageToughness","combatDamageToughness") => new("CombatDamageToughness"),
            ("forge/game/staticability/StaticAbilityCombatDamageNegatePower","combatDamageNegatePower") => new("CombatDamageNegatePower"),
            ("forge/game/staticability/StaticAbilityInfectDamage","isInfectDamage") => new("InfectDamage"),
            ("forge/game/staticability/StaticAbilityWitherDamage","isWitherDamage") => new("WitherDamage"),
            _ => null
        };

        private bool TryMakeStaticModeIterator(JFrame caller,JValue receiver,out JValue result)
        {
            result = default;
            if (!UseVersionedStaticSourceIndex || !CanReuseCallFrames || observation != null ||
                receiver.Reference is not { ClassName: staticSourceCollection } collection) return false;
            // These pinned loops already combined the zones and added their
            // special host. Apply the mode index after that deduplication.
            (int gameLocal,int hostLocal,StaticModeQuery query) selected;
            switch (caller.Method.Owner,caller.Method.Id,caller.Pc)
            {
                case ("forge/game/cost/CostAdjustment",6225,216): selected = (5,4,new("RaiseCost")); break;
                case ("forge/game/cost/CostAdjustment",6227,162): selected = (7,8,new("ReduceCost","SetCost")); break;
                case ("forge/game/staticability/StaticAbilityCantBeCast",9900,35): selected = (3,1,new("CantBeCast")); break;
                case ("forge/game/staticability/StaticAbilityCountersRemain",10006,43): selected = (2,0,new("CountersRemain")); break;
                case ("forge/game/staticability/StaticAbilityCastWithFlash",_,_)
                    when caller.Method.Name is "anyWithFlash" or "anyWithFlashNeedsInfo":
                    selected = (3,1,new("CastWithFlash")); break;
                default: return false;
            }
            if (caller.Locals[selected.gameLocal].Reference is not { ClassName: "forge/game/Game" } game ||
                !statics.TryGetValue("forge/game/zone/ZoneType.STATIC_ABILITIES_SOURCE_ZONES:Ljava/util/EnumSet;",out var sourceZones) ||
                sourceZones.Reference?.Payload is not JavaList zones ||
                !HasZone("Battlefield") || !HasZone("Stack") || !HasZone("Command") ||
                readStaticModeSources?.Invoke(game,selected.query)?.Reference is not { } sources)
                return false;
            var proof = priorityCardFields!;
            if (ReadPriority(collection,proof.CollectionList).Reference?.Payload is not JavaList { Values: List<JValue> cards } ||
                ReadPriority(sources,proof.CollectionList).Reference?.Payload is not JavaList allowed) return false;
            var host = caller.Locals[selected.hostLocal].Reference;
            var candidates = new HashSet<JObject>();
            foreach (var entry in allowed.Values) candidates.Add(entry.Reference!);
            var selectedCards = new List<JValue>(candidates.Count + 1);
            foreach (var entry in cards)
                if (ReferenceEquals(entry.Reference,host) || candidates.Contains(entry.Reference!)) selectedCards.Add(entry);
            var rows = new JavaList(new ListStorage(selectedCards));
            result = JValue.R(HostObject("aot/Iterator",new JavaIterator(rows)));
            StaticModeIterators++;
            return true;

            bool HasZone(string name)
            {
                foreach (var zone in zones.Values)
                    if (InspectEnumName(zone) == name) return true;
                return false;
            }
        }

        private void InstallDevotionSourceIndex()
        {
            const string gameType = "forge/game/Game";
            const string playerType = "forge/game/player/Player";
            const string zoneType = "forge/game/zone/Zone";
            const string devotion = "forge/game/staticability/StaticAbilityDevotion";
            const string abilityType = "forge/game/staticability/StaticAbility";
            const string keywordType = "forge/game/keyword/KeywordInstance";
            const string signature = "(L"+playerType+";)I";
            const string sourcesKey = "forge/game/zone/ZoneType.STATIC_ABILITIES_SOURCE_ZONES:Ljava/util/EnumSet;";

            JField? Field(string type,string member) => Program.Classes.TryGetValue(type,out var owner) &&
                owner.Fields.TryGetValue(member,out var field) ? field : null;
            var playerGame = Field(playerType,"game:L"+gameType+";");
            var players = Field(gameType,"ingamePlayers:Lforge/game/player/PlayerCollection;");
            var stack = Field(gameType,"stackZone:L"+zoneType+";");
            var zones = Field(playerType,"zones:Ljava/util/Map;");
            var cards = Field(zoneType,"cardList:L"+staticSourceCollection+";");
            var phased = Field(priorityCard,"phasedOut:L"+playerType+";");
            var modes = Field(abilityType,"modes:Ljava/util/Set;");
            var parameters = Field("forge/game/CardTraitBase","mapParams:Ljava/util/Map;");
            var keywordStatics = Field(keywordType,"staticAbilities:Ljava/util/List;");
            if (playerGame == null || players == null || stack == null || zones == null || cards == null || phased == null ||
                modes == null || keywordStatics == null || !Program.Classes.TryGetValue(devotion,out var type) ||
                !type.Methods.TryGetValue("getDevotionMod"+signature,out var original)) return;

            var proof = priorityCardFields ??= new PriorityCardFields(Program);
            JObject? lastGame = null;
            long lastRevision = -1;
            int lastLink = -1;
            bool known = false;
            var activeModes = new List<StaticModeSource>();
            var filteredCollections = new Dictionary<StaticModeQuery,JValue>();
            var sourceMode = new HashSet<string>(StringComparer.Ordinal);

            bool Refresh(JObject game,JavaList sourceTypes)
            {
                CheckLinkCaches();
                var index = staticSourceIndex ??= new StaticSourceIndex();
                if (ReferenceEquals(lastGame,game) && lastRevision == index.StateVersion && lastLink == linkVersion)
                    return known;
                StaticModeSourceRebuilds++;
                activeModes.Clear();
                filteredCollections.Clear();
                var actualPlayers = ReadPriority(game,players).Reference;
                known = index.Watch(game,players) && index.Watch(game,stack) &&
                    sourceTypes.Storage.ExternalVersion == null &&
                    TryList(actualPlayers,index,out var seats) && ScanZones(seats,index,game,sourceTypes);
                sourceTypes.Storage.StaticSourceChanged = index.Changed;
                lastGame = game;
                lastRevision = index.StateVersion;
                lastLink = linkVersion;
                return known;
            }

            readStaticModeSources = (game,query) =>
            {
                if (!statics.TryGetValue(sourcesKey,out var sourceZones) ||
                    sourceZones.Reference?.Payload is not JavaList { EnumClass: "forge/game/zone/ZoneType" } sourceTypes ||
                    !Refresh(game,sourceTypes)) return null;
                if (filteredCollections.TryGetValue(query,out var existing)) return existing;
                var eligible = new List<JValue>();
                foreach (var source in activeModes)
                    if (source.Modes == null || query.First == null || source.Modes.Contains(query.First) || query.Second is { } second && source.Modes.Contains(second) ||
                        query.Third is { } third && source.Modes.Contains(third)) eligible.Add(source.Card);
                var result = Allocate(staticSourceCollection);
                if (proof.CollectionList == null || !TrySetDeclaredInstanceField(result,proof.CollectionList,ListOf(eligible)))
                    return null;
                var collection = JValue.R(result);
                filteredCollections.Add(query,collection);
                return collection;
            };
            InstallIndexedBlockerCheck();
            InstallIndexedFlashChecks();

            Bind(devotion,"getDevotionMod",signature,(_,receiver,args) =>
            {
                JHostResult Stock() => JHostResult.Schedule(new JFrame(original,receiver,args) { InitializeOnEntry = true });
                if (!UseVersionedStaticSourceIndex || !CanReuseCallFrames || observation != null ||
                    args[0].Reference is not { ClassName: playerType } player ||
                    ReadPriority(player,playerGame).Reference is not { ClassName: gameType } game ||
                    !statics.TryGetValue(sourcesKey,out var sourceZones) ||
                    sourceZones.Reference?.Payload is not JavaList { EnumClass: "forge/game/zone/ZoneType" } sourceTypes)
                    return Stock();
                long before = StaticModeSourceRebuilds;
                bool ready = Refresh(game,sourceTypes);
                DevotionAbsenceScans += StaticModeSourceRebuilds - before;
                if (!ready) return Stock();
                foreach (var source in activeModes)
                    if (source.Modes == null || source.Modes.Contains("Devotion")) return Stock();
                DevotionAbsenceHits++;
                return Done(JValue.I(0));
            });

            bool ScanZones(JavaList seats,StaticSourceIndex index,JObject game,JavaList sourceTypes)
            {
                foreach (var kind in sourceTypes.Values)
                {
                    string? name = InspectEnumName(kind);
                    if (name == "Stack")
                    {
                        if (!ScanZone(ReadPriority(game,stack).Reference,index,false)) return false;
                        continue;
                    }
                    if (name is not ("Battlefield" or "Graveyard" or "Exile" or "Command" or "Hand")) return false;
                    foreach (var seat in seats.Values)
                    {
                        var player = seat.Reference;
                        if (player?.ClassName != playerType || !index.Watch(player,zones) ||
                            ReadPriority(player,zones).Reference?.Payload is not JavaMap { Inverse: null } map) return false;
                        map.Storage.StaticSourceChanged = index.Changed;
                        JObject? zone = null;
                        foreach (var pair in map.Entries)
                            if (ReferenceEquals(pair.Key.Reference,kind.Reference)) { zone = pair.Value.Reference; break; }
                        if (zone != null && !ScanZone(zone,index,name == "Battlefield")) return false;
                    }
                }
                return true;
            }

            bool TryList(JObject? holder,StaticSourceIndex index,out JavaList list)
            {
                list = null!;
                if (ReadPriority(holder,proof.CollectionList).Reference?.Payload is not JavaList
                    { Storage.ExternalVersion: null, Values: List<JValue> } rows ||
                    !index.Watch(holder,proof.CollectionList) || !index.Watch(holder,proof.CollectionMod) ||
                    !index.Watch(holder,proof.CollectionContent)) return false;
                rows.Storage.StaticSourceChanged = index.Changed;
                list = rows;
                return true;
            }

            bool ScanZone(JObject? zone,StaticSourceIndex index,bool battlefield)
            {
                if (zone?.ClassName is not (zoneType or "forge/game/zone/PlayerZone" or "forge/game/zone/PlayerZoneBattlefield") ||
                    !index.Watch(zone,cards) || !TryList(ReadPriority(zone,cards).Reference,index,out var rows)) return false;
                foreach (var value in rows.Values)
                {
                    if (battlefield)
                    {
                        if (!index.Watch(value.Reference,phased)) return false;
                        if (ReadPriority(value.Reference,phased).Reference != null) continue;
                    }
                    sourceMode.Clear();
                    // A split, copied or otherwise opaque card is a candidate for every
                    // mode. Keep its position and let Forge check it in the original loop.
                    if (!ScanCard(value,index)) activeModes.Add(new StaticModeSource(value,null));
                    else if (sourceMode.Count > 0) activeModes.Add(new StaticModeSource(value,new HashSet<string>(sourceMode,StringComparer.Ordinal)));
                }
                return true;
            }

            bool ScanCard(JValue value,StaticSourceIndex index)
            {
                var card = value.Reference;
                var state = PlainPriorityState(value,proof);
                if (card == null || state == null || !ReferenceEquals(ReadPriority(state,proof.StateOwner).Reference,card) ||
                    ReadPriority(state,proof.LandTraits).Reference?.Payload is not JavaList
                        { Values.Count: 1, Storage.ExternalVersion: null } land ||
                    land.Values[0].Reference is not { ClassName: priorityState+"$LandTraitChanges" } landTrait ||
                    !ReferenceEquals(ReadPriority(landTrait,proof.LandTraitState).Reference,state) ||
                    !index.Watch(card,proof.Current) || !index.Watch(card,proof.States) || !index.Watch(card,proof.Cloned) ||
                    !index.Watch(card,proof.Changed) || !index.Watch(card,proof.ChangedText) ||
                    !index.Watch(ReadPriority(card,proof.Changed).Reference,proof.Snap) ||
                    !index.Watch(ReadPriority(card,proof.ChangedText).Reference,proof.Snap) ||
                    !index.Watch(state,proof.StateOwner) || !index.Watch(state,proof.LandTraits) ||
                    !index.Watch(state,proof.StaticAbilities) || !index.Watch(state,proof.CachedKeywords) ||
                    ReadPriority(card,proof.States).Reference?.Payload is not JavaMap { Inverse: null } faces ||
                    ReadPriority(card,proof.Cloned).Reference?.Payload is not JavaMap { Inverse: null } clones ||
                    !TryList(ReadPriority(state,proof.StaticAbilities).Reference,index,out var intrinsic) ||
                    !ReadAbilityModes(intrinsic,index,card)) return false;
                land.Storage.StaticSourceChanged = index.Changed;
                faces.Storage.StaticSourceChanged = index.Changed;
                clones.Storage.StaticSourceChanged = index.Changed;

                var collection = ReadPriority(state,proof.CachedKeywords).Reference;
                if (!index.Watch(collection,proof.KeywordMap) ||
                    ReadPriority(collection,proof.KeywordMap).Reference?.Payload is not JavaMultimap keywords)
                    return false;
                keywords.StaticSourceChanged = index.Changed;
                foreach (var entry in keywords.Entries)
                {
                    if (entry.Value.Reference is not { } keyword ||
                        Resolve(keyword.ClassName,"applyStaticAbility","(Ljava/util/List;)Ljava/util/List;")?.Owner != keywordType ||
                        !index.Watch(keyword,keywordStatics) ||
                        ReadPriority(keyword,keywordStatics).Reference?.Payload is not JavaList { Storage.ExternalVersion: null } abilities ||
                        !ReadAbilityModes(abilities,index,card)) return false;
                }
                return true;
            }

            bool ReadAbilityModes(JavaList abilities,StaticSourceIndex index,JObject source)
            {
                abilities.Storage.StaticSourceChanged = index.Changed;
                foreach (var value in abilities.Values)
                {
                    var ability = value.Reference;
                    if (ability?.ClassName != abilityType || !index.Watch(ability,modes) ||
                        ReadPriority(ability,modes).Reference?.Payload is not JavaList { Storage.ExternalVersion: null } modeList)
                        return false;
                    modeList.Storage.StaticSourceChanged = index.Changed;
                    bool cantBlock=false,minMax=false;
                    foreach (var mode in modeList.Values)
                    {
                        if (InspectEnumName(mode) is not { } name) return false;
                        sourceMode.Add(name);
                        cantBlock|=name=="CantBlockBy";
                        minMax|=name=="MinMaxBlocker";
                    }
                    // Card.getAbilityText checks general conditions before looking at modes.
                    // Keep every trait that can evaluate a script, even for unrelated modes.
                    if (!OnlyZoneConditions(ability,index,out var parametersMap))
                        sourceMode.Add("aot/BlockingTextConditions");
                    // This display loop excludes the source card first. Flying and
                    // landwalk on that same source can never add text to another card.
                    // Actual blocker legality still uses the unfiltered combat modes.
                    if(minMax || cantBlock && !(parametersMap!=null && index.Watch(ability,proof.Host) &&
                        ReferenceEquals(ReadPriority(ability,proof.Host).Reference,source) && SelfAttacker(parametersMap)))
                        sourceMode.Add("aot/OtherCardsBlockingText");
                }
                return true;
            }

            static bool SelfAttacker(JavaMap map)
            {
                bool self=false;
                foreach(var entry in map.Entries){
                    if(entry.Key.Reference?.Text=="InvertValidAttacker")return false;
                    if(entry.Key.Reference?.Text=="ValidAttacker")self=entry.Value.Reference?.Text is "Creature.Self" or "Card.Self";
                }
                return self;
            }

            bool OnlyZoneConditions(JObject ability,StaticSourceIndex index,out JavaMap? parametersMap)
            {
                parametersMap=null;
                if (!index.Watch(ability,parameters) || ReadPriority(ability,parameters).Reference?.Payload is not JavaMap
                    { Inverse: null, CaseInsensitive: false } map) return false;
                parametersMap=map;
                map.Storage.StaticSourceChanged = index.Changed;
                map.Storage.StaticSourceValueChanged = index.Changed;
                string? present=null;
                bool hasPresent=false;
                string? compare=null,zone=null;
                foreach (var parameter in map.Entries)
                    switch(parameter.Key.Reference?.Text){
                        case null: case "Condition": case "Phases": case "PlayerTurn": case "TopCardOfLibraryIs":
                        case "GameStage": case "ClassLevel": case "CheckSVar": case "CheckSecondSVar":
                        case "CheckThirdSVar": case "CheckFourthSVar":return false;
                        case "IsPresent":hasPresent=true;present=parameter.Value.Reference?.Text;break;
                        case "PresentCompare":compare=parameter.Value.Reference?.Text;break;
                        case "PresentZone":zone=parameter.Value.Reference?.Text;break;
                    }
                return !hasPresent||zone is null or "Battlefield" &&
                    (present=="Permanent.YouCtrl+YouDontOwn" && compare=="LT2" ||
                     present=="Card.IsCommander+YouCtrl" && compare is null or "GE1");
            }
        }

        private void InstallIndexedBlockerCheck()
        {
            const string owner="forge/game/staticability/StaticAbilityCantAttackBlock";
            const string card="forge/game/card/Card", game="forge/game/Game";
            const string staticAbility="forge/game/staticability/StaticAbility", mode="forge/game/staticability/StaticAbilityMode";
            const string cardArg="L"+card+";";
            const string args="("+cardArg+cardArg+")Z";
            if(!Program.Classes[owner].Methods.TryGetValue("cantBlockBy"+args,out var stock)||
               !Program.Classes[card].Fields.TryGetValue("game:L"+game+";",out var gameField)||
               !Program.Classes["forge/game/GameEntity"].Fields.TryGetValue("id:I",out var cardId))return;

            Bind(owner,"cantBlockBy",args,(runtime,receiver,values)=>{
                JHostResult Stock()=>JHostResult.Schedule(new JFrame(stock,receiver,values){InitializeOnEntry=true});
                if(!runtime.CanReuseCallFrames||observation!=null||!UseVersionedStaticSourceIndex||
                   values[0].Reference is not { ClassName:card } attacker||
                   ReadPriority(attacker,gameField).Reference is not { ClassName:game } match||
                   readStaticModeSources?.Invoke(match,new StaticModeQuery("CantBlockBy"))?.Reference is not {} candidates||
                   ReadPriority(candidates,priorityCardFields?.CollectionList).Reference?.Payload is not JavaList rows||
                   !statics.TryGetValue(mode+".CantBlockBy:L"+mode+";",out var blockingMode))return Stock();
                var ordered=new List<JValue>(rows.Values.Count+2);
                var ids=new HashSet<int>();
                if(!Append(values[0])||!Append(values[1]))return Stock();
                foreach(var source in rows.Values)
                    if(!Append(source))return Stock();
                foreach(var source in ordered){
                    var traits=InvokeSynchronous(card,"getStaticAbilities","()Lforge/util/collect/FCollectionView;",source,Array.Empty<JValue>());
                    if(ReadPriority(traits.Reference,priorityCardFields!.CollectionList).Reference?.Payload is not JavaList list)
                        return Stock();
                    foreach(var trait in list.Values){
                        if(InvokeSynchronous(staticAbility,"checkConditions","(L"+mode+";)Z",trait,new[]{blockingMode}).Int==0)continue;
                        if(InvokeSynchronous(owner,"applyCantBlockByAbility","(L"+staticAbility+";"+cardArg+cardArg+")Z",
                            default,new[]{trait,values[0],values[1]},"invokestatic").Int!=0)return Done(JValue.I(1));
                    }
                }
                return Done(JValue.I(0));

                bool Append(JValue value)
                {
                    if(value.Reference==null)return true;
                    if(value.Reference.ClassName!=card||ReadPriority(value.Reference,cardId) is not { Kind:JKind.Int } id)
                        return false;
                    if(ids.Add(id.Int))ordered.Add(value);
                    return true;
                }
            });
        }

        private void InstallIndexedFlashChecks()
        {
            const string owner="forge/game/staticability/StaticAbilityCastWithFlash";
            const string card="forge/game/card/Card",player="forge/game/player/Player",game="forge/game/Game";
            const string ability="forge/game/staticability/StaticAbility",mode="forge/game/staticability/StaticAbilityMode";
            const string args="(Lforge/game/spellability/SpellAbility;L"+card+";L"+player+";)Z";
            const string read="()Lforge/util/collect/FCollectionView;";
            if(!Program.Classes[player].Fields.TryGetValue("game:L"+game+";",out var gameField)||
               !Program.Classes[card].Fields.TryGetValue("lkiCMC:I",out var lki))return;
            foreach(string method in new[]{"anyWithFlash","anyWithFlashNeedsInfo"}){
                if(!Program.Classes[owner].Methods.TryGetValue(method+args,out var stock))continue;
                string apply=method=="anyWithFlash"?"applyWithFlashAbility":"applyWithFlashNeedsInfo";
                Bind(owner,method,args,(runtime,receiver,values)=>{
                    JHostResult Stock()=>JHostResult.Schedule(new JFrame(stock,receiver,values){InitializeOnEntry=true});
                    if(!runtime.CanReuseCallFrames||observation!=null||!UseVersionedStaticSourceIndex||
                       values[1].Reference is not { ClassName:card } presented||
                       ReadPriority(values[2].Reference,gameField).Reference is not { ClassName:game } match||
                       readStaticModeSources?.Invoke(match,new StaticModeQuery("CastWithFlash"))?.Reference is not {} possible||
                       ReadPriority(possible,priorityCardFields?.CollectionList).Reference?.Payload is not JavaList sources||
                       !statics.TryGetValue(mode+".CastWithFlash:L"+mode+";",out var flash))return Stock();
                    var own=Rules(values[1]);
                    if(own==null)return Stock();
                    bool alternate=ReadPriority(presented,lki).Int>=0;
                    if(alternate)
                        foreach(var trait in own.Values)
                            if(IsFlash(trait))return Stock();
                    bool foundSource=false;
                    foreach(var source in sources.Values){
                        bool same=ReferenceEquals(source.Reference,presented);
                        foundSource|=same;
                        var rows=same?own:Rules(source);
                        if(rows==null)return Stock();
                        if(Applies(rows))return Done(JValue.I(1));
                    }
                    return Done(JValue.I(!foundSource&&!alternate&&Applies(own)?1:0));

                    JavaList? Rules(JValue source)=>
                        ReadPriority(InvokeSynchronous(card,"getStaticAbilities",read,source,Array.Empty<JValue>()).Reference,
                            priorityCardFields!.CollectionList).Reference?.Payload as JavaList;
                    bool IsFlash(JValue trait)=>
                        InvokeSynchronous(ability,"checkMode","(L"+mode+";)Z",trait,new[]{flash}).Int!=0;
                    bool Applies(JavaList rules)
                    {
                        foreach(var trait in rules.Values){
                            if(!IsFlash(trait)||InvokeSynchronous(ability,"checkConditions","(L"+mode+";)Z",trait,new[]{flash}).Int==0)
                                continue;
                            if(InvokeSynchronous(owner,apply,"(L"+ability+";"+args.Substring(1),default,
                                new[]{trait,values[0],values[1],values[2]},"invokestatic").Int!=0)return true;
                        }
                        return false;
                    }
                });
            }
        }

    }
}
