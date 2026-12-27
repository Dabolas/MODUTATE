using Planeswalker.ForgeAot;

public static class PartyBindingsRegression
{
    public static void Run(string root,Action<bool,string> check)
    {
        var rt=new JRuntime(new JProgram());
        const string guava="com/google/common/collect/", list=guava+"ArrayListMultimap";
        JValue Static(string cls,string name,string desc,params JValue[] args)=>
            rt.InvokeSynchronous(cls,name,desc,default,args,"invokestatic");
        JValue Call(string cls,string name,string desc,JValue obj,params JValue[] args)=>
            rt.InvokeSynchronous(cls,name,desc,obj,args,"invokeinterface");
        JValue S(string text)=>JValue.R(rt.String(text));
        int Size(JValue view)=>Call("java/util/Map","size","()I",view).Int;
        var m=Static(list,"create","()L"+list+";");
        var map=Static(guava+"Multimaps","asMap","(L"+guava+"ListMultimap;)Ljava/util/Map;",m);
        check(Size(map)==0,"empty map");
        void Add(string key,string value)=>Call(guava+"Multimap","put","(Ljava/lang/Object;Ljava/lang/Object;)Z",m,S(key),S(value));
        Add("Warrior","a");
        Add("Warrior","b");
        Add("Cleric","b");
        check(Size(map)==2,"view tracks keys, not entries");
        var values=Call("java/util/Map","get","(Ljava/lang/Object;)Ljava/lang/Object;",map,S("Warrior"));
        check(Call("java/util/Collection","size","()I",values).Int==2,"party candidates retained");
        Call("java/util/Map","remove","(Ljava/lang/Object;)Ljava/lang/Object;",map,S("Warrior"));
        check(Size(map)==1 && Call(guava+"Multimap","size","()I",m).Int==1,"live view write-through");
        bool Prime(int n)=>Static("com/google/common/math/IntMath","isPrime","(I)Z",JValue.I(n)).Int!=0;
        foreach(int x in new[]{0,1,4,9,25,121,2147395600})check(!Prime(x),"non-prime "+x);
        foreach(int x in new[]{2,3,5,97,2147483647})check(Prime(x),"prime "+x);
        try{Prime(-1);check(false,"negative argument accepted");}
        catch(JavaFault ex){check(ex.Value.ClassName=="java/lang/IllegalArgumentException","negative argument");}
        try{Static("java/util/Map$Entry","comparingByValue","(Ljava/util/Comparator;)Ljava/util/Comparator;",default(JValue));
            check(false,"null comparator accepted");}
        catch(JavaFault ex){check(ex.Value.ClassName=="java/lang/NullPointerException","null comparator");}
    }
}
