using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        public long EnchantmentFilterRowsSkipped { get; private set; }
        public long ContinuousSelectorNativeRows { get; private set; }
        public bool UseNativeContinuousSelectors { get; set; } = true;

        private void InstallEnchantmentFilter()
        {
            const string lists = "forge/game/card/CardLists";
            const string collection = "forge/game/card/CardCollection";
            const string continuous = "forge/game/staticability/StaticAbilityContinuous";
            const string test = "(Ljava/lang/String;Lforge/game/player/Player;Lforge/game/card/Card;Lforge/game/CardTraitBase;)Z";
            const string filter = "(Ljava/lang/Iterable;" + "Ljava/lang/String;Lforge/game/player/Player;Lforge/game/card/Card;Lforge/game/CardTraitBase;)L" + collection + ";";
            if (!Program.Classes.TryGetValue(lists,out var cardLists) ||
                !cardLists.Methods.TryGetValue("getValidCards"+filter,out var original)) return;

            JField? Field(string owner,string member) => Program.Classes.TryGetValue(owner,out var type) &&
                type.Fields.TryGetValue(member,out var field) ? field : null;
            var gameField = Field(priorityCard,"game:Lforge/game/Game;");
            var phasedOut = Field(priorityCard,"phasedOut:Lforge/game/player/Player;");
            var piece = Field(priorityCard,"gamePieceType:Lforge/card/GamePieceType;");
            var ownerField = Field(priorityCard,"owner:Lforge/game/player/Player;");
            var controller = Field(priorityCard,"controller:Lforge/game/player/Player;");
            var tempControllers = Field(priorityCard,"tempControllers:Ljava/util/NavigableMap;");
            var lookback = Field("forge/game/Game","changeZoneLKIInfo:Lcom/google/common/collect/Table;");
            var id = Field("forge/game/GameEntity","id:I");
            var timestamp = Field(priorityCard,"gameTimestamp:J");

            Bind(lists,"getValidCards",filter,(rt,receiver,args) =>
            {
                JHostResult Native() => JHostResult.Schedule(new JFrame(original,receiver,args));
                if (!CanReuseCallFrames || observation != null || frames.Count == 0 ||
                    args[0].Reference is not { ClassName: collection } cards) return Native();
                string? selector = args[1].Reference?.Text;
                var caller = frames[frames.Count - 1].Method;
                bool layer = caller is { Owner: continuous, Name: "getAffectedCards" };
                bool amount = caller is { Owner: "forge/game/ability/AbilityUtils", Name: "xCount" };
                bool enchantment = layer && selector == "Enchantment.nonLand";
                bool playerTarget=layer&&selector=="You";
                bool signed = UseNativeContinuousSelectors && (layer && selector is "Card.Horror+YouCtrl" or
                    "Creature.modified+YouCtrl" or "Creature.YouCtrl" or "Land.YouOwn" or "Card.YouCtrl+cmcGE6+wasCast" ||
                    amount && selector is "Creature.YouCtrl" or "Artifact.YouCtrl" or "Card.OppOwn");
                if (!enchantment && !signed && !playerTarget) return Native();

                var fields = priorityCardFields ??= new PriorityCardFields(Program);
                if (ReadPriority(cards,fields.CollectionList).Reference?.Payload is not JavaList
                    { Storage.ExternalVersion: null, Values: List<JValue> rows } || enchantment && rows.Count < 16) return Native();

                // The ring uses Forge's original filter on all possible enchantments, including
                // alternate faces, changed types and LKI. Reject only provable type mismatches.
                var matches = new List<JValue>();
                var validArgs = new[]{args[1],args[2],args[3],args[4]};
                var opponents = selector == "Card.OppOwn" ? new Dictionary<JObject,bool>() : null;
                foreach (var card in rows.ToArray())
                {
                    if (enchantment && CertainlyNotEnchantment(card,fields)) EnchantmentFilterRowsSkipped++;
                    else if(playerTarget&&TryReadSimpleCardValidity(card,args[1],args[3],out var exactTarget)){
                        if(exactTarget.Int!=0)matches.Add(card);
                    }
                    else if (signed && TrySignedSelector(card,args[2],selector!,fields,opponents,out bool selected))
                    {
                        ContinuousSelectorNativeRows++;
                        if (selected) matches.Add(card);
                    }
                    else if (rt.InvokeSynchronous(priorityCard,"isValid",test,card,validArgs).Int != 0) matches.Add(card);
                }
                if(fields.CollectionList==null||fields.CollectionMod==null)return Native();
                var result=rt.Allocate(collection);
                var data=new JavaList(new ListStorage(matches){Version=matches.Count});
                TrySetDeclaredInstanceField(result,fields.CollectionList,JValue.R(HostObject("java/util/ArrayList",data)));
                if(matches.Count!=0)TrySetDeclaredInstanceField(result,fields.CollectionMod,JValue.I(1));
                return Done(JValue.R(result));
            });

            bool TrySignedSelector(JValue value,JValue sourcePlayer,string selector,PriorityCardFields fields,
                Dictionary<JObject,bool>? opponents,out bool selected)
            {
                selected = false;
                if (value.Reference is not { ClassName: priorityCard, SnapshotProjection: null } card ||
                    sourcePlayer.Reference is not { ClassName: "forge/game/player/Player" } source ||
                    InspectEnumName(ReadPriority(card,fields.StateName)) is null or "PreparedSpell" ||
                    ReadPriority(card,phasedOut) is not { Kind: JKind.Reference } phased) return false;
                if (phased.Reference != null) return true;
                string? requiredType = selector switch {
                    "Card.Horror+YouCtrl" => "Horror",
                    "Creature.modified+YouCtrl" or "Creature.YouCtrl" => "Creature",
                    "Artifact.YouCtrl" => "Artifact",
                    "Land.YouOwn" => "Land",
                    _ => null
                };
                if (selector.StartsWith("Card.",System.StringComparison.Ordinal))
                {
                    string? pieceType = InspectEnumName(ReadPriority(card,piece));
                    if (pieceType == null) return false;
                    if (pieceType == "EFFECT") return true;
                }
                if (requiredType != null)
                {
                    if (ReadPriority(card,fields.Current).Reference is not { ClassName: priorityState } state ||
                        ReadPriority(state,fields.ChangedType) is not { Kind: JKind.Reference } changed) return false;
                    var actualType = changed.Reference ?? ReadPriority(state,fields.PrintedType).Reference;
                    if (actualType?.ClassName != "forge/card/CardType" ||
                        ReadPriority(actualType,fields.AllCreatureTypes) is not { Kind: JKind.Int, Int: 0 } ||
                        ReadPriority(actualType,fields.Subtypes).Reference?.Payload is not JavaList
                            { Storage.ExternalVersion: null, Values: List<JValue> subtypes } ||
                        ReadPriority(actualType,fields.CoreTypes).Reference?.Payload is not JavaList
                            { EnumClass: "forge/card/CardType$CoreType", Storage.ExternalVersion: null, Values: List<JValue> core })
                        return false;
                    bool hasType = false;
                    foreach (var subtype in subtypes)
                    {
                        if (subtype.Reference?.Text is not { } text) return false;
                        if (text == requiredType) { hasType = true; break; }
                    }
                    if (!hasType && requiredType != "Horror")
                        foreach (var basic in core)
                            if (InspectEnumName(basic) == requiredType) { hasType = true; break; }
                    if (!hasType) return true;
                }
                var owner = ReadPriority(card,ownerField).Reference;
                if (opponents != null)
                {
                    const string player = "forge/game/player/Player";
                    const string players = "forge/game/player/PlayerCollection";
                    if (owner?.ClassName != player || ReadPriority(card,gameField).Reference == null) return false;
                    if (!opponents.TryGetValue(owner,out selected))
                    {
                        var enemies = InvokeSynchronous(player,"getOpponents","()L"+players+";",JValue.R(owner),System.Array.Empty<JValue>());
                        opponents[owner] = selected = InvokeSynchronous(players,"contains","(Ljava/lang/Object;)Z",enemies,new[]{sourcePlayer}).Int != 0;
                    }
                    return true;
                }
                var governingPlayer = owner;
                if (selector != "Land.YouOwn")
                {
                    var game = ReadPriority(card,gameField).Reference;
                    if (!UsesLiveController(game,card) ||
                        ReadPriority(card,tempControllers).Reference?.Payload is not JavaMap { Entries.Count: 0 } ||
                        ReadPriority(card,controller) is not { Kind: JKind.Reference } current) return false;
                    governingPlayer = current.Reference ?? owner;
                }
                if (governingPlayer is not { ClassName: "forge/game/player/Player" }) return false;
                if (!ReferenceEquals(governingPlayer,source))
                {
                    if (ReadPriority(governingPlayer,id) is not { Kind: JKind.Int } left ||
                        ReadPriority(source,id) is not { Kind: JKind.Int } right) return false;
                    if (left.Int != right.Int) return true;
                }
                selected = selector switch {
                    "Creature.modified+YouCtrl" => InvokeSynchronous(priorityCard,"isModified","()Z",value,System.Array.Empty<JValue>()).Int != 0,
                    "Card.YouCtrl+cmcGE6+wasCast" => InvokeSynchronous(priorityCard,"wasCast","()Z",value,System.Array.Empty<JValue>()).Int != 0 &&
                        InvokeSynchronous(priorityCard,"getCMC","()I",value,System.Array.Empty<JValue>()).Int >= 6,
                    _ => true
                };
                return true;
            }

            bool UsesLiveController(JObject? game,JObject card)
            {
                if(ReadPriority(game,lookback).Reference?.Payload is not JavaTable table)return false;
                if(table.Entries.Count==0)return true;
                if(table.Entries.Count>16||ReadPriority(card,id) is not { Kind:JKind.Int } number||
                   ReadPriority(card,timestamp) is not { Kind:JKind.Long } time)return false;
                // Game.getChangeZoneLKIInfo selects by id and timestamp. An
                // entry for another object cannot change this card's controller.
                foreach(var entry in table.Entries){
                    if(!TryBoxedInt(entry.Row,out int historicalId)||
                       entry.Column.Reference?.Boxed is not { Kind:JKind.Long } historicalTime)return false;
                    if(historicalId==number.Int&&historicalTime.Long==time.Long)return false;
                }
                return true;
            }
        }

        private bool TryReadSimpleCardValidity(JValue receiver,JValue restriction,JValue origin,out JValue result)
        {
            result=default;
            if (restriction.Reference?.Text is not ("Card" or "card" or "Card.Self" or "Creature" or "Horror" or "Land" or "Instant" or "You" or
                   "Sorcery" or "Artifact" or "Enchantment" or "Planeswalker" or "Legendary") ||
                !CanReuseCallFrames || observation != null || receiver.Reference is not
                    { ClassName: priorityCard, SnapshotProjection: null } card ||
                priorityCardFields is not { } fields || InspectEnumName(ReadPriority(card,fields.StateName)) is null or "PreparedSpell")
                return false;
            string rule=restriction.Reference.Text;
            if(rule is "Card" or "card" or "Card.Self")
            {
                var storage=Program.Classes[priorityCard].Fields;
                if(!storage.TryGetValue("gamePieceType:Lforge/card/GamePieceType;",out var piece)||
                   InspectEnumName(ReadPriority(card,piece)) is not { } pieceType)return false;
                bool allowed=pieceType!="EFFECT";
                if(allowed&&rule=="Card.Self"){
                    if(origin.Reference is not { ClassName:priorityCard, SnapshotProjection:null } source||
                       !storage.TryGetValue("game:Lforge/game/Game;",out var game)||ReadPriority(card,game).Reference==null||
                       !storage.TryGetValue("phasedOut:Lforge/game/player/Player;",out var phased)||
                       ReadPriority(card,phased) is not { Kind:JKind.Reference } phase||
                       !Program.Classes["forge/game/GameEntity"].Fields.TryGetValue("id:I",out var id)||
                       ReadPriority(card,id) is not { Kind:JKind.Int } left||ReadPriority(source,id) is not { Kind:JKind.Int } right)return false;
                    allowed=phase.Reference==null&&left.Int==right.Int;
                }
                result=JValue.I(allowed?1:0);
                return true;
            }
            if (ReadPriority(card,fields.Current).Reference is not { ClassName: priorityState } state ||
                ReadPriority(state,fields.ChangedType) is not { Kind: JKind.Reference } changed) return false;
            var actual=changed.Reference??ReadPriority(state,fields.PrintedType).Reference;
            if (actual?.ClassName!="forge/card/CardType" ||
                ReadPriority(actual,fields.AllCreatureTypes) is not { Kind:JKind.Int,Int:0 } ||
                ReadPriority(actual,fields.Subtypes).Reference?.Payload is not JavaList { Storage.ExternalVersion:null } subtypes ||
                ReadPriority(actual,fields.CoreTypes).Reference?.Payload is not JavaList
                    { EnumClass:"forge/card/CardType$CoreType",Storage.ExternalVersion:null } core)return false;
            foreach(var subtype in subtypes.Values)
                if(subtype.Reference?.Text==rule){result=JValue.I(1);return true;}
            var chosen=core;
            if(rule=="Legendary"){
                if(!Program.Classes["forge/card/CardType"].Fields.TryGetValue("supertypes:Ljava/util/Set;",out var field)||
                   ReadPriority(actual,field).Reference?.Payload is not JavaList
                       { EnumClass:"forge/card/CardType$Supertype",Storage.ExternalVersion:null } types)return false;
                chosen=types;
            }
            foreach(var type in chosen.Values)
                if(InspectEnumName(type)==rule){result=JValue.I(1);return true;}
            result=JValue.I(0);
            return true;
        }

        private bool CertainlyNotEnchantment(JValue card,PriorityCardFields fields)
        {
            if (card.Reference is not { ClassName: priorityCard } source ||
                ReadPriority(source,fields.Current).Reference is not { ClassName: priorityState } state ||
                ReadPriority(state,fields.ChangedType) is not { Kind: JKind.Reference } types)
                return false;
            var type = types.Reference ?? ReadPriority(state,fields.PrintedType).Reference;
            if (type?.ClassName != "forge/card/CardType" ||
                ReadPriority(type,fields.AllCreatureTypes) is not { Kind: JKind.Int, Int: 0 } ||
                ReadPriority(type,fields.Subtypes).Reference?.Payload is not JavaList
                    { Storage.ExternalVersion: null, Values: List<JValue> subtypes } ||
                ReadPriority(type,fields.CoreTypes).Reference?.Payload is not JavaList
                    { EnumClass: "forge/card/CardType$CoreType", Storage.ExternalVersion: null, Values: List<JValue> core })
                return false;

            foreach (var subtype in subtypes)
                if (subtype.Reference?.Text is null or "Enchantment") return false;
            foreach (var typeValue in core)
                if (InspectEnumName(typeValue) is null or "Enchantment") return false;
            return true;
        }
    }
}
