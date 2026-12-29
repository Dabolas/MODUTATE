using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    // Copying a creature with the same optional as-enters copy text can
    // reinstall the replacement as a fresh VM object. Repeatedly accepting
    // it may have no finite end. Canonicalise just this voluntary loop:
    // after two complete identical iterations the player must exit. Keep
    // the original card and all alternative targets legal. No card names,
    // VM identities or hidden zones enter the IPC frame.
    sealed record CloneStep(int Seat,int Host,string Label,string Text,string View);
    CloneStep? pendingCopy, previousCopy;
    int copyAt=-1, completedAt=-1, lastCopyTarget=-1, repeats;
    JHostResult ConfirmCopyOrReplacement(int seat,JValue replacement)
    {
        var card=C(replacement,"getHostCard","()Lforge/game/card/Card;");
        string label=TrainingCardLabel(seat,card);
        int revision=training!.Revision;
        CloneStep? step=null;
        if(label.StartsWith("Stack:",StringComparison.Ordinal))
            step=new CloneStep(seat,C(card,"getId","()I").Int,label,
                OptionalText(C(replacement,"getParam","(Ljava/lang/String;)Ljava/lang/String;",g.S("ReplaceWith"))),
                Newtonsoft.Json.JsonConvert.SerializeObject(ProjectFor(seat,trainingKnowledge)));
        if(step==null || step!=previousCopy || completedAt+1!=revision)repeats=0;
        bool exit=repeats>=2;
        bool yes=TrainingAsk(seat,"confirmReplacementEffect","ChooseReplacement",
            exit?["no"]:["no","yes"],1,1,[exit?0:1])[0]==1;
        pendingCopy=yes?step:null;
        copyAt=training.Revision;
        return JHostResult.Complete(JValue.I(yes?1:0));
    }
    void TrackSingleCopy(int seat,JValue ability,JValue target)
    {
        var step=pendingCopy;
        pendingCopy=null;
        if(step==null || step.Seat!=seat || training!.Revision!=copyAt+1 ||
           ability.Reference==null || BotApi(ability)!="Clone" ||
           !TrainingCardLabel(seat,target).StartsWith("Battlefield:",StringComparison.Ordinal))return;
        int id=C(target,"getId","()I").Int;
        repeats=step==previousCopy && id==lastCopyTarget ? repeats+1 : 1;
        previousCopy=step;
        lastCopyTarget=id;
        completedAt=training.Revision;
    }
    void InstallTrainingDecisions()
    {
        // InstallDecisions provided the original Forge transaction handlers. Change
        // only the strategy dispatch, never attach an additional AotHostAdapter.
        payTableMana=(due,spell,matrix,quote,effect)=>TrainingPay(due,spell,matrix,quote,effect,0);
        payBotMana=TrainingPay;
        availableTableMana=ability=>TableManaCapacity(ability,0);
        availableBotMana=TableManaCapacity;
        quoteSimpleBattlefieldAbilities=QuoteSimpleBattlefieldAbilities;
        quoteOrdinaryManaOffer=QuoteOrdinaryManaOffer;
        canOfferBotLifeCost=null;
        chooseForageMode=TrainingForageMode;
        confirmTrainingGift=seat=>TrainingAsk(seat,"CostPromiseGift","PayCosts",["seat:"+(1-seat)],1,1,[0]);
        chooseReductionPlan=TrainingReductionPlan;
        quoteReductionMana=TrainingReductionMana;
        costedSpellTargets=TrainingAffordableTargets;
        costedSingleModes=TrainingSingleModes;
        costedModeTargets=TrainingModalTargets;
        InstallManaQuotePaths();
        invalidateManaQuote=()=>{priorityManaReplacements=null;priorityHasManaModifiers=null;};
        invalidateFacePreviewManaQuote=()=>{invalidateManaQuote();Array.Clear(priorityManaSources,0,priorityManaSources.Length);};
        chooseOfferedFace=(_,_)=>throw new HostDecisionGap("unsupported training chooseSingleCardFace");
        var methods=g.Rt.Program.Classes["forge/game/player/PlayerController"].Methods.Values
            .Where(m=>(m.Access&0x400)!=0).GroupBy(m=>m.Name);
        foreach(var group in methods){
            string name=group.Key;
            // The list overload is already bound directly by InstallDecisions.
            if(name=="chooseSingleCardFace")continue;
            var signatures=group.Select(m=>m.Name+m.Descriptor).ToArray();
            var original=g.Decision(name);
            g.SetDecision(name,(controller,args)=>{
                if(checkingActions)return original!=null?original(controller,args):throw new HostDecisionGap("probe "+name);
                var seat=ControllerSeat(controller);
                if(seat is <0 or >1)throw new HostDecisionGap("unknown controller "+name);
                var result=TrainingDispatch(seat,name,args,()=>original!=null?
                    original(controller,args):throw new HostDecisionGap(name));
                string signature=signatures.Length==1?signatures[0]:name switch{
                    "reveal"=>signatures.Single(x=>x.Contains(Seat(args[2])<0?"PlayerView;":"Player;")),
                    "chooseSomeType"=>signatures.Single(x=>x.Contains(args.Length==4?"Collection;Z)":"Collection;)")),
                    "chooseNumber"=>signatures.Single(x=>x.Contains(args[2].Reference==null?"II)":"List;")),
                    "chooseCardName"=>signatures.Single(x=>x.Contains(args.Length==3?"List;":"Predicate;")),
                    _=>throw new HostDecisionGap("unsupported overload "+name)
                };
                if(!training!.Hits.TryGetValue(signature,out var counts))training.Hits[signature]=counts=new int[2];
                counts[seat]++;
                return result;
            });
        }
    }
    JHostResult TrainingDispatch(int seat,string name,JValue[] a,Func<JHostResult> execute)
    {
        // Capability is single-use and never crosses another controller callback.
        var previousSearch=rememberedSearch;
        rememberedSearch=null;
        JHostResult Done(JValue v=default)=>JHostResult.Complete(v);
        JHostResult Yes(bool flag)=>Done(JValue.I(flag?1:0));
        int One(string kind,string[] choices,int prefer=0)=>TrainingAsk(seat,name,kind,choices,1,1,[prefer])[0];
        int Number(int lo,int hi){
            if(lo>hi||(long)hi-lo>4095)throw new HostDecisionGap("unsupported numeric domain "+name);
            return lo+One("ChooseNumber",Enumerable.Range(lo,hi-lo+1).Select(x=>x.ToString()).ToArray());
        }
        JValue[] Select(string kind,JValue[] legal,int min,int max){
            max=Math.Min(max,legal.Length);
            if(min>max||min<0)throw new HostDecisionGap("selection bounds "+name);
            string[] labels=legal.Select(v=>TrainingLabel(seat,v)).ToArray();
            var result=TrainingAsk(seat,name,kind,labels,min,max,Enumerable.Range(0,min).ToArray());
            return result.Select(i=>legal[i]).ToArray();
        }
        switch(name){
            case "chooseSpellAbilityToPlay":return Done(TrainingPriority(seat));
            case "chooseCardName":return Done(TrainingName(seat,a));
            case "chooseSingleCardState":{
                // UnlockDoor offers the printed faces of a controlled public Room.
                // Return the actual CardState, not its name or a Card reference.
                if(a.Length!=4 || BotApi(a[0])!="UnlockDoor" || BotParameter(a[0],"Mode")!="Unlock" ||
                   BotParameter(a[0],"Choices")!="Room.YouCtrl+!FullyUnlocked")
                    throw new HostDecisionGap("unverified face menu");
                var faces=Items(a[1]);
                if(faces.Length==0 || faces.Any(f=>!g.Rt.IsInstance(f.Reference,"forge/game/card/CardState")))
                    throw new HostDecisionGap("invalid face menu");
                return Done(faces[One("ChooseMode",faces.Select(f=>"face:"+Name(f)).ToArray())]);
            }
            case "chooseCardsPile":{
                if(a.Length!=4 || BotApi(a[0])!="TwoPiles")
                    throw new HostDecisionGap("invalid pile menu");
                var conceal=OptionalText(a[3]);
                var pileLabels=TrainingPileLabels(conceal,Items(a[1]),Items(a[2]),TrainingVisibleName);
                return Yes(One("ChooseCards",pileLabels)==0);
            }
            case "chooseProtectionType":{
                var protection=Items(a[1]);
                return Done(protection[One("ChooseType",protection.Select(x=>g.Rt.StringValue(x)).ToArray())]);
            }
            case "getAbilityToPlay":
                var variants=CastChoices(a[0],a[1],seat);
                return Done(variants.Length==0?default:Select("ChooseMode",variants,1,1)[0]);
            case "chooseSingleCardForZoneChange":
            case "chooseCardsForZoneChange":
            case "chooseEntitiesForEffect":{
                // Host contracts: Duel.InstallPlayer, DuelChoices.SearchLibrary,
                // DuelVisuals.Offers. Forge already applied restrictions to the menu.
                bool entities=name=="chooseEntitiesForEffect";
                bool single=name=="chooseSingleCardForZoneChange";
                if(a.Length!=(entities||single?8:9)||a[entities?0:3].Reference==null)
                    throw new HostDecisionGap("invalid selection domain "+name);
                var domain=Items(a[entities?0:3]);
                int lower=single?(a[6].Int==0?1:0):a[entities?1:4].Int;
                int upper=single?1:a[entities?2:5].Int;
                if(lower<0||upper<lower||single&&(a[6].Int<0||a[6].Int>1))
                    throw new HostDecisionGap("invalid selection bounds "+name);
                // Match Forge's 'as many as possible' when a legal set is small.
                int floor=Math.Min(domain.Length,lower);
                int ceiling=Math.Min(domain.Length,upper);
                var identity=new HashSet<JObject>();
                var choiceRows=new List<(string Label,JValue Value)>();
                string[]? cachedLabels=null;
                foreach(var item in domain){
                    if(item.Reference==null||!identity.Add(item.Reference))
                        throw new HostDecisionGap("null/duplicate entity "+name);
                    bool card=g.Rt.IsInstance(item.Reference,"forge/game/card/Card");
                    if(!card&&(!entities||Seat(item)<0))
                        throw new HostDecisionGap("unsupported entity "+name);
                    string label=TrainingLabel(seat,item);
                    if(label=="hidden"){
                        // An explicit search of the acting player's library or
                        // a Dig/look menu grants temporary inspection only of
                        // those offered cards. No D/R expansion or ledger writes.
                        // Opponent private zones and unverified looks fail closed.
                        var ability=a[entities?4:2];
                        if(!card||ability.Reference==null)
                            throw new HostDecisionGap("unverified private choice "+name);
                        bool HasFlag(string flag)=>C(ability,"hasParam","(Ljava/lang/String;)Z",g.S(flag)).Int!=0;
                        bool ownLibrary=Zone(seat,"Library").Any(x=>ReferenceEquals(x.Reference,item.Reference));
                        bool allowed=ownLibrary ? (entities
                            ? g.Rt.InspectEnumName(C(ability,"getApi","()Lforge/game/ability/ApiType;"))=="Dig"
                            : a[1].Reference!=null&&Items(a[1]).Any(z=>g.Rt.InspectEnumName(z)=="Library")
                                && Seat(a[single?7:8])==seat)
                            : TrainingLookAtTarget(seat,ability,item,entities,domain,a) ||
                              (!entities && !single && TrainingNamedSearch(seat,ability,item,domain,a));
                        if(!allowed||HasFlag("NoLook")||HasFlag("Random"))
                            throw new HostDecisionGap("unverified library permission "+name);
                        if(HasFlag("NoLooking")){
                            if(!single||previousSearch==null)
                                throw new HostDecisionGap("unverified library permission "+name);
                            // No new look. Only labels that *this seat* just picked,
                            // and only if the complete remembered batch matches.
                            cachedLabels??=ResumeKnownMenu(seat,a,domain,previousSearch);
                            label=cachedLabels[choiceRows.Count];
                        }else label="look:card:"+TrainingVisibleName(item);
                    }
                    choiceRows.Add((label,item));
                }
                // Order by *public* labels only. An offered library has no
                // exposed physical order. Equal labels remain fungible copies.
                var sortedRows=choiceRows.OrderBy(r=>r.Label,StringComparer.Ordinal).ToArray();
                var menuLabels=sortedRows.Select(r=>r.Label).ToArray();
                var chosenIndices=TrainingAsk(seat,name,"ChooseCards",menuLabels,floor,ceiling,
                    Enumerable.Range(0,floor).ToArray());
                var selectedCards=chosenIndices.Select(i=>sortedRows[i].Value).ToArray();
                if(!entities && selectedCards.Length>0 &&
                   ((!single && floor==2 && ceiling==2) || (single && cachedLabels!=null && domain.Length==2))){
                    var remaining=single
                        ? sortedRows.Where(r=>!ReferenceEquals(r.Value.Reference,selectedCards[0].Reference)).ToArray()
                        : chosenIndices.Select(i=>sortedRows[i]).ToArray();
                    rememberedSearch=IssueKnownMenu(seat,a,remaining,single);
                }
                // Declining a single optional choice returns Java null.
                // Both multi-select callbacks require a java.util.List.
                if(single)return Done(selectedCards.Length==0?default:selectedCards[0]);
                return Done(g.Rt.ListOf(selectedCards));
            }
            case "chooseSingleEntityForEffect":
                var offered=Items(a[0]);
                // Forge ChooseSource inserts pseudo-cards as section headers.
                // Its resolver loops on null or Card.getName().startsWith("--").
                // Filter by that exact VM rule before projecting a legal menu.
                if(a[2].Reference!=null && BotApi(a[2])=="ChooseSource"){
                    if(a[4].Int!=0 || offered.Any(v=>v.Reference==null ||
                            !g.Rt.IsInstance(v.Reference,"forge/game/card/Card")))
                        throw new HostDecisionGap("invalid ChooseSource menu");
                    offered=offered.Where(v=>!Name(v).StartsWith("--",StringComparison.Ordinal)).ToArray();
                    if(offered.Length==0)
                        throw new HostDecisionGap("empty ChooseSource menu");
                }
                var chosenEntity=offered.Length==0?default:Select("ChooseCards",offered,a[4].Int==0?1:0,1).FirstOrDefault();
                if(offered.Length==1 && a[4].Int==0)TrackSingleCopy(seat,a[2],chosenEntity);
                return Done(chosenEntity);
            case "declareAttackers":case "declareBlockers":
                TrainingCombat(seat,a[1],name=="declareAttackers");
                return Done();
            case "mulliganKeepHand":
                bool keep=Zone(seat,"Hand").Count(c=>B(c,"isLand")) is >=2 and <=5||a[1].Int>=2;
                return Yes(One("Mulligan",["mulligan","keep"],keep?1:0)==1);
            case "tuckCardsViaMulligan":
                return Done(Cards(Select("ChooseBottomCards",Items(a[0]),a[1].Int,a[1].Int)));
            case "chooseCardsToDiscardUnlessType":{
                // Forge permits an ordinary discard OR one card satisfying the
                // VM's type predicate. Never flatten these to a 1..N subset.
                var hand=Items(a[1]);
                int count=Math.Min(hand.Length,a[0].Int);
                if(count<0)throw new HostDecisionGap("negative discard count");
                var sa=a[3];
                var matching=Items(S("forge/game/card/CardLists","getValidCards",
                    "(Ljava/lang/Iterable;[Ljava/lang/String;Lforge/game/player/Player;Lforge/game/card/Card;Lforge/game/CardTraitBase;)Lforge/game/card/CardCollection;",
                    Cards(hand),a[2],C(sa,"getActivatingPlayer","()Lforge/game/player/Player;"),
                    C(sa,"getHostCard","()Lforge/game/card/Card;"),sa));
                if(count>1 && matching.Length>0 &&
                    One("ChooseMode",["discard:ordinary:"+count,"discard:matching-one"])==1)
                    return Done(Cards(Select("Discard",matching,1,1)));
                return Done(Cards(Select("Discard",hand,count,count)));
            }
            case "chooseCardsToDiscardToMaximumHandSize":
                return Done(Cards(Select("Discard",Zone(seat,"Hand"),a[0].Int,a[0].Int)));
            case "chooseCardsToDiscardFrom":
                return Done(Cards(Select("Discard",Items(a[2]),a[3].Int,a[4].Int)));
            case "chooseCardsToRevealFromHand":{
                var cards=Items(a[2]);
                var hand=Zone(seat,"Hand");
                if(cards.Any(card=>!hand.Any(x=>ReferenceEquals(card.Reference,x.Reference))) ||
                   cards.Select(card=>card.Reference).Distinct().Count()!=cards.Length)
                    throw new HostDecisionGap("reveal choices must belong to the acting hand");
                // Only this controller sees the offered cards. Forge applies the
                // reveal and notifies the other seat after the choice commits.
                // For a reveal effect (e.g. party size), do as much as
                // possible. Never relax the cardinality of an actual cost.
                var (least,most)=TrainingCodec.EffectBounds(cards.Length,a[0].Int,a[1].Int);
                return Done(Cards(Select("ChooseCards",cards,least,most)));
            }
            case "chooseCardsForCost":return Done(TrainingCostCards(seat,a));
            case "chooseCardsForEffect":{
                // Mandatory "as many as possible" is different from optional.
                // Do not let a decline-capable menu accept 0 < n < minimum.
                var pool=Items(a[0]);
                var (least,most)=TrainingCodec.EffectBounds(pool.Length,a[3].Int,a[4].Int);
                if(least>0 && a[5].Int!=0 && One("Confirm",["decline","choose"])==0)
                    return Done(Cards(Array.Empty<JValue>()));
                return Done(Cards(Select("ChooseCards",pool,least,most)));
            }
            case "chooseSomeType":case "chooseKeywordForPump":{
                bool type=name=="chooseSomeType";
                var textOptions=Items(a[type?2:0]);
                bool opt=type && a.Length==4 && a[3].Int!=0;
                var strings=textOptions.Select(v=>(type?"type:":"keyword:")+g.Rt.StringValue(v)).ToArray();
                var ids=TrainingAsk(seat,name,type?"ChooseType":"ChooseMode",strings,opt?0:1,
                    Math.Min(1,strings.Length),opt?Array.Empty<int>():[0]);
                return Done(ids.Length==0?default:textOptions[ids[0]]);
            }
            case "chooseColors":{
                // Each candidate is an entire admissible set. A color cannot repeat.
                var masks=OfferedColors(a[4]).Select(x=>C(x,"getColorMask","()B").Int).ToArray();
                var valid=TrainingCodec.ColorSets(masks,a[2].Int,a[3].Int);
                var setLabels=valid.Select(n=>"colors:"+string.Concat("WUBRG".Where((_,i)=>(n&(1<<i))!=0))).ToArray();
                return Done(S("forge/card/ColorSet","fromMask","(I)Lforge/card/ColorSet;",
                    JValue.I(valid[One("ChooseColor",setLabels)])));
            }
            case "announceRequirements":{
                // HeadlessDecisions already probes PayMana with X restored in a finally.
                // Supply both seats with the actual affordable set, holes included.
                string field=g.Rt.StringValue(a[3]);
                if(field!="X"){
                    if(field=="Exiled")throw new HostDecisionGap("requires staged exile payment");
                    return Done(a[2].Int<a[1].Int?default:g.Rt.BoxInt(Number(a[1].Int,a[2].Int)));
                }
                int X(int[] legal)=>legal[One("ChooseNumber",legal.Select(x=>"X:"+x).ToArray())];
                var human=announcedPayableX;
                var bot=botPayableX;
                var resource=botResourceX;
                try{
                    announcedPayableX=X;
                    botPayableX=(_,_,legal)=>X(legal.ToArray());
                    botResourceX=(_,_,lo,hi)=>Number(lo,hi);
                    return execute();
                }finally{
                    announcedPayableX=human;
                    botPayableX=bot;
                    botResourceX=resource;
                }
            }
            case "chooseSaToActivateFromOpeningHand":
                return Done(g.Rt.ListOf(Select("ChooseMode",Items(a[0]),0,Items(a[0]).Length)));
            case "choosePermanentsToSacrifice":case "choosePermanentsToDestroy":{
                var pool=Items(a[3]);
                var (least,most)=TrainingCodec.EffectBounds(pool.Length,a[1].Int,a[2].Int);
                return Done(Cards(Select(name=="choosePermanentsToSacrifice"?"Sacrifice":"ChooseCards",pool,least,most)));
            }
            case "chooseNewTargetsFor":{
                if(a.Length!=3 || a[0].Reference==null || (uint)a[2].Int>1)
                    throw new HostDecisionGap("invalid target replacement");
                var ability=a[0];
                var old=C(ability,"getTargets","()Lforge/game/spellability/TargetChoices;");
                // setupNewTargets (Forge M9445) handles each subability independently.
                // A copy preserves the original number of slots, including zero.
                if(a[2].Int!=0 && old.Reference!=null && B(ability,"usesTargeting") &&
                        !B(ability,"isDividedAsYouChoose")){
                    int slots=C(old,"size","()I").Int;
                    if(slots==0 && B(ability,"isTargetNumberValid"))return Done();
                    if(slots>1){
                        if(One("Confirm",["no","yes"],1)==0)return Done();
                        return Done(ReselectCopiedTargets(seat,ability,old,a[1]));
                    }
                }
                if(old.Reference==null || C(old,"size","()I").Int!=1 ||
                        B(ability,"isDividedAsYouChoose") || !B(ability,"usesTargeting"))
                    throw new HostDecisionGap("unsupported compound target replacement");
                // Forge uses the last flag for optional reselection. On decline
                // return null, without ever clearing the original TargetChoices.
                if(a[2].Int!=0 && One("Confirm",["no","yes"],1)==0)return Done();
                bool committed=false;
                try{
                    bool ok=SelectTargets(ability,1,a[1],[],chooseTarget:(_,legal)=>{
                        var alternatives=legal.Where(v=>C(old,"contains","(Ljava/lang/Object;)Z",v).Int==0).ToArray();
                        if(alternatives.Any(v=>TrainingLabel(seat,v) is "hidden" or "option" or "none"))
                            throw new HostDecisionGap("unverified replacement target visibility");
                        return alternatives.Length==0?default:Select("ChooseTargets",alternatives,1,1)[0];
                    });
                    if(!ok)return Done();
                    var chosen=C(ability,"getTargets","()Lforge/game/spellability/TargetChoices;");
                    if(chosen.Reference==null || C(chosen,"size","()I").Int!=1 ||
                        !B(ability,"isTargetNumberValid"))
                        throw new HostDecisionGap("target replacement cardinality");
                    committed=true;
                    return Done(chosen);
                }finally{
                    if(!committed)C(ability,"setTargets","(Lforge/game/spellability/TargetChoices;)V",old);
                }
            }
            case "specifyManaCombo":{
                if(a.Length!=4 || a[1].Reference==null || (uint)a[3].Int>1)
                    throw new HostDecisionGap("invalid mana combination");
                var allowed=OfferedColors(a[1]).Select(v=>C(v,"getColorMask","()B").Int).ToList();
                int amount=a[2].Int;
                bool distinct=a[3].Int!=0;
                if(amount<0 || (amount>0 && allowed.Count==0) || (distinct && amount>allowed.Count))
                    throw new HostDecisionGap("no legal mana allocation");
                var counts=new Dictionary<int,int>();
                for(int i=0;i<amount;i++){
                    int index=One("ChooseColor",TrainingCodec.ColorChoices(allowed.ToArray()));
                    int mask=allowed[index];
                    counts[mask]=counts.GetValueOrDefault(mask)+1;
                    if(distinct)allowed.RemoveAt(index);
                }
                if(counts.Values.Sum()!=amount)throw new HostDecisionGap("mana allocation total");
                return Done(g.Rt.MapOf(counts.Select(p=>new KeyValuePair<JValue,JValue>(
                    S("java/lang/Byte","valueOf","(B)Ljava/lang/Byte;",JValue.I(p.Key)),g.Rt.BoxInt(p.Value)))));
            }
            case "chooseTargetsFor":
                return Yes(SelectTargets(a[0],null,default,[],chooseNumber:(_,lo,hi)=>lo==hi?lo:Number(lo,hi),
                    chooseTarget:(_,legal)=>Select("ChooseTargets",legal,1,1)[0]));
            case "confirmAction":case "confirmTrigger":case "confirmPayment":case "confirmStaticApplication":
            case "chooseBinary":case "willPutCardOnTop":
                return Yes(One("Confirm",["no","yes"],1)==1);
            case "confirmReplacementEffect":
                return ConfirmCopyOrReplacement(seat,a[0]);
            case "chooseSingleStaticAbility":{
                // The candidate index addresses the exact offered VM ability.
                // Reveal only its host's seat-scoped label, never rules text or IDs.
                var rules=Items(a[0]);
                if(rules.Length==0)throw new HostDecisionGap("empty static ability domain");
                var modes=rules.Select(v=>"static:"+TrainingLabel(seat,
                    C(v,"getHostCard","()Lforge/game/card/Card;"))).ToArray();
                return Done(rules[One("ChooseMode",modes)]);
            }
            case "chooseCounterType":{
                // Only the offered CounterType values are legal. Return the
                // actual VM object (never the displayed name or a guessed enum).
                var types=Items(a[0]);
                if(types.Length==0)throw new HostDecisionGap("empty chooseCounterType domain");
                var names=types.Select(t=>"counter:"+OptionalText(C(t,"getName","()Ljava/lang/String;"))).ToArray();
                return Done(types[One("ChooseMode",names)]);
            }
            case "chooseNumberForKeywordCost":
                // addKeywordCost passes 1 as the structural cap, not an affordability witness.
                if(IsOffspring(a) && !CastingProbe(()=>OffspringPayable(a,seat)))
                    return Done(JValue.I(Number(0,0)));
                return Done(JValue.I(Number(0,a[4].Int)));
            case "chooseSingleReplacementEffect":{
                // Use the actual offered list, in order. Only the projected host
                // label is visible; the reply selects the exact effect by offset.
                var replacementOffers=Items(a[0]);
                if(replacementOffers.Length==0 ||
                   replacementOffers.Any(r=>r.Reference==null ||
                       !g.Rt.IsInstance(r.Reference,"forge/game/replacement/ReplacementEffect")))
                    throw new HostDecisionGap("invalid chooseSingleReplacementEffect domain");
                var replacementMenu=replacementOffers.Select(r=>"replacement:"+
                    TrainingCardLabel(seat,C(r,"getHostCard","()Lforge/game/card/Card;"))).ToArray();
                int replacementChoice=One("ChooseReplacement",replacementMenu);
                return Done(replacementOffers[replacementChoice]);
            }
            case "arrangeForScry":{
                // Look permission is local to this callback. Never enumerate
                // either library, record a persistent ID or update the other seat.
                var scryOffers=Items(a[0]);
                if(scryOffers.Any(c=>c.Reference==null ||
                    !g.Rt.IsInstance(c.Reference,"forge/game/card/Card")))
                    throw new HostDecisionGap("invalid arrangeForScry domain");
                var scryMenu=scryOffers.Select(c=>"scry:card:"+Name(c))
                    .Append("scry:bottom").ToArray();
                // TrainingCodec.Validate demands a complete, unique permutation.
                // One divider permits empty top, empty bottom, and duplicates by copy.
                var scryAnswer=TrainingAsk(seat,name,"OrderCards",scryMenu,
                    scryMenu.Length,scryMenu.Length,Enumerable.Range(0,scryMenu.Length).ToArray());
                int scryDivider=Array.IndexOf(scryAnswer,scryOffers.Length);
                if(scryDivider<0)throw new HostDecisionGap("missing scry divider");
                var scryTop=Cards(scryAnswer.Take(scryDivider).Select(i=>scryOffers[i]));
                var scryBottom=Cards(scryAnswer.Skip(scryDivider+1).Select(i=>scryOffers[i]));
                return Done(S("org/apache/commons/lang3/tuple/Pair","of",
                    "(Ljava/lang/Object;Ljava/lang/Object;)Lorg/apache/commons/lang3/tuple/Pair;",
                    scryTop,scryBottom));
            }
            case "arrangeForSurveil":{
                // This controller alone has permission to inspect the offered
                // top cards. No library offsets, persistent IDs or other cards.
                var peek=Items(a[0]);
                var menu=peek.Select(c=>"surveil:card:"+Name(c)).Append("surveil:graveyard").ToArray();
                // A complete permutation plus one divider encodes ordered
                // (top, moved) collections, including either empty side.
                var indices=TrainingAsk(seat,name,"OrderCards",menu,menu.Length,menu.Length,
                    Enumerable.Range(0,menu.Length).ToArray());
                int split=Array.IndexOf(indices,peek.Length);
                if(split<0)throw new HostDecisionGap("missing surveil divider");
                var top=Cards(indices.Take(split).Select(i=>peek[i]));
                var moved=Cards(indices.Skip(split+1).Select(i=>peek[i]));
                return Done(S("org/apache/commons/lang3/tuple/Pair","of",
                    "(Ljava/lang/Object;Ljava/lang/Object;)Lorg/apache/commons/lang3/tuple/Pair;",top,moved));
            }
            case "chooseNumber":
                if(a[2].Reference==null)return Done(JValue.I(Number(a[2].Int,a[3].Int)));
                var nums=Items(a[2]).Select(g.Rt.UnboxInt).ToArray();
                return Done(JValue.I(nums[One("ChooseNumber",nums.Select(n=>n.ToString()).ToArray())]));
            case "chooseColor":{
                // Retain Forge's order and the active payment plan's restricted
                // ColorSet. The VM expects the selected byte mask, not its index.
                if(a[2].Reference==null)throw new HostDecisionGap("missing chooseColor set");
                var masks=OfferedColors(a[2]).Select(c=>C(c,"getColorMask","()B")).ToArray();
                var domain=TrainingCodec.ColorChoices(masks.Select(m=>m.Int).ToArray());
                return Done(masks[One("ChooseColor",domain)]);
            }
            case "orderBlockers":case "orderAttackers":case "orderMoveToZoneList":
                var order=Items(a[name=="orderMoveToZoneList"?0:1]);
                return Done(Cards(Select("OrderCards",order,order.Length,order.Length)));
            case "orderSimultaneousSa":
                var triggers=Items(a[0]);
                return Done(g.Rt.ListOf(Select("OrderTriggers",triggers,triggers.Length,triggers.Length)));

            case "chooseModeForAbility":{
                var legalModes=TrainingSingleModes(a[0],LegalModes(Items(a[1])));
                int least=a[2].Int,most=a[3].Int;
                if(a[4].Int!=0){
                    // CharmEffect.chainAbilities sorts and clones each occurrence.
                    // Offer complete MULTISETS as single choices so an index never
                    // occurs twice in the answer, even for a repeated mode.
                    if(HasModeCosts(a[0],legalModes))
                        throw new HostDecisionGap("repeat modes with additional mana");
                    string Paw(JValue obj)=>OptionalText(C(obj,"getParam","(Ljava/lang/String;)Ljava/lang/String;",g.S("Pawprint")));
                    var weighted=C(a[0],"hasParam","(Ljava/lang/String;)Z",g.S("Pawprint")).Int!=0;
                    int Amount(JValue obj)=>int.TryParse(Paw(obj),out int value)&&value>0?value:
                        throw new HostDecisionGap("non-integer modal budget");
                    int budget=weighted?Amount(a[0]):most;
                    var costs=legalModes.Select(m=>weighted?Amount(m):1).ToArray();
                    var variantsByCount=TrainingCodec.RepeatingModes(costs,least,most,budget);
                    var sets=variantsByCount.Select(set=>"repeat:"+set.Sum(x=>costs[x])+":"+string.Join(",",set)).ToArray();
                    var chosenSet=variantsByCount[One("ChooseMode",sets)];
                    return Done(g.Rt.ListOf(chosenSet.Select(i=>legalModes[i]).ToArray()));
                }
                if(!HasModeCosts(a[0],legalModes))
                    return Done(g.Rt.ListOf(Select("ChooseMode",legalModes,least,most)));
                var combinations=AffordableModes(a[0],legalModes,least,most).ToArray();
                if(combinations.Length==0)throw new HostDecisionGap("no payable mode set");
                var menuLabels=combinations.Select((set,index)=>
                    "modes:"+index+":"+string.Join("+",set.Select(m=>TrainingLabel(seat,m)))).ToArray();
                return Done(g.Rt.ListOf(combinations[One("ChooseMode",menuLabels)]));
            }
            case "chooseSpellAbilitiesForEffect":{
                var abilities=Items(a[0]);
                var (least,most)=TrainingCodec.EffectBounds(abilities.Length,a[3].Int,a[3].Int);
                return Done(g.Rt.ListOf(Select("ChooseMode",abilities,least,most)));
            }
            case "chooseCardsForConvokeOrImprovise":
                return Done(ChooseTapReduction(a,seat));
            case "payCombatCost":
            case "payCostToPreventEffect":{
                var cost=a[name=="payCombatCost"?1:0];
                var spell=a[name=="payCombatCost"?2:1];
                var payer=g.Players[seat];
                if(!CanPayPart(cost,spell,payer,true))return Yes(false);
                var parts=Items(C(cost,"getCostParts","()Ljava/util/List;"));
                // Pure damage prevention costs already ask the payer once via
                // CostDamage.visit -> confirmPayment. Preserve damage prevention,
                // redirection and the Java payment result. No second prompt.
                if(name=="payCostToPreventEffect" && parts.Length==1 &&
                   parts[0].Reference?.ClassName=="forge/game/cost/CostDamage"){
                    var payers=a.Length==4 && a[3].Reference!=null ? Items(a[3]) : Array.Empty<JValue>();
                    if(!TrainingTargetedDamage(seat,Seat(C(spell,"getActivatingPlayer","()"+BotPlayer)),
                        BotParameter(spell,"UnlessPayer"),payers.Select(Seat).ToArray()))
                        throw new HostDecisionGap("unverified damage payer");
                    var controller=C(payer,"getController","()Lforge/game/player/PlayerController;");
                    return Done(PayResolvingCost(controller,cost,spell,default));
                }
                if(name=="payCostToPreventEffect" && parts.Length==1 &&
                   parts[0].Reference?.ClassName=="forge/game/cost/CostDraw"){
                    var payers=a.Length==4 && a[3].Reference!=null ? Items(a[3]) : Array.Empty<JValue>();
                    if(!TrainingClericDraw(seat,Seat(C(spell,"getActivatingPlayer","()"+BotPlayer)),
                        payers.Select(Seat).ToArray(),BotApi(spell),k=>BotParameter(spell,k)))
                        throw new HostDecisionGap("unverified draw payer");
                    var previousDraw=acceptDrawPayment;
                    bool asked=false;
                    try{
                        acceptDrawPayment=(part,sa,who,recipients)=>{
                            if(asked || !ReferenceEquals(sa.Reference,spell.Reference) || Seat(who)!=seat ||
                               recipients.Length!=1 || Seat(recipients[0])!=seat ||
                               C(part,"getAbilityAmount","("+SpellObject+")I",sa).Int!=1)
                                throw new HostDecisionGap("unverified draw cost");
                            asked=true;
                            return One("Confirm",["no","yes"],1)==1;
                        };
                        var controller=C(payer,"getController","()Lforge/game/player/PlayerController;");
                        return Done(PayResolvingCost(controller,cost,spell,default));
                    }finally{acceptDrawPayment=previousDraw;}
                }
                string[] acceptedParts={"CostPartMana","CostPayLife","CostDiscard","CostSacrifice","CostTapType","CostExile"};
                if(name=="payCostToPreventEffect" && parts.Length==1 &&
                    parts[0].Reference?.ClassName=="forge/game/cost/CostReveal"){
                    var part=parts[0];
                    var payers=a.Length==4 && a[3].Reference!=null ? Items(a[3]) : Array.Empty<JValue>();
                    if(!TrainingOptionalReveal(seat,Seat(C(spell,"getActivatingPlayer","()"+BotPlayer)),
                        payers.Select(Seat).ToArray(),BotApi(spell),k=>BotParameter(spell,k),
                        Items(C(part,"getRevealFrom","()Ljava/util/List;")).Select(v=>g.Rt.InspectEnumName(v)??"").ToArray(),
                        OptionalText(C(part,"getType","()Ljava/lang/String;")),
                        C(part,"getAbilityAmount","("+SpellObject+")I",spell).Int) ||
                        B(part,"payCostFromSource"))
                        throw new HostDecisionGap("unverified optional reveal");
                    // The VM's reveal path calls chooseCardsForCost with
                    // cancellation enabled. Let it prompt once and commit.
                    var controller=C(payer,"getController","()Lforge/game/player/PlayerController;");
                    return Done(PayResolvingCost(controller,cost,spell,default));
                }
                if(parts.Any(part=>!acceptedParts.Any(cls=>g.Rt.IsInstance(part.Reference!,"forge/game/cost/"+cls))))
                    throw new HostDecisionGap("unsupported optional resolving cost component");
                if(!B(cost,"isMandatory")&&One("Confirm",["no","yes"],1)==0)return Yes(false);
                // The controller's opt-in is not a payment. Return exactly
                // Forge's payment result and never debit mana or cards ourselves.
                var prevLife=acceptLifePayment;
                var prevInput=takesCostInput;
                var prevCards=pickCostCards;
                var prevGroup=pickCostGroup;
                try{
                    acceptLifePayment=(part,sa,who)=>Seat(who)==seat&&ReferenceEquals(sa.Reference,spell.Reference);
                    takesCostInput=who=>!checkingActions&&Seat(who)==seat;
                    pickCostCards=(title,domain,n)=>Select("PayCosts",domain,n,n);
                    pickCostGroup=(title,groups)=>One("PayCosts",groups);
                    var ctrl=C(payer,"getController","()Lforge/game/player/PlayerController;");
                    return Done(PayResolvingCost(ctrl,cost,spell,name=="payCombatCost"?a[3]:default));
                }finally{
                    acceptLifePayment=prevLife;
                    takesCostInput=prevInput;
                    pickCostCards=prevCards;
                    pickCostGroup=prevGroup;
                }
            }
            case "chooseOptionalCosts":
                var options=SupportedOptions(a[0],Items(a[1]),seat);
                var labels=options.Select((x,i)=>$"variant:{i} count:{x.Length}").ToArray();
                return Done(g.Rt.ListOf(options[One("PayCosts",labels)]));
            case "assignCombatDamage":
                return Done(TrainingCombatDamage(seat,a));
            case "reveal":TrainingReveal(seat,a);return Done();
            case "notifyOfValue":case "revealAnte":case "revealAISkipCards":case "revealUnsupported":
            case "autoPassCancel":case "awaitNextInput":case "cancelAwaitNextInput":return Done();
            case "playChosenSpellAbility":case "playSpellAbilityNoStack":case "playTrigger":
            case "playSaFromPlayEffect":case "orderAndPlaySimultaneousSa":
            case "payManaCost":case "applyManaToCost":case "getCostDecisionMaker":case "orderCosts":
                return execute();
            default:throw new HostDecisionGap("unimplemented training decision "+name);
        }
    }
}
