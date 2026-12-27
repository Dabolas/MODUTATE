using Planeswalker.Core;
using Planeswalker.ForgeAot;
using Planeswalker.ForgeAot.Generated;
using Planeswalker.ForgeConsole;
using System.Text;
using System.Diagnostics;
using Planeswalker.TableHost;

// The live host shares the legal-action, payment and BOT controller with full-match replays.
// The outer phase/mulligan frame is owned by the player loop and survives UI redraws.
public sealed partial class HeadlessMatch
{
    readonly L3Game g;
    readonly CardDatabase catalogue;
    readonly BotDecisions tape;
    readonly LivePolicy input=new();
    sealed class LivePolicy { public int Version=>4; }
    int priorityDecisions, revision;
    readonly List<string> castingCheckpoints=new();
    bool recordingCast, running, opening=true;
    Action<string>? log;
    void Snapshot(string reason) => log?.Invoke(reason);
    public MatchView View {get;private set;}=new();
    public bool Waiting=>reply!=null;
    public bool Finished=>View.gameOver;
    public bool PromptSnapshotsOnly {get;set;}
    public long Seed {get;}
    Func<string,int[],bool>? reply;
    JValue answer;
    List<JValue> actions=new();
    int[] actionCardIds=Array.Empty<int>();
    int[] preparedActionSourceIds=Array.Empty<int>();
    int landActionCardId=-1;
    int automaticStackPasses;
    bool continueStackWithoutActionQuote;
    IEnumerator<int>? preparing;
    readonly int openingDeckSize;
    readonly string?[] companions;
    readonly string[]? archenemyRoster;
    readonly bool timeLockModule;
    readonly bool cascadeModule;
    readonly CommandModuleView[][] equippedModules;
    readonly bool[] echoModules;
    readonly (bool Energy,bool Recruit)[] energyRecruitModules;
    readonly (bool Fear,bool MindLord)[] horrorModules;
    const string TimeLockRules="所有牌手只可以于其能施放法术的时机下施放咒语。";
    readonly string[][] draftCompanionOrder;
    int openingCardsLoaded;
    public Action<int>? OnOpeningProgress {get;set;}
    long lastProjection;
    static readonly string[] zones={"Battlefield","Graveyard","Exile","Command"};
    static readonly string[] humanZones={"Battlefield","Graveyard","Exile","Command","Hand"};
    readonly Dictionary<int,int> projectedStackIds=new();

    public HeadlessMatch(CardDatabase db,byte[] types,byte[] messages,string[] human,string[] bot,long seed,Action<string>? log=null)
        : this(db,types,messages,new DuelDeck(human),new DuelDeck(bot),seed,log){}

    public HeadlessMatch(CardDatabase db,byte[] types,byte[] messages,DuelDeck human,DuelDeck bot,long seed,Action<string>? log=null,
        TableBotStyle botStyle=TableBotStyle.Replay)
        : this(db,types,ReadDuelLocalization(messages),human,bot,seed,log,botStyle,false){}

    static ConsoleLocalization ReadDuelLocalization(byte[] messages)=>
        new(Encoding.UTF8.GetString(messages).Split('\n').Select(s=>s.TrimEnd('\r')));

