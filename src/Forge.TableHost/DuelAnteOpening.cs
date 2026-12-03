using Planeswalker.Core;
using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    const string RaiseStakeName="加注模组",ReduceStakeName="减注模组",QuozName="库兹模组";
    const string RaiseStakeRules="开局时，对手将其牌库顶牌加入赌注。";
    const string ReduceStakeRules="开局时，选择你的一张赌注，将它洗回你的牌库。";
    const string QuozRules="开局时，押注你的牌库顶牌。选择目标牌手并猜硬币正反。猜对则目标输掉游戏，猜错则你输掉游戏。";
    readonly string?[]? initialAnteNames;
    readonly bool raiseStakeModule,reduceStakeModule,quozModule;
    int initialPlayerStakeId=-1;
    Action? continueAnteOpening;

    void PlaceInitialAnte()
    {
        for(int seat=0;seat<g.Players.Count;seat++){
            foreach(var card in Zone(seat,"Library").Concat(Zone(seat,"Sideboard")))physicalAnteCards.Add(CardId(card));
            if(initialAnteNames?[seat] is not { } name)continue;
            int id=CardId(g.Card(name,seat,"Ante"));
            physicalAnteCards.Add(id);
            if(seat==0)initialPlayerStakeId=id;
        }
    }

    readonly HashSet<int> physicalAnteCards=new();
    int CardId(JValue card)=>C(card,"getId","()I").Int;
    bool IsPhysicalCard(JValue card)=>physicalAnteCards.Contains(CardId(card));

    void ProjectAnte(MatchView view)
    {
        var playerCards=Zone(0,"Ante").Where(IsPhysicalCard).ToArray();
        if(initialPlayerStakeId>=0)
            view.playerInitialAnteIndex=Array.FindIndex(playerCards,card=>C(card,"getId","()I").Int==initialPlayerStakeId);
        view.playerAnte=playerCards.Select(AnteCatalogueName).ToArray();
        view.guestAnte=Zone(1,"Ante").Where(IsPhysicalCard).Select(AnteCatalogueName).ToArray();
    }

    string AnteCatalogueName(JValue card)
    {
        string name=Name(card);
        int split=name.IndexOf(" // ",StringComparison.Ordinal);
        if(split<0||catalogue.ContainsCard(name))return name;
        string firstFace=name.Substring(0,split);
        return catalogue.ContainsCard(firstFace)?firstFace:name;
    }

    JValue OpeningAbility(JValue effect,string script,int seat=0)
    {
        var ability=S("forge/game/ability/AbilityFactory","getAbility","(Ljava/lang/String;"+BotCard+")"+SpellObject,g.S(script),effect);
        C(ability,"setActivatingPlayer","("+BotPlayer+")V",g.Players[seat]);
        return ability;
    }

    void ResolveOpeningAbility(JValue ability)=>S("forge/game/ability/AbilityUtils","resolve","("+SpellObject+")V",ability);

    JValue MoveOpeningStake(JValue card,int seat,string destination,JValue ability)=>
        C(g.Action,"moveTo","(Lforge/game/zone/Zone;"+BotCard+SpellObject+")"+BotCard,g.Zone(seat,destination),card,ability);

    bool StakeLibraryTop(int seat,JValue ability)
    {
        if(g.Count(seat,"Library")==0)return false;
        var top=C(g.Zone(seat,"Library"),"get","(I)"+BotCard,JValue.I(0));
        return C(MoveOpeningStake(top,seat,"Ante",ability),"isInZone","(Lforge/game/zone/ZoneType;)Z",
            g.Enum("forge/game/zone/ZoneType","Ante")).Int!=0;
    }

    void StartAnteOpening()
    {
        if(raiseStakeModule){
            var effect=CreateModuleEffect(RaiseStakeName,RaiseStakeRules);
            StakeLibraryTop(1,OpeningAbility(effect,"DB$ ChangeZone | Destination$ Ante"));
        }
        if(reduceStakeModule){
            var cards=Zone(0,"Ante");
            if(cards.Length==1){ReturnOpeningStake(cards[0]);}
            else if(cards.Length>1){
                var choice=new ChoiceView{id=revision,kind="cards",title=ReduceStakeName,min=1,max=1,
                    instructions="选择一张自己的赌注，洗回牌库。"};
                OfferAnteOpeningChoice(choice,cards.Length,selected=>{
                    ReturnOpeningStake(cards[selected]);
                    OfferQuozTarget();
                });
                SetChoiceOptions(choice,cards,Name);
                return;
            }
        }
        OfferQuozTarget();
    }

    void ReturnOpeningStake(JValue card)
    {
        var effect=CreateModuleEffect(ReduceStakeName,ReduceStakeRules);
        var ability=OpeningAbility(effect,"DB$ ChangeZone | Destination$ Library");
        MoveOpeningStake(card,0,"Library",ability);
        C(g.Players[0],"shuffle","("+SpellObject+")V",ability);
        lastNotice=ReduceStakeName+" · 已将 "+Name(card)+" 洗回牌库";
    }

    void OfferAnteOpeningChoice(ChoiceView choice,int optionCount,Action<int> resolve)
    {
        PublishPrompt(choice.title,(command,ids)=>{
            if(command!="choice"||ids.Length!=1||(uint)ids[0]>=optionCount)return false;
            int selected=ids[0];
            continueAnteOpening=()=>resolve(selected);
            return true;
        },false);
        choice.id=revision;
        View.choice=choice;
    }

    void OfferQuozTarget()
    {
        if(!quozModule){FinishOpening();return;}
        var effect=CreateModuleEffect(QuozName,QuozRules);
        bool staked=StakeLibraryTop(0,OpeningAbility(effect,"DB$ ChangeZone | Destination$ Ante"));
        OfferAnteOpeningChoice(new ChoiceView{kind="options",title=QuozName,min=1,max=1,
            instructions=(staked?"牌库顶牌已加入赌注。":"没有牌加入赌注。")+"选择猜中时输掉游戏的牌手。",
            options=new[]{new OptionView{id=0,label="自己"},new OptionView{id=1,label="对手"}}},2,target=>OfferQuozGuess(effect,target));
    }

    void OfferQuozGuess(JValue effect,int target)
    {
        OfferAnteOpeningChoice(new ChoiceView{kind="confirm",title=QuozName,min=1,max=1,
            instructions=target==0?"目标是你自己。请选择硬币正反。":"猜对则对手落败，猜错则你落败。",
            options=new[]{new OptionView{id=0,label="正面"},new OptionView{id=1,label="反面"}}},2,guess=>ResolveQuoz(effect,target,guess==0));
    }

    void ResolveQuoz(JValue effect,int target,bool heads)
    {
        var coin=OpeningAbility(effect,"DB$ FlipCoin | Flipper$ You | RememberWinner$ True");
        C(coin,"setAdditionalAbility","(Ljava/lang/String;"+SpellObject+")V",g.S("WinSubAbility"),
            OpeningAbility(effect,"DB$ LosesGame | Defined$ "+(target==0?"You":"Opponent")));
        C(coin,"setAdditionalAbility","(Ljava/lang/String;"+SpellObject+")V",g.S("LoseSubAbility"),
            OpeningAbility(effect,"DB$ LosesGame | Defined$ You"));
        const string chooseBinary="chooseBinary";
        var previous=g.Decision(chooseBinary)!;
        g.SetDecision(chooseBinary,(controller,args)=>ReferenceEquals(args[0].Reference,coin.Reference)
            ?JHostResult.Complete(JValue.I(heads?1:0)):previous(controller,args));
        try{ResolveOpeningAbility(coin);}
        finally{g.SetDecision(chooseBinary,previous);}
        bool correct=C(effect,"isRemembered","(Ljava/lang/Object;)Z",g.Players[0]).Int!=0;
        string rescue=lastNotice.StartsWith(LichModuleName,StringComparison.Ordinal)?" · 巫妖模组替代了败局":"";
        lastNotice=QuozName+" · 掷出"+(correct==heads?"正面":"反面")+"，你猜"+(correct?"对了":"错了")+rescue;
        if(B(g.Game,"isGameOver")){
            opening=false;
            Refresh();
        }else FinishOpening();
    }
}
