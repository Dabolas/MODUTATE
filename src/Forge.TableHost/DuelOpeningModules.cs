using Planeswalker.Core;
using Planeswalker.ForgeAot;
using Planeswalker.TableHost;

public sealed partial class HeadlessMatch
{
    static readonly string[] PowerNine={"Ancestral Recall","Black Lotus","Mox Emerald","Mox Jet","Mox Pearl",
        "Mox Ruby","Mox Sapphire","Time Walk","Timetwister"};
    readonly bool alphaModule,blackDiamondModule,directorModule;

    static CommandModuleView[] DescribeModules(Planeswalker.TableHost.DuelDeck deck,bool opponent=false)
    {
        var modules=new List<CommandModuleView>(11);
        void Add(bool equipped,string name,string art,string rules,bool enabled=true,string brief="")
        {
            if(equipped)modules.Add(new CommandModuleView{name=name,artKey="Modules/"+art,rules=rules,enabled=enabled,brief=brief});
        }
        void AddUrza(UrzaChips chip,string name,string art,string rules){
            int count=UrzaSet.Count(deck.UrzaModules);
            Add((deck.UrzaModules&chip)!=0,name,art,UrzaSet.Description(rules,count),brief:UrzaSet.Label(count)+"\n"+rules);
        }
        AddUrza(UrzaChips.Head,UrzaSet.HeadName,"urza-head-module",UrzaSet.HeadRules);
        AddUrza(UrzaChips.Body,UrzaSet.BodyName,"urza-body-module",UrzaSet.BodyRules);
        AddUrza(UrzaChips.Device,UrzaSet.DeviceName,"urza-device-module",UrzaSet.DeviceRules);
        int elminsterCount=ElminsterSet.Count(deck.ElminsterModules);
        void AddElminster(ElminsterChips chip,string name,string art,string rules)=>
            Add((deck.ElminsterModules&chip)!=0,name,art,ElminsterSet.Description(rules,elminsterCount),
                brief:ElminsterSet.Label(elminsterCount)+"\n"+rules);
        AddElminster(ElminsterChips.Crown,ElminsterSet.CrownName,"elminster-crown-module",ElminsterSet.CrownRules);
        AddElminster(ElminsterChips.Ring,ElminsterSet.RingName,"elminster-ring-module",ElminsterSet.RingRules);
        AddElminster(ElminsterChips.Robe,ElminsterSet.RobeName,"elminster-robe-module",ElminsterSet.RobeRules);
        AddElminster(ElminsterChips.Staff,ElminsterSet.StaffName,"elminster-staff-module",ElminsterSet.StaffRules);
        AddElminster(ElminsterChips.Sword,ElminsterSet.SwordName,"elminster-sword-module",ElminsterSet.SwordRules);
        if(!opponent){
            Add(deck.TimeLockModule,"锁时模组","TimeLock",TimeLockRules);
            Add(deck.CascadeModule,"血辫模组","Cascade",CascadeModuleRules);
            Add(deck.ContractModule,"下界之契约模组","contract-module","仅在赌注局有效。你可以弃掉手牌，押注牌库顶牌，再抓七张牌。",deck.AnteGame);
            Add(deck.AlphaModule,"阿尔法模组","alpha-module","开局将 Power Nine 洗入你的牌库。这九张牌只在本局有效。");
            Add(deck.BlackDiamondModule,BlackDiamondName,"black-diamond-module","仅在赌注局有效。你可以押注三张手牌，加三点同色法术力。该法术力跨步骤和阶段保留。",deck.AnteGame);
            Add(deck.DirectorModule,"导演模组","director-module","第一回合后你额外进行一个回合，该回合由 AI 替你行动。");
            Add(deck.LichModule,LichModuleName,"lich-module",LichModuleRules,deck.AnteGame,
                "赌注局每局一次。落败前回收牌张，抓七，生命回到20，再押半副牌库。");
            Add(deck.AnteGame&&deck.RaiseStakeModule,RaiseStakeName,"raise-stake-module",RaiseStakeRules);
            Add(deck.AnteGame&&deck.ReduceStakeModule,ReduceStakeName,"reduce-stake-module",ReduceStakeRules);
            Add(deck.AnteGame&&deck.QuozModule,QuozName,"quoz-module",QuozRules,brief:"押牌库顶牌，猜硬币。猜中目标落败，猜错你落败。");
            Add(deck.AnteGame&&deck.ArenaModule,ArenaModuleName,"arena-module",ArenaModuleRules);
        }
        Add(deck.FearModule,FearName,"fear-module",FearRules);
        Add(deck.MindLordModule,MindLordName,"mind-lord-module",MindLordRules);
        Add(deck.EchoModule,EchoModuleName,"echo-module",EchoModuleRules);
        Add(deck.EnergyModule,EnergyModuleName,"energy-module",EnergyModuleRules);
        Add(deck.RecruitModule,RecruitModuleName,"recruit-module",RecruitModuleRules);
        return modules.Count==0?Array.Empty<CommandModuleView>():modules.ToArray();
    }

    void ShuffleInPowerNine()
    {
        foreach(string name in PowerNine)g.Card(name,0,"Library");
        C(g.Players[0],"shuffle","(Lforge/game/spellability/SpellAbility;)V",default(JValue));
    }

    const string BlackDiamondName="黑钻模组";
    enum BlackDiamondStep { None, Cards, Color }
    BlackDiamondStep blackDiamondStep;
    JValue[] diamondStakes=Array.Empty<JValue>();
    int diamondColor;

