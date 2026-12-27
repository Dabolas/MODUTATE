using Planeswalker.ForgeAot;

// No engine references, VM ids, deck recipes, order of either library or setup RNG
// are representable on the public wire. Card addresses are per-frame array offsets.
public sealed record TrainingObservation(int seat,int turn,string phase,int active,int priority,
    TrainingSide[] players,string[] stack,string[] revealed);
public sealed record TrainingSide(int seat,int life,int handCount,int libraryCount,int mana,
    string[] hand,TrainingPermanent[] battlefield,string[] graveyard,string[] exile,string[] command);
public sealed record TrainingPermanent(string name,bool tapped,bool sick,int damage,int power,int toughness);

// One ledger per match. A reveal is evidence for its recipient only, never an
// endorsement to follow a hidden object through a move or a shuffle.
public sealed class TrainingKnowledge
{
    sealed record Entry(int Owner,string Zone,object[] Snapshot,string[] Names);
    readonly List<Entry>[] entries={new(),new()};

    static void Check(int seat) {
        if((uint)seat>1) throw new ArgumentOutOfRangeException(nameof(seat));
    }

    internal void Remember(int viewer,int owner,string zone,JValue[] state,string[] names) {
        Check(viewer); Check(owner);
        if(zone is not ("Hand" or "Library")) return;
        entries[viewer].Add(new Entry(owner,zone,state.Select(x=>(object)x.Reference!).ToArray(),
            names.OrderBy(name=>name,StringComparer.Ordinal).ToArray()));
    }

    public void Invalidate(int owner,string zone) {
        Check(owner);
        foreach(var list in entries) list.RemoveAll(e=>e.Owner==owner && e.Zone==zone);
    }

    internal string[] Read(int viewer,Func<int,string,JValue[]> current) {
        Check(viewer);
        var list=entries[viewer];
        if(list.Count==0) return Array.Empty<string>();
        // Compare only within the audit boundary. Drop even partial knowledge on
        // an untracked zone change. The observer is never given positional hints.
        list.RemoveAll(e=>{
            var now=current(e.Owner,e.Zone);
            if(now.Length!=e.Snapshot.Length) return true;
            for(int i=0;i<now.Length;i++)
                if(!ReferenceEquals(now[i].Reference,e.Snapshot[i])) return true;
            return false;
        });
        return list.SelectMany(e=>e.Names.Select(n=>e.Owner+":"+e.Zone+":"+n))
            .OrderBy(s=>s,StringComparer.Ordinal).ToArray();
    }
}

public sealed partial class HeadlessMatch
{
    readonly TrainingKnowledge trainingKnowledge=new();
    readonly bool[] trainingProbed=new bool[2];
    public int TrainingDifferentials {get; private set;}

    void TrainingReveal(int seat,JValue[] args)
    {
        if(checkingActions || args.Length!=5 || args[0].Reference==null) return;
        var owner=Seat(args[2]);
        // The CardView overload cannot establish object lifetime. Fail closed.
        if(owner<0 || args[1].Reference==null) return;
        var zone=g.Rt.InspectEnumName(args[1]);
        if(zone is not ("Hand" or "Library")) return;
        var state=Zone(owner,zone);
        var names=Items(args[0]).Where(c=>c.Reference!=null &&
            state.Any(t=>ReferenceEquals(t.Reference,c.Reference))).Select(Name).ToArray();
        if(names.Length!=0) trainingKnowledge.Remember(seat,owner,zone,state,names);
    }

    string TrainingVisibleName(JValue c)=>c.Reference==null ? "unknown" :
        B(c,"isFaceDown") ? "face-down" : Name(c);

    TrainingPermanent TrainingPermanentView(JValue c) {
        bool faceDown=B(c,"isFaceDown");
        bool creature=!faceDown && B(c,"isCreature");
        return new TrainingPermanent(faceDown?"face-down":Name(c),B(c,"isTapped"),
            creature && B(c,"isSick"),C(c,"getDamage","()I").Int,
            creature?C(c,"getNetPower","()I").Int:0,creature?C(c,"getNetToughness","()I").Int:0);
    }

    public TrainingObservation ProjectFor(int seat,TrainingKnowledge knowledge)
    {
        if((uint)seat>1 || g.Players.Count!=2 || !ReferenceEquals(knowledge,trainingKnowledge))
            throw new HostDecisionGap("InformationLeak invalid seat/knowledge binding");
        TrainingSide Side(int i) => new TrainingSide(i,g.Life(i),g.Count(i,"Hand"),g.Count(i,"Library"),
            g.ManaCount(i),i==seat?Zone(i,"Hand").Select(Name).ToArray():Array.Empty<string>(),
            Zone(i,"Battlefield").Select(TrainingPermanentView).ToArray(),
            Zone(i,"Graveyard").Select(TrainingVisibleName).ToArray(),
            Zone(i,"Exile").Select(TrainingVisibleName).ToArray(),
            Zone(i,"Command").Where(c=>B(c,"getRenderForUI")).Select(TrainingVisibleName).ToArray());
        var stack=Items(g.Stack).Select(e=>{
            var ability=C(e,"getSpellAbility","()Lforge/game/spellability/SpellAbility;");
            return TrainingVisibleName(C(ability,"getHostCard","()Lforge/game/card/Card;"));
        }).ToArray();
        return new TrainingObservation(seat,C(g.Phase,"getTurn","()I").Int,
            opening?"MULLIGAN":g.Rt.InspectEnumName(C(g.Phase,"getPhase","()Lforge/game/phase/PhaseType;"))??"",
            Seat(C(g.Phase,"getPlayerTurn","()Lforge/game/player/Player;")),
            Seat(C(g.Phase,"getPriorityPlayer","()Lforge/game/player/Player;")),
            new[]{Side(0),Side(1)},stack,knowledge.Read(seat,Zone));
    }

