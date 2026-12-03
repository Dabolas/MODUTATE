using System;
using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        public long NativeGraveyardCounts { get; private set; }
        public long NativeStaticCountAttempts { get; private set; }
        public string? NativeStaticCountFallback { get; private set; }

        public bool TryCountStaticCards(JValue source,JValue amount,JValue ability,out JValue result)
        {
            result=default;
            const string utils="forge/game/ability/AbilityUtils";
            const string card="forge/game/card/Card";
            const string game="forge/game/Game";
            const string trait="forge/game/CardTraitBase";
            const string player="forge/game/player/Player";
            const string players="forge/game/player/PlayerCollection";
            const string zone="forge/game/zone/ZoneType";
            const string stringType="Ljava/lang/String;";
            const string playerType="L"+player+";";
            if (amount.Reference?.Text is not { } expression || !CanReuseCallFrames || observation!=null ||
                source.Reference is not { ClassName:card } origin || ability.Reference?.ClassName!="forge/game/staticability/StaticAbility") return false;
            var selector=(expression.StartsWith("Count$",StringComparison.Ordinal)?expression.Substring(6):expression) switch {
                "ValidGraveyard Card.OppOwn"=>1,
                "Valid Artifact.YouCtrl"=>2,
                "Valid Crab.YouCtrl,Ooze.YouCtrl,Horror.YouCtrl"=>3,
                _=>0
            };
            if(selector==0)return false;
            NativeStaticCountAttempts++;
            bool Fallback(string reason){NativeStaticCountFallback??=reason;return false;}
            string zoneName=selector==1?"Graveyard":"Battlefield";
            if(!statics.TryGetValue(zone+"."+zoneName+":L"+zone+";",out var selectedZone))return Fallback("zone type");

            JField? Field(string owner,string key) => Program.Classes[owner].Fields.TryGetValue(key,out var field)?field:null;
            var match=ReadPriority(origin,Field(card,"game:L"+game+";")).Reference;
            if(selector!=1&&ReadPriority(match,Field(game,"changeZoneLKIInfo:Lcom/google/common/collect/Table;")).Reference?.Payload
                is not JavaTable { Entries.Count:0 })return Fallback("historical battlefield");
            var fields=priorityCardFields ??= new PriorityCardFields(Program);
            var seats=ReadPriority(match,Field(game,"ingamePlayers:L"+players+";")).Reference;
            if (ReadPriority(seats,fields.CollectionList).Reference?.Payload is not JavaList
                { Storage.ExternalVersion:null, Values:List<JValue> participants }) return Fallback("players");
            var text=InvokeSynchronous(utils,"applyAbilityTextChangeEffects","("+stringType+"L"+trait+";)"+stringType,
                default,new[]{amount,ability},"invokestatic");
            if (text.Reference?.Text != amount.Reference.Text) return Fallback("changed text");
            var host=InvokeSynchronous(trait,"getHostCard","()L"+card+";",ability,Array.Empty<JValue>());
            if (host.Reference?.ClassName!=card) return Fallback("host class");
            var controller=InvokeSynchronous(card,"getController","()"+playerType,host,Array.Empty<JValue>());
            if (controller.Reference?.ClassName!=player) return Fallback("controller class");

            var owner=Field(card,"owner:"+playerType);
            var phased=Field(card,"phasedOut:"+playerType);
            var piece=Field(card,"gamePieceType:Lforge/card/GamePieceType;");
            var id=Field("forge/game/GameEntity","id:I");
            var control=Field(card,"controller:"+playerType);
            var temporary=Field(card,"tempControllers:Ljava/util/NavigableMap;");
            if (owner==null||phased==null||piece==null||id==null||control==null||temporary==null) return Fallback("card fields");

            var opponents=new Dictionary<JObject,bool>();
            var seen=new HashSet<int>();
            int total=0;
            foreach (var seat in participants)
            {
                if (seat.Reference?.ClassName!=player) return Fallback("seat class");
                var picks=InvokeSynchronous(player,"getCardsIn","(L"+zone+";)Lforge/game/card/CardCollectionView;",seat,new[]{selectedZone});
                if (ReadPriority(picks.Reference,fields.CollectionList).Reference?.Payload is not JavaList
                    { Storage.ExternalVersion:null, Values:List<JValue> cards }) return Fallback("card collection");
                foreach (var value in cards)
                {
                    if (value.Reference is not { ClassName:card, SnapshotProjection:null } candidate ||
                        ReadPriority(candidate,id) is not { Kind:JKind.Int } identity ||
                        ReadPriority(candidate,phased) is not { Kind:JKind.Reference } phase ||
                        InspectEnumName(ReadPriority(candidate,piece)) is not { } kind) return Fallback("card identity or phase");
                    if (!seen.Add(identity.Int)||phase.Reference!=null||selector==1&&kind=="EFFECT") continue;
                    var cardOwner=ReadPriority(candidate,owner).Reference;
                    if (cardOwner?.ClassName!=player) return false;
                    if (selector!=1)
                    {
                        if (ReadPriority(candidate,temporary).Reference?.Payload is not JavaMap { Entries.Count:0 } ||
                            ReadPriority(candidate,control) is not { Kind:JKind.Reference } current) return false;
                        var governing=current.Reference??cardOwner;
                        if (!ReferenceEquals(governing,controller.Reference))
                        {
                            if(ReadPriority(governing,id) is not { Kind:JKind.Int } actual||
                               ReadPriority(controller.Reference,id) is not { Kind:JKind.Int } expected)return false;
                            if(actual.Int!=expected.Int)continue;
                        }
                        if(ReadPriority(candidate,fields.Current).Reference is not { ClassName:priorityState } face||
                           ReadPriority(face,fields.ChangedType) is not { Kind:JKind.Reference } changed)return false;
                        var type=changed.Reference??ReadPriority(face,fields.PrintedType).Reference;
                        if(type?.ClassName!="forge/card/CardType"||ReadPriority(type,fields.AllCreatureTypes) is not { Kind:JKind.Int,Int:0 }||
                           ReadPriority(type,fields.Subtypes).Reference?.Payload is not JavaList { Storage.ExternalVersion:null } subtypes||
                           ReadPriority(type,fields.CoreTypes).Reference?.Payload is not JavaList
                               { EnumClass:"forge/card/CardType$CoreType",Storage.ExternalVersion:null } core)return false;
                        bool found=false;
                        foreach(var subtype in subtypes.Values)
                            if(selector==2?subtype.Reference?.Text=="Artifact":subtype.Reference?.Text is "Crab" or "Ooze" or "Horror"){
                                found=true;
                                break;
                            }
                        if(selector==2&&!found)
                            foreach(var item in core.Values)
                                if(InspectEnumName(item)=="Artifact"){found=true;break;}
                        if(found)total++;
                        continue;
                    }
                    if (!opponents.TryGetValue(cardOwner,out bool included))
                    {
                        var enemies=InvokeSynchronous(player,"getOpponents","()L"+players+";",JValue.R(cardOwner),Array.Empty<JValue>());
                        opponents[cardOwner]=included=InvokeSynchronous(players,"contains","(Ljava/lang/Object;)Z",enemies,
                            new[]{controller}).Int!=0;
                    }
                    if (included) total++;
                }
            }
            NativeGraveyardCounts++;
            result=JValue.I(total);
            return true;
        }
    }
}