    private HeadlessMatch(CardDatabase db,byte[] types,ConsoleLocalization localization,DuelDeck human,DuelDeck bot,long seed,Action<string>? log,
        TableBotStyle botStyle,bool fixedLayout,DuelDeck[]? allies=null,string[]? allyNames=null,
        TrainingController? training=null)
    {
        catalogue=db;this.log=log;this.botStyle=botStyle;Seed=seed;tape=new BotDecisions(seed);
        var decks=new[]{human,bot}.Concat(allies??Array.Empty<DuelDeck>()).ToArray();
        archenemyRoster=allyNames==null?null:new[]{"你","伊尔神斯因"}.Concat(allyNames).ToArray();
        raidAllyPolicies=decks.Select((deck,seat)=>seat>=2&&archenemyRoster!=null?AllyPolicy(deck):RaidAllyPolicy.General).ToArray();
        ilsensineBoss=archenemyRoster!=null&&bot.Commanders.Contains(CardDatabase.IlsensineName);
        priorityManaSources=new List<ManaOption[]>?[decks.Length];
        g=new L3Game("",TableProgram.Open(),db,true,null,localization,types,live:true);
        g.Rt.SynchronousInstructionLimit=100000000;
        // Visual presentation owns pacing. The translated delay has no rule-side effect.
        g.Rt.Delay=_=>JHostResult.Complete();
        directorModule=human.DirectorModule;
        if(archenemyRoster!=null){
            BindRaidViewUpdates();
            BindRaidCommanderProperties();
            BindRaidReplacementScan();
            BindRaidGraveyardCount();
            BindRaidStackCastPreview();
            BindRaidTurnOrder();
            BindRaidQuoteInvalidation();
            BindRaidSharedLife();
            BindRaidManaLookups();
            BindRaidTriggerZones();
            if(Volatile.Read(ref raidInputPrepared)==0)
                idleInputPreparation=PrepareRaidInput(db,types,localization).GetEnumerator();
        }
        this.training=training;
        InstallDecisions();
        if(training!=null)InstallTrainingDecisions();
        else {
            InstallPlayer();
            InstallTableChoices();
            InstallBotPolicy();
        }
        if(raidAllyPolicies.Contains(RaidAllyPolicy.Gale))InstallGaleReplayDecision();
        companions=decks.Select(deck=>deck.Companion).ToArray();
        timeLockModule=human.TimeLockModule;
        cascadeModule=human.CascadeModule;
        anteGame=human.AnteGame;
        contractModule=human.ContractModule&&anteGame;
        alphaModule=human.AlphaModule;
        blackDiamondModule=human.BlackDiamondModule&&anteGame;
        lichModule=human.LichModule&&anteGame;
        if(anteGame){
            arenaModule=human.ArenaModule;
            initialAnteNames=new[]{human.InitialAnte,bot.InitialAnte};
            raiseStakeModule=human.RaiseStakeModule;
            reduceStakeModule=human.ReduceStakeModule;
            quozModule=human.QuozModule;
        }
        equippedModules=decks.Select((deck,index)=>DescribeModules(deck,opponent:index!=0)).ToArray();
        echoModules=decks.Select(deck=>deck.EchoModule).ToArray();
        horrorModules=decks.Select(deck=>(deck.FearModule,deck.MindLordModule)).ToArray();
        energyRecruitModules=decks.Select(deck=>(deck.EnergyModule,deck.RecruitModule)).ToArray();
        urzaChips=decks.Select(deck=>deck.UrzaModules).ToArray();
        elminsterChips=decks.Select(deck=>deck.ElminsterModules).ToArray();
        if(urzaChips.Any(chips=>(chips&UrzaChips.Body)!=0))BindUrzaTurnCount();
        draftCompanionOrder=decks.Select(deck=>deck.IsDraft?deck.Sideboard:Array.Empty<string>()).ToArray();
        if(training==null){
            InstallCompanionChoice();
            InstallCasting();
            InstallExileAnnouncement();
        }
        if(ilsensineBoss)InstallIlsensineDecisions();
        var outside=decks.Select(deck=>deck.OutsideCards()).ToArray();
        var commanders=decks.Any(deck=>deck.Commanders.Length!=0)?decks.Select(deck=>deck.Commanders).ToArray():null;
        if(commanders!=null){
            // The stock two-seat mulligan service ordinarily charges for the first London mulligan.
            const string mulligan="forge/game/mulligan/AbstractMulligan";
            g.Rt.Bind(mulligan,"beforeFirstMulligan","()V",(runtime,instance,_)=>{
                runtime.PutField(instance,mulligan,"firstMulliganFree","Z",JValue.I(1));
                return JHostResult.Complete();
            });
        }
        openingDeckSize=decks.Sum(deck=>deck.Main.Length)+outside.Sum(cards=>cards.Length)+
            (commanders?.Sum(cards=>cards.Length)??0);
        preparing=g.InitializeSteps(0,seed,decks.Select(deck=>deck.Main).ToArray(),false,
            sideboards:outside,draft:human.IsDraft||bot.IsDraft,commanders:commanders,fixedLayout:fixedLayout,archenemyNames:archenemyRoster).GetEnumerator();
        View.status="starting";
    }
    void StartOpeningHand()
    {
        if(archenemyRoster!=null)InstallArchenemySchemes();
        if(anteGame){
            var rules=C(g.Game,"getRules","()Lforge/game/GameRules;");
            C(rules,"setPlayForAnte","(Z)V",JValue.I(1));
            PlaceInitialAnte();
        }
        if(timeLockModule)InstallTimeLockModule();
        if(cascadeModule)InstallCascadeModule();
        if(alphaModule)ShuffleInPowerNine();
        if(lichModule)InstallLichModule();
        if(arenaModule)InstallArenaModule();
        for(int seat=0;seat<echoModules.Length;seat++)if(echoModules[seat])InstallEchoModule(seat);
        for(int seat=0;seat<horrorModules.Length;seat++) {
            if(horrorModules[seat].Fear)InstallFearModule(seat);
            if(horrorModules[seat].MindLord)InstallMindLordModule(seat);
        }
        for(int seat=0;seat<energyRecruitModules.Length;seat++){
            var modules=energyRecruitModules[seat];
            if(modules.Energy)InstallEnergyModule(seat);
            if(modules.Recruit)InstallRecruitModule(seat);
        }
        for(int seat=0;seat<urzaChips.Length;seat++)if(urzaChips[seat]!=UrzaChips.None)InstallUrzaEffects(seat,urzaChips[seat]);
        for(int seat=0;seat<elminsterChips.Length;seat++)
            if(elminsterChips[seat]!=ElminsterChips.None)InstallElminsterEffects(seat,elminsterChips[seat]);
        for(int seat=0;seat<companions.Length;seat++)
            if(companions[seat] is { } companion&&!Zone(seat,"Command").Any(card=>Name(card)==companion))
                throw new ArgumentException((seat==0?"你的":"对手的")+"起始牌组不满足行侣「"+companion+"」的登记条件。");
        var first=g.Players[training?.First??(archenemyRoster==null?0:1)];
        C(g.Action,"runPreOpeningHandActions","(Lforge/game/player/Player;)V",first);
        C(g.Game,"setAge","(Lforge/game/GameStage;)V",g.Enum("forge/game/GameStage","Mulligan"));
        foreach(var player in g.Players) C(player,"drawCards","(I)Lforge/game/card/CardCollectionView;",C(player,"getStartingHandSize","()I"));
        var service=g.New("forge/game/mulligan/MulliganService","(Lforge/game/player/Player;)V",first);
        Begin(service,"forge/game/mulligan/MulliganService","perform()V");
        if(training==null)Refresh();
    }
    void InstallTimeLockModule()
    {
        var effect=CreateModuleEffect("锁时模组",TimeLockRules);
        C(effect,"addStaticAbility","(Ljava/lang/String;)Lforge/game/staticability/StaticAbility;",
            g.S("Mode$ CantBeCast | EffectZone$ Command | ValidCard$ Card | OnlySorcerySpeed$ True | Description$ "+TimeLockRules));
        C(g.Zone(0,"Command"),"add","(Lforge/game/card/Card;)V",effect);
    }

