// Static C# generated from pinned Forge class files. GPL-3.0-or-later.
using System;
using Planeswalker.ForgeAot;
namespace Planeswalker.ForgeAot.Generated{internal static class C1208{
internal static JClass Build(){var c=new JClass("forge/game/replacement/ReplacementHandler$LayerCandidate","java/lang/Object",new string[]{},48);Add0(c);return c;}
private static void Add0(JClass c){
c.Add(new JField("effect","Lforge/game/replacement/ReplacementEffect;",false,JValue.Default("Lforge/game/replacement/ReplacementEffect;"),null));
c.Add(new JField("zone","Lforge/game/zone/Zone;",false,JValue.Default("Lforge/game/zone/Zone;"),null));
c.Add(new JMethod(120006,"forge/game/replacement/ReplacementHandler$LayerCandidate","<init>","(Lforge/game/replacement/ReplacementEffect;Lforge/game/zone/Zone;)V",2,3,2,new JHandler[]{},M120006));
}
internal static JStep M120006(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[0]);f.Pc=1;continue;}
case 1:{return rt.Call(f,"java/lang/Object","<init>","()V","invokespecial",4);}
case 4:{f.Push(f.Locals[0]);f.Pc=5;continue;}
case 5:{f.Push(f.Locals[1]);f.Pc=6;continue;}
case 6:{var value=f.Pop();rt.PutField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidate","effect","Lforge/game/replacement/ReplacementEffect;",value);f.Pc=9;continue;}
case 9:{f.Push(f.Locals[0]);f.Pc=10;continue;}
case 10:{f.Push(f.Locals[2]);f.Pc=11;continue;}
case 11:{var value=f.Pop();rt.PutField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidate","zone","Lforge/game/zone/Zone;",value);f.Pc=14;continue;}
case 14:{return JStep.ReturnVoid;}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}
}}
