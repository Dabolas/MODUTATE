using System.Reflection;
using Planeswalker.ForgeAot;

internal static class TrainingHostChecks
{
    // Keep policy guard helpers private in the distributed library.
    static T Guard<T>(string name) where T : Delegate =>
        (typeof(HeadlessMatch).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new MissingMethodException(name)).CreateDelegate<T>();

    public static void Run()
    {
        Console.WriteLine($"Private named search: {NamedMenus()} checks passed.");
        int total = RuntimeAdapters() + TemporaryLook() + ExtraCosts() + RevealAndDraw();
        if (total != 97) throw new InvalidDataException("Incomplete training host regressions");
        Console.WriteLine($"Training host: {total} checks passed.");
        Console.WriteLine($"Private hand menus: {HandMenus()} checks passed.");
        Console.WriteLine($"Two-pile visibility: {Piles()} checks passed.");
    }

    static int NamedMenus()
    {
        var legal=Guard<Func<string[],JValue[],JValue[],JValue[],JValue,Func<JValue,JValue>,Func<JValue,string>,bool>>("TrainingNamedDomain");
        int n=0;
        void Check(string label,bool ok)
        {
            if(!ok)throw new InvalidDataException(label);
            ++n;
        }
        var rt=new JRuntime(new JProgram());
        var a=JValue.R(rt.String("A"));
        var a2=JValue.R(rt.String("A2"));
        var b=JValue.R(rt.String("B"));
        var stale=JValue.R(rt.String("same name, other zone"));
        string Name(JValue x)=>ReferenceEquals(x.Reference,b.Reference)?"Forest":"Plains";
        JValue[] zone=[a,b,a2];
        JValue[] shown=[b,a2,a];
        bool Allowed(string[] names,JValue[] views,JValue[] offered,JValue selected)=>
            legal(names,zone,views,offered,selected,v=>v,Name);
        Check("named copies, arbitrary reveal order",Allowed(["Plains"],shown,[a,a2],a));
        Check("reject absent name",!Allowed([],shown,[a,a2],a));
        Check("reject empty name",!Allowed([""],shown,[a,a2],a));
        Check("ambiguous source names",!Allowed(["Plains","Forest"],shown,[a,a2],a));
        Check("unrelated named card",!Allowed(["Forest"],shown,[a,a2],a));
        Check("filter bypass",!Allowed(["Plains"],shown,[a,b,a2],a));
        Check("stale physical copy",!Allowed(["Plains"],shown,[a,stale],a));
        Check("duplicate physical selection",!Allowed(["Plains"],shown,[a,a],a));
        Check("selection outside menu",!Allowed(["Plains"],shown,[a],a2));
        Check("absent reveal",!Allowed(["Plains"],[],[a,a2],a));
        Check("partial reveal",!Allowed(["Plains"],[a,a2],[a,a2],a));
        Check("stale reveal",!Allowed(["Plains"],[stale,b,a2],[a,a2],a));
        Check("duplicate reveal",!Allowed(["Plains"],[a,b,a],[a,a2],a));
        return n;
    }

    static int Piles()
    {
        var labels=Guard<Func<string,JValue[],JValue[],Func<JValue,string>,string[]>>("TrainingPileLabels");
        var rt=new JRuntime(new JProgram());
        var a=JValue.R(rt.String("A"));
        var b=JValue.R(rt.String("B"));
        int n=0;
        void Check(string label,bool ok)
        {
            if(!ok)throw new InvalidDataException(label);
            ++n;
        }
        string Hidden(JValue _) => throw new InvalidOperationException("private card read");
        string AOnly(JValue x) => ReferenceEquals(x.Reference,a.Reference) ? "A" : Hidden(x);
        var visible=labels("False",[b,a],[a],rt.StringValue);
        Check("public pile labels",visible.SequenceEqual(["pile:1:2:A / B","pile:2:1:A"]));
        Check("order within pile",visible.SequenceEqual(labels("False",[a,b],[a],rt.StringValue)));
        Check("both hidden",labels("True",[a],[b,a],Hidden).SequenceEqual(["pile:1:1:hidden","pile:2:2:hidden"]));
        Check("first hidden",labels("One",[b],[a],AOnly).SequenceEqual(["pile:1:1:hidden","pile:2:1:A"]));
        Check("empty pile",labels("True",[],[a],Hidden)[0]=="pile:1:0:hidden");
        try {labels("",[b],[a],Hidden);Check("unknown concealment",false);}
        catch(HostDecisionGap){++n;}
        return n;
    }