    JValue CreateModuleEffect(string name,string rules,int seat=0)
    {
        var id=C(g.Game,"nextCardId","()I");
        var effect=g.New("forge/game/card/Card","(ILforge/game/Game;)V",id,g.Game);
        C(effect,"setGameTimestamp","(J)V",C(g.Game,"getNextTimestamp","()J"));
        C(effect,"setName","(Ljava/lang/String;)V",g.S(name));
        C(effect,"setOwner","(Lforge/game/player/Player;)V",g.Players[seat]);
        C(effect,"setGamePieceType","(Lforge/card/GamePieceType;)V",g.Enum("forge/card/GamePieceType","EFFECT"));
        C(effect,"setRenderForUI","(Z)V",JValue.I(0));
        C(effect,"setOracleText","(Ljava/lang/String;)V",g.S(rules));
        return effect;
    }
    void InstallCompanionChoice()
    {
        var otherChoices=g.Decision("chooseSingleEntityForEffect")!;
        g.SetDecision("chooseSingleEntityForEffect",(controller,args)=>{
            var ability=args[2];
            if(ability.Reference==null||g.Rt.InspectEnumName(C(ability,"getApi","()Lforge/game/ability/ApiType;"))!="CompanionChoose")
                return otherChoices(controller,args);
            int seat=ControllerSeat(controller);
            if(companions[seat] is { } declared)
                return JHostResult.Complete(Items(args[0]).FirstOrDefault(card=>Name(card)==declared));

            var eligible=Items(args[0]);
            foreach(string candidate in draftCompanionOrder[seat]){
                var chosen=eligible.FirstOrDefault(card=>Name(card)==candidate);
                if(chosen.Reference==null)continue;
                companions[seat]=candidate;
                return JHostResult.Complete(chosen);
            }
            return JHostResult.Complete();
        });
    }
    void Begin(JValue receiver,string owner,string key)
    {
        g.Rt.Start(g.Rt.Program.Classes[owner].Methods[key],receiver);
        running=true;
    }
    public void Tick()
    {
        if(Waiting||Finished)return;
        if(pendingContract){
            pendingContract=false;
            if(acceptedContract)ApplyOpeningContract();
            ContinueOpeningAfterContract();
            return;
        }
        if(blackDiamondStep!=BlackDiamondStep.None){
            AdvanceBlackDiamond();
            return;
        }
        if(continueAnteOpening!=null){
            var next=continueAnteOpening;
            continueAnteOpening=null;
            next();
            return;
        }
        if(preparing!=null){
            long deadline=Stopwatch.GetTimestamp()+Stopwatch.Frequency/250;
            do{
                if(!preparing.MoveNext()){
                    preparing.Dispose();preparing=null;
                    OnOpeningProgress?.Invoke(97);
                    if(phaseLesson!=null)StartPhaseLesson();
                    else if(savedPractice is { } fixture){
                        savedPractice=null;
                        StartSavedPractice(fixture);
                    }else StartOpeningHand();
                    break;
                }
                if(preparing.Current==1){
                    openingCardsLoaded++;
                    OnOpeningProgress?.Invoke(35+55*openingCardsLoaded/Math.Max(1,openingDeckSize));
                }
            }while(Stopwatch.GetTimestamp()<deadline);
            return;
        }
        if(!running){
            priorityDecisions=0;
            Begin(g.Phase,"forge/game/phase/PhaseHandler","mainLoopStep()V");
        }
        if(g.Rt.RunSlice(75000,4)!=JRunState.Completed){PublishProgressIfDue();return;}
        running=false;
        if(opening){
            if(contractModule&&g.Count(0,"Library")>0){
                OfferOpeningContract();
                return;
            }
            ContinueOpeningAfterContract();
        }
        // Human prompts and terminal results always publish immediately. Avoid
        // walking every visible zone for intermediate BOT steps between paints.
        if(B(g.Game,"isGameOver")||!PromptSnapshotsOnly&&Stopwatch.GetTimestamp()-lastProjection>=Stopwatch.Frequency/8)Refresh();
        FinishAutomaticLessonStep();
        PublishProgressIfDue();
    }

