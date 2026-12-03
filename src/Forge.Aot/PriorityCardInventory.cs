using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private const string priorityCard = "forge/game/card/Card";
        private const string priorityState = "forge/game/card/CardState";
        private const string priorityCollection = "forge/util/collect/FCollection";
        private const string prioritySnapshot = "forge/util/collect/FSnapshotTable";
        private const string prioritySortedSnap = prioritySnapshot + "$SortedSnap";
        private const string priorityKeyword = "forge/game/keyword/KeywordInstance";
        private const string priorityAbility = "forge/game/spellability/SpellPermanent";
        private const string priorityZone = "forge/game/zone/Zone";
        private PriorityCardFields? priorityCardFields;
        private int priorityProofVersion = -1;
        private bool priorityMethodsUnbound;

        public long PassivePriorityCards { get; private set; }
        public long NativePassivePriorityCards { get; private set; }
        public long IndexedEmptyStaticSources { get; private set; }
        public long NativeEmptyStaticAbilities { get; private set; }
        public long NativeEmptyManaSources { get; private set; }

        private sealed class PriorityCardFields
        {
            internal readonly JField? Current, States, Cloned, Changed, ChangedText, ChangedTypes, Snap, Size, CachedKeywords,
                KeywordMap, KeywordAbilities, StaticAbilities, Abilities, Permanent, CollectionList, PrintedType, ChangedType,
                CoreTypes, Subtypes, AllCreatureTypes, Host, LandTraits;
            internal readonly JField? StateName, FaceDown, Merged, CurrentZone, LastKnownZone, ZoneType, Paper, Rules, Split,
                ParentState, StateView, ViewState, Activator, Subs, Additional, AdditionalLists, Pips, LandTraitState,
                StateOwner, Suspected, CounterStatics, StaticCommands, CollectionMod, CollectionContent, KeywordStatics, StaticModes;

            internal PriorityCardFields(JProgram program)
            {
                JField? Field(string owner,string member) => program.Classes.TryGetValue(owner,out var type) &&
                    type.Fields.TryGetValue(member,out var field) ? field : null;
                Current = Field(priorityCard,"currentState:L"+priorityState+";");
                States = Field(priorityCard,"states:Ljava/util/Map;");
                Cloned = Field(priorityCard,"clonedStates:Ljava/util/NavigableMap;");
                Changed = Field(priorityCard,"changedCardTraits:Lcom/google/common/collect/Table;");
                ChangedText = Field(priorityCard,"changedCardTraitsByText:Lcom/google/common/collect/Table;");
                ChangedTypes = Field(priorityCard,"changedCardTypes:Lcom/google/common/collect/Table;");
                Snap = Field(prioritySnapshot,"snap:L"+prioritySnapshot+"$Snap;");
                Size = Field(prioritySortedSnap,"n:I");
                CachedKeywords = Field(priorityState,"cachedKeywords:Lforge/game/keyword/KeywordCollection;");
                KeywordMap = Field("forge/game/keyword/KeywordCollection","map:Lcom/google/common/collect/Multimap;");
                KeywordAbilities = Field(priorityKeyword,"abilities:Ljava/util/List;");
                StaticAbilities = Field(priorityState,"staticAbilities:L"+priorityCollection+";");
                Abilities = Field(priorityState,"abilities:L"+priorityCollection+";");
                Permanent = Field(priorityState,"permanentAbility:Lforge/game/spellability/SpellAbility;");
                CollectionList = Field(priorityCollection,"list:Ljava/util/ArrayList;");
                PrintedType = Field(priorityState,"type:Lforge/card/CardType;");
                ChangedType = Field(priorityState,"changedType:Lforge/card/CardTypeView;");
                CoreTypes = Field("forge/card/CardType","coreTypes:Ljava/util/Set;");
                Subtypes = Field("forge/card/CardType","subtypes:Ljava/util/Set;");
                AllCreatureTypes = Field("forge/card/CardType","allCreatureTypes:Z");
                Host = Field("forge/game/CardTraitBase","hostCard:L"+priorityCard+";");
                LandTraits = Field(priorityState,"landTraitChanges:Ljava/util/List;");
                LandTraitState = Field(priorityState+"$LandTraitChanges","state:L"+priorityState+";");
                StateName = Field(priorityCard,"currentStateName:Lforge/card/CardStateName;");
                FaceDown = Field(priorityCard,"facedown:Z");
                Merged = Field(priorityCard,"mergedCards:Lforge/game/card/CardCollection;");
                CurrentZone = Field(priorityCard,"currentZone:L"+priorityZone+";");
                LastKnownZone = Field(priorityCard,"savedLastKnownZone:L"+priorityZone+";");
                ZoneType = Field(priorityZone,"zoneType:Lforge/game/zone/ZoneType;");
                Paper = Field(priorityCard,"paperCard:Lforge/item/IPaperCard;");
                Rules = Field("forge/item/PaperCard","rules:Lforge/card/CardRules;");
                Split = Field("forge/card/CardRules","splitType:Lforge/card/CardSplitType;");
                ParentState = Field("forge/game/CardTraitBase","cardState:L"+priorityState+";");
                const string stateView = "forge/game/card/CardView$CardStateView";
                StateView = Field(priorityState,"view:L"+stateView+";");
                ViewState = Field(stateView,"state:Lforge/card/CardStateName;");
                const string spellAbility = "forge/game/spellability/SpellAbility";
                Activator = Field(spellAbility,"activatingPlayer:Lforge/game/player/Player;");
                Subs = Field(spellAbility,"subAbility:Lforge/game/spellability/AbilitySub;");
                Additional = Field(spellAbility,"additionalAbilities:Ljava/util/Map;");
                AdditionalLists = Field(spellAbility,"additionalAbilityLists:Ljava/util/Map;");
                Pips = Field(spellAbility,"pipsToReduce:Lcom/google/common/base/Supplier;");
                StateOwner = Field(priorityState,"card:L"+priorityCard+";");
                Suspected = Field(priorityCard,"suspectedStatic:Lforge/game/staticability/StaticAbility;");
                CounterStatics = Field(priorityCard,"counterTypeKeywordStatic:Ljava/util/Map;");
                StaticCommands = Field(priorityCard,"staticCommandList:Ljava/util/List;");
                CollectionMod = Field(priorityCollection,"modCount:I");
                CollectionContent = Field(priorityCollection,"contentVersion:I");
                KeywordStatics = Field(priorityKeyword,"staticAbilities:Ljava/util/List;");
                StaticModes = Field("forge/game/staticability/StaticAbility","modes:Ljava/util/Set;");
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private JValue ReadPriority(JObject? target,JField? field)
        {
            if(target==null||field==null||target.SnapshotProjection!=null)return default;
            if(observation==null&&target.InstanceLayout is {} layout){
                int slot=field.InstanceSlot;
                if((uint)slot<(uint)layout.Fields.Length&&ReferenceEquals(layout.Fields[slot],field))
                    return target.IndexedField(slot);
            }
            return TryGetInstanceField(target,field,out var value)?value:default;
        }

        private bool EmptyPriorityTraits(JObject card,JField? field,PriorityCardFields proof)
        {
            var table = ReadPriority(card,field).Reference;
            var contents = ReadPriority(table,proof.Snap).Reference;
            return table?.ClassName == prioritySnapshot && contents?.ClassName == prioritySortedSnap &&
                ReadPriority(contents,proof.Size) is { Kind: JKind.Int, Int: 0 };
        }

        private JObject? PlainPriorityState(JValue card,PriorityCardFields proof)
        {
            if (!CanReuseCallFrames || observation != null || card.Reference is not { ClassName: priorityCard } source ||
                ReadPriority(source,proof.Current).Reference is not { ClassName: priorityState } state ||
                ReadPriority(source,proof.States).Reference?.Payload is not JavaMap { Entries.Count: 1 } faces ||
                !ReferenceEquals(faces.Entries[0].Value.Reference,state) || InspectEnumName(faces.Entries[0].Key) != "Original" ||
                ReadPriority(source,proof.Cloned).Reference?.Payload is not JavaMap { Entries.Count: 0 } ||
                !EmptyPriorityTraits(source,proof.Changed,proof) || !EmptyPriorityTraits(source,proof.ChangedText,proof))
                return null;
            return state;
        }

        private bool HasEmptyStaticAbilities(JValue card, PriorityCardFields proof)
        {
            var state = PlainPriorityState(card,proof);
            return state != null && ReadPriority(ReadPriority(state,proof.StaticAbilities).Reference,proof.CollectionList)
                    .Reference?.Payload is JavaList { Values.Count: 0 } &&
                ReadPriority(ReadPriority(state,proof.CachedKeywords).Reference,proof.KeywordMap)
                    .Reference?.Payload is JavaMultimap { Entries.Count: 0 };
        }

        public bool PrioritySourceHasNoStaticAbilities(JValue card)
        {
            if (!HasEmptyStaticAbilities(card,priorityCardFields ??= new PriorityCardFields(Program))) return false;
            IndexedEmptyStaticSources++;
            return true;
        }

        private void InstallEmptyStaticAbilityPath()
        {
            const string signature = "()Lforge/util/collect/FCollectionView;";
            const string emptyKey = priorityCollection + ".EMPTY:L" + priorityCollection + ";";
            if (!Program.Classes.TryGetValue(priorityCard,out var card) ||
                !card.Methods.TryGetValue("getStaticAbilities" + signature,out var original)) return;

            var proof = priorityCardFields ??= new PriorityCardFields(Program);
            Bind(priorityCard,"getStaticAbilities",signature,(_,receiver,args) =>
            {
                if (frames.Count == 0 || !ConsumesStaticAbilitiesLocally(frames[frames.Count-1].Method) ||
                    !HasEmptyStaticAbilities(receiver,proof) ||
                    !statics.TryGetValue(emptyKey,out var empty) ||
                    empty.Reference is not { ClassName: priorityCollection + "$EmptyFCollection" })
                    return JHostResult.Schedule(new JFrame(original,receiver,args));

                // These consumers immediately iterate the result or test membership.
                // They never retain, compare, or mutate the returned collection.
                NativeEmptyStaticAbilities++;
                return JHostResult.Complete(empty);
            });
        }

        private static bool ConsumesStaticAbilitiesLocally(JMethod caller) => caller.Owner switch
        {
            "forge/game/GameAction" => caller.Name is "checkStaticAbilities" or "hasStaticAbilityAffectingZone",
            "forge/game/cost/CostAdjustment" => caller.Name == "adjust",
            "forge/game/staticability/StaticAbilityAlternativeCost" => caller.Name == "alternativeCosts",
            "forge/game/staticability/StaticAbilityCantBeCast" =>
                caller.Name is "cantBeCastAbility" or "cantBeActivatedAbility",
            "forge/game/staticability/StaticAbilityCantPutCounter" => caller.Name == "anyCantPutCounter",
            "forge/game/staticability/StaticAbilityCantTarget" =>
                caller.Name is "cantTarget" or "collectTargetRestrictions",
            _ => false
        };

        private bool TryDescribeInertPriorityPermanent(JValue card,out JValue spell)
        {
            spell = default;
            var proof = priorityCardFields ??= new PriorityCardFields(Program);
            var state = PlainPriorityState(card,proof);
            if (state == null || !EmptyPriorityTraits(card.Reference!,proof.ChangedTypes,proof) ||
                ReadPriority(ReadPriority(state,proof.Abilities).Reference,proof.CollectionList)
                    .Reference?.Payload is not JavaList { Values.Count: 0 } ||
                ReadPriority(state,proof.LandTraits).Reference?.Payload is not JavaList { Values.Count: 1 } land ||
                land.Values[0].Reference is not { ClassName: priorityState+"$LandTraitChanges" } landTraits ||
                !ReferenceEquals(ReadPriority(landTraits,proof.LandTraitState).Reference,state) ||
                ReadPriority(ReadPriority(state,proof.CachedKeywords).Reference,proof.KeywordMap)
                    .Reference?.Payload is not JavaMultimap keywords) return false;

            foreach (var item in keywords.Entries)
                if (item.Value.Reference is not { ClassName: "forge/game/keyword/SimpleKeyword" } key ||
                    ReadPriority(key,proof.KeywordAbilities).Reference?.Payload is not JavaList { Values.Count: 0 }) return false;

            var type = ReadPriority(state,proof.ChangedType).Reference ?? ReadPriority(state,proof.PrintedType).Reference;
            if (type?.ClassName != "forge/card/CardType" ||
                ReadPriority(type,proof.CoreTypes).Reference?.Payload is not JavaList { Values.Count: 1 } core ||
                InspectEnumName(core.Values[0]) is not ("Creature" or "Artifact" or "Enchantment" or "Planeswalker") ||
                ReadPriority(type,proof.AllCreatureTypes) is not { Kind: JKind.Int, Int: 0 } ||
                ReadPriority(type,proof.Subtypes).Reference?.Payload is not JavaList subtypes) return false;
            foreach (var item in subtypes.Values)
                if (item.Reference?.Text is null or "Aura") return false;

            var existing = ReadPriority(state,proof.Permanent);
            if (existing.Reference is not { ClassName: priorityAbility } ability ||
                !ReferenceEquals(ReadPriority(ability,proof.Host).Reference,card.Reference)) return false;

            spell = existing;
            return true;
        }

        public bool TryGetInertPriorityPermanent(JValue card,out JValue spell)
        {
            if (!TryDescribeInertPriorityPermanent(card,out spell)) return false;
            PassivePriorityCards++;
            return true;
        }

        public bool PrioritySourceHasNoManaAbilities(JValue card)
        {
            // The intrinsic spell already exists, and the certified state
            // cannot create a land, keyword, or granted mana ability.
            if (!TryDescribeInertPriorityPermanent(card,out _)) return false;
            NativeEmptyManaSources++;
            return true;
        }

        public bool TryPrepareInertPriorityPermanent(JValue card,JValue player)
        {
            if (!CanReuseCallFrames || observation != null || player.Reference == null ||
                card.Reference is not { ClassName: priorityCard } source) return false;
            var proof = priorityCardFields ??= new PriorityCardFields(Program);
            if (proof.Merged == null || ReadPriority(source,proof.Merged).Reference != null ||
                ReadPriority(source,proof.FaceDown) is not { Kind: JKind.Int, Int: 0 } ||
                InspectEnumName(ReadPriority(source,proof.StateName)) != "Original") return false;
            var zone = ReadPriority(source,proof.LastKnownZone).Reference ?? ReadPriority(source,proof.CurrentZone).Reference;
            if (proof.LastKnownZone == null || zone?.ClassName != "forge/game/zone/PlayerZoneBattlefield" ||
                InspectEnumName(ReadPriority(zone,proof.ZoneType)) != "Battlefield") return false;
            var paper = ReadPriority(source,proof.Paper).Reference;
            if (paper?.ClassName != "forge/item/PaperCard" ||
                ReadPriority(paper,proof.Rules).Reference is not { ClassName: "forge/card/CardRules" } rules ||
                InspectEnumName(ReadPriority(rules,proof.Split)) is null or "Modal" ||
                !TryDescribeInertPriorityPermanent(card,out var spell)) return false;
            var ability = spell.Reference!;
            var printedState = ReadPriority(ability,proof.ParentState).Reference;
            var view = ReadPriority(printedState,proof.StateView).Reference;
            if (printedState?.ClassName != priorityState || view?.ClassName != "forge/game/card/CardView$CardStateView" ||
                InspectEnumName(ReadPriority(view,proof.ViewState)) != "Original" ||
                proof.Subs == null || ReadPriority(ability,proof.Subs).Reference != null ||
                ReadPriority(ability,proof.Additional).Reference?.Payload is not JavaMap { Entries.Count: 0, Inverse: null } ||
                ReadPriority(ability,proof.AdditionalLists).Reference?.Payload is not JavaMap { Entries.Count: 0, Inverse: null } ||
                ReadPriority(ability,proof.Pips).Reference is not { ClassName: "aot/MemoizedSupplier",
                    Payload: MemoizedSupplier { Computed: true } memo } ||
                memo.Value.Reference is not { ClassName: "java/util/ArrayList", Payload: JavaList
                    { Immutable: false, FixedSize: false, Storage.ExternalVersion: null, Values: List<JValue> pips } list })
                return false;

            CheckLinkCaches();
            if (priorityProofVersion != linkVersion)
            {
                bool Unbound(string type,string name,string descriptor) =>
                    !FindVirtualBinding(type,name,descriptor,out _,out _);
                priorityMethodsUnbound =
                    Unbound(priorityCard,"isInPlay","()Z") &&
                    Unbound(priorityCard,"isInZone","(Lforge/game/zone/ZoneType;)Z") &&
                    Unbound(priorityCard,"getLastKnownZone","()L"+priorityZone+";") &&
                    Unbound(priorityCard,"getZone","()L"+priorityZone+";") &&
                    Unbound(zone.ClassName,"is","(Lforge/game/zone/ZoneType;)Z") &&
                    Unbound(priorityCard,"isFaceDown","()Z") &&
                    Unbound(priorityCard,"hasMergedCard","()Z") &&
                    Unbound(priorityCard,"getCurrentStateName","()Lforge/card/CardStateName;") &&
                    Unbound(priorityCard,"isModal","()Z") &&
                    Unbound(priorityCard,"getRules","()Lforge/card/CardRules;") &&
                    Unbound(priorityCard,"getPaperCard","()Lforge/item/IPaperCard;") &&
                    Unbound(paper.ClassName,"getRules","()Lforge/card/CardRules;") &&
                    Unbound(rules.ClassName,"getSplitType","()Lforge/card/CardSplitType;") &&
                    Unbound(priorityAbility,"isAdventure","()Z") &&
                    Unbound(priorityAbility,"getCardStateName","()Lforge/card/CardStateName;") &&
                    Unbound(priorityAbility,"getCardState","()L"+priorityState+";") &&
                    Unbound(priorityState,"getView","()Lforge/game/card/CardView$CardStateView;") &&
                    Unbound(view.ClassName,"getState","()Lforge/card/CardStateName;") &&
                    Unbound(priorityAbility,"setActivatingPlayer","(Lforge/game/player/Player;)V") &&
                    Unbound(priorityAbility,"clearPipsToReduce","()V");
                priorityProofVersion = linkVersion;
            }
            if (!priorityMethodsUnbound || proof.Activator == null ||
                (!ReferenceEquals(ReadPriority(ability,proof.Activator).Reference,player.Reference) &&
                 !TrySetDeclaredInstanceField(ability,proof.Activator,player))) return false;

            // Keep both offer-side mutations, including ArrayList.clear's version bump.
            pips.Clear();
            list.Version++;
            PassivePriorityCards++;
            NativePassivePriorityCards++;
            return true;
        }
    }
}