    static int HandMenus()
    {
        int n=0;
        void Check(string label,bool ok)
        {
            if(!ok)throw new InvalidDataException(label);
            ++n;
        }
        var rt=new JRuntime(new JProgram());
        var a=JValue.R(rt.String("A"));
        var b=JValue.R(rt.String("B"));
        var land=JValue.R(rt.String("Mountain"));
        var duplicateName=JValue.R(new JRuntime(new JProgram()).String("A"));
        var look=Guard<Func<Func<string,string>,Func<string,bool>,JValue[],JValue[],JValue[],JValue,
            Func<JValue,JValue>,Func<JValue,bool>,bool>>("TrainingHandExile");
        var options=new Dictionary<string,string>{
            ["ValidTgts"]="Opponent",["Chooser"]="You",["DefinedPlayer"]="Targeted",
            ["ChangeNum"]="1",["ChangeType"]="Card.nonLand",["Mandatory"]="True"
        };
        string Param(string key)=>options.GetValueOrDefault(key,"");
        bool Allowed(JValue[] views,JValue[] domain,JValue item)=>
            look(Param,options.ContainsKey,[a,b,land],views,domain,item,v=>v,
                c=>ReferenceEquals(c.Reference,land.Reference));
        JValue[] all=[land,a,b];
        Check("full reveal, unordered",Allowed(all,[b,a],a));
        Check("missing reveal",!Allowed([],[a,b],b));
        Check("only legal targets revealed",!Allowed([a,b],[a,b],b));
        Check("same name, changed object",!Allowed([duplicateName,b,land],[a,b],b));
        Check("substituted object",!Allowed(all,[duplicateName,b],b));
        Check("extra land",!Allowed(all,[land,b,a],a));
        Check("duplicate identity",!Allowed(all,[a,a],a));
        Check("stale selection",!Allowed(all,[a,b],duplicateName));
        Check("missing selection",!Allowed(all,[b],b));
        Check("same name, distinct objects",look(Param,options.ContainsKey,[a,duplicateName],
            [duplicateName,a],[a,duplicateName],a,v=>v,v=>false));
        foreach(var p in options.ToArray()){
            options.Remove(p.Key);
            Check("missing "+p.Key,!Allowed(all,[a,b],a));
            options.Add(p.Key,p.Value);
        }
        foreach(string flag in new[]{"NoLooking","NoLook","Random","RandomChange"}){
            options.Add(flag,"");
            Check(flag,!Allowed(all,[a,b],a));
            options.Remove(flag);
        }
        options.Add("Optional","True");
        Check("contradictory flags",!Allowed(all,[a,b],a));
        options.Remove("Mandatory");
        Check("optional full reveal",Allowed(all,[a,b],a));
        Check("optional partial reveal",!Allowed([a,b],[a,b],a));
        Check("optional stale selection",!Allowed(all,[a,b],duplicateName));
        Check("optional illegal domain",!Allowed(all,[a,b,land],land));
        options["Optional"]="False";
        Check("optional must be explicit",!Allowed(all,[a,b],a));
        options.Clear();
        options.Add("UnlessCost","Reveal<1/Giant>");
        options.Add("UnlessPayer","You");
        options.Add("UnlessSwitched","True");
        var reveal=Guard<Func<int,int,int[],string,Func<string,string>,string[],string,int,bool>>(
            "TrainingOptionalReveal");
        bool Pay(int seat,int active,int[] payers,string[] zones,string restriction="Giant",int count=1,
            string api="ImmediateTrigger")=>reveal(seat,active,payers,api,Param,zones,restriction,count);
        Check("seat one",Pay(1,1,[1],["Hand"]));
        Check("seat zero",Pay(0,0,[0],["Hand"]));
        Check("wrong activator",!Pay(1,0,[1],["Hand"]));
        Check("wrong payer",!Pay(0,0,[1],["Hand"]));
        Check("multiple payers",!Pay(1,1,[1,0],["Hand"]));
        Check("wrong zone",!Pay(1,1,[1],["Library"]));
        Check("mixed zones",!Pay(1,1,[1],["Hand","Library"]));
        Check("different restriction",!Pay(1,1,[1],["Hand"],"Card"));
        Check("different quantity",!Pay(1,1,[1],["Hand"],count:2));
        Check("different API",!Pay(1,1,[1],["Hand"],api:"Draw"));
        foreach(var p in options.ToArray()){
            options.Remove(p.Key);
            Check("missing "+p.Key,!Pay(1,1,[1],["Hand"]));
            options.Add(p.Key,p.Value);
        }
        for(int size=0;size<=3;++size)
            for(int party=0;party<=4;++party){
                int available=Math.Min(size,party);
                Check("reveal as much as possible",TrainingCodec.EffectBounds(size,party,party)==(available,available));
            }
        foreach(var (lower,upper) in new[]{(-1,1),(2,1)}){
            try {TrainingCodec.EffectBounds(1,lower,upper);Check("invalid reveal bounds",false);}
            catch(HostDecisionGap){++n;}
        }
        return n;
    }

