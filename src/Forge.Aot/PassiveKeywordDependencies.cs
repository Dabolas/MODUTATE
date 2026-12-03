namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        public long PassiveKeywordDependencyShortcuts { get; private set; }
        public long PassiveKeywordPreviewShortcuts { get; private set; }

        private void InstallPassiveKeywordDependencies()
        {
            const string owner = "forge/game/GameAction";
            const string name = "findStaticAbilityToApply";
            const string type = "forge/game/staticability/StaticAbility";
            const string emptyKey = "forge/game/card/CardCollection.EMPTY:Lforge/game/card/CardCollectionView;";
            const string signature = "(Lforge/game/staticability/StaticAbilityLayer;Ljava/util/List;Lforge/game/card/CardCollectionView;Ljava/util/Map;Lcom/google/common/collect/Table;)L" + type + ";";
            if (!Program.Classes.TryGetValue(owner,out var action) || !action.Methods.TryGetValue(name+signature,out var original) ||
                !Program.Classes.TryGetValue("forge/game/CardTraitBase",out var trait) ||
                !trait.Fields.TryGetValue("mapParams:Ljava/util/Map;",out var parameters)) return;
            var proof = priorityCardFields ??= new PriorityCardFields(Program);
            JField? lkiCmc = Program.Classes.TryGetValue(priorityCard,out var cardType) &&
                cardType.Fields.TryGetValue("lkiCMC:I",out var cmc) ? cmc : null;

            Bind(owner,name,signature,(rt,receiver,args) =>
            {
                if (rt.CanReuseCallFrames && rt.observation == null && rt.InspectEnumName(args[0]) == "ABILITIES" &&
                    args[1].Reference?.Payload is JavaList { Values.Count: > 1, Storage.ExternalVersion: null } effects &&
                    rt.statics.TryGetValue(emptyKey,out var empty) &&
                    (ReferenceEquals(args[2].Reference,empty.Reference) || args[4].Reference == null && IsSinglePreview(args[2])))
                {
                    bool independent = true;
                    foreach (var value in effects.Values)
                    {
                        if (!IsPassiveKeywordEffect(value)) { independent = false; break; }
                    }
                    if (independent)
                    {
                        rt.PassiveKeywordDependencyShortcuts++;
                        if (!ReferenceEquals(args[2].Reference,empty.Reference)) rt.PassiveKeywordPreviewShortcuts++;
                        return JHostResult.Complete(effects.Values[0]);
                    }
                }
                return JHostResult.Schedule(new JFrame(original,receiver,args));
            });

            bool IsSinglePreview(JValue list)
            {
                // The ordinary prospective battlefield copy changes card selection, but
                // none of these additive keywords can change any signed selector.
                return lkiCmc != null && list.Reference is { ClassName: staticSourceCollection } collection &&
                    ReadPriority(collection,proof.CollectionList).Reference?.Payload is JavaList
                        { Values.Count: 1, Storage.ExternalVersion: null } rows &&
                    rows.Values[0].Reference is { ClassName: priorityCard, SnapshotProjection: null } card &&
                    TryGetInstanceField(card,lkiCmc,out var cost) && cost.Int >= 0;
            }

            bool IsPassiveKeywordEffect(JValue value)
            {
                if (value.Reference is not { ClassName: type, SnapshotProjection: null } effect ||
                    ReadPriority(effect,parameters).Reference?.Payload is not JavaMap { Inverse: null } map)
                    return false;

                bool continuous = false;
                string? selector = null, zone = null, keyword = null;
                foreach (var item in map.Entries)
                {
                    if (item.Value.Reference is not { ClassName: "java/lang/String", Text: { } text }) return false;
                    switch (item.Key.Reference?.Text)
                    {
                        case "Mode" when text == "Continuous": continuous = true; break;
                        case "Description": break;
                        case "Affected": selector = text; break;
                        case "AffectedZone": zone = text; break;
                        case "AddKeyword": keyword = text; break;
                        default: return false;
                    }
                }

                // These keywords cannot change static abilities or a property
                // read by any of these selectors, including subtype membership.
                return continuous && ((selector,zone,keyword) is
                    ("Card.YouCtrl+cmcGE6+wasCast","Stack","Cascade") or
                    ("Creature.modified+YouCtrl",null or "Battlefield","Trample") or
                    ("Card.Horror+YouCtrl",null or "Battlefield","Menace"));
            }
        }
    }
}