    void FinishOpening()
    {
        opening=false;
        foreach(var p in g.Players) C(p,"runStartGameScripts","()V");
        C(g.Game,"setAge","(Lforge/game/GameStage;)V",g.Enum("forge/game/GameStage","Play"));
        var first=C(g.Action,"runOpeningHandActions","(Lforge/game/player/Player;)Lforge/game/player/Player;",g.Players[training?.First??(archenemyRoster==null?0:1)]);
        if(training!=null)training.First=Seat(first);
        for(int seat=0;seat<urzaChips.Length;seat++)if(urzaChips[seat]!=UrzaChips.None)GrantUrzaOpeningCards(seat,urzaChips[seat]);
        C(g.Action,"checkStateEffects","(Z)Z",JValue.I(1));
        FireNewGameTriggers();
        C(g.Game,"setStartingPlayer","(Lforge/game/player/Player;)V",first);
        C(g.Phase,"setupFirstTurn","(Lforge/game/player/Player;Ljava/lang/Runnable;)V",first,default);
        if(directorModule)InstallDirectorTurn();
    }
    void FireNewGameTriggers()=>
        C(C(g.Game,"getTriggerHandler","()Lforge/game/trigger/TriggerHandler;"),"runTrigger","(Lforge/game/trigger/TriggerType;Ljava/util/Map;Z)V",
            g.Enum("forge/game/trigger/TriggerType","NewGame"),S("forge/game/ability/AbilityKey","newMap","()Ljava/util/EnumMap;"),JValue.I(1));
    JHostResult Ask(string descriptor,string prompt,Func<string,int[],bool> handler,bool ok=true,string okLabel="OK",bool cancel=false)
    {
        PublishPrompt(prompt,handler,ok,okLabel,cancel);
        var method=new JMethod(-230,"java/lang/Object","tableInput","()"+descriptor,8,0,1,Array.Empty<JHandler>(),(rt,f)=>
            Waiting?JStep.Yield:descriptor=="V"?JStep.ReturnVoid:JStep.Return(answer));
        return JHostResult.Schedule(new JFrame(method,default,Array.Empty<JValue>()));
    }
    void PublishPrompt(string prompt,Func<string,int[],bool> handler,bool ok=true,string okLabel="OK",bool cancel=false)
    {
        automaticStackPasses=0;
        continueStackWithoutActionQuote=false;
        Refresh();View.prompt=prompt;View.ok=ok;View.okLabel=okLabel;View.cancel=cancel;View.cancelLabel=opening?"Mulligan":"取消";
        pendingProgress=turnChanged=false;
        View.inputReady=true;reply=handler;answer=default;
    }
    public bool Submit(long id,string command,params int[] ids)
    {
        if(reply==null||id!=View.inputId)return false;
        if(command=="concede"){
            C(g.Players[0],"concede","()V");
            C(g.Action,"checkStateEffects","(Z)Z",JValue.I(1));
            reply=null;Refresh();return true;
        }
        if(!reply(command,ids))return false;
        log?.Invoke($"{id} {command} {string.Join(",",ids)}");
        resolvedStaticRevision=-1;checkedResolutionTail=false;
        reply=null;View.inputReady=false;View.choice=null;View.prompt="正在结算";View.inputId=++revision;
        return true;
    }
    void InstallPlayer()
    {
        g.SetDecision("mulliganKeepHand",(ctrl,a)=>{
            if(ControllerSeat(ctrl)==0)
                return Ask("Z","查看手牌，决定保留或调度。",(cmd,ids)=>{answer=JValue.I(cmd=="ok"?1:0);return cmd=="ok"||cmd=="cancel";},true,"Keep",true);
            var hand=Zone(ControllerSeat(ctrl),"Hand");
            bool keep=TacticalBot?!BotShouldMulligan(hand,a[1].Int):hand.Count(c=>B(c,"isLand")) is >=2 and <=5||a[1].Int>=2;
            return JHostResult.Complete(JValue.I(keep?1:0));
        });
        g.SetDecision("tuckCardsViaMulligan",(ctrl,a)=>{
            var hand=Items(a[0]);int n=a[1].Int;
            if(ControllerSeat(ctrl)!=0)return JHostResult.Complete(Cards((TacticalBot?BotKeepOrder(hand,ControllerSeat(ctrl)).Reverse():hand).Take(n)));
            if(n==0)return JHostResult.Complete(Cards(hand.Take(0)));
            return BottomFromHand(hand,n);
        });
        g.SetDecision("chooseSpellAbilityToPlay",(ctrl,a)=>PreparePriority(ControllerSeat(ctrl)));
        g.SetDecision("declareAttackers",(ctrl,a)=>CombatChoice(ControllerSeat(ctrl),a[1],true));
        g.SetDecision("declareBlockers",(ctrl,a)=>CombatChoice(ControllerSeat(ctrl),a[1],false));
        foreach(bool multi in new[]{false,true}){
            string key=multi?"chooseCardsForZoneChange":"chooseSingleCardForZoneChange";
            g.SetDecision(key,(ctrl,a)=>{
                var legal=Items(a[3]);int min=multi?a[4].Int:(a[6].Int!=0?0:1),max=multi?a[5].Int:1;
                JValue ToAnswer(IEnumerable<JValue> cards)=>multi?g.Rt.ListOf(cards.ToArray()):cards.FirstOrDefault();
                var origins=Items(a[1]);
                bool library=origins.Any(z=>g.Rt.InspectEnumName(z)=="Library");
                int seat=ControllerSeat(ctrl);
                if(UsesTacticalBot(seat)){
                    var destination=g.Rt.InspectEnumName(a[0]);
                    bool giveUpCard=destination is "Graveyard" or "Exile" or "Library"&&origins.Any(z=>g.Rt.InspectEnumName(z)=="Hand");
                    return JHostResult.Complete(ToAnswer(BotChooseZoneCards(legal,min,max,library,giveUpCard,a[2],seat)));
                }
                if(checkingActions||!HumanSeat(seat))return JHostResult.Complete(ToAnswer(EffectSelection(key,legal,min,max,false)));
                if(library)return SearchLibrary(a,legal,min,max,multi,ToAnswer);
                if(legal.Length==0)return JHostResult.Complete(ToAnswer(Array.Empty<JValue>()));
                var source=C(a[2],"getHostCard","()Lforge/game/card/Card;");
                bool imprint=C(a[2],"hasParam","(Ljava/lang/String;)Z",g.S("Imprint")).Int!=0;
                return CardSelection(Name(source)+(imprint?" · 从手牌选择要压印的牌":" · 选择要移动的牌"),legal,min,max,ToAnswer,multi?"Ljava/util/List;":"Lforge/game/card/Card;");
            });
        }
    }
    internal Action<L3Game>? FirstMainFixture;
    JHostResult PreparePriority(int seat)
    {
        raidCascadeOnlyStack = null;
        shareRaidManaQuote=archenemyRoster!=null;
        if(phaseLesson!=null&&!TeachPriority(seat))return JHostResult.Complete();
        Array.Clear(priorityManaSources,0,priorityManaSources.Length);
        priorityHasManaModifiers=null;
        priorityManaReplacements=null;
        bool stackContinuation=false;
        bool reachedYieldDestination=false;
        bool human=HumanSeat(seat);
        if(human){
            stagedExiles.Clear();
            int turn=C(g.Phase,"getTurn","()I").Int;
            if(skippingTurn>=0){
                if(archenemyRoster!=null){
                    if(turn==skippingTurn || C(g.Phase,"isPlayerTurn","("+BotPlayer+")Z",g.Players[0]).Int==0)
                        return JHostResult.Complete();
                    reachedYieldDestination=true;
                }else if(skippingTurn==turn){
                    if(g.Rt.InspectEnumName(C(g.Phase,"getPhase","()Lforge/game/phase/PhaseType;")) is not ("END_OF_TURN" or "CLEANUP"))
                        return JHostResult.Complete();
                    reachedYieldDestination=true;
                }
                skippingTurn=-1;
            }
            if(automaticStackPasses>0||continueStackWithoutActionQuote){
                string phase=g.Rt.InspectEnumName(C(g.Phase,"getPhase","()Lforge/game/phase/PhaseType;"))??"";
                if(B(g.Stack,"isEmpty")||phaseStops.Contains(phase)&&lastPriorityWindow!=(turn,phase)){
                    automaticStackPasses=0;
                    continueStackWithoutActionQuote=false;
                }else if(automaticStackPasses>0){
                    automaticStackPasses--;
                    passiveAutoPass=true;
                    return JHostResult.Complete();
                }else{
                    stackContinuation=true;
                    continueStackWithoutActionQuote=false;
                }
            }
        }
        if(FirstMainFixture!=null&&seat==0&&g.Rt.InspectEnumName(C(g.Phase,"getPhase","()Lforge/game/phase/PhaseType;"))=="MAIN1"){
            var setup=FirstMainFixture;FirstMainFixture=null;setup(g);
            priorityGraphCertified=false;
        }
        priorityQuoteRevision=g.Rt.StaticSourceRevision;
        raiseQuoteRevision=-2;
        delvePlans.Clear();
        var botWindow=UsesTacticalBot(seat)?CurrentBotWindow(seat):null;
        if(botWindow is { StackEmpty:true, MayActOnEmptyStack:false }){
            passiveAutoPass=true;
            return JHostResult.Complete();
        }
        var ally=raidAllyPolicies[seat];
        if(botWindow!=null&&ally!=RaidAllyPolicy.General&&RaidAllyWaitsForFriendlyStack(botWindow,seat,ally)){
            passiveAutoPass=true;
            return JHostResult.Complete();
        }
        if(!human && ++priorityDecisions>256)throw new HostDecisionGap("Priority window exceeds 256 legal decisions without yielding priority");
        var legal=new List<JValue>();
        var mayHaveAlternativeCosts=botWindow==null?null:new Lazy<bool>(HasAlternativeActionCosts);
        IEnumerator<int>? scan=null;
        Random? previewRandom=null;
        bool resumePriority=false;
        bool StackContinuationInput(string command,int[] _)
        {
            if(command=="resumePriority"){
                resumePriority=true;
                return true;
            }
            if(command!="yieldStackFast")return false;
            StartStackPass(fast:true);
            return true;
        }
        var method=new JMethod(-231,"java/lang/Object","tablePriority","()Ljava/util/List;",8,0,1,Array.Empty<JHandler>(),(rt,frame)=>{
            if(frame.Pc==1)return Waiting?JStep.Yield:JStep.Return(answer);
            if(!rt.Tick()||rt.SliceExpired)return JStep.Yield;
            if(frame.Pc==0&&stackContinuation){
                PublishPrompt("正在自动让过堆叠",StackContinuationInput,ok:false);
                View.stackContinuation=true;
                frame.Pc=2;
                return JStep.Yield;
            }
            if(frame.Pc==2){
                if(Waiting)return JStep.Yield;
                if(!resumePriority)return JStep.Return(default);
                frame.Pc=3;
            }
            scan??=CollectActions(seat,!human,legal,botWindow==null?null:ability=>BotConsiderAction(ability,botWindow,ally,seat),
                mayHaveAlternativeCosts==null?null:card=>BotConsiderBattlefieldCard(card,mayHaveAlternativeCosts),
                ally!=RaidAllyPolicy.General&&botWindow is {OwnMain:true,StackEmpty:true}).GetEnumerator();
            var previousRandom=tape.PreviewRandom;
            if(human)tape.PreviewRandom=previewRandom??=new Random(unchecked((int)(Seed^(Seed>>32))));
            checkingActions=true;
            try{if((botWindow==null||legal.Count<20)&&scan.MoveNext())return JStep.Continue;}
            finally{checkingActions=false;tape.PreviewRandom=previousRandom;}
            scan.Dispose();
            if(phaseLesson!=null&&LessonSpell is string lessonSpell){
                if(lessonStep==1)RequireLesson(!legal.Any(sa=>B(sa,"isSpell")&&Name(C(sa,"getHostCard","()Lforge/game/card/Card;"))=="Chain Lightning"),
                    "规则引擎不应在对手结束步骤提供法术施放动作");
                bool allowLand=lessonStep is 5 or 7;
                legal.RemoveAll(sa=>!B(sa,"isManaAbility")&&!(allowLand&&B(sa,"isLandAbility"))&&Name(C(sa,"getHostCard","()Lforge/game/card/Card;"))!=lessonSpell);
            }
            if(!human){
                var selected=botWindow==null?PickPriority(seat,legal):BotPriority(legal,botWindow,seat,ally);
                if(selected.Reference==null&&g.Rt.StaticSourceRevision==priorityQuoteRevision)passiveAutoPass=true;
                return JStep.Return(selected);
            }
            string phase=g.Rt.InspectEnumName(C(g.Phase,"getPhase","()Lforge/game/phase/PhaseType;"))??"";
            var window=(C(g.Phase,"getTurn","()I").Int,phase);
            bool stop=reachedYieldDestination||phaseLesson!=null||phaseStops.Contains(phase)&&lastPriorityWindow!=window;
            lastPriorityWindow=window;
            if(!stop && legal.Count==0 && B(g.Stack,"isEmpty"))return JStep.Return(JValue.R(null));
            actions=legal;
            PublishPrompt(stop?"已在指定步骤停留，可行动或继续。":"双击亮框卡牌，施放或选择可用异能。",Priority,true,stop?"继续此步骤":"OK");
            View.priorityWindow=true;
            var visible=View.players.SelectMany(p=>p.cards).Select(c=>c.id).ToHashSet();
            // The same legal cast can be selected on the exile object or on its battlefield source.
            var preparedSources=View.players.SelectMany(p=>p.cards).Where(c=>c.preparedSpellId>=0)
                .ToDictionary(c=>c.preparedSpellId,c=>c.id);
            actionCardIds=new int[actions.Count];
            preparedActionSourceIds=new int[actions.Count];
            Array.Fill(preparedActionSourceIds,-1);
            var castablePrepared=new HashSet<int>();
            var castable=new HashSet<int>();
            var landPlays=new HashSet<int>();
            var manaAbilities=new HashSet<int>();
            var otherAbilities=new HashSet<int>();
            var channelAbilities=new HashSet<int>();
            for(int i=0;i<actions.Count;i++){
                int actual=AbilityCardId(actions[i]);
                actionCardIds[i]=actual;
                if(B(actions[i],"isSpell")){
                    castable.Add(actual);
                    if(preparedSources.TryGetValue(actual,out int source)){
                        preparedActionSourceIds[i]=source;
                        castablePrepared.Add(source);
                    }
                }
                else if(B(actions[i],"isLandAbility"))landPlays.Add(actionCardIds[i]);
                else if(B(actions[i],"isManaAbility"))manaAbilities.Add(actionCardIds[i]);
                else{
                    otherAbilities.Add(actionCardIds[i]);
                    if(IsChannelAbility(actions[i]))channelAbilities.Add(actionCardIds[i]);
                }
                if(visible.Contains(actionCardIds[i]))continue;
                var card=C(actions[i],"getHostCard","()Lforge/game/card/Card;");
                if(!B(card,"isFaceDown")&&C(card,"mayPlayerLook","(Lforge/game/player/Player;)Z",g.Players[0]).Int!=0){
                    var row=Card(card,"External");View.players[0].cards=View.players[0].cards.Append(row).ToArray();visible.Add(row.id);
                }
            }
            var actionable=actionCardIds.Concat(castablePrepared).ToHashSet();
            foreach(var row in View.players.SelectMany(p=>p.cards)){
                row.actionable=actionable.Contains(row.id);
                row.canCast=castable.Contains(row.id);
                row.canPlayLand=landPlays.Contains(row.id);
                row.canProduceMana=manaAbilities.Contains(row.id);
                row.canActivateAbility=otherAbilities.Contains(row.id);
                row.canChannel=channelAbilities.Contains(row.id);
                row.canCastPrepared=castablePrepared.Contains(row.id);
            }
            if(phaseLesson!=null)RecordLessonPriorityInput();
            frame.Pc=1;
            return JStep.Yield;
        });
        return JHostResult.Schedule(new JFrame(method,default,Array.Empty<JValue>()));
    }
    void StartStackPass(bool fast)
    {
        // The user can resume at the next boundary. Only quote legal responses
        // there if they stop auto-yielding rather than submitting another pass.
        automaticStackPasses=3;
        continueStackWithoutActionQuote=fast&&projectedTableSize>=100;
        passiveAutoPass=g.Rt.StaticSourceRevision==priorityQuoteRevision;
        answer=default;
    }
    bool Priority(string cmd,int[] ids)
    {
        if(cmd=="skipEnd"&&View.choice==null&&(archenemyRoster!=null||View.phase is not ("END_OF_TURN" or "CLEANUP"))){
            skippingTurn=View.turn;
            automaticStackPasses=0;
            continueStackWithoutActionQuote=false;
            answer=default;
            return true;
        }
        if((cmd is "yieldStack" or "yieldStackFast")&&View.choice==null&&View.okLabel=="OK"&&phaseLesson==null&&!B(g.Stack,"isEmpty")){
            StartStackPass(cmd=="yieldStackFast");
            return true;
        }
        if(cmd=="ok"&&View.choice==null){
            if(phaseLesson!=null){
                if(lessonStep!=7)return false;
                lessonSecondMainPassed=true;
            }
            passiveAutoPass=g.Rt.StaticSourceRevision==priorityQuoteRevision;
            answer=JValue.R(null);return true;
        }
        if(cmd=="choice"&&View.choice!=null){
            if(ids.Length==0){landActionCardId=-1;View.choice=null;View.inputId=++revision;return false;}
            if(ids.Length!=1||!View.choice.options.Any(o=>o.id==ids[0]&&!o.disabled))return false;
            if(View.choice.kind=="land-action"){
                int id=landActionCardId;
                landActionCardId=-1;
                View.choice=null;
                return ChoosePriorityCard(ids[0]==0?"cardMana":"cardAbility",id);
            }
            answer=g.Rt.ListOf(new[]{actions[ids[0]]});return true;
        }
        if(View.choice!=null||ids.Length!=1||cmd is not ("card" or "cardUseLand" or "cardMana" or "cardAbility" or "cardLand" or "cardChannel" or "cardPrepared" or "cardSpell"))return false;
        return ChoosePriorityCard(cmd,ids[0]);
    }

