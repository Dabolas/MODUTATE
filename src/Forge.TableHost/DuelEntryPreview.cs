using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    JObject? currentRaidEntry;
    JValue raidEntryCard;
    bool raidEntryPreviewSafe;
    int raidEntryLayersShared;
    int raidEntryProvenMoves;
    string? raidEntryProofFailure;
    int raidEntryReplacementFreeMoves;
    string? raidEntryReplacementBlocker;
    int raidHistoryReplacementFreeMoves;
    string raidEntryKnownLayers=>string.Join(",",seenRaidMoveLayers.Select(value=>g.Rt.InspectEnumName(JValue.R(value))));

    bool CanSkipRaidHistoricalMove(JValue parameters)
    {
        var destination=g.Rt.InspectEnumName(RaidEntryParameter(parameters,"Destination"));
        var history=RaidEntryParameter(parameters,"LastStateBattlefield");
        if(archenemyRoster==null||checkingActions||destination is null or "Battlefield"||history.Reference==null||
           RaidEntryParameter(parameters,"ReplacementEffect").Reference!=null||
           C(parameters,"containsKey","(Ljava/lang/Object;)Z",g.Enum("forge/game/ability/AbilityKey","CounterMap")).Int!=0)return false;
        var affected=RaidEntryParameter(parameters,"Affected");
        if(affected.Reference?.ClassName!="forge/game/card/Card")return false;
        int enteringId=C(affected,"getId","()I").Int;
        bool commander=B(affected,"isCommander");
        var cards=C(g.Game,"getCardsInGame","()Lforge/game/card/CardCollectionView;");
        if(!Items(cards).All(card=>Misses(card,false))||!Items(history).All(card=>Misses(card,true)))return false;
        raidHistoryReplacementFreeMoves++;
        RecordUnreplacedCascadeReturn(parameters,affected,destination);
        return true;

        bool Misses(JValue card,bool historical){
            if(g.Rt.IsPlainCardWithoutReplacements(card))return true;
            foreach(var effect in Items(C(card,"getReplacementEffects",RaidPreviewCollection))){
                if(g.Rt.InspectEnumName(C(effect,"getMode","()Lforge/game/replacement/ReplacementType;"))!="Moved")continue;
                var zone=historical?C(card,"getLastKnownZone","()Lforge/game/zone/Zone;"):
                    C(g.Game,"getZoneOf","("+BotCard+")Lforge/game/zone/Zone;",card);
                if(C(effect,"zonesCheck","(Lforge/game/zone/Zone;)Z",zone).Int!=0&&
                   !RaidMoveEffectMisses(effect,parameters,enteringId,excludeCommander:!commander))return false;
            }
            return true;
        }
    }

    bool CanSkipRaidEntryReplacements(JValue parameters)
    {
        if(archenemyRoster==null||checkingActions||
           g.Rt.InspectEnumName(RaidEntryParameter(parameters,"Destination"))!="Battlefield")return false;
        currentRaidEntry=parameters.Reference;
        raidEntryPreviewSafe=TryProveRaidEntry(parameters,out raidEntryCard);
        if(!raidEntryPreviewSafe)return false;
        var affected=raidEntryCard;
        if(!B(C(affected,"getStoredKeywords","()Ljava/util/Map;"),"isEmpty"))return false;
        var cast=C(affected,"getCastSA","()"+SpellObject);
        if(cast.Reference!=null&&C(cast,"getKeyword","()Lforge/game/keyword/KeywordInterface;").Reference!=null)return false;
        int enteringId=C(affected,"getId","()I").Int;
        foreach(var source in raidCascadeWorld)
            if(!ContainsNoApplicableReplacement(JValue.R(source),false))return false;
        var lastBattlefield=RaidEntryParameter(parameters,"LastStateBattlefield");
        if(lastBattlefield.Reference!=null)
            foreach(var card in Items(lastBattlefield))
                if(!ContainsNoApplicableReplacement(card,true))return false;
        raidEntryReplacementFreeMoves++;
        return true;

        bool ContainsNoApplicableReplacement(JValue card,bool fromLastBattlefield)
        {
            if(g.Rt.IsPlainCardWithoutReplacements(card))return true;
            foreach(var effect in Items(C(card,"getReplacementEffects",RaidPreviewCollection))){
                var mode=g.Rt.InspectEnumName(C(effect,"getMode","()Lforge/game/replacement/ReplacementType;"));
                if(mode is not ("Moved" or "AddCounter"))continue;
                if(C(card,"getId","()I").Int==enteringId)return false;
                var zone=fromLastBattlefield?C(card,"getLastKnownZone","()Lforge/game/zone/Zone;"):
                    C(g.Game,"getZoneOf","("+BotCard+")Lforge/game/zone/Zone;",card);
                if(C(effect,"zonesCheck","(Lforge/game/zone/Zone;)Z",zone).Int==0)continue;
                if(RaidMoveEffectMisses(effect,parameters,enteringId))continue;
                raidEntryReplacementBlocker??=Name(card)+": "+string.Join(",",g.Rt.MapItems(C(effect,"getMapParams","()Ljava/util/Map;"))
                    .Select(row=>g.Rt.StringValue(row.Key)+"="+g.Rt.StringValue(row.Value)));
                return false;
            }
            return true;
        }
    }

    JValue RaidEntryParameter(JValue map,string key)=>C(map,"get","(Ljava/lang/Object;)Ljava/lang/Object;",g.Enum("forge/game/ability/AbilityKey",key));

    bool TryProveRaidEntry(JValue parameters,out JValue affected)
    {
        affected=default;
        var batch=RaidEntryParameter(parameters,"InternalTriggerTable");
        if(RaidEntryParameter(parameters,"ReplacementEffect").Reference!=null||
           batch.Reference!=null&&C(batch,"containsColumn","(Ljava/lang/Object;)Z",g.Enum(RaidPreviewZone,"Battlefield")).Int!=0||
           RaidEntryParameter(parameters,"CounterMap").Reference is {} counters&&!B(JValue.R(counters),"isEmpty")){
            raidEntryProofFailure??="ETB replacements, batch or counters";
            return false;
        }
        affected=RaidEntryParameter(parameters,"Affected");
        if(affected.Reference?.ClassName!="forge/game/card/Card"||B(affected,"isLKI")||B(affected,"isFaceDown")||
           B(affected,"hasAlternateState")||B(affected,"hasMergedCard")||
           Items(C(affected,"getReplacementEffects",RaidPreviewCollection)).Any(effect=>
               g.Rt.InspectEnumName(C(effect,"getMode","()Lforge/game/replacement/ReplacementType;")) is null or "Moved")||
           !OnlyPassiveStoredKeywords(affected)||
           !B(C(affected,"getStoredReplacements","()Lcom/google/common/collect/Table;"),"isEmpty")){
            raidEntryProofFailure??="entry card has preliminary traits: "+(affected.Reference==null?"":Name(affected));
            return false;
        }
        var previousFailure=raidCascadeProofFailure;
        raidCascadeProofFailure=null;
        bool safe=ProveCascadeOnlyStack(entryPreview:true,incoming:affected);
        if(!safe)raidEntryProofFailure??=raidCascadeProofFailure;
        raidCascadeProofFailure=previousFailure;
        return safe;
    }

    bool OnlyPassiveStoredKeywords(JValue card)
    {
        var stored=C(card,"getStoredKeywords","()Ljava/util/Map;");
        foreach(var pair in g.Rt.MapItems(stored)){
            var keyword=pair.Value;
            if(g.Rt.StringValue(C(keyword,"getOriginal","()Ljava/lang/String;")) is not
               ("Cascade" or "Menace" or "Trample" or "Lifelink")||
               Items(C(keyword,"getReplacements","()Ljava/util/Collection;")).Length!=0||
               Items(C(keyword,"getStaticAbilities","()Ljava/util/Collection;")).Length!=0)return false;
        }
        return true;
    }

    bool CanShareRaidEntryPreview(JMethod run,JValue[] args)
    {
        var rt=g.Rt;
        if(archenemyRoster==null||checkingActions||run.Id!=9030||
           rt.InspectEnumName(args[0])!="Moved"||args[1].Reference is not { } map||
           args[2].Reference is not { } layer||!rt.TryGetCallerLocal(run,116,2,out var currentParameters)||
           !ReferenceEquals(currentParameters.Reference,map))return false;

        var layerName=rt.InspectEnumName(args[2]);
        if(!ReferenceEquals(currentRaidEntry,map)){
            currentRaidEntry=map;
            raidEntryCard=default;
            raidEntryPreviewSafe=false;
            if(rt.InspectEnumName(RaidEntryParameter(args[1],"Destination"))!="Battlefield")return false;
            raidEntryPreviewSafe=TryProveRaidEntry(args[1],out var affected);
            if(raidEntryPreviewSafe)raidEntryCard=affected;
        }
        if(layerName=="CantHappen"&&raidEntryPreviewSafe)raidEntryProvenMoves++;
        // A blank layer contributes no rules. The last layer still builds
        // NewCard and handles ordinary ETB, counters, and replacement choices.
        if(!raidEntryPreviewSafe||layerName is not ("CantHappen" or "Control" or "Copy" or "Transform")||
           seenRaidMoveLayers.Contains(layer)&&!OnlyUnrelatedSelfReplacements(layer,args[1],raidEntryCard)){
            currentRaidEntry=null;
            return false;
        }
        raidEntryLayersShared++;
        return true;
    }

    bool OnlyUnrelatedSelfReplacements(JObject layer,JValue parameters,JValue entering)
    {
        const string layerType="Lforge/game/replacement/ReplacementLayer;";
        const string modeType="Lforge/game/replacement/ReplacementType;";
        int enteringId=C(entering,"getId","()I").Int;
        for(int i=raidMoveEffects.Count-1;i>=0;i--){
            if(!raidMoveEffects[i].TryGetTarget(out var tracked)){raidMoveEffects.RemoveAt(i);continue;}
            var effect=JValue.R(tracked);
            if(!ReferenceEquals(C(effect,"getLayer","()"+layerType).Reference,layer)||
               g.Rt.InspectEnumName(C(effect,"getMode","()"+modeType)) is not ("Moved" or "AddCounter"))continue;
            var host=C(effect,"getHostCard","()"+BotCard);
            if(host.Reference?.ClassName!="forge/game/card/Card"||!RaidMoveEffectMisses(effect,parameters,enteringId))return false;
        }
        return true;
    }

    bool RaidMoveEffectMisses(JValue effect,JValue eventParameters,int enteringId,bool excludeCommander=false)
    {
        if(effect.Reference?.ClassName!="forge/game/replacement/ReplaceMoved")return false;
        // Requirements run before the event filters. Only admit script fields
        // that cannot add requirements or change during the projected move.
        var parameters=g.Rt.MapItems(C(effect,"getMapParams","()Ljava/util/Map;"));
        bool self=false, differentZone=false, phyrexianCheck=false, commanderOnly=false;
        foreach(var parameter in parameters){
            string key=g.Rt.StringValue(parameter.Key);
            string value=g.Rt.StringValue(parameter.Value);
            switch(key){
                case "ValidCard": self=value=="Card.Self";commanderOnly=value=="Card.IsCommander+YouOwn";break;
                case "Destination": case "Origin":
                    var eventZone=RaidEntryParameter(eventParameters,key);
                    var zones=S(RaidPreviewZone,"listValueOf","(Ljava/lang/String;)Ljava/util/List;",parameter.Value);
                    differentZone|=C(zones,"contains","(Ljava/lang/Object;)Z",eventZone).Int==0;
                    break;
                case "Event": case "Layer": case "ActiveZones": case "ReplaceWith": case "ReplacementResult": case "Description":
                case "Secondary": case "Optional": case "OptionalDecider": case "CommanderMoveReplacement": case "BattleProtector":
                case "ValidLKI": case "ValidCause": case "ValidStackSa":
                case "ExcludeDestination": case "Fizzle": case "Cycling": case "Discard": case "EffectOnly":
                case "FoundSearchingLibrary": break;
                case "CheckSVar" when value=="PhySpent": phyrexianCheck=true;break;
                case "SVarCompare" when value=="LT0": break;
                default: return false;
            }
        }
        if(phyrexianCheck&&(C(effect,"isKeyword","(Lforge/game/keyword/Keyword;)Z",
                g.Enum("forge/game/keyword/Keyword","COMPLEATED")).Int==0||
            g.Rt.StringValue(C(effect,"getSVar","(Ljava/lang/String;)Ljava/lang/String;",g.S("PhySpent")))!=
                "Count$EachPhyrexianPaidWithLife/Negative"))return false;
        if(differentZone||commanderOnly&&excludeCommander)return true;
        if(!self)return false;
        var host=C(effect,"getHostCard","()"+BotCard);
        return host.Reference?.ClassName=="forge/game/card/Card"&&C(host,"getId","()I").Int!=enteringId;
    }
}