    string TrainingCardLabel(int seat,JValue card)
    {
        if(card.Reference==null) return "unknown";
        var zone=g.Rt.GetField(card,"forge/game/card/Card","currentZone","Lforge/game/zone/Zone;");
        if(zone.Reference==null) return "hidden";
        var key=g.Rt.InspectEnumName(g.Rt.GetField(zone,"forge/game/zone/Zone","zoneType",
            "Lforge/game/zone/ZoneType;"));
        if(key=="Stack") return "Stack:"+TrainingVisibleName(card);
        if(key is not ("Hand" or "Battlefield" or "Graveyard" or "Exile" or "Command")) return "hidden";
        for(int owner=0;owner<2;owner++){
            if(key=="Hand" && owner!=seat) continue;
            if(!ReferenceEquals(g.Zone(owner,key).Reference,zone.Reference)) continue;
            var rows=Zone(owner,key);
            int position=0;
            foreach(var row in rows){
                if(key=="Command" && !B(row,"getRenderForUI")) continue;
                if(ReferenceEquals(row.Reference,card.Reference))
                    return key+":"+owner+":"+position+":"+(key=="Hand"?Name(card):TrainingVisibleName(card));
                position++;
            }
        }
        return "hidden";
    }

    string TrainingLabel(int seat,JValue obj)
    {
        if((uint)seat>1) throw new HostDecisionGap("InformationLeak invalid observer");
        if(obj.Reference==null) return "none";
        if(Seat(obj) is int i && i>=0) return "seat:"+i;
        if(g.Rt.IsInstance(obj.Reference,"forge/game/card/Card")) return TrainingCardLabel(seat,obj);
        if(g.Rt.IsInstance(obj.Reference,"forge/game/spellability/SpellAbility")){
            var host=C(obj,"getHostCard","()Lforge/game/card/Card;");
            return TrainingCardLabel(seat,host);
        }
        // The index of a legitimate option in the current menu is still actionable.
        // Never serialize arbitrary toString(), internal names, addresses or text.
        return "option";
    }

    string[] TrainingPriorityOptions(int seat,List<JValue> legal)=>legal.Select(a=>
        (B(a,"isLandAbility")?"land:":B(a,"isManaAbility")?"mana:":B(a,"isSpell")?"cast:":"ability:")
        +TrainingLabel(seat,a)).ToArray();

    void TrainingDifferential(int seat,Func<string[]> candidates)
    {
        if(trainingProbed[seat]) return;
        int opp=1-seat;
        var hand=Zone(opp,"Hand");
        var library=Zone(opp,"Library");
        var ownLibrary=Zone(seat,"Library");
        if(hand.Length==0 || library.Length<2 || ownLibrary.Length<2 ||
            trainingKnowledge.Read(seat,Zone).Length!=0) return;
        // Use the real runtime. No GameAction, shuffle, move event, choice or
        // random draw is emitted. Restore the original collection and back links.
        byte[] Encode() => System.Text.Encoding.UTF8.GetBytes(Newtonsoft.Json.JsonConvert.SerializeObject(
            new { view=ProjectFor(seat,trainingKnowledge), candidates=candidates() }));
        var baseline=Encode();
        var undo=new Stack<Action>();
        void Patch(JValue receiver,string type,string field,string descriptor,JValue next){
            var previous=g.Rt.GetField(receiver,type,field,descriptor);
            undo.Push(()=>g.Rt.PutField(receiver,type,field,descriptor,previous));
            g.Rt.PutField(receiver,type,field,descriptor,next);
        }
        void SwapZone(int owner,string key,JValue[] cards) {
            Patch(g.Zone(owner,key),"forge/game/zone/Zone","cardList",
                "Lforge/game/card/CardCollection;",Cards(cards.Reverse()));
        }
        try{
            int changed=Array.FindIndex(library,c=>Name(c)!=Name(hand[0]));
            if(changed<0) changed=0;
            (hand[0],library[changed])=(library[changed],hand[0]);
            SwapZone(opp,"Hand",hand);
            SwapZone(opp,"Library",library);
            SwapZone(seat,"Library",ownLibrary);
            Patch(hand[0],"forge/game/card/Card","currentZone","Lforge/game/zone/Zone;",g.Zone(opp,"Hand"));
            Patch(library[changed],"forge/game/card/Card","currentZone","Lforge/game/zone/Zone;",g.Zone(opp,"Library"));
            if(!ReferenceEquals(Zone(opp,"Hand").Last().Reference,hand[0].Reference)
                || !ReferenceEquals(Zone(opp,"Library").First().Reference,library.Last().Reference)
                || !ReferenceEquals(Zone(seat,"Library").First().Reference,ownLibrary.Last().Reference))
                throw new HostDecisionGap("InformationLeak differential perturbation not applied");
            if(!baseline.SequenceEqual(Encode()))
                throw new HostDecisionGap("InformationLeak ProjectFor/candidate differential");
        } finally { while(undo.Count!=0) undo.Pop()(); }
        if(!baseline.SequenceEqual(Encode()))
            throw new HostDecisionGap("InformationLeak post-restore differential");
        trainingProbed[seat]=true;
        TrainingDifferentials++;
    }

    void VerifyTrainingProjection(int seat,Func<string[]> candidateFactory)=>TrainingDifferential(seat,candidateFactory);
}
