// Static C# generated from pinned Forge class files. GPL-3.0-or-later.
using System;
using Planeswalker.ForgeAot;
namespace Planeswalker.ForgeAot.Generated{internal static class C1209{
internal static JClass Build(){var c=new JClass("forge/game/replacement/ReplacementHandler$LayerCandidateCollector","java/lang/Object",new string[]{"forge/util/Visitor"},48);Add0(c);return c;}
private static void Add0(JClass c){
c.Add(new JField("event","Lforge/game/replacement/ReplacementType;",false,JValue.Default("Lforge/game/replacement/ReplacementType;"),null));
c.Add(new JField("runParams","Ljava/util/Map;",false,JValue.Default("Ljava/util/Map;"),null));
c.Add(new JField("layer","Lforge/game/replacement/ReplacementLayer;",false,JValue.Default("Lforge/game/replacement/ReplacementLayer;"),null));
c.Add(new JField("possibleReplacers","Ljava/util/List;",false,JValue.Default("Ljava/util/List;"),null));
c.Add(new JField("laterCandidates","Ljava/util/List;",false,JValue.Default("Ljava/util/List;"),null));
c.Add(new JField("this$0","Lforge/game/replacement/ReplacementHandler;",false,JValue.Default("Lforge/game/replacement/ReplacementHandler;"),null));
c.Add(new JMethod(120007,"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","<init>","(Lforge/game/replacement/ReplacementHandler;Lforge/game/replacement/ReplacementType;Ljava/util/Map;Lforge/game/replacement/ReplacementLayer;Ljava/util/List;Ljava/util/List;)V",2,7,2,new JHandler[]{},M120007));
c.Add(new JMethod(120008,"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","visit","(Lforge/game/card/Card;)Z",1,7,7,new JHandler[]{},M120008));
c.Add(new JMethod(120009,"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","visit","(Ljava/lang/Object;)Z",4161,2,2,new JHandler[]{},M120009));
}
internal static JStep M120007(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[0]);f.Pc=1;continue;}
case 1:{f.Push(f.Locals[1]);f.Pc=2;continue;}
case 2:{var value=f.Pop();rt.PutField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","this$0","Lforge/game/replacement/ReplacementHandler;",value);f.Pc=5;continue;}
case 5:{f.Push(f.Locals[0]);f.Pc=6;continue;}
case 6:{return rt.Call(f,"java/lang/Object","<init>","()V","invokespecial",9);}
case 9:{f.Push(f.Locals[0]);f.Pc=10;continue;}
case 10:{f.Push(f.Locals[2]);f.Pc=11;continue;}
case 11:{var value=f.Pop();rt.PutField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","event","Lforge/game/replacement/ReplacementType;",value);f.Pc=14;continue;}
case 14:{f.Push(f.Locals[0]);f.Pc=15;continue;}
case 15:{f.Push(f.Locals[3]);f.Pc=16;continue;}
case 16:{var value=f.Pop();rt.PutField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","runParams","Ljava/util/Map;",value);f.Pc=19;continue;}
case 19:{f.Push(f.Locals[0]);f.Pc=20;continue;}
case 20:{f.Push(f.Locals[4]);f.Pc=22;continue;}
case 22:{var value=f.Pop();rt.PutField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","layer","Lforge/game/replacement/ReplacementLayer;",value);f.Pc=25;continue;}
case 25:{f.Push(f.Locals[0]);f.Pc=26;continue;}
case 26:{f.Push(f.Locals[5]);f.Pc=28;continue;}
case 28:{var value=f.Pop();rt.PutField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","possibleReplacers","Ljava/util/List;",value);f.Pc=31;continue;}
case 31:{f.Push(f.Locals[0]);f.Pc=32;continue;}
case 32:{f.Push(f.Locals[6]);f.Pc=34;continue;}
case 34:{var value=f.Pop();rt.PutField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","laterCandidates","Ljava/util/List;",value);f.Pc=37;continue;}
case 37:{return JStep.ReturnVoid;}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M120008(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[1]);f.Pc=1;continue;}
case 1:{return rt.Call(f,"forge/game/card/Card","getReplacementEffects","()Lforge/util/collect/FCollectionView;","invokevirtual",4);}
case 4:{f.Locals[2]=f.Pop();f.Pc=5;continue;}
case 5:{f.Push(f.Locals[2]);f.Pc=6;continue;}
case 6:{return rt.Call(f,"forge/util/collect/FCollectionView","isEmpty","()Z","invokeinterface",11);}
case 11:{f.Pc=f.Pop().Int==0?16:14;continue;}
case 14:{f.Push(JValue.I(1));f.Pc=15;continue;}
case 15:{return JStep.Return(JNumbers.Narrow(f.Method.ReturnType,f.Pop()));}
case 16:{f.Push(f.Locals[0]);f.Pc=17;continue;}
case 17:{f.Push(rt.GetField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","this$0","Lforge/game/replacement/ReplacementHandler;"));f.Pc=20;continue;}
case 20:{f.Push(rt.GetField(f.Pop(),"forge/game/replacement/ReplacementHandler","game","Lforge/game/Game;"));f.Pc=23;continue;}
case 23:{f.Push(f.Locals[1]);f.Pc=24;continue;}
case 24:{return rt.Call(f,"forge/game/Game","getZoneOf","(Lforge/game/card/Card;)Lforge/game/zone/Zone;","invokevirtual",27);}
case 27:{f.Locals[3]=f.Pop();f.Pc=28;continue;}
case 28:{f.Push(f.Locals[2]);f.Pc=29;continue;}
case 29:{return rt.Call(f,"forge/util/collect/FCollectionView","iterator","()Ljava/util/Iterator;","invokeinterface",34);}
case 34:{f.Locals[4]=f.Pop();f.Pc=36;continue;}
case 36:{f.Push(f.Locals[4]);f.Pc=38;continue;}
case 38:{return rt.Call(f,"java/util/Iterator","hasNext","()Z","invokeinterface",43);}
case 43:{f.Pc=f.Pop().Int==0?163:46;continue;}
case 46:{f.Push(f.Locals[4]);f.Pc=48;continue;}
case 48:{return rt.Call(f,"java/util/Iterator","next","()Ljava/lang/Object;","invokeinterface",53);}
case 53:{var value=f.Pop();if(value.Reference!=null&&!rt.IsInstance(value.Reference,"forge/game/replacement/ReplacementEffect"))throw rt.Fault("java/lang/ClassCastException");f.Push(value);f.Pc=56;continue;}
case 56:{f.Locals[5]=f.Pop();f.Pc=58;continue;}
case 58:{f.Push(f.Locals[5]);f.Pc=60;continue;}
case 60:{return rt.Call(f,"forge/game/replacement/ReplacementEffect","getMode","()Lforge/game/replacement/ReplacementType;","invokevirtual",63);}
case 63:{f.Push(f.Locals[0]);f.Pc=64;continue;}
case 64:{f.Push(rt.GetField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","event","Lforge/game/replacement/ReplacementType;"));f.Pc=67;continue;}
case 67:{var b=f.Pop().Reference;var a=f.Pop().Reference;f.Pc=ReferenceEquals(a,b)?73:70;continue;}
case 70:{f.Pc=36;continue;}
case 73:{f.Push(f.Locals[5]);f.Pc=75;continue;}
case 75:{return rt.Call(f,"forge/game/replacement/ReplacementEffect","getLayer","()Lforge/game/replacement/ReplacementLayer;","invokevirtual",78);}
case 78:{f.Locals[6]=f.Pop();f.Pc=80;continue;}
case 80:{f.Push(f.Locals[6]);f.Pc=82;continue;}
case 82:{f.Push(f.Locals[0]);f.Pc=83;continue;}
case 83:{f.Push(rt.GetField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","layer","Lforge/game/replacement/ReplacementLayer;"));f.Pc=86;continue;}
case 86:{var b=f.Pop().Reference;var a=f.Pop().Reference;f.Pc=!ReferenceEquals(a,b)?120:89;continue;}
case 89:{f.Push(f.Locals[0]);f.Pc=90;continue;}
case 90:{f.Push(rt.GetField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","this$0","Lforge/game/replacement/ReplacementHandler;"));f.Pc=93;continue;}
case 93:{f.Push(f.Locals[5]);f.Pc=95;continue;}
case 95:{f.Push(f.Locals[0]);f.Pc=96;continue;}
case 96:{f.Push(rt.GetField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","event","Lforge/game/replacement/ReplacementType;"));f.Pc=99;continue;}
case 99:{f.Push(f.Locals[0]);f.Pc=100;continue;}
case 100:{f.Push(rt.GetField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","runParams","Ljava/util/Map;"));f.Pc=103;continue;}
case 103:{f.Push(f.Locals[0]);f.Pc=104;continue;}
case 104:{f.Push(rt.GetField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","layer","Lforge/game/replacement/ReplacementLayer;"));f.Pc=107;continue;}
case 107:{f.Push(f.Locals[3]);f.Pc=108;continue;}
case 108:{f.Push(f.Locals[0]);f.Pc=109;continue;}
case 109:{f.Push(rt.GetField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","possibleReplacers","Ljava/util/List;"));f.Pc=112;continue;}
case 112:{return rt.Call(f,"forge/game/replacement/ReplacementHandler","collectReplacer","(Lforge/game/replacement/ReplacementEffect;Lforge/game/replacement/ReplacementType;Ljava/util/Map;Lforge/game/replacement/ReplacementLayer;Lforge/game/zone/Zone;Ljava/util/List;)Z","invokevirtual",115);}
case 115:{f.Pc=f.Pop().Int!=0?160:118;continue;}
case 118:{f.Push(JValue.I(0));f.Pc=119;continue;}
case 119:{return JStep.Return(JNumbers.Narrow(f.Method.ReturnType,f.Pop()));}
case 120:{f.Push(f.Locals[6]);f.Pc=122;continue;}
case 122:{f.Pc=f.Pop().Reference==null?160:125;continue;}
case 125:{f.Push(f.Locals[6]);f.Pc=127;continue;}
case 127:{return rt.Call(f,"forge/game/replacement/ReplacementLayer","ordinal","()I","invokevirtual",130);}
case 130:{f.Push(f.Locals[0]);f.Pc=131;continue;}
case 131:{f.Push(rt.GetField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","layer","Lforge/game/replacement/ReplacementLayer;"));f.Pc=134;continue;}
case 134:{return rt.Call(f,"forge/game/replacement/ReplacementLayer","ordinal","()I","invokevirtual",137);}
case 137:{int b=f.Pop().Int;int a=f.Pop().Int;f.Pc=a<=b?160:140;continue;}
case 140:{f.Push(f.Locals[0]);f.Pc=141;continue;}
case 141:{f.Push(rt.GetField(f.Pop(),"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","laterCandidates","Ljava/util/List;"));f.Pc=144;continue;}
case 144:{if(!rt.EnsureInitialized(f,"forge/game/replacement/ReplacementHandler$LayerCandidate"))return JStep.Continue;f.Push(JValue.R(rt.Allocate("forge/game/replacement/ReplacementHandler$LayerCandidate")));f.Pc=147;continue;}
case 147:{f.StackOp("dup");f.Pc=148;continue;}
case 148:{f.Push(f.Locals[5]);f.Pc=150;continue;}
case 150:{f.Push(f.Locals[3]);f.Pc=151;continue;}
case 151:{return rt.Call(f,"forge/game/replacement/ReplacementHandler$LayerCandidate","<init>","(Lforge/game/replacement/ReplacementEffect;Lforge/game/zone/Zone;)V","invokespecial",154);}
case 154:{return rt.Call(f,"java/util/List","add","(Ljava/lang/Object;)Z","invokeinterface",159);}
case 159:{f.StackOp("pop");f.Pc=160;continue;}
case 160:{f.Pc=36;continue;}
case 163:{f.Push(JValue.I(1));f.Pc=164;continue;}
case 164:{return JStep.Return(JNumbers.Narrow(f.Method.ReturnType,f.Pop()));}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M120009(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[0]);f.Pc=1;continue;}
case 1:{f.Push(f.Locals[1]);f.Pc=2;continue;}
case 2:{var value=f.Pop();if(value.Reference!=null&&!rt.IsInstance(value.Reference,"forge/game/card/Card"))throw rt.Fault("java/lang/ClassCastException");f.Push(value);f.Pc=5;continue;}
case 5:{return rt.Call(f,"forge/game/replacement/ReplacementHandler$LayerCandidateCollector","visit","(Lforge/game/card/Card;)Z","invokevirtual",8);}
case 8:{return JStep.Return(JNumbers.Narrow(f.Method.ReturnType,f.Pop()));}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}
}}
