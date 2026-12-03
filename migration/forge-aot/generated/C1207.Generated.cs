// Static C# generated from pinned Forge class files. GPL-3.0-or-later.
using System;
using Planeswalker.ForgeAot;
namespace Planeswalker.ForgeAot.Generated{internal static class C1207{
internal static JClass Build(){var c=new JClass("forge/game/staticability/StaticAbilityCantTarget$CandidateScope","java/lang/Object",new string[]{},49);Add0(c);return c;}
private static void Add0(JClass c){
c.Add(new JField("game","Lforge/game/Game;",false,JValue.Default("Lforge/game/Game;"),null));
c.Add(new JField("previous","Lforge/game/staticability/StaticAbilityCantTarget$CandidateScope;",false,JValue.Default("Lforge/game/staticability/StaticAbilityCantTarget$CandidateScope;"),null));
c.Add(new JField("restrictions","Ljava/util/List;",false,JValue.Default("Ljava/util/List;"),null));
c.Add(new JMethod(120004,"forge/game/staticability/StaticAbilityCantTarget$CandidateScope","<init>","(Lforge/game/Game;Lforge/game/staticability/StaticAbilityCantTarget$CandidateScope;)V",2,3,2,new JHandler[]{},M120004));
}
internal static JStep M120004(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[0]);f.Pc=1;continue;}
case 1:{return rt.Call(f,"java/lang/Object","<init>","()V","invokespecial",4);}
case 4:{f.Push(f.Locals[0]);f.Pc=5;continue;}
case 5:{f.Push(f.Locals[1]);f.Pc=6;continue;}
case 6:{var value=f.Pop();rt.PutField(f.Pop(),"forge/game/staticability/StaticAbilityCantTarget$CandidateScope","game","Lforge/game/Game;",value);f.Pc=9;continue;}
case 9:{f.Push(f.Locals[0]);f.Pc=10;continue;}
case 10:{f.Push(f.Locals[2]);f.Pc=11;continue;}
case 11:{var value=f.Pop();rt.PutField(f.Pop(),"forge/game/staticability/StaticAbilityCantTarget$CandidateScope","previous","Lforge/game/staticability/StaticAbilityCantTarget$CandidateScope;",value);f.Pc=14;continue;}
case 14:{return JStep.ReturnVoid;}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}
}}