    static int RuntimeAdapters()
    {
        var vm = new JRuntime(new JProgram());
        const string Multi="com/google/common/collect/Multiset";
        const string Hash="com/google/common/collect/HashMultiset";
        JValue Str(string? value) => JValue.R(value is null ? null : vm.String(value));
        int Contains(string? text,string? part) => vm.InvokeSynchronous(
            "org/apache/commons/lang3/StringUtils","containsIgnoreCase",
            "(Ljava/lang/CharSequence;Ljava/lang/CharSequence;)Z",default,
            new[]{Str(text),Str(part)},"invokestatic").Int;
        var bag=vm.InvokeSynchronous(Hash,"create","()L"+Hash+";",default,Array.Empty<JValue>(),"invokestatic");
        int Call(string method,string desc,params JValue[] argv) =>
            vm.InvokeSynchronous(Multi,method,desc,bag,argv,"invokeinterface").Int;
        int checks=0;
        void Check(string name, int result, int expected)
        {
            if (result!=expected) throw new Exception(name+": "+result+" != "+expected);
            checks++;
        }
        var flying=Str("Flying");
        const string Description="Create two 1/1 white Human creature tokens.\nAdamant \u2014 If at least three white mana was spent";
        const string Unary="(Ljava/lang/Object;)Z";
        Check("ELD U+2014",Contains(Description,"Create"),1);
        Check("ELD no-match",Contains(Description,"fight"),0);
        Check("case-insensitive ASCII",Contains("rather than crEaTE more","Create"),1);
        Check("mixed script",Contains("中文 é\u2014CrEaTe!","É\u2014create"),1);
        Check("nontrivial fold",Contains("x\u0130y","I"),1);
        Check("Greek final sigma",Contains("x\u03C2","\u03A3"),1);
        Check("supplementary case",Contains("x\U00010428Y","\U00010400y"),1);
        Check("no multi-character expansion",Contains("Straße","STRASSE"),0);
        Check("null text",Contains(null,""),0);
        Check("null needle",Contains("x",null),0);
        Check("empty text",Contains("","x"),0);
        Check("empty needle",Contains("x",""),1);
        Check("both empty",Contains("",""),1);
        Check("absent",Call("remove",Unary,flying),0);
        Check("existing add",Call("add","(Ljava/lang/Object;I)I",flying,JValue.I(2)),0);
        Check("second counter",Call("add",Unary,Str("Trample")),1);
        Check("first removal",Call("remove",Unary,flying),1);
        Check("one remains",Call("count","(Ljava/lang/Object;)I",flying),1);
        Check("remaining size",Call("size","()I"),2);
        Check("concrete dispatch",vm.InvokeSynchronous(Hash,"remove",Unary,bag,new[]{flying},"invokevirtual").Int,1);
        Check("last copy disappears",Call("contains",Unary,flying),0);
        Check("repeat false",Call("remove",Unary,flying),0);
        Check("other key survives",Call("contains",Unary,Str("Trample")),1);
        Check("old two-argument overload",Call("remove","(Ljava/lang/Object;I)I",Str("Trample"),JValue.I(3)),1);
        Check("zero after removal",Call("isEmpty","()Z"),1);
        Check("null key add",Call("add",Unary,JValue.R(null)),1);
        Check("null key removal",Call("remove",Unary,JValue.R(null)),1);
        Check("null key gone",Call("remove",Unary,JValue.R(null)),0);
        return checks;
    }

