using System;
using Planeswalker.ForgeAot;

public static class MatcherFunctionRegression
{
    public static void Run(string root,Action<bool,string> check)
    {
        // Same erased Function.apply and instantiated MatchResult signature as
        // SacrificeEffect.M3707/M3709. No card database or generated catalog needed.
        const string type="regression/RegexCallback", matcher="java/util/regex/Matcher";
        const string signature="(Ljava/util/regex/MatchResult;)Ljava/lang/String;";
        const string factory="()Ljava/util/function/Function;";
        var site=new JLambdaSite("test",factory,type+"$1","java/util/function/Function","apply",
            "(Ljava/lang/Object;)Ljava/lang/Object;",signature,type,"invoke",signature,6,[],[]);
        var program=new JProgram();
        var cls=new JClass(type,"java/lang/Object",[],1);
        cls.Add(new JMethod(1,type,"create",factory,9,0,1,[],(r,f)=>
            f.Pc==0?r.DynamicCall(f,site.Id,factory,1):JStep.Return(f.Pop())));
        program.Add(cls);
        program.Add(JRuntime.LambdaClass(site));
        program.LambdaSites.Add(site.Id,site);
        var rt=new JRuntime(program);
        JValue S(string text)=>JValue.R(rt.String(text));
        JValue Matcher(string pattern,string text)
        {
            var compiled=rt.InvokeSynchronous("java/util/regex/Pattern","compile",
                "(Ljava/lang/String;)Ljava/util/regex/Pattern;",default,[S(pattern)],"invokestatic");
            return rt.InvokeSynchronous("java/util/regex/Pattern","matcher",
                "(Ljava/lang/CharSequence;)Ljava/util/regex/Matcher;",compiled,[S(text)]);
        }
        Func<JValue,JValue> callback=arg=>{
            var group=rt.InvokeSynchronous("java/util/regex/MatchResult","group","()Ljava/lang/String;",arg,[],"invokeinterface");
            return rt.InvokeSynchronous("java/lang/String","toLowerCase","()Ljava/lang/String;",group,[]);
        };
        int calls=0;
        rt.Bind(type,"invoke",signature,(r,s,a)=>{calls++;return JHostResult.Complete(callback(a[0]));});
        var function=rt.InvokeSynchronous(type,"create",factory,default,[],"invokestatic");
        string Apply(JValue m,JValue fn)=>rt.StringValue(rt.InvokeSynchronous(matcher,"replaceAll",
            "(Ljava/util/function/Function;)Ljava/lang/String;",m,[fn]));
        void Reject(string fault,Action attempt)
        {
            try{attempt();check(false,"missing "+fault);}
            catch(JavaFault ex){check(ex.Value.ClassName==fault,"expected "+fault+" got "+ex.Value.ClassName);}
        }
        var offer=Matcher(@"\b(?:Creature|Artifact)\b","Sacrifice Creature, Artifact or Creaturely.");
        rt.InvokeSynchronous(matcher,"find","()Z",offer,[]);
        check(Apply(offer,function)=="Sacrifice creature, artifact or Creaturely."&&calls==2,
              "reset, dynamic MatchResult callback and case conversion");
        check(Apply(Matcher("A","B"),function)=="B"&&calls==2,"no callback without match");
        callback=_=>S(@"[$1]\$");
        check(Apply(Matcher("(a)","axa"),function)=="[a]$x[a]$","capture and escaped replacement");
        callback=_=>S("-");
        check(Apply(Matcher("","ab"),function)=="-a-b-","zero-width progression");
        Reject("java/lang/NullPointerException",()=>Apply(Matcher("a","b"),default));
        callback=_=>default;
        Reject("java/lang/NullPointerException",()=>Apply(Matcher("a","a"),function));
        callback=arg=>{rt.InvokeSynchronous(matcher,"find","()Z",arg,[]);return S("x");};
        Reject("java/util/ConcurrentModificationException",()=>Apply(Matcher("a","aa"),function));
    }
}