    bool NonManaAction(JValue ability)=>!B(ability,"isManaAbility")&&!B(ability,"isSpell")&&!B(ability,"isLandAbility");

    bool ChoosePriorityCard(string command,int id)
    {
        var matching=actions.Select((sa,i)=>(sa,i)).Where(v=>actionCardIds[v.i]==id||preparedActionSourceIds[v.i]==id&&id>=0).ToArray();
        if(matching.Length==0)return false;
        if(command=="cardUseLand"){
            var fromLand=matching.Where(v=>actionCardIds[v.i]==id).Select(v=>v.sa).ToArray();
            bool mana=fromLand.Any(sa=>B(sa,"isManaAbility")),utility=fromLand.Any(NonManaAction);
            if(mana||utility){
                var source=C(fromLand[0],"getHostCard","()Lforge/game/card/Card;");
                if(!B(source,"isLand")||!B(source,"isInPlay"))return false;
                const string abilities="()Lforge/util/collect/FCollectionView;";
                bool hasMana=mana||!B(C(source,"getManaAbilities",abilities),"isEmpty");
                bool hasUtility=utility||Items(C(source,"getNonManaAbilities",abilities)).Any(sa=>B(sa,"isActivatedAbility"));
                if(hasMana&&hasUtility){
                    landActionCardId=id;
                    View.choice=new ChoiceView{id=++revision,kind="land-action",title=Name(source),min=1,max=1,optional=true,
                        options=new[]{new OptionView{id=0,label="产费",disabled=!mana},new OptionView{id=1,label="启动异能",disabled=!utility}}};
                    View.inputId=revision;
                    return false;
                }
            }
            command=mana?"cardMana":matching.Any(v=>preparedActionSourceIds[v.i]>=0)?"card":"cardAbility";
        }
        var choices=matching.Where(v=>command switch{
            "cardMana"=>B(v.sa,"isManaAbility"),
            "cardAbility"=>NonManaAction(v.sa),
            "cardLand"=>B(v.sa,"isLandAbility"),
            "cardChannel"=>IsChannelAbility(v.sa),
            "cardPrepared"=>preparedActionSourceIds[v.i]>=0,
            "cardSpell"=>actionCardIds[v.i]==id&&B(v.sa,"isSpell"),
            _=>true
        }).ToArray();
        if(choices.Length==0)return false;
        if(choices.Length==1){answer=g.Rt.ListOf(new[]{choices[0].sa});return true;}
        View.choice=new ChoiceView{id=++revision,kind="ability",title=command=="cardMana"?"选择产费异能":
            command=="cardAbility"?"选择要启动的异能":"选择要进行的动作",min=1,max=1,optional=true,
            options=choices.Select(v=>new OptionView{id=v.i,label=(preparedActionSourceIds[v.i]>=0?"施放备法咒语 · ":"")+
                g.Rt.StringValue(C(v.sa,"toString","()Ljava/lang/String;"))}).ToArray()};View.inputId=revision;
        return false;
    }
    bool IsChannelAbility(JValue sa)=>OptionalText(C(sa,"getParam","(Ljava/lang/String;)Ljava/lang/String;",g.S("PrecostDesc")))
        .StartsWith("Channel",StringComparison.Ordinal);
    JHostResult PickCards(string prompt,JValue[] legal,int min,int max,Func<IEnumerable<JValue>,JValue> build,string type)
    {
        var wait=Ask(type,prompt,(cmd,ids)=>{
            if(cmd!="choice"||ids.Length<min||ids.Length>max||ids.Distinct().Count()!=ids.Length||ids.Any(i=>i<0||i>=legal.Length))return false;
            answer=build(ids.Select(i=>legal[i]));return true;
        },false);
        View.choice=new ChoiceView{id=revision,kind="options",title=prompt,min=min,max=max,options=legal.Select((c,i)=>new OptionView{id=i,label=Name(c)}).ToArray()};
        return wait;
    }
    string Name(JValue card)=>g.Rt.StringValue(C(card,"getName","()Ljava/lang/String;"));
    CardView Card(JValue card,string zone,Dictionary<JObject,CardView?>? stackFaces=null){
        bool hidden=B(card,"isFaceDown")&&C(card,"mayPlayerLook","(Lforge/game/player/Player;)Z",g.Players[0]).Int==0;
        var currentType=C(card,"getType","()Lforge/card/CardTypeView;");
        bool creature=B(currentType,"isCreature");
        var row=new CardView{id=C(card,"getId","()I").Int,name=hidden?"面朝下的牌":Name(card),zone=zone,
            text=hidden?"":g.Rt.StringValue(C(card,"getOracleText","()Ljava/lang/String;")),mana=hidden?"":g.Rt.StringValue(C(C(card,"getManaCost","()Lforge/card/mana/ManaCost;"),"toString","()Ljava/lang/String;")),
            type=hidden?"":g.Rt.StringValue(C(currentType,"toString","()Ljava/lang/String;")),creature=creature,land=B(currentType,"isLand"),tapped=B(card,"isTapped"),token=B(card,"isToken"),
            counters=Counters(card),
            damage=zone=="Battlefield"?C(card,"getDamage","()I").Int:0,summoningSick=zone=="Battlefield"&&creature&&B(card,"isSick"),
            power=creature?C(card,"getNetPower","()I").Int:0,toughness=creature?C(card,"getNetToughness","()I").Int:0};
        if(stackFaces!=null&&stackFaces.TryGetValue(card.Reference!,out var stackFace)&&stackFace==null){
            var face=row.CopyForTable();
            face.zone="Stack";
            face.damage=0;
            face.summoningSick=false;
            ProjectCardArt(card,face,hidden);
            stackFaces[card.Reference!]=face;
        }
        ProjectCardArt(card,row,hidden);
        if(zone=="Battlefield")ProjectPermanentDetails(card,currentType,row,hidden);
        return row;
    }
    void ProjectCardArt(JValue card,CardView row,bool hidden)
    {
        row.preparedCopy=!hidden&&row.token&&(row.zone is "Exile" or "Stack")&&
            g.Rt.InspectEnumName(C(card,"getCurrentStateName","()Lforge/card/CardStateName;"))=="PreparedSpell";
        if(!hidden&&!row.preparedCopy&&(row.token||B(card,"isEmblem")))ProjectTokenArt(card,row);
    }
    void ProjectTokenArt(JValue card,CardView row)
    {
        // Copies can inherit a regular card face. Only a real token image or a
        // matching PaperToken supplies the script ID (many tokens share a name).
        var face=C(card,"getCurrentState","()Lforge/game/card/CardState;");
        var image=OptionalText(C(face,"getImageKey","()Ljava/lang/String;"));
        if(image.StartsWith("t:",StringComparison.Ordinal)){
            var id=image.Substring(2).Split('|')[0];
            row.tokenKey=id.EndsWith("$alt",StringComparison.Ordinal)?id.Substring(0,id.Length-4):id;
            row.artKey="Tokens/"+row.tokenKey+(image.EndsWith("$alt",StringComparison.Ordinal)?"$alt":"");
            return;
        }
        // The face's printed name survives an effect that only changes the
        // permanent's displayed name and identifies the correct transformed face.
        string printed=Name(face);
        if(printed.Length!=0&&printed!=row.name)row.artKey=printed;
        if(image.Length!=0)return;
        var paper=g.Rt.GetField(card,"forge/game/card/Card","paperCard","Lforge/item/IPaperCard;");
        if(paper.Reference?.ClassName!="forge/item/PaperToken")return;
        bool back=B(card,"isBackSide");
        if(!back&&Name(paper)!=printed)return;
        row.tokenKey=OptionalText(C(paper,"getImageFilename","(I)Ljava/lang/String;",JValue.I(1)));
        if(row.tokenKey.Length!=0)row.artKey="Tokens/"+row.tokenKey+(back?"$alt":"");
    }
    string SeatName(int seat)=>archenemyRoster?[seat]??(seat==0?"你":"BOT");
    TargetView? Target(JValue value,IReadOnlyDictionary<int,int>? stackIds=null)
    {
        if(value.Reference==null)return null;
        int seat=Seat(value);
        if(seat>=0)return new TargetView{kind="player",id=seat,name=SeatName(seat)};
        if(g.Rt.IsInstance(value.Reference,"forge/game/card/Card"))return new TargetView{kind="card",id=C(value,"getId","()I").Int,name=B(value,"isFaceDown")?"面朝下的牌":Name(value)};
        if(g.Rt.IsInstance(value.Reference,"forge/game/spellability/SpellAbility")){
            if(stackIds!=null)
                return stackIds.TryGetValue(C(value,"getId","()I").Int,out int id)
                    ?new TargetView{kind="stack",id=id,name=Describe(value)}:null;
            var stackEntry=C(g.Stack,"getInstanceMatchingSpellAbilityID","(Lforge/game/spellability/SpellAbility;)Lforge/game/spellability/SpellAbilityStackInstance;",value);
            if(stackEntry.Reference!=null)
                return new TargetView{kind="stack",id=C(stackEntry,"getId","()I").Int,name=Describe(value)};
        }
        return null;
    }
    void Refresh(){
        View=ProjectTable();
        View.inputId=++revision;
        lastProjection=Stopwatch.GetTimestamp();
    }
    MatchView ProjectTable(){
        var phase=C(g.Phase,"getPhase","()Lforge/game/phase/PhaseType;");
        bool over=B(g.Game,"isGameOver");
        bool directed=!over&&DirectorControls();
        int turn=C(g.Phase,"getTurn","()I").Int;
        string notice=directed?"导演模组 · AI 正在代你行动":lastNotice;
        if(!over&&!directed&&completedDirectorTurn>0&&turn==completedDirectorTurn+1&&string.IsNullOrEmpty(notice))
            notice=$"导演模组 · 第 {completedDirectorTurn} 回合已由 AI 执行";
        var view=new MatchView{archenemy=archenemyRoster!=null,turn=turn,phase=opening?"MULLIGAN":g.Rt.InspectEnumName(phase)??"",
            activePlayerId=Seat(C(g.Phase,"getPlayerTurn","()Lforge/game/player/Player;")),
            priorityPlayerId=Seat(C(g.Phase,"getPriorityPlayer","()Lforge/game/player/Player;")),status=over?"finished":"playing",gameOver=over,
            notice=notice,directorTurn=directed,prompt="正在推进对局"};
        view.schemeRoster=schemeRoster;
        view.lastScheme=lastScheme;
        if(anteGame)ProjectAnte(view);
        var spells=Items(g.Stack).Select(entry=>{
            var ability=C(entry,"getSpellAbility","()Lforge/game/spellability/SpellAbility;");
            return (Id:C(entry,"getId","()I").Int,Ability:ability,Source:C(ability,"getHostCard","()Lforge/game/card/Card;"));
        }).ToArray();
        var stackFaces=new Dictionary<JObject,CardView?>();
        foreach(var spell in spells)stackFaces.TryAdd(spell.Source.Reference!,null);
        view.players=g.Players.Select((p,seat)=>new PlayerView{id=seat,local=seat==0,name=SeatName(seat),lost=B(p,"hasLost"),life=g.Life(seat),
            command=CommandState(p,seat),counters=Counters(p),handCount=g.Count(seat,"Hand"),libraryCount=g.Count(seat,"Library"),
            schemeDeckCount=archenemyRoster!=null&&seat==1?g.Count(seat,"SchemeDeck"):0,
            cards=(seat==0||archenemyRoster!=null&&seat>=2?humanZones:zones).SelectMany(z=>Zone(seat,z)
                .Where(c=>z!="Command"||B(c,"getRenderForUI")&&(companions[seat]==null||!Name(c).EndsWith(" Companion Effect",StringComparison.Ordinal)))
                .Select(c=>{var row=Card(c,z,stackFaces);row.companion=z=="Command"&&row.name==companions[seat];return row;})).ToArray(),
            manaPool=ManaPoolView(seat)
        }).ToArray();
        foreach(var player in view.players){
            if(opening||player.libraryCount==0)continue;
            var top=C(g.Zone(player.id,"Library"),"get","(I)Lforge/game/card/Card;",JValue.I(0));
            if(C(top,"mayPlayerLook","(Lforge/game/player/Player;)Z",g.Players[0]).Int!=0)
                player.cards=player.cards.Append(Card(top,"LibraryTop")).ToArray();
        }
        var combat=C(g.Game,"getCombat","()Lforge/game/combat/Combat;");
        if(combat.Reference!=null)ProjectCombat(view,combat);
        projectedStackIds.Clear();
        foreach(var spell in spells)projectedStackIds.TryAdd(C(spell.Ability,"getId","()I").Int,spell.Id);
        view.stackItems=spells.Select(spell=>{
            var sa=spell.Ability;
            var source=spell.Source;
            var face=stackFaces[source.Reference!];
            if(face==null){
                face=Card(source,"Stack");
                stackFaces[source.Reference!]=face;
            }
            return new StackView{id=spell.Id,source=face,
                targets=Items(C(sa,"getTargets","()Lforge/game/spellability/TargetChoices;"))
                    .Select(t=>Target(t,projectedStackIds)).Where(t=>t!=null).Cast<TargetView>().ToArray(),
                ability=!B(sa,"isSpell"),playerId=Seat(C(sa,"getActivatingPlayer","()Lforge/game/player/Player;")),text=g.Rt.StringValue(C(sa,"toString","()Ljava/lang/String;"))};
        }).ToArray();
        view.stack=view.stackItems.Select(s=>s.text).ToArray();
        projectedTableSize=view.players.Sum(player=>player.cards.Length)+view.stackItems.Length;
        if(phaseLesson!=null)ProjectPhaseLesson(view);
        return view;
    }
}