    static int TemporaryLook()
    {
        var rt = new JRuntime(new JProgram());
        var policy=Guard<Func<Func<string,string>,Func<string,bool>,JValue[],JValue[],JValue,bool>>("TrainingTriggeredTopThree");
        var argsMap=new Dictionary<string,string> {
            ["WithMayLook"]="True",["ExileFaceDown"]="True",["DestinationZone"]="Exile",
            ["DestinationZone2"]="Graveyard",["ChangeValid"]="Card",["SkipReorder"]="True",["RememberChanged"]="True"
        };
        var top=new[]{JValue.R(rt.String("A")),JValue.R(rt.String("B")),JValue.R(rt.String("C"))};
        var sameName=JValue.R(new JRuntime(new JProgram()).String("A"));
        int checks=0;
        void Verify(string scenario,bool expected,JValue[] current,JValue[] domain,JValue offered){
            bool result=policy(k=>argsMap.GetValueOrDefault(k,""),argsMap.ContainsKey,current,domain,offered);
            if(result!=expected)throw new Exception(scenario);
            checks++;
        }
        Verify("all",true,top,top,top[0]);
        Verify("permutation",true,top,[top[2],top[1],top[0]],top[2]);
        Verify("short library",true,[top[0]],[top[0]],top[0]);
        Verify("empty",false,[],[],default);
        Verify("expanded",false,top,[..top,sameName],top[2]);
        Verify("too many",false,[..top,sameName],[..top,sameName],top[2]);
        Verify("incomplete",false,top,[top[1],top[2]],top[1]);
        Verify("same name, different reference",false,top,[sameName,top[1],top[2]],top[1]);
        Verify("fourth offered",false,top,top,sameName);
        Verify("duplicate",false,top,[top[0],top[0],top[2]],top[0]);
        foreach(var kv in new Dictionary<string,string>(argsMap)){
            argsMap[kv.Key]="False";
            Verify("wrong "+kv.Key,false,top,top,top[1]);
            argsMap[kv.Key]=kv.Value;
        }
        foreach(var flag in new[]{"NoLook","NoLooking","Random","RandomChange","SourceZone","Chooser","ValidTgts","ChangeNum"}){
            argsMap[flag]="";
            Verify("reject "+flag,false,top,top,top[1]);
            argsMap.Remove(flag);
        }
        return checks;
    }

    static int ExtraCosts()
    {
        var rt = new JRuntime(new JProgram());
        var damage=Guard<Func<int,int,string,int[],bool>>("TrainingTargetedDamage");
        var quote=Guard<Func<bool,JValue[],Func<JValue,bool>,Func<JValue,bool>,bool>>("TrainingNeedsTargetQuote");
        int checks=0;
        void Check(string name,bool expected,bool value)
        {
            if(expected!=value) throw new Exception(name);
            checks++;
        }
        Check("pay seat 1",true,damage(1,0,"Targeted",[1]));
        Check("pay seat 0",true,damage(0,1,"Targeted",[0]));
        Check("reject invalid seat",false,damage(2,-1,"Targeted",[2]));
        Check("reject self paying caster",false,damage(0,0,"Targeted",[0]));
        Check("reject ambiguous payer",false,damage(0,1,"Targeted",[0,1]));
        Check("reject absent payer",false,damage(1,0,"Targeted",[]));
        Check("reject wrong seat",false,damage(1,0,"Targeted",[0]));
        Check("reject non-targeted",false,damage(1,0,"Each",[1]));
        var taxed=JValue.R(rt.String("taxed"));
        var ordinary=JValue.R(rt.String("ordinary"));
        var privateZone=JValue.R(rt.String("private"));
        bool Public(JValue v) => !ReferenceEquals(v.Reference,privateZone.Reference);
        bool Raise(JValue v) {
            if(!Public(v))throw new Exception("private zone tax probe");
            return ReferenceEquals(v.Reference,taxed.Reference);
        }
        Check("existing spell tax",true,quote(true,[ordinary],Public,Raise));
        Check("host short circuit",true,quote(true,[taxed],v=>throw new Exception(),Raise));
        Check("surcharge permanent first",true,quote(false,[taxed,ordinary],Public,Raise));
        Check("surcharge permanent last",true,quote(false,[ordinary,taxed],Public,Raise));
        Check("no board surcharge",false,quote(false,[ordinary],Public,Raise));
        Check("empty legal domain",false,quote(false,[],Public,Raise));
        Check("do not inspect private",false,quote(false,[privateZone],Public,Raise));
        Check("private mixed",true,quote(false,[privateZone,taxed],Public,Raise));
        return checks;
    }