    void ContinueOpeningAfterContract()
    {
        if(blackDiamondModule){
            var hand=Zone(0,"Hand").Where(IsPhysicalCard).ToArray();
            if(hand.Length>=3){
                blackDiamondStep=BlackDiamondStep.Cards;
                PublishPrompt(BlackDiamondName,(command,ids)=>{
                    if(command!="choice")return false;
                    if(ids.Length==0)return true;
                    if(ids.Length!=3||ids.Distinct().Count()!=3||ids.Any(i=>(uint)i>=hand.Length))return false;
                    diamondStakes=ids.Select(i=>hand[i]).ToArray();
                    return true;
                },false);
                var choice=new ChoiceView{id=revision,kind="cards",title=BlackDiamondName,min=3,max=3,optional=true,
                    instructions="押注手牌里的三张牌，换取三点同色法术力。"};
                SetChoiceOptions(choice,hand,Name);
                View.choice=choice;
                return;
            }
        }
        StartAnteOpening();
    }

    void AdvanceBlackDiamond()
    {
        if(blackDiamondStep==BlackDiamondStep.Cards&&diamondStakes.Length>0){
            string[] labels={"白色 {W}","蓝色 {U}","黑色 {B}","红色 {R}","绿色 {G}"};
            blackDiamondStep=BlackDiamondStep.Color;
            PublishPrompt(BlackDiamondName,(command,ids)=>{
                if(command!="choice"||ids.Length!=1||(uint)ids[0]>=labels.Length)return false;
                diamondColor=ids[0];
                return true;
            },false);
            View.choice=new ChoiceView{id=revision,kind="options",title=BlackDiamondName,min=1,max=1,
                instructions="选择三点法术力的颜色。这份法术力会跨步骤和阶段保留。",
                options=labels.Select((label,id)=>new OptionView{id=id,label=label}).ToArray()};
            return;
        }
        if(blackDiamondStep==BlackDiamondStep.Color){
            var effect=CreateModuleEffect(BlackDiamondName,"押注三张手牌，加三点跨阶段保留的同色法术力。");
            char color="WUBRG"[diamondColor];
            var ability=S("forge/game/ability/AbilityFactory","getAbility",
                "(Ljava/lang/String;Lforge/game/card/Card;)Lforge/game/spellability/SpellAbility;",
                g.S("DB$ Mana | Produced$ "+color+" | Amount$ 3 | PersistentMana$ True"),effect);
            C(ability,"setActivatingPlayer","(Lforge/game/player/Player;)V",g.Players[0]);
            foreach(var card in diamondStakes)
                C(g.Action,"moveTo","(Lforge/game/zone/Zone;Lforge/game/card/Card;Lforge/game/spellability/SpellAbility;)Lforge/game/card/Card;",
                    g.Zone(0,"Ante"),card,ability);
            S("forge/game/ability/AbilityUtils","resolve","(Lforge/game/spellability/SpellAbility;)V",ability);
        }
        blackDiamondStep=BlackDiamondStep.None;
        diamondStakes=Array.Empty<JValue>();
        StartAnteOpening();
    }

    JValue directorMarker;
    bool directorTurnActive;
    int completedDirectorTurn;

    void InstallDirectorTurn()
    {
        const string owner="forge/game/Game";
        const string method="onCleanupPhase";
        var cleanup=g.Rt.Program.Classes[owner].Methods[method+"()V"];
        g.Rt.Bind(owner,method,"()V",(_,receiver,args)=>{
            if(directorMarker.Reference==null&&C(g.Phase,"getTurn","()I").Int==1)ScheduleDirectorTurn();
            return JHostResult.Schedule(new JFrame(cleanup,receiver,args));
        });
        const string handler="forge/game/trigger/TriggerHandler";
        const string register="registerThisTurnDelayedTrigger",triggerArg="(Lforge/game/trigger/Trigger;)V";
        var registerTrigger=g.Rt.Program.Classes[handler].Methods[register+triggerArg];
        g.Rt.Bind(handler,register,triggerArg,(_,receiver,args)=>{
            if(directorMarker.Reference!=null&&ReferenceEquals(args[0].Reference,directorMarker.Reference))
                directorTurnActive=true;
            return JHostResult.Schedule(new JFrame(registerTrigger,receiver,args));
        });
        const string clear="clearThisTurnDelayedTrigger";
        var clearTriggers=g.Rt.Program.Classes[handler].Methods[clear+"()V"];
        g.Rt.Bind(handler,clear,"()V",(_,receiver,args)=>{
            if(directorTurnActive){
                completedDirectorTurn=C(g.Phase,"getTurn","()I").Int;
                directorTurnActive=false;
            }
            return JHostResult.Schedule(new JFrame(clearTriggers,receiver,args));
        });
    }

    void ScheduleDirectorTurn()
    {
        const string handlerClass="forge/game/trigger/TriggerHandler";
        var effect=CreateModuleEffect("导演模组","本回合由 AI 替你行动。");
        // This marker is registered only when this exact extra turn starts. Its phase condition
        // cannot match during the controller's own extra turn, so it adds nothing to the stack.
        directorMarker=S(handlerClass,"parseTrigger","(Ljava/lang/String;Lforge/game/card/Card;Z)Lforge/game/trigger/Trigger;",
            g.S("Mode$ Phase | Phase$ Upkeep | ValidPlayer$ Player.Opponent"),effect,JValue.I(0));
        var extra=C(g.Phase,"addExtraTurn","(Lforge/game/player/Player;)Lforge/game/phase/ExtraTurn;",g.Players[0]);
        C(extra,"addTrigger","(Lforge/game/trigger/Trigger;)V",directorMarker);
    }

    bool DirectorControls()=>directorTurnActive;

    bool HumanSeat(int seat)=>training==null&&seat==0&&!DirectorControls();
    bool HumanDecision(JValue controller)=>HumanSeat(ControllerSeat(controller));
}