    static int RevealAndDraw()
    {
        var rt=new JRuntime(new JProgram());
        var hand=Guard<Func<int,JValue[],JValue[],JValue[],JValue,string[],Func<JValue,string>,Func<JValue,bool>,bool>>("TrainingVisibleImprints");
        var draw=Guard<Func<int,int,int[],string,Func<string,string>,bool>>("TrainingClericDraw");
        var a=JValue.R(rt.String("A"));
        var b=JValue.R(rt.String("B"));
        var land=JValue.R(rt.String("Mountain"));
        var x=JValue.R(new JRuntime(new JProgram()).String("A"));
        JValue[] cards=[a,b,land];
        string[] reveals=["0:Hand:B","0:Hand:A","0:Hand:Mountain"];
        string Name(JValue value)=>rt.StringValue(value);
        bool Creature(JValue value)=>!ReferenceEquals(value.Reference,land.Reference);
        int n=0;
        void Check(string name,bool expected,bool value)
        {
            if(expected!=value)throw new Exception(name);
            ++n;
        }
        Check("reveal/exile",true,hand(1,cards,cards,[b,a],a,reveals,Name,Creature));
        Check("opposite seat",true,hand(0,[a],[a],[a],a,["1:Hand:A"],Name,Creature));
        Check("invalid seat",false,hand(2,cards,cards,[a],a,reveals,Name,Creature));
        Check("same name in another zone",false,hand(1,cards,cards,[x],x,reveals,Name,Creature));
        Check("not imprinted",false,hand(1,cards,[a],[b],b,reveals,Name,Creature));
        Check("noncreature",false,hand(1,cards,cards,[land],land,reveals,Name,Creature));
        Check("not in menu",false,hand(1,cards,cards,[b],a,reveals,Name,Creature));
        Check("mixed unauthorized domain",false,hand(1,cards,cards,[a,x],a,reveals,Name,Creature));
        Check("duplicated entity",false,hand(1,cards,cards,[a,a],a,reveals,Name,Creature));
        Check("no reveal",false,hand(1,cards,cards,[a],a,[],Name,Creature));
        Check("partial reveal",false,hand(1,cards,cards,[a],a,["0:Hand:A"],Name,Creature));
        Check("wrong viewer",false,hand(0,cards,cards,[a],a,reveals,Name,Creature));
        Check("hand changed",false,hand(1,[a,b],cards,[a],a,reveals,Name,Creature));
        Check("expired object",false,hand(1,[x,b,land],cards,[a],a,reveals,Name,Creature));
        var options=new Dictionary<string,string>{
            ["UnlessPayer"]="You",["Defined"]="You",["UnlessCost"]="Draw<1/You>",
            ["UnlessSwitched"]="True",["LifeAmount"]="1",["ConditionPresent"]="Creature.Cleric",
            ["ConditionDefined"]="TriggeredCardLKICopy",["ConditionCompare"]="EQ1"
        };
        string Param(string key)=>options.GetValueOrDefault(key,"");
        Check("draw for seat 0",true,draw(0,0,[0],"LoseLife",Param));
        Check("draw for seat 1",true,draw(1,1,[1],"LoseLife",Param));
        Check("draw wrong activator",false,draw(1,0,[1],"LoseLife",Param));
        Check("draw wrong seat",false,draw(0,0,[1],"LoseLife",Param));
        Check("draw two payers",false,draw(0,0,[1,0],"LoseLife",Param));
        Check("draw unexpected API",false,draw(0,0,[0],"Draw",Param));
        foreach(var kv in new Dictionary<string,string>(options)){
            options.Remove(kv.Key);
            Check("draw missing "+kv.Key,false,draw(0,0,[0],"LoseLife",Param));
            options[kv.Key]=kv.Value;
        }
        return n;
    }
}

internal static class TemporalInterventionChecks
{
    public static void Run(Planeswalker.ForgeConsole.CardDatabase db, byte[] types, byte[] messages)
    {
        static string[] Forty(string land,string spell) =>
            Enumerable.Repeat(land,20).Concat(Enumerable.Repeat(spell,20)).ToArray();
        var a=Forty("Swamp","Temporal Intervention");
        var b=Forty("Forest","Hill Giant");
        for(int seat=0;seat<2;seat++)
        {
            bool targeted=false, resolved=false;
            int[] Exchange(TrainingDecision d)
            {
                if(!resolved && d.Kind=="ChooseTargets")
                {
                    if(d.Seat!=seat || !d.Candidates.SequenceEqual(new[]{"seat:"+(1-seat)}))
                        throw new InvalidOperationException("Expected opponent only: "+string.Join(",",d.Candidates));
                    targeted=true;
                }
                if(targeted && d.Visible is TrainingObservation o &&
                   o.players[seat].graveyard.Contains("Temporal Intervention") &&
                   o.players[1-seat].graveyard.Contains("Hill Giant"))
                    resolved=true;
                return d.Suggested;
            }
            HeadlessMatch.Train(db,types,messages,seat==0?[a,b]:[b,a],89700L,seat,["external","external"],Exchange);
            if(!targeted || !resolved)
                throw new InvalidOperationException($"Temporal Intervention seat {seat}: target={targeted}, discard={resolved}");
            Console.WriteLine($"Temporal Intervention seat {seat}: only seat {1-seat} legal, opposing nonland discarded.");
        }
    }
}
