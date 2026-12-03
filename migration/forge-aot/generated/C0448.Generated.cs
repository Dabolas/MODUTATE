// Static C# generated from pinned Forge class files. GPL-3.0-or-later.
using System;
using Planeswalker.ForgeAot;
namespace Planeswalker.ForgeAot.Generated{internal static class C448{
internal static JClass Build(){var c=new JClass("forge/game/card/CardCopyService","java/lang/Object",new string[]{},33);Add0(c);return c;}
private static void Add0(JClass c){
c.Add(new JField("copyFrom","Lforge/game/card/Card;",false,JValue.Default("Lforge/game/card/Card;"),null));
c.Add(new JField("toGame","Lforge/game/Game;",false,JValue.Default("Lforge/game/Game;"),null));
c.Add(new JMethod(4921,"forge/game/card/CardCopyService","<init>","(Lforge/game/card/Card;)V",1,2,3,new JHandler[]{},M4921));
c.Add(new JMethod(4922,"forge/game/card/CardCopyService","<init>","(Lforge/game/card/Card;Lforge/game/Game;)V",1,3,2,new JHandler[]{},M4922));
c.Add(new JMethod(4923,"forge/game/card/CardCopyService","copyCard","(Z)Lforge/game/card/Card;",17,2,3,new JHandler[]{},M4923));
c.Add(new JMethod(4924,"forge/game/card/CardCopyService","copyCard","(ZLforge/game/player/Player;)Lforge/game/card/Card;",17,5,4,new JHandler[]{},M4924));
c.Add(new JMethod(4925,"forge/game/card/CardCopyService","copyState","(Lforge/game/card/Card;Lforge/card/CardStateName;Lforge/game/card/Card;Lforge/card/CardStateName;)V",10,4,5,new JHandler[]{},M4925));
c.Add(new JMethod(4926,"forge/game/card/CardCopyService","copyState","(Lforge/game/card/Card;Lforge/card/CardStateName;Lforge/game/card/Card;Lforge/card/CardStateName;Z)V",10,7,3,new JHandler[]{},M4926));
c.Add(new JMethod(4927,"forge/game/card/CardCopyService","copyStats","(Lforge/game/card/Card;Lforge/game/player/Player;Z)Lforge/game/card/Card;",9,7,5,new JHandler[]{},M4927));
c.Add(new JMethod(4928,"forge/game/card/CardCopyService","copyCopiableCharacteristics","(Lforge/game/card/Card;Lforge/game/spellability/SpellAbility;Lforge/game/spellability/SpellAbility;)V",1,7,4,new JHandler[]{},M4928));
c.Add(new JMethod(4929,"forge/game/card/CardCopyService","getLKICopyList","(Ljava/lang/Iterable;Ljava/util/Map;)Ljava/util/List;",9,5,4,new JHandler[]{},M4929));
c.Add(new JMethod(4930,"forge/game/card/CardCopyService","getLKICopy","(Lforge/game/card/Card;)Lforge/game/card/Card;",9,1,3,new JHandler[]{},M4930));
c.Add(new JMethod(4931,"forge/game/card/CardCopyService","getLKICopy","(Lforge/game/card/Card;Ljava/util/Map;)Lforge/game/card/Card;",9,2,3,new JHandler[]{},M4931));
c.Add(new JMethod(4932,"forge/game/card/CardCopyService","getLKICopy","(Lforge/game/GameEntity;Ljava/util/Map;)Lforge/game/GameEntity;",9,2,3,new JHandler[]{},M4932));
c.Add(new JMethod(4933,"forge/game/card/CardCopyService","getLKICopy","()Lforge/game/card/Card;",1,1,2,new JHandler[]{},M4933));
c.Add(new JMethod(4934,"forge/game/card/CardCopyService","copyAbilityText","(Lforge/game/card/CardView;Lforge/game/card/CardView;)V",10,2,3,new JHandler[]{},M4934));
c.Add(new JMethod(4935,"forge/game/card/CardCopyService","getLKICopy","(Ljava/util/Map;)Lforge/game/card/Card;",1,7,7,new JHandler[]{},M4935));
}

internal static JStep M4921(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[0]);f.Pc=1;continue;}
case 1:{f.Push(f.Locals[1]);f.Pc=2;continue;}
case 2:{f.Push(f.Locals[1]);f.Pc=3;continue;}
case 3:{f.Pc=f.Pop().Reference!=null?10:6;continue;}
case 6:{f.Push(JValue.R(null));f.Pc=7;continue;}
case 7:{f.Pc=14;continue;}
case 10:{f.Push(f.Locals[1]);f.Pc=11;continue;}
case 11:{return rt.Call(f,"forge/game/card/Card","getGame","()Lforge/game/Game;","invokevirtual",14);}
case 14:{return rt.Call(f,"forge/game/card/CardCopyService","<init>","(Lforge/game/card/Card;Lforge/game/Game;)V","invokespecial",17);}
case 17:{return JStep.ReturnVoid;}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M4922(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[0]);f.Pc=1;continue;}
case 1:{return rt.Call(f,"java/lang/Object","<init>","()V","invokespecial",4);}
case 4:{f.Push(f.Locals[0]);f.Pc=5;continue;}
case 5:{f.Push(f.Locals[1]);f.Pc=6;continue;}
case 6:{var value=f.Pop();rt.PutField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;",value);f.Pc=9;continue;}
case 9:{f.Push(f.Locals[0]);f.Pc=10;continue;}
case 10:{f.Push(f.Locals[2]);f.Pc=11;continue;}
case 11:{var value=f.Pop();rt.PutField(f.Pop(),"forge/game/card/CardCopyService","toGame","Lforge/game/Game;",value);f.Pc=14;continue;}
case 14:{return JStep.ReturnVoid;}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M4923(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[0]);f.Pc=1;continue;}
case 1:{f.Push(f.Locals[1]);f.Pc=2;continue;}
case 2:{f.Push(f.Locals[0]);f.Pc=3;continue;}
case 3:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=6;continue;}
case 6:{return rt.Call(f,"forge/game/card/Card","getOwner","()Lforge/game/player/Player;","invokevirtual",9);}
case 9:{return rt.Call(f,"forge/game/card/CardCopyService","copyCard","(ZLforge/game/player/Player;)Lforge/game/card/Card;","invokevirtual",12);}
case 12:{return JStep.Return(f.Pop());}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M4924(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[0]);f.Pc=1;continue;}
case 1:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=4;continue;}
case 4:{return rt.Call(f,"forge/game/card/Card","isRealToken","()Z","invokevirtual",7);}
case 7:{f.Pc=f.Pop().Int!=0?30:10;continue;}
case 10:{f.Push(f.Locals[0]);f.Pc=11;continue;}
case 11:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=14;continue;}
case 14:{return rt.Call(f,"forge/game/card/Card","getCopiedPermanent","()Lforge/game/card/Card;","invokevirtual",17);}
case 17:{f.Pc=f.Pop().Reference!=null?30:20;continue;}
case 20:{f.Push(f.Locals[0]);f.Pc=21;continue;}
case 21:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=24;continue;}
case 24:{return rt.Call(f,"forge/game/card/Card","getPaperCard","()Lforge/item/IPaperCard;","invokevirtual",27);}
case 27:{f.Pc=f.Pop().Reference!=null?95:30;continue;}
case 30:{f.Push(f.Locals[0]);f.Pc=31;continue;}
case 31:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=34;continue;}
case 34:{f.Push(f.Locals[2]);f.Pc=35;continue;}
case 35:{f.Push(f.Locals[1]);f.Pc=36;continue;}
case 36:{return rt.Call(f,"forge/game/card/CardCopyService","copyStats","(Lforge/game/card/Card;Lforge/game/player/Player;Z)Lforge/game/card/Card;","invokestatic",39);}
case 39:{f.Locals[3]=f.Pop();f.Pc=40;continue;}
case 40:{f.Push(f.Locals[3]);f.Pc=41;continue;}
case 41:{f.Push(f.Locals[0]);f.Pc=42;continue;}
case 42:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=45;continue;}
case 45:{return rt.Call(f,"forge/game/card/Card","getEffectSource","()Lforge/game/card/Card;","invokevirtual",48);}
case 48:{return rt.Call(f,"forge/game/card/Card","setEffectSource","(Lforge/game/card/Card;)V","invokevirtual",51);}
case 51:{f.Push(f.Locals[3]);f.Pc=52;continue;}
case 52:{f.Push(f.Locals[0]);f.Pc=53;continue;}
case 53:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=56;continue;}
case 56:{return rt.Call(f,"forge/game/card/Card","isBoon","()Z","invokevirtual",59);}
case 59:{return rt.Call(f,"forge/game/card/Card","setBoon","(Z)V","invokevirtual",62);}
case 62:{f.Push(f.Locals[3]);f.Pc=63;continue;}
case 63:{f.Push(f.Locals[0]);f.Pc=64;continue;}
case 64:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","toGame","Lforge/game/Game;"));f.Pc=67;continue;}
case 67:{return rt.Call(f,"forge/game/card/Card","dangerouslySetGame","(Lforge/game/Game;)V","invokevirtual",70);}
case 70:{f.Push(f.Locals[3]);f.Pc=71;continue;}
case 71:{f.Push(f.Locals[0]);f.Pc=72;continue;}
case 72:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=75;continue;}
case 75:{return rt.Call(f,"forge/game/card/Card","getTokenSpawningAbility","()Lforge/game/spellability/SpellAbility;","invokevirtual",78);}
case 78:{return rt.Call(f,"forge/game/card/Card","setTokenSpawningAbility","(Lforge/game/spellability/SpellAbility;)V","invokevirtual",81);}
case 81:{f.Push(f.Locals[3]);f.Pc=82;continue;}
case 82:{f.Push(f.Locals[0]);f.Pc=83;continue;}
case 83:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=86;continue;}
case 86:{return rt.Call(f,"forge/game/card/Card","getCopiedPermanent","()Lforge/game/card/Card;","invokevirtual",89);}
case 89:{return rt.Call(f,"forge/game/card/Card","setCopiedPermanent","(Lforge/game/card/Card;)V","invokevirtual",92);}
case 92:{f.Pc=140;continue;}
case 95:{f.Push(f.Locals[1]);f.Pc=96;continue;}
case 96:{f.Pc=f.Pop().Int==0?117:99;continue;}
case 99:{f.Push(f.Locals[0]);f.Pc=100;continue;}
case 100:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=103;continue;}
case 103:{return rt.Call(f,"forge/game/card/Card","getPaperCard","()Lforge/item/IPaperCard;","invokevirtual",106);}
case 106:{f.Push(f.Locals[2]);f.Pc=107;continue;}
case 107:{f.Push(f.Locals[0]);f.Pc=108;continue;}
case 108:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","toGame","Lforge/game/Game;"));f.Pc=111;continue;}
case 111:{return rt.Call(f,"forge/game/card/CardFactory","getCard","(Lforge/item/IPaperCard;Lforge/game/player/Player;Lforge/game/Game;)Lforge/game/card/Card;","invokestatic",114);}
case 114:{f.Pc=139;continue;}
case 117:{f.Push(f.Locals[0]);f.Pc=118;continue;}
case 118:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=121;continue;}
case 121:{return rt.Call(f,"forge/game/card/Card","getPaperCard","()Lforge/item/IPaperCard;","invokevirtual",124);}
case 124:{f.Push(f.Locals[2]);f.Pc=125;continue;}
case 125:{f.Push(f.Locals[0]);f.Pc=126;continue;}
case 126:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=129;continue;}
case 129:{return rt.Call(f,"forge/game/card/Card","getId","()I","invokevirtual",132);}
case 132:{f.Push(f.Locals[0]);f.Pc=133;continue;}
case 133:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","toGame","Lforge/game/Game;"));f.Pc=136;continue;}
case 136:{return rt.Call(f,"forge/game/card/CardFactory","getCard","(Lforge/item/IPaperCard;Lforge/game/player/Player;ILforge/game/Game;)Lforge/game/card/Card;","invokestatic",139);}
case 139:{f.Locals[3]=f.Pop();f.Pc=140;continue;}
case 140:{f.Push(f.Locals[3]);f.Pc=141;continue;}
case 141:{f.Push(f.Locals[0]);f.Pc=142;continue;}
case 142:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=145;continue;}
case 145:{return rt.Call(f,"forge/game/card/Card","getZone","()Lforge/game/zone/Zone;","invokevirtual",148);}
case 148:{return rt.Call(f,"forge/game/card/Card","setZone","(Lforge/game/zone/Zone;)V","invokevirtual",151);}
case 151:{f.Push(f.Locals[3]);f.Pc=152;continue;}
case 152:{f.Push(f.Locals[0]);f.Pc=153;continue;}
case 153:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=156;continue;}
case 156:{return rt.Call(f,"forge/game/card/Card","getFaceupCardStateName","()Lforge/card/CardStateName;","invokevirtual",159);}
case 159:{f.Push(JValue.I(1));f.Pc=160;continue;}
case 160:{return rt.Call(f,"forge/game/card/Card","setState","(Lforge/card/CardStateName;Z)Z","invokevirtual",163);}
case 163:{f.StackOp("pop");f.Pc=164;continue;}
case 164:{f.Push(f.Locals[3]);f.Pc=165;continue;}
case 165:{f.Push(f.Locals[0]);f.Pc=166;continue;}
case 166:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=169;continue;}
case 169:{return rt.Call(f,"forge/game/card/Card","isBackSide","()Z","invokevirtual",172);}
case 172:{return rt.Call(f,"forge/game/card/Card","setBackSide","(Z)V","invokevirtual",175);}
case 175:{f.Push(f.Locals[3]);f.Pc=176;continue;}
case 176:{f.Push(f.Locals[0]);f.Pc=177;continue;}
case 177:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=180;continue;}
case 180:{return rt.Call(f,"forge/game/card/Card","getGamePieceType","()Lforge/card/GamePieceType;","invokevirtual",183);}
case 183:{return rt.Call(f,"forge/game/card/Card","setGamePieceType","(Lforge/card/GamePieceType;)V","invokevirtual",186);}
case 186:{f.Push(f.Locals[3]);f.Pc=187;continue;}
case 187:{f.Push(f.Locals[0]);f.Pc=188;continue;}
case 188:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=191;continue;}
case 191:{return rt.Call(f,"forge/game/card/Card","isTokenCard","()Z","invokevirtual",194);}
case 194:{return rt.Call(f,"forge/game/card/Card","setTokenCard","(Z)V","invokevirtual",197);}
case 197:{f.Push(f.Locals[0]);f.Pc=198;continue;}
case 198:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","toGame","Lforge/game/Game;"));f.Pc=201;continue;}
case 201:{f.Push(f.Locals[0]);f.Pc=202;continue;}
case 202:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=205;continue;}
case 205:{return rt.Call(f,"forge/game/card/Card","getGame","()Lforge/game/Game;","invokevirtual",208);}
case 208:{var b=f.Pop().Reference;var a=f.Pop().Reference;f.Pc=!ReferenceEquals(a,b)?340:211;continue;}
case 211:{f.Push(f.Locals[3]);f.Pc=212;continue;}
case 212:{f.Push(f.Locals[0]);f.Pc=213;continue;}
case 213:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=216;continue;}
case 216:{return rt.Call(f,"forge/game/card/Card","isCollectible","()Z","invokevirtual",219);}
case 219:{return rt.Call(f,"forge/game/card/Card","setCollectible","(Z)V","invokevirtual",222);}
case 222:{f.Push(f.Locals[0]);f.Pc=223;continue;}
case 223:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=226;continue;}
case 226:{return rt.Call(f,"forge/game/card/Card","hasCardAttachments","()Z","invokevirtual",229);}
case 229:{f.Pc=f.Pop().Int==0?243:232;continue;}
case 232:{f.Push(f.Locals[3]);f.Pc=233;continue;}
case 233:{f.Push(f.Locals[0]);f.Pc=234;continue;}
case 234:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=237;continue;}
case 237:{return rt.Call(f,"forge/game/card/Card","getAttachedCards","()Lforge/game/card/CardCollectionView;","invokevirtual",240);}
case 240:{return rt.Call(f,"forge/game/card/Card","setAttachedCards","(Ljava/lang/Iterable;)V","invokevirtual",243);}
case 243:{f.Push(f.Locals[0]);f.Pc=244;continue;}
case 244:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=247;continue;}
case 247:{return rt.Call(f,"forge/game/card/Card","isAttachedToEntity","()Z","invokevirtual",250);}
case 250:{f.Pc=f.Pop().Int==0?264:253;continue;}
case 253:{f.Push(f.Locals[3]);f.Pc=254;continue;}
case 254:{f.Push(f.Locals[0]);f.Pc=255;continue;}
case 255:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=258;continue;}
case 258:{return rt.Call(f,"forge/game/card/Card","getEntityAttachedTo","()Lforge/game/GameEntity;","invokevirtual",261);}
case 261:{return rt.Call(f,"forge/game/card/Card","setEntityAttachedTo","(Lforge/game/GameEntity;)V","invokevirtual",264);}
case 264:{f.Push(f.Locals[0]);f.Pc=265;continue;}
case 265:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=268;continue;}
case 268:{return rt.Call(f,"forge/game/card/Card","hasMergedCard","()Z","invokevirtual",271);}
case 271:{f.Pc=f.Pop().Int==0?285:274;continue;}
case 274:{f.Push(f.Locals[3]);f.Pc=275;continue;}
case 275:{f.Push(f.Locals[0]);f.Pc=276;continue;}
case 276:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=279;continue;}
case 279:{return rt.Call(f,"forge/game/card/Card","getMergedCards","()Lforge/game/card/CardCollectionView;","invokevirtual",282);}
case 282:{return rt.Call(f,"forge/game/card/Card","setMergedCards","(Ljava/lang/Iterable;)V","invokevirtual",285);}
case 285:{f.Push(f.Locals[3]);f.Pc=286;continue;}
case 286:{f.Push(f.Locals[0]);f.Pc=287;continue;}
case 287:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=290;continue;}
case 290:{return rt.Call(f,"forge/game/card/Card","getLeavesPlayCommands","()Ljava/util/List;","invokevirtual",293);}
case 293:{return rt.Call(f,"forge/game/card/Card","setLeavesPlayCommands","(Ljava/util/List;)V","invokevirtual",296);}
case 296:{f.Push(f.Locals[3]);f.Pc=297;continue;}
case 297:{f.Push(f.Locals[0]);f.Pc=298;continue;}
case 298:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=301;continue;}
case 301:{return rt.Call(f,"forge/game/card/Card","isSpecialized","()Z","invokevirtual",304);}
case 304:{return rt.Call(f,"forge/game/card/Card","setSpecialized","(Z)V","invokevirtual",307);}
case 307:{f.Push(f.Locals[3]);f.Pc=308;continue;}
case 308:{f.Push(f.Locals[0]);f.Pc=309;continue;}
case 309:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=312;continue;}
case 312:{return rt.Call(f,"forge/game/card/Card","getRemembered","()Ljava/lang/Iterable;","invokevirtual",315);}
case 315:{return rt.Call(f,"forge/game/card/Card","addRemembered","(Ljava/lang/Iterable;)V","invokevirtual",318);}
case 318:{f.Push(f.Locals[3]);f.Pc=319;continue;}
case 319:{f.Push(f.Locals[0]);f.Pc=320;continue;}
case 320:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=323;continue;}
case 323:{return rt.Call(f,"forge/game/card/Card","getImprintedCards","()Lforge/game/card/CardCollectionView;","invokevirtual",326);}
case 326:{return rt.Call(f,"forge/game/card/Card","addImprintedCards","(Ljava/lang/Iterable;)V","invokevirtual",329);}
case 329:{f.Push(f.Locals[3]);f.Pc=330;continue;}
case 330:{f.Push(f.Locals[0]);f.Pc=331;continue;}
case 331:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=334;continue;}
case 334:{return rt.Call(f,"forge/game/card/Card","isRealCommander","()Z","invokevirtual",337);}
case 337:{return rt.Call(f,"forge/game/card/Card","setCommander","(Z)V","invokevirtual",340);}
case 340:{f.Push(f.Locals[0]);f.Pc=341;continue;}
case 341:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=344;continue;}
case 344:{return rt.Call(f,"forge/game/card/Card","getCurrentState","()Lforge/game/card/CardState;","invokevirtual",347);}
case 347:{return rt.Call(f,"forge/game/card/CardState","getFoil","()I","invokevirtual",350);}
case 350:{f.Locals[4]=f.Pop();f.Pc=352;continue;}
case 352:{f.Push(f.Locals[4]);f.Pc=354;continue;}
case 354:{f.Pc=f.Pop().Int<=0?363:357;continue;}
case 357:{f.Push(f.Locals[3]);f.Pc=358;continue;}
case 358:{f.Push(f.Locals[4]);f.Pc=360;continue;}
case 360:{return rt.Call(f,"forge/game/card/Card","setFoil","(I)V","invokevirtual",363);}
case 363:{f.Push(f.Locals[3]);f.Pc=364;continue;}
case 364:{return JStep.Return(f.Pop());}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M4925(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[0]);f.Pc=1;continue;}
case 1:{f.Push(f.Locals[1]);f.Pc=2;continue;}
case 2:{f.Push(f.Locals[2]);f.Pc=3;continue;}
case 3:{f.Push(f.Locals[3]);f.Pc=4;continue;}
case 4:{f.Push(JValue.I(1));f.Pc=5;continue;}
case 5:{return rt.Call(f,"forge/game/card/CardCopyService","copyState","(Lforge/game/card/Card;Lforge/card/CardStateName;Lforge/game/card/Card;Lforge/card/CardStateName;Z)V","invokestatic",8);}
case 8:{return JStep.ReturnVoid;}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M4926(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[2]);f.Pc=1;continue;}
case 1:{f.Push(f.Locals[0]);f.Pc=2;continue;}
case 2:{return rt.Call(f,"forge/game/card/Card","getSpellText","()Ljava/lang/String;","invokevirtual",5);}
case 5:{return rt.Call(f,"forge/game/card/Card","setText","(Ljava/lang/String;)V","invokevirtual",8);}
case 8:{f.Push(f.Locals[2]);f.Pc=9;continue;}
case 9:{return rt.Call(f,"forge/game/card/Card","getStates","()Ljava/util/Set;","invokevirtual",12);}
case 12:{f.Push(f.Locals[3]);f.Pc=13;continue;}
case 13:{return rt.Call(f,"java/util/Set","contains","(Ljava/lang/Object;)Z","invokeinterface",18);}
case 18:{f.Pc=f.Pop().Int!=0?28:21;continue;}
case 21:{f.Push(f.Locals[2]);f.Pc=22;continue;}
case 22:{f.Push(f.Locals[3]);f.Pc=23;continue;}
case 23:{f.Push(f.Locals[4]);f.Pc=25;continue;}
case 25:{return rt.Call(f,"forge/game/card/Card","addAlternateState","(Lforge/card/CardStateName;Z)V","invokevirtual",28);}
case 28:{f.Push(f.Locals[2]);f.Pc=29;continue;}
case 29:{f.Push(f.Locals[3]);f.Pc=30;continue;}
case 30:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",33);}
case 33:{f.Locals[5]=f.Pop();f.Pc=35;continue;}
case 35:{f.Push(f.Locals[0]);f.Pc=36;continue;}
case 36:{f.Push(f.Locals[1]);f.Pc=37;continue;}
case 37:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",40);}
case 40:{f.Locals[6]=f.Pop();f.Pc=42;continue;}
case 42:{f.Push(f.Locals[5]);f.Pc=44;continue;}
case 44:{f.Push(f.Locals[6]);f.Pc=46;continue;}
case 46:{f.Push(JValue.I(0));f.Pc=47;continue;}
case 47:{return rt.Call(f,"forge/game/card/CardState","copyFrom","(Lforge/game/card/CardState;Z)V","invokevirtual",50);}
case 50:{return JStep.ReturnVoid;}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M4927(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[0]);f.Pc=1;continue;}
case 1:{return rt.Call(f,"forge/game/card/Card","getId","()I","invokevirtual",4);}
case 4:{f.Locals[3]=f.Pop();f.Pc=5;continue;}
case 5:{f.Push(f.Locals[2]);f.Pc=6;continue;}
case 6:{f.Pc=f.Pop().Int==0?25:9;continue;}
case 9:{f.Push(f.Locals[1]);f.Pc=10;continue;}
case 10:{f.Pc=f.Pop().Reference!=null?17:13;continue;}
case 13:{f.Push(JValue.I(0));f.Pc=14;continue;}
case 14:{f.Pc=24;continue;}
case 17:{f.Push(f.Locals[1]);f.Pc=18;continue;}
case 18:{return rt.Call(f,"forge/game/player/Player","getGame","()Lforge/game/Game;","invokevirtual",21);}
case 21:{return rt.Call(f,"forge/game/Game","nextCardId","()I","invokevirtual",24);}
case 24:{f.Locals[3]=f.Pop();f.Pc=25;continue;}
case 25:{f.Push(f.Locals[0]);f.Pc=26;continue;}
case 26:{f.Push(JValue.I(rt.IsInstance(f.Pop().Reference,"forge/game/ability/effects/DetachedCardEffect")?1:0));f.Pc=29;continue;}
case 29:{f.Pc=f.Pop().Int==0?49:32;continue;}
case 32:{if(!rt.EnsureInitialized(f,"forge/game/ability/effects/DetachedCardEffect"))return JStep.Continue;f.Push(JValue.R(rt.Allocate("forge/game/ability/effects/DetachedCardEffect")));f.Pc=35;continue;}
case 35:{f.StackOp("dup");f.Pc=36;continue;}
case 36:{f.Push(f.Locals[0]);f.Pc=37;continue;}
case 37:{var value=f.Pop();if(value.Reference!=null&&!rt.IsInstance(value.Reference,"forge/game/ability/effects/DetachedCardEffect"))throw rt.Fault("java/lang/ClassCastException");f.Push(value);f.Pc=40;continue;}
case 40:{f.Push(f.Locals[2]);f.Pc=41;continue;}
case 41:{return rt.Call(f,"forge/game/ability/effects/DetachedCardEffect","<init>","(Lforge/game/ability/effects/DetachedCardEffect;Z)V","invokespecial",44);}
case 44:{f.Locals[4]=f.Pop();f.Pc=46;continue;}
case 46:{f.Pc=67;continue;}
case 49:{if(!rt.EnsureInitialized(f,"forge/game/card/Card"))return JStep.Continue;f.Push(JValue.R(rt.Allocate("forge/game/card/Card")));f.Pc=52;continue;}
case 52:{f.StackOp("dup");f.Pc=53;continue;}
case 53:{f.Push(f.Locals[3]);f.Pc=54;continue;}
case 54:{f.Push(f.Locals[0]);f.Pc=55;continue;}
case 55:{return rt.Call(f,"forge/game/card/Card","getPaperCard","()Lforge/item/IPaperCard;","invokevirtual",58);}
case 58:{f.Push(f.Locals[0]);f.Pc=59;continue;}
case 59:{return rt.Call(f,"forge/game/card/Card","getGame","()Lforge/game/Game;","invokevirtual",62);}
case 62:{return rt.Call(f,"forge/game/card/Card","<init>","(ILforge/item/IPaperCard;Lforge/game/Game;)V","invokespecial",65);}
case 65:{f.Locals[4]=f.Pop();f.Pc=67;continue;}
case 67:{f.Push(f.Locals[4]);f.Pc=69;continue;}
case 69:{f.Push(f.Locals[1]);f.Pc=70;continue;}
case 70:{return rt.Call(f,"forge/game/card/Card","setOwner","(Lforge/game/player/Player;)V","invokevirtual",73);}
case 73:{f.Push(f.Locals[4]);f.Pc=75;continue;}
case 75:{f.Push(f.Locals[0]);f.Pc=76;continue;}
case 76:{return rt.Call(f,"forge/game/card/Card","getSetCode","()Ljava/lang/String;","invokevirtual",79);}
case 79:{return rt.Call(f,"forge/game/card/Card","setSetCode","(Ljava/lang/String;)V","invokevirtual",82);}
case 82:{f.Push(f.Locals[0]);f.Pc=83;continue;}
case 83:{return rt.Call(f,"forge/game/card/Card","getStates","()Ljava/util/Set;","invokevirtual",86);}
case 86:{return rt.Call(f,"java/util/Set","iterator","()Ljava/util/Iterator;","invokeinterface",91);}
case 91:{f.Locals[5]=f.Pop();f.Pc=93;continue;}
case 93:{f.Push(f.Locals[5]);f.Pc=95;continue;}
case 95:{return rt.Call(f,"java/util/Iterator","hasNext","()Z","invokeinterface",100);}
case 100:{f.Pc=f.Pop().Int==0?129:103;continue;}
case 103:{f.Push(f.Locals[5]);f.Pc=105;continue;}
case 105:{return rt.Call(f,"java/util/Iterator","next","()Ljava/lang/Object;","invokeinterface",110);}
case 110:{var value=f.Pop();if(value.Reference!=null&&!rt.IsInstance(value.Reference,"forge/card/CardStateName"))throw rt.Fault("java/lang/ClassCastException");f.Push(value);f.Pc=113;continue;}
case 113:{f.Locals[6]=f.Pop();f.Pc=115;continue;}
case 115:{f.Push(f.Locals[0]);f.Pc=116;continue;}
case 116:{f.Push(f.Locals[6]);f.Pc=118;continue;}
case 118:{f.Push(f.Locals[4]);f.Pc=120;continue;}
case 120:{f.Push(f.Locals[6]);f.Pc=122;continue;}
case 122:{f.Push(JValue.I(0));f.Pc=123;continue;}
case 123:{return rt.Call(f,"forge/game/card/CardCopyService","copyState","(Lforge/game/card/Card;Lforge/card/CardStateName;Lforge/game/card/Card;Lforge/card/CardStateName;Z)V","invokestatic",126);}
case 126:{f.Pc=93;continue;}
case 129:{f.Push(f.Locals[4]);f.Pc=131;continue;}
case 131:{f.Push(f.Locals[0]);f.Pc=132;continue;}
case 132:{return rt.Call(f,"forge/game/card/Card","getCurrentStateName","()Lforge/card/CardStateName;","invokevirtual",135);}
case 135:{f.Push(JValue.I(0));f.Pc=136;continue;}
case 136:{return rt.Call(f,"forge/game/card/Card","setState","(Lforge/card/CardStateName;Z)Z","invokevirtual",139);}
case 139:{f.StackOp("pop");f.Pc=140;continue;}
case 140:{f.Push(f.Locals[4]);f.Pc=142;continue;}
case 142:{f.Push(f.Locals[0]);f.Pc=143;continue;}
case 143:{return rt.Call(f,"forge/game/card/Card","isBackSide","()Z","invokevirtual",146);}
case 146:{return rt.Call(f,"forge/game/card/Card","setBackSide","(Z)V","invokevirtual",149);}
case 149:{f.Push(f.Locals[4]);f.Pc=151;continue;}
case 151:{return JStep.Return(f.Pop());}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M4928(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[1]);f.Pc=1;continue;}
case 1:{return rt.Call(f,"forge/game/card/Card","isFaceDown","()Z","invokevirtual",4);}
case 4:{f.Locals[4]=f.Pop();f.Pc=6;continue;}
case 6:{f.Push(f.Locals[4]);f.Pc=8;continue;}
case 8:{f.Pc=f.Pop().Int==0?37:11;continue;}
case 11:{f.Push(f.Locals[1]);f.Pc=12;continue;}
case 12:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=15;continue;}
case 15:{f.Push(JValue.I(0));f.Pc=16;continue;}
case 16:{return rt.Call(f,"forge/game/card/Card","setState","(Lforge/card/CardStateName;Z)Z","invokevirtual",19);}
case 19:{f.StackOp("pop");f.Pc=20;continue;}
case 20:{f.Push(f.Locals[0]);f.Pc=21;continue;}
case 21:{f.Push(f.Locals[1]);f.Pc=22;continue;}
case 22:{f.Push(f.Locals[2]);f.Pc=23;continue;}
case 23:{f.Push(f.Locals[3]);f.Pc=24;continue;}
case 24:{return rt.Call(f,"forge/game/card/CardCopyService","copyCopiableCharacteristics","(Lforge/game/card/Card;Lforge/game/spellability/SpellAbility;Lforge/game/spellability/SpellAbility;)V","invokevirtual",27);}
case 27:{f.Push(f.Locals[1]);f.Pc=28;continue;}
case 28:{if(!rt.StaticReady(f,"forge/card/CardStateName","FaceDown","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","FaceDown","Lforge/card/CardStateName;"));f.Pc=31;continue;}
case 31:{f.Push(JValue.I(0));f.Pc=32;continue;}
case 32:{return rt.Call(f,"forge/game/card/Card","setState","(Lforge/card/CardStateName;Z)Z","invokevirtual",35);}
case 35:{f.StackOp("pop");f.Pc=36;continue;}
case 36:{return JStep.ReturnVoid;}
case 37:{f.Push(f.Locals[0]);f.Pc=38;continue;}
case 38:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=41;continue;}
case 41:{return rt.Call(f,"forge/game/card/Card","isFlipCard","()Z","invokevirtual",44);}
case 44:{f.Locals[5]=f.Pop();f.Pc=46;continue;}
case 46:{f.Push(f.Locals[0]);f.Pc=47;continue;}
case 47:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=50;continue;}
case 50:{return rt.Call(f,"forge/game/card/Card","getCurrentStateName","()Lforge/card/CardStateName;","invokevirtual",53);}
case 53:{if(!rt.StaticReady(f,"forge/card/CardStateName","Backside","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Backside","Lforge/card/CardStateName;"));f.Pc=56;continue;}
case 56:{var b=f.Pop().Reference;var a=f.Pop().Reference;f.Pc=ReferenceEquals(a,b)?72:59;continue;}
case 59:{f.Push(f.Locals[0]);f.Pc=60;continue;}
case 60:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=63;continue;}
case 63:{return rt.Call(f,"forge/game/card/Card","getCurrentStateName","()Lforge/card/CardStateName;","invokevirtual",66);}
case 66:{if(!rt.StaticReady(f,"forge/card/CardStateName","Meld","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Meld","Lforge/card/CardStateName;"));f.Pc=69;continue;}
case 69:{var b=f.Pop().Reference;var a=f.Pop().Reference;f.Pc=!ReferenceEquals(a,b)?76:72;continue;}
case 72:{f.Push(JValue.I(1));f.Pc=73;continue;}
case 73:{f.Pc=77;continue;}
case 76:{f.Push(JValue.I(0));f.Pc=77;continue;}
case 77:{f.Locals[6]=f.Pop();f.Pc=79;continue;}
case 79:{f.Push(f.Locals[5]);f.Pc=81;continue;}
case 81:{f.Pc=f.Pop().Int==0?146:84;continue;}
case 84:{f.Push(f.Locals[1]);f.Pc=85;continue;}
case 85:{return rt.Call(f,"forge/game/card/Card","getCurrentStateName","()Lforge/card/CardStateName;","invokevirtual",88);}
case 88:{if(!rt.StaticReady(f,"forge/card/CardStateName","Flipped","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Flipped","Lforge/card/CardStateName;"));f.Pc=91;continue;}
case 91:{return rt.Call(f,"forge/card/CardStateName","equals","(Ljava/lang/Object;)Z","invokevirtual",94);}
case 94:{f.Pc=f.Pop().Int==0?114:97;continue;}
case 97:{f.Push(f.Locals[0]);f.Pc=98;continue;}
case 98:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=101;continue;}
case 101:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=104;continue;}
case 104:{f.Push(f.Locals[1]);f.Pc=105;continue;}
case 105:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=108;continue;}
case 108:{return rt.Call(f,"forge/game/card/CardCopyService","copyState","(Lforge/game/card/Card;Lforge/card/CardStateName;Lforge/game/card/Card;Lforge/card/CardStateName;)V","invokestatic",111);}
case 111:{f.Pc=129;continue;}
case 114:{f.Push(f.Locals[0]);f.Pc=115;continue;}
case 115:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=118;continue;}
case 118:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=121;continue;}
case 121:{f.Push(f.Locals[1]);f.Pc=122;continue;}
case 122:{f.Push(f.Locals[1]);f.Pc=123;continue;}
case 123:{return rt.Call(f,"forge/game/card/Card","getCurrentStateName","()Lforge/card/CardStateName;","invokevirtual",126);}
case 126:{return rt.Call(f,"forge/game/card/CardCopyService","copyState","(Lforge/game/card/Card;Lforge/card/CardStateName;Lforge/game/card/Card;Lforge/card/CardStateName;)V","invokestatic",129);}
case 129:{f.Push(f.Locals[0]);f.Pc=130;continue;}
case 130:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=133;continue;}
case 133:{if(!rt.StaticReady(f,"forge/card/CardStateName","Flipped","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Flipped","Lforge/card/CardStateName;"));f.Pc=136;continue;}
case 136:{f.Push(f.Locals[1]);f.Pc=137;continue;}
case 137:{if(!rt.StaticReady(f,"forge/card/CardStateName","Flipped","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Flipped","Lforge/card/CardStateName;"));f.Pc=140;continue;}
case 140:{return rt.Call(f,"forge/game/card/CardCopyService","copyState","(Lforge/game/card/Card;Lforge/card/CardStateName;Lforge/game/card/Card;Lforge/card/CardStateName;)V","invokestatic",143);}
case 143:{f.Pc=281;continue;}
case 146:{f.Push(f.Locals[0]);f.Pc=147;continue;}
case 147:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=150;continue;}
case 150:{return rt.Call(f,"forge/game/card/Card","isTransformable","()Z","invokevirtual",153);}
case 153:{f.Pc=f.Pop().Int==0?236:156;continue;}
case 156:{f.Push(f.Locals[2]);f.Pc=157;continue;}
case 157:{f.Pc=f.Pop().Reference==null?236:160;continue;}
case 160:{if(!rt.StaticReady(f,"forge/game/ability/ApiType","CopySpellAbility","Lforge/game/ability/ApiType;"))return JStep.Continue;f.Push(rt.GetStatic("forge/game/ability/ApiType","CopySpellAbility","Lforge/game/ability/ApiType;"));f.Pc=163;continue;}
case 163:{f.Push(f.Locals[2]);f.Pc=164;continue;}
case 164:{return rt.Call(f,"forge/game/spellability/SpellAbility","getApi","()Lforge/game/ability/ApiType;","invokevirtual",167);}
case 167:{return rt.Call(f,"forge/game/ability/ApiType","equals","(Ljava/lang/Object;)Z","invokevirtual",170);}
case 170:{f.Pc=f.Pop().Int==0?236:173;continue;}
case 173:{f.Push(f.Locals[3]);f.Pc=174;continue;}
case 174:{f.Pc=f.Pop().Reference==null?236:177;continue;}
case 177:{f.Push(f.Locals[3]);f.Pc=178;continue;}
case 178:{return rt.Call(f,"forge/game/spellability/SpellAbility","isSpell","()Z","invokevirtual",181);}
case 181:{f.Pc=f.Pop().Int==0?236:184;continue;}
case 184:{f.Push(f.Locals[3]);f.Pc=185;continue;}
case 185:{return rt.Call(f,"forge/game/spellability/SpellAbility","getHostCard","()Lforge/game/card/Card;","invokevirtual",188);}
case 188:{return rt.Call(f,"forge/game/card/Card","isPermanent","()Z","invokevirtual",191);}
case 191:{f.Pc=f.Pop().Int==0?236:194;continue;}
case 194:{f.Push(f.Locals[0]);f.Pc=195;continue;}
case 195:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=198;continue;}
case 198:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=201;continue;}
case 201:{f.Push(f.Locals[1]);f.Pc=202;continue;}
case 202:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=205;continue;}
case 205:{return rt.Call(f,"forge/game/card/CardCopyService","copyState","(Lforge/game/card/Card;Lforge/card/CardStateName;Lforge/game/card/Card;Lforge/card/CardStateName;)V","invokestatic",208);}
case 208:{f.Push(f.Locals[0]);f.Pc=209;continue;}
case 209:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=212;continue;}
case 212:{if(!rt.StaticReady(f,"forge/card/CardStateName","Backside","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Backside","Lforge/card/CardStateName;"));f.Pc=215;continue;}
case 215:{f.Push(f.Locals[1]);f.Pc=216;continue;}
case 216:{if(!rt.StaticReady(f,"forge/card/CardStateName","Backside","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Backside","Lforge/card/CardStateName;"));f.Pc=219;continue;}
case 219:{return rt.Call(f,"forge/game/card/CardCopyService","copyState","(Lforge/game/card/Card;Lforge/card/CardStateName;Lforge/game/card/Card;Lforge/card/CardStateName;)V","invokestatic",222);}
case 222:{f.Push(f.Locals[1]);f.Pc=223;continue;}
case 223:{f.Push(f.Locals[0]);f.Pc=224;continue;}
case 224:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=227;continue;}
case 227:{return rt.Call(f,"forge/game/card/Card","isBackSide","()Z","invokevirtual",230);}
case 230:{return rt.Call(f,"forge/game/card/Card","setBackSide","(Z)V","invokevirtual",233);}
case 233:{f.Pc=281;continue;}
case 236:{f.Push(f.Locals[6]);f.Pc=238;continue;}
case 238:{f.Pc=f.Pop().Int==0?262:241;continue;}
case 241:{f.Push(f.Locals[0]);f.Pc=242;continue;}
case 242:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=245;continue;}
case 245:{f.Push(f.Locals[0]);f.Pc=246;continue;}
case 246:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=249;continue;}
case 249:{return rt.Call(f,"forge/game/card/Card","getCurrentStateName","()Lforge/card/CardStateName;","invokevirtual",252);}
case 252:{f.Push(f.Locals[1]);f.Pc=253;continue;}
case 253:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=256;continue;}
case 256:{return rt.Call(f,"forge/game/card/CardCopyService","copyState","(Lforge/game/card/Card;Lforge/card/CardStateName;Lforge/game/card/Card;Lforge/card/CardStateName;)V","invokestatic",259);}
case 259:{f.Pc=281;continue;}
case 262:{f.Push(f.Locals[0]);f.Pc=263;continue;}
case 263:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=266;continue;}
case 266:{f.Push(f.Locals[0]);f.Pc=267;continue;}
case 267:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=270;continue;}
case 270:{return rt.Call(f,"forge/game/card/Card","getCurrentStateName","()Lforge/card/CardStateName;","invokevirtual",273);}
case 273:{f.Push(f.Locals[1]);f.Pc=274;continue;}
case 274:{f.Push(f.Locals[1]);f.Pc=275;continue;}
case 275:{return rt.Call(f,"forge/game/card/Card","getCurrentStateName","()Lforge/card/CardStateName;","invokevirtual",278);}
case 278:{return rt.Call(f,"forge/game/card/CardCopyService","copyState","(Lforge/game/card/Card;Lforge/card/CardStateName;Lforge/game/card/Card;Lforge/card/CardStateName;)V","invokestatic",281);}
case 281:{return JStep.ReturnVoid;}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M4929(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[0]);f.Pc=1;continue;}
case 1:{f.Pc=f.Pop().Reference!=null?6:4;continue;}
case 4:{f.Push(JValue.R(null));f.Pc=5;continue;}
case 5:{return JStep.Return(f.Pop());}
case 6:{f.Push(f.Locals[0]);f.Pc=7;continue;}
case 7:{f.Push(JValue.I(rt.IsInstance(f.Pop().Reference,"java/util/Collection")?1:0));f.Pc=10;continue;}
case 10:{f.Pc=f.Pop().Int==0?34:13;continue;}
case 13:{f.Push(f.Locals[0]);f.Pc=14;continue;}
case 14:{var value=f.Pop();if(value.Reference!=null&&!rt.IsInstance(value.Reference,"java/util/Collection"))throw rt.Fault("java/lang/ClassCastException");f.Push(value);f.Pc=17;continue;}
case 17:{f.Locals[3]=f.Pop();f.Pc=18;continue;}
case 18:{if(!rt.EnsureInitialized(f,"java/util/ArrayList"))return JStep.Continue;f.Push(JValue.R(rt.Allocate("java/util/ArrayList")));f.Pc=21;continue;}
case 21:{f.StackOp("dup");f.Pc=22;continue;}
case 22:{f.Push(f.Locals[3]);f.Pc=23;continue;}
case 23:{return rt.Call(f,"java/util/Collection","size","()I","invokeinterface",28);}
case 28:{return rt.Call(f,"java/util/ArrayList","<init>","(I)V","invokespecial",31);}
case 31:{f.Pc=41;continue;}
case 34:{if(!rt.EnsureInitialized(f,"java/util/ArrayList"))return JStep.Continue;f.Push(JValue.R(rt.Allocate("java/util/ArrayList")));f.Pc=37;continue;}
case 37:{f.StackOp("dup");f.Pc=38;continue;}
case 38:{return rt.Call(f,"java/util/ArrayList","<init>","()V","invokespecial",41);}
case 41:{f.Locals[2]=f.Pop();f.Pc=42;continue;}
case 42:{f.Push(f.Locals[0]);f.Pc=43;continue;}
case 43:{return rt.Call(f,"java/lang/Iterable","iterator","()Ljava/util/Iterator;","invokeinterface",48);}
case 48:{f.Locals[3]=f.Pop();f.Pc=49;continue;}
case 49:{f.Push(f.Locals[3]);f.Pc=50;continue;}
case 50:{return rt.Call(f,"java/util/Iterator","hasNext","()Z","invokeinterface",55);}
case 55:{f.Pc=f.Pop().Int==0?92:58;continue;}
case 58:{f.Push(f.Locals[3]);f.Pc=59;continue;}
case 59:{return rt.Call(f,"java/util/Iterator","next","()Ljava/lang/Object;","invokeinterface",64);}
case 64:{var value=f.Pop();if(value.Reference!=null&&!rt.IsInstance(value.Reference,"forge/game/card/Card"))throw rt.Fault("java/lang/ClassCastException");f.Push(value);f.Pc=67;continue;}
case 67:{f.Locals[4]=f.Pop();f.Pc=69;continue;}
case 69:{f.Push(f.Locals[2]);f.Pc=70;continue;}
case 70:{if(!rt.EnsureInitialized(f,"forge/game/card/CardCopyService"))return JStep.Continue;f.Push(JValue.R(rt.Allocate("forge/game/card/CardCopyService")));f.Pc=73;continue;}
case 73:{f.StackOp("dup");f.Pc=74;continue;}
case 74:{f.Push(f.Locals[4]);f.Pc=76;continue;}
case 76:{return rt.Call(f,"forge/game/card/CardCopyService","<init>","(Lforge/game/card/Card;)V","invokespecial",79);}
case 79:{f.Push(f.Locals[1]);f.Pc=80;continue;}
case 80:{return rt.Call(f,"forge/game/card/CardCopyService","getLKICopy","(Ljava/util/Map;)Lforge/game/card/Card;","invokevirtual",83);}
case 83:{return rt.Call(f,"java/util/List","add","(Ljava/lang/Object;)Z","invokeinterface",88);}
case 88:{f.StackOp("pop");f.Pc=89;continue;}
case 89:{f.Pc=49;continue;}
case 92:{f.Push(f.Locals[2]);f.Pc=93;continue;}
case 93:{return JStep.Return(f.Pop());}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M4930(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{if(!rt.EnsureInitialized(f,"forge/game/card/CardCopyService"))return JStep.Continue;f.Push(JValue.R(rt.Allocate("forge/game/card/CardCopyService")));f.Pc=3;continue;}
case 3:{f.StackOp("dup");f.Pc=4;continue;}
case 4:{f.Push(f.Locals[0]);f.Pc=5;continue;}
case 5:{return rt.Call(f,"forge/game/card/CardCopyService","<init>","(Lforge/game/card/Card;)V","invokespecial",8);}
case 8:{return rt.Call(f,"forge/game/card/CardCopyService","getLKICopy","()Lforge/game/card/Card;","invokevirtual",11);}
case 11:{return JStep.Return(f.Pop());}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M4931(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{if(!rt.EnsureInitialized(f,"forge/game/card/CardCopyService"))return JStep.Continue;f.Push(JValue.R(rt.Allocate("forge/game/card/CardCopyService")));f.Pc=3;continue;}
case 3:{f.StackOp("dup");f.Pc=4;continue;}
case 4:{f.Push(f.Locals[0]);f.Pc=5;continue;}
case 5:{return rt.Call(f,"forge/game/card/CardCopyService","<init>","(Lforge/game/card/Card;)V","invokespecial",8);}
case 8:{f.Push(f.Locals[1]);f.Pc=9;continue;}
case 9:{return rt.Call(f,"forge/game/card/CardCopyService","getLKICopy","(Ljava/util/Map;)Lforge/game/card/Card;","invokevirtual",12);}
case 12:{return JStep.Return(f.Pop());}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M4932(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[0]);f.Pc=1;continue;}
case 1:{f.Push(JValue.I(rt.IsInstance(f.Pop().Reference,"forge/game/card/Card")?1:0));f.Pc=4;continue;}
case 4:{f.Pc=f.Pop().Int==0?23:7;continue;}
case 7:{if(!rt.EnsureInitialized(f,"forge/game/card/CardCopyService"))return JStep.Continue;f.Push(JValue.R(rt.Allocate("forge/game/card/CardCopyService")));f.Pc=10;continue;}
case 10:{f.StackOp("dup");f.Pc=11;continue;}
case 11:{f.Push(f.Locals[0]);f.Pc=12;continue;}
case 12:{var value=f.Pop();if(value.Reference!=null&&!rt.IsInstance(value.Reference,"forge/game/card/Card"))throw rt.Fault("java/lang/ClassCastException");f.Push(value);f.Pc=15;continue;}
case 15:{return rt.Call(f,"forge/game/card/CardCopyService","<init>","(Lforge/game/card/Card;)V","invokespecial",18);}
case 18:{f.Push(f.Locals[1]);f.Pc=19;continue;}
case 19:{return rt.Call(f,"forge/game/card/CardCopyService","getLKICopy","(Ljava/util/Map;)Lforge/game/card/Card;","invokevirtual",22);}
case 22:{return JStep.Return(f.Pop());}
case 23:{f.Push(f.Locals[0]);f.Pc=24;continue;}
case 24:{return JStep.Return(f.Pop());}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M4933(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[0]);f.Pc=1;continue;}
case 1:{return rt.Call(f,"com/google/common/collect/Maps","newHashMap","()Ljava/util/HashMap;","invokestatic",4);}
case 4:{return rt.Call(f,"forge/game/card/CardCopyService","getLKICopy","(Ljava/util/Map;)Lforge/game/card/Card;","invokevirtual",7);}
case 7:{return JStep.Return(f.Pop());}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M4934(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[1]);f.Pc=1;continue;}
case 1:{return rt.Call(f,"forge/game/card/CardView","getCurrentState","()Lforge/game/card/CardView$CardStateView;","invokevirtual",4);}
case 4:{if(!rt.StaticReady(f,"forge/trackable/TrackableProperty","AbilityText","Lforge/trackable/TrackableProperty;"))return JStep.Continue;f.Push(rt.GetStatic("forge/trackable/TrackableProperty","AbilityText","Lforge/trackable/TrackableProperty;"));f.Pc=7;continue;}
case 7:{f.Push(f.Locals[0]);f.Pc=8;continue;}
case 8:{return rt.Call(f,"forge/game/card/CardView","getCurrentState","()Lforge/game/card/CardView$CardStateView;","invokevirtual",11);}
case 11:{return rt.Call(f,"forge/game/card/CardView$CardStateView","getAbilityText","()Ljava/lang/String;","invokevirtual",14);}
case 14:{return rt.Call(f,"forge/game/card/CardView$CardStateView","set","(Lforge/trackable/TrackableProperty;Ljava/lang/Object;)V","invokevirtual",17);}
case 17:{f.Push(f.Locals[0]);f.Pc=18;continue;}
case 18:{return rt.Call(f,"forge/game/card/CardView","hasAlternateState","()Z","invokevirtual",21);}
case 21:{f.Pc=f.Pop().Int==0?48:24;continue;}
case 24:{f.Push(f.Locals[1]);f.Pc=25;continue;}
case 25:{return rt.Call(f,"forge/game/card/CardView","hasAlternateState","()Z","invokevirtual",28);}
case 28:{f.Pc=f.Pop().Int==0?48:31;continue;}
case 31:{f.Push(f.Locals[1]);f.Pc=32;continue;}
case 32:{return rt.Call(f,"forge/game/card/CardView","getAlternateState","()Lforge/game/card/CardView$CardStateView;","invokevirtual",35);}
case 35:{if(!rt.StaticReady(f,"forge/trackable/TrackableProperty","AbilityText","Lforge/trackable/TrackableProperty;"))return JStep.Continue;f.Push(rt.GetStatic("forge/trackable/TrackableProperty","AbilityText","Lforge/trackable/TrackableProperty;"));f.Pc=38;continue;}
case 38:{f.Push(f.Locals[0]);f.Pc=39;continue;}
case 39:{return rt.Call(f,"forge/game/card/CardView","getAlternateState","()Lforge/game/card/CardView$CardStateView;","invokevirtual",42);}
case 42:{return rt.Call(f,"forge/game/card/CardView$CardStateView","getAbilityText","()Ljava/lang/String;","invokevirtual",45);}
case 45:{return rt.Call(f,"forge/game/card/CardView$CardStateView","set","(Lforge/trackable/TrackableProperty;Ljava/lang/Object;)V","invokevirtual",48);}
case 48:{return JStep.ReturnVoid;}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}

internal static JStep M4935(JRuntime rt,JFrame f)
{
while(rt.Tick()){f.LastPc=f.Pc;switch(f.Pc){
case 0:{f.Push(f.Locals[0]);f.Pc=1;continue;}
case 1:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=4;continue;}
case 4:{f.Pc=f.Pop().Reference!=null?9:7;continue;}
case 7:{f.Push(JValue.R(null));f.Pc=8;continue;}
case 8:{return JStep.Return(f.Pop());}
case 9:{f.Push(f.Locals[1]);f.Pc=10;continue;}
case 10:{f.Push(f.Locals[0]);f.Pc=11;continue;}
case 11:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=14;continue;}
case 14:{return rt.Call(f,"forge/game/card/Card","getId","()I","invokevirtual",17);}
case 17:{return rt.Call(f,"java/lang/Integer","valueOf","(I)Ljava/lang/Integer;","invokestatic",20);}
case 20:{return rt.Call(f,"java/util/Map","get","(Ljava/lang/Object;)Ljava/lang/Object;","invokeinterface",25);}
case 25:{var value=f.Pop();if(value.Reference!=null&&!rt.IsInstance(value.Reference,"forge/game/card/Card"))throw rt.Fault("java/lang/ClassCastException");f.Push(value);f.Pc=28;continue;}
case 28:{f.Locals[2]=f.Pop();f.Pc=29;continue;}
case 29:{f.Push(f.Locals[2]);f.Pc=30;continue;}
case 30:{f.Pc=f.Pop().Reference==null?35:33;continue;}
case 33:{f.Push(f.Locals[2]);f.Pc=34;continue;}
case 34:{return JStep.Return(f.Pop());}
case 35:{f.Push(f.Locals[1]);f.Pc=36;continue;}
case 36:{return rt.Call(f,"java/util/Map","isEmpty","()Z","invokeinterface",41);}
case 41:{f.Pc=f.Pop().Int==0?107:44;continue;}
case 44:{if(!rt.EnsureInitialized(f,"io/sentry/Breadcrumb"))return JStep.Continue;f.Push(JValue.R(rt.Allocate("io/sentry/Breadcrumb")));f.Pc=47;continue;}
case 47:{f.StackOp("dup");f.Pc=48;continue;}
case 48:{f.Push(JValue.R(rt.String("CardUtil:getLKICopy copy object")));f.Pc=51;continue;}
case 51:{return rt.Call(f,"io/sentry/Breadcrumb","<init>","(Ljava/lang/String;)V","invokespecial",54);}
case 54:{f.Locals[3]=f.Pop();f.Pc=55;continue;}
case 55:{f.Push(f.Locals[3]);f.Pc=56;continue;}
case 56:{f.Push(JValue.R(rt.String("Card")));f.Pc=59;continue;}
case 59:{f.Push(f.Locals[0]);f.Pc=60;continue;}
case 60:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=63;continue;}
case 63:{return rt.Call(f,"forge/game/card/Card","getName","()Ljava/lang/String;","invokevirtual",66);}
case 66:{return rt.Call(f,"io/sentry/Breadcrumb","setData","(Ljava/lang/String;Ljava/lang/Object;)V","invokevirtual",69);}
case 69:{f.Push(f.Locals[3]);f.Pc=70;continue;}
case 70:{f.Push(JValue.R(rt.String("CardState")));f.Pc=73;continue;}
case 73:{f.Push(f.Locals[0]);f.Pc=74;continue;}
case 74:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=77;continue;}
case 77:{return rt.Call(f,"forge/game/card/Card","getCurrentStateName","()Lforge/card/CardStateName;","invokevirtual",80);}
case 80:{return rt.Call(f,"forge/card/CardStateName","toString","()Ljava/lang/String;","invokevirtual",83);}
case 83:{return rt.Call(f,"io/sentry/Breadcrumb","setData","(Ljava/lang/String;Ljava/lang/Object;)V","invokevirtual",86);}
case 86:{f.Push(f.Locals[3]);f.Pc=87;continue;}
case 87:{f.Push(JValue.R(rt.String("Player")));f.Pc=90;continue;}
case 90:{f.Push(f.Locals[0]);f.Pc=91;continue;}
case 91:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=94;continue;}
case 94:{return rt.Call(f,"forge/game/card/Card","getController","()Lforge/game/player/Player;","invokevirtual",97);}
case 97:{return rt.Call(f,"forge/game/player/Player","getName","()Ljava/lang/String;","invokevirtual",100);}
case 100:{return rt.Call(f,"io/sentry/Breadcrumb","setData","(Ljava/lang/String;Ljava/lang/Object;)V","invokevirtual",103);}
case 103:{f.Push(f.Locals[3]);f.Pc=104;continue;}
case 104:{return rt.Call(f,"io/sentry/Sentry","addBreadcrumb","(Lio/sentry/Breadcrumb;)V","invokestatic",107);}
case 107:{f.Push(f.Locals[0]);f.Pc=108;continue;}
case 108:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=111;continue;}
case 111:{f.Push(JValue.I(rt.IsInstance(f.Pop().Reference,"forge/game/ability/effects/DetachedCardEffect")?1:0));f.Pc=114;continue;}
case 114:{f.Pc=f.Pop().Int==0?136:117;continue;}
case 117:{if(!rt.EnsureInitialized(f,"forge/game/ability/effects/DetachedCardEffect"))return JStep.Continue;f.Push(JValue.R(rt.Allocate("forge/game/ability/effects/DetachedCardEffect")));f.Pc=120;continue;}
case 120:{f.StackOp("dup");f.Pc=121;continue;}
case 121:{f.Push(f.Locals[0]);f.Pc=122;continue;}
case 122:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=125;continue;}
case 125:{var value=f.Pop();if(value.Reference!=null&&!rt.IsInstance(value.Reference,"forge/game/ability/effects/DetachedCardEffect"))throw rt.Fault("java/lang/ClassCastException");f.Push(value);f.Pc=128;continue;}
case 128:{f.Push(JValue.I(0));f.Pc=129;continue;}
case 129:{return rt.Call(f,"forge/game/ability/effects/DetachedCardEffect","<init>","(Lforge/game/ability/effects/DetachedCardEffect;Z)V","invokespecial",132);}
case 132:{f.Locals[3]=f.Pop();f.Pc=133;continue;}
case 133:{f.Pc=167;continue;}
case 136:{if(!rt.EnsureInitialized(f,"forge/game/card/Card"))return JStep.Continue;f.Push(JValue.R(rt.Allocate("forge/game/card/Card")));f.Pc=139;continue;}
case 139:{f.StackOp("dup");f.Pc=140;continue;}
case 140:{f.Push(f.Locals[0]);f.Pc=141;continue;}
case 141:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=144;continue;}
case 144:{return rt.Call(f,"forge/game/card/Card","getId","()I","invokevirtual",147);}
case 147:{f.Push(f.Locals[0]);f.Pc=148;continue;}
case 148:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=151;continue;}
case 151:{return rt.Call(f,"forge/game/card/Card","getPaperCard","()Lforge/item/IPaperCard;","invokevirtual",154);}
case 154:{f.Push(f.Locals[0]);f.Pc=155;continue;}
case 155:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=158;continue;}
case 158:{return rt.Call(f,"forge/game/card/Card","getGame","()Lforge/game/Game;","invokevirtual",161);}
case 161:{f.Push(JValue.R(null));f.Pc=162;continue;}
case 162:{f.Push(JValue.I(1));f.Pc=163;continue;}
case 163:{return rt.Call(f,"forge/game/card/Card","<init>","(ILforge/item/IPaperCard;Lforge/game/Game;Lforge/trackable/Tracker;Z)V","invokespecial",166);}
case 166:{f.Locals[3]=f.Pop();f.Pc=167;continue;}
case 167:{f.Push(f.Locals[1]);f.Pc=168;continue;}
case 168:{f.Push(f.Locals[0]);f.Pc=169;continue;}
case 169:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=172;continue;}
case 172:{return rt.Call(f,"forge/game/card/Card","getId","()I","invokevirtual",175);}
case 175:{return rt.Call(f,"java/lang/Integer","valueOf","(I)Ljava/lang/Integer;","invokestatic",178);}
case 178:{f.Push(f.Locals[3]);f.Pc=179;continue;}
case 179:{return rt.Call(f,"java/util/Map","put","(Ljava/lang/Object;Ljava/lang/Object;)Ljava/lang/Object;","invokeinterface",184);}
case 184:{f.StackOp("pop");f.Pc=185;continue;}
case 185:{f.Push(f.Locals[3]);f.Pc=186;continue;}
case 186:{f.Push(f.Locals[0]);f.Pc=187;continue;}
case 187:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=190;continue;}
case 190:{return rt.Call(f,"forge/game/card/Card","getSetCode","()Ljava/lang/String;","invokevirtual",193);}
case 193:{return rt.Call(f,"forge/game/card/Card","setSetCode","(Ljava/lang/String;)V","invokevirtual",196);}
case 196:{f.Push(f.Locals[3]);f.Pc=197;continue;}
case 197:{f.Push(f.Locals[0]);f.Pc=198;continue;}
case 198:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=201;continue;}
case 201:{return rt.Call(f,"forge/game/card/Card","getOwner","()Lforge/game/player/Player;","invokevirtual",204);}
case 204:{return rt.Call(f,"forge/game/card/Card","setOwner","(Lforge/game/player/Player;)V","invokevirtual",207);}
case 207:{f.Push(f.Locals[3]);f.Pc=208;continue;}
case 208:{f.Push(f.Locals[0]);f.Pc=209;continue;}
case 209:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=212;continue;}
case 212:{return rt.Call(f,"forge/game/card/Card","getController","()Lforge/game/player/Player;","invokevirtual",215);}
case 215:{f.Push(JValue.L(0));f.Pc=216;continue;}
case 216:{return rt.Call(f,"forge/game/card/Card","setController","(Lforge/game/player/Player;J)V","invokevirtual",219);}
case 219:{f.Push(f.Locals[3]);f.Pc=220;continue;}
case 220:{f.Push(f.Locals[0]);f.Pc=221;continue;}
case 221:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=224;continue;}
case 224:{return rt.Call(f,"forge/game/card/Card","isCommander","()Z","invokevirtual",227);}
case 227:{return rt.Call(f,"forge/game/card/Card","setCommander","(Z)V","invokevirtual",230);}
case 230:{f.Push(f.Locals[3]);f.Pc=231;continue;}
case 231:{f.Push(f.Locals[0]);f.Pc=232;continue;}
case 232:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=235;continue;}
case 235:{return rt.Call(f,"forge/game/card/Card","isCollectible","()Z","invokevirtual",238);}
case 238:{return rt.Call(f,"forge/game/card/Card","setCollectible","(Z)V","invokevirtual",241);}
case 241:{f.Push(f.Locals[3]);f.Pc=242;continue;}
case 242:{f.Push(f.Locals[0]);f.Pc=243;continue;}
case 243:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=246;continue;}
case 246:{return rt.Call(f,"forge/game/card/Card","getCMC","()I","invokevirtual",249);}
case 249:{return rt.Call(f,"forge/game/card/Card","setLKICMC","(I)V","invokevirtual",252);}
case 252:{f.Push(f.Locals[3]);f.Pc=253;continue;}
case 253:{f.Push(f.Locals[0]);f.Pc=254;continue;}
case 254:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=257;continue;}
case 257:{return rt.Call(f,"forge/game/card/Card","getLastKnownZone","()Lforge/game/zone/Zone;","invokevirtual",260);}
case 260:{return rt.Call(f,"forge/game/card/Card","setLastKnownZone","(Lforge/game/zone/Zone;)V","invokevirtual",263);}
case 263:{f.Push(f.Locals[3]);f.Pc=264;continue;}
case 264:{f.Push(f.Locals[0]);f.Pc=265;continue;}
case 265:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=268;continue;}
case 268:{return rt.Call(f,"forge/game/card/Card","getEffectSource","()Lforge/game/card/Card;","invokevirtual",271);}
case 271:{f.Push(f.Locals[1]);f.Pc=272;continue;}
case 272:{return rt.Call(f,"forge/game/card/CardCopyService","getLKICopy","(Lforge/game/card/Card;Ljava/util/Map;)Lforge/game/card/Card;","invokestatic",275);}
case 275:{return rt.Call(f,"forge/game/card/Card","setEffectSource","(Lforge/game/card/Card;)V","invokevirtual",278);}
case 278:{f.Push(f.Locals[0]);f.Pc=279;continue;}
case 279:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=282;continue;}
case 282:{return rt.Call(f,"forge/game/card/Card","getOnlyOriginalStateForCopy","()Lforge/game/card/CardState;","invokevirtual",285);}
case 285:{f.Locals[4]=f.Pop();f.Pc=287;continue;}
case 287:{f.Push(f.Locals[4]);f.Pc=289;continue;}
case 289:{f.Pc=f.Pop().Reference==null?305:292;continue;}
case 292:{f.Push(f.Locals[3]);f.Pc=293;continue;}
case 293:{return rt.Call(f,"forge/game/card/Card","getCurrentState","()Lforge/game/card/CardState;","invokevirtual",296);}
case 296:{f.Push(f.Locals[4]);f.Pc=298;continue;}
case 298:{f.Push(JValue.I(1));f.Pc=299;continue;}
case 299:{return rt.Call(f,"forge/game/card/CardState","copyFrom","(Lforge/game/card/CardState;Z)V","invokevirtual",302);}
case 302:{f.Pc=677;continue;}
case 305:{f.Push(f.Locals[0]);f.Pc=306;continue;}
case 306:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=309;continue;}
case 309:{return rt.Call(f,"forge/game/card/Card","isFlipCard","()Z","invokevirtual",312);}
case 312:{f.Pc=f.Pop().Int==0?368:315;continue;}
case 315:{f.Push(f.Locals[3]);f.Pc=316;continue;}
case 316:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=319;continue;}
case 319:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",322);}
case 322:{f.Push(f.Locals[0]);f.Pc=323;continue;}
case 323:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=326;continue;}
case 326:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=329;continue;}
case 329:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",332);}
case 332:{f.Push(JValue.I(1));f.Pc=333;continue;}
case 333:{return rt.Call(f,"forge/game/card/CardState","copyFrom","(Lforge/game/card/CardState;Z)V","invokevirtual",336);}
case 336:{f.Push(f.Locals[3]);f.Pc=337;continue;}
case 337:{if(!rt.StaticReady(f,"forge/card/CardStateName","Flipped","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Flipped","Lforge/card/CardStateName;"));f.Pc=340;continue;}
case 340:{f.Push(JValue.I(0));f.Pc=341;continue;}
case 341:{return rt.Call(f,"forge/game/card/Card","addAlternateState","(Lforge/card/CardStateName;Z)V","invokevirtual",344);}
case 344:{f.Push(f.Locals[3]);f.Pc=345;continue;}
case 345:{if(!rt.StaticReady(f,"forge/card/CardStateName","Flipped","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Flipped","Lforge/card/CardStateName;"));f.Pc=348;continue;}
case 348:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",351);}
case 351:{f.Push(f.Locals[0]);f.Pc=352;continue;}
case 352:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=355;continue;}
case 355:{if(!rt.StaticReady(f,"forge/card/CardStateName","Flipped","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Flipped","Lforge/card/CardStateName;"));f.Pc=358;continue;}
case 358:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",361);}
case 361:{f.Push(JValue.I(1));f.Pc=362;continue;}
case 362:{return rt.Call(f,"forge/game/card/CardState","copyFrom","(Lforge/game/card/CardState;Z)V","invokevirtual",365);}
case 365:{f.Pc=677;continue;}
case 368:{f.Push(f.Locals[0]);f.Pc=369;continue;}
case 369:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=372;continue;}
case 372:{return rt.Call(f,"forge/game/card/Card","isTransformable","()Z","invokevirtual",375);}
case 375:{f.Pc=f.Pop().Int==0?431:378;continue;}
case 378:{f.Push(f.Locals[3]);f.Pc=379;continue;}
case 379:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=382;continue;}
case 382:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",385);}
case 385:{f.Push(f.Locals[0]);f.Pc=386;continue;}
case 386:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=389;continue;}
case 389:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=392;continue;}
case 392:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",395);}
case 395:{f.Push(JValue.I(1));f.Pc=396;continue;}
case 396:{return rt.Call(f,"forge/game/card/CardState","copyFrom","(Lforge/game/card/CardState;Z)V","invokevirtual",399);}
case 399:{f.Push(f.Locals[3]);f.Pc=400;continue;}
case 400:{if(!rt.StaticReady(f,"forge/card/CardStateName","Backside","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Backside","Lforge/card/CardStateName;"));f.Pc=403;continue;}
case 403:{f.Push(JValue.I(0));f.Pc=404;continue;}
case 404:{return rt.Call(f,"forge/game/card/Card","addAlternateState","(Lforge/card/CardStateName;Z)V","invokevirtual",407);}
case 407:{f.Push(f.Locals[3]);f.Pc=408;continue;}
case 408:{if(!rt.StaticReady(f,"forge/card/CardStateName","Backside","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Backside","Lforge/card/CardStateName;"));f.Pc=411;continue;}
case 411:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",414);}
case 414:{f.Push(f.Locals[0]);f.Pc=415;continue;}
case 415:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=418;continue;}
case 418:{if(!rt.StaticReady(f,"forge/card/CardStateName","Backside","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Backside","Lforge/card/CardStateName;"));f.Pc=421;continue;}
case 421:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",424);}
case 424:{f.Push(JValue.I(1));f.Pc=425;continue;}
case 425:{return rt.Call(f,"forge/game/card/CardState","copyFrom","(Lforge/game/card/CardState;Z)V","invokevirtual",428);}
case 428:{f.Pc=677;continue;}
case 431:{f.Push(f.Locals[0]);f.Pc=432;continue;}
case 432:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=435;continue;}
case 435:{if(!rt.StaticReady(f,"forge/card/CardStateName","Secondary","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Secondary","Lforge/card/CardStateName;"));f.Pc=438;continue;}
case 438:{return rt.Call(f,"forge/game/card/Card","hasState","(Lforge/card/CardStateName;)Z","invokevirtual",441);}
case 441:{f.Pc=f.Pop().Int==0?497:444;continue;}
case 444:{f.Push(f.Locals[3]);f.Pc=445;continue;}
case 445:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=448;continue;}
case 448:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",451);}
case 451:{f.Push(f.Locals[0]);f.Pc=452;continue;}
case 452:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=455;continue;}
case 455:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=458;continue;}
case 458:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",461);}
case 461:{f.Push(JValue.I(1));f.Pc=462;continue;}
case 462:{return rt.Call(f,"forge/game/card/CardState","copyFrom","(Lforge/game/card/CardState;Z)V","invokevirtual",465);}
case 465:{f.Push(f.Locals[3]);f.Pc=466;continue;}
case 466:{if(!rt.StaticReady(f,"forge/card/CardStateName","Secondary","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Secondary","Lforge/card/CardStateName;"));f.Pc=469;continue;}
case 469:{f.Push(JValue.I(0));f.Pc=470;continue;}
case 470:{return rt.Call(f,"forge/game/card/Card","addAlternateState","(Lforge/card/CardStateName;Z)V","invokevirtual",473);}
case 473:{f.Push(f.Locals[3]);f.Pc=474;continue;}
case 474:{if(!rt.StaticReady(f,"forge/card/CardStateName","Secondary","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Secondary","Lforge/card/CardStateName;"));f.Pc=477;continue;}
case 477:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",480);}
case 480:{f.Push(f.Locals[0]);f.Pc=481;continue;}
case 481:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=484;continue;}
case 484:{if(!rt.StaticReady(f,"forge/card/CardStateName","Secondary","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Secondary","Lforge/card/CardStateName;"));f.Pc=487;continue;}
case 487:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",490);}
case 490:{f.Push(JValue.I(1));f.Pc=491;continue;}
case 491:{return rt.Call(f,"forge/game/card/CardState","copyFrom","(Lforge/game/card/CardState;Z)V","invokevirtual",494);}
case 494:{f.Pc=677;continue;}
case 497:{f.Push(f.Locals[0]);f.Pc=498;continue;}
case 498:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=501;continue;}
case 501:{if(!rt.StaticReady(f,"forge/card/CardStateName","PreparedSpell","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","PreparedSpell","Lforge/card/CardStateName;"));f.Pc=504;continue;}
case 504:{return rt.Call(f,"forge/game/card/Card","hasState","(Lforge/card/CardStateName;)Z","invokevirtual",507);}
case 507:{f.Pc=f.Pop().Int==0?563:510;continue;}
case 510:{f.Push(f.Locals[3]);f.Pc=511;continue;}
case 511:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=514;continue;}
case 514:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",517);}
case 517:{f.Push(f.Locals[0]);f.Pc=518;continue;}
case 518:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=521;continue;}
case 521:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=524;continue;}
case 524:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",527);}
case 527:{f.Push(JValue.I(1));f.Pc=528;continue;}
case 528:{return rt.Call(f,"forge/game/card/CardState","copyFrom","(Lforge/game/card/CardState;Z)V","invokevirtual",531);}
case 531:{f.Push(f.Locals[3]);f.Pc=532;continue;}
case 532:{if(!rt.StaticReady(f,"forge/card/CardStateName","PreparedSpell","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","PreparedSpell","Lforge/card/CardStateName;"));f.Pc=535;continue;}
case 535:{f.Push(JValue.I(0));f.Pc=536;continue;}
case 536:{return rt.Call(f,"forge/game/card/Card","addAlternateState","(Lforge/card/CardStateName;Z)V","invokevirtual",539);}
case 539:{f.Push(f.Locals[3]);f.Pc=540;continue;}
case 540:{if(!rt.StaticReady(f,"forge/card/CardStateName","PreparedSpell","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","PreparedSpell","Lforge/card/CardStateName;"));f.Pc=543;continue;}
case 543:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",546);}
case 546:{f.Push(f.Locals[0]);f.Pc=547;continue;}
case 547:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=550;continue;}
case 550:{if(!rt.StaticReady(f,"forge/card/CardStateName","PreparedSpell","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","PreparedSpell","Lforge/card/CardStateName;"));f.Pc=553;continue;}
case 553:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",556);}
case 556:{f.Push(JValue.I(1));f.Pc=557;continue;}
case 557:{return rt.Call(f,"forge/game/card/CardState","copyFrom","(Lforge/game/card/CardState;Z)V","invokevirtual",560);}
case 560:{f.Pc=677;continue;}
case 563:{f.Push(f.Locals[0]);f.Pc=564;continue;}
case 564:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=567;continue;}
case 567:{return rt.Call(f,"forge/game/card/Card","isSplitCard","()Z","invokevirtual",570);}
case 570:{f.Pc=f.Pop().Int==0?655:573;continue;}
case 573:{f.Push(f.Locals[3]);f.Pc=574;continue;}
case 574:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=577;continue;}
case 577:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",580);}
case 580:{f.Push(f.Locals[0]);f.Pc=581;continue;}
case 581:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=584;continue;}
case 584:{if(!rt.StaticReady(f,"forge/card/CardStateName","Original","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","Original","Lforge/card/CardStateName;"));f.Pc=587;continue;}
case 587:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",590);}
case 590:{f.Push(JValue.I(1));f.Pc=591;continue;}
case 591:{return rt.Call(f,"forge/game/card/CardState","copyFrom","(Lforge/game/card/CardState;Z)V","invokevirtual",594);}
case 594:{f.Push(f.Locals[3]);f.Pc=595;continue;}
case 595:{if(!rt.StaticReady(f,"forge/card/CardStateName","LeftSplit","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","LeftSplit","Lforge/card/CardStateName;"));f.Pc=598;continue;}
case 598:{f.Push(JValue.I(0));f.Pc=599;continue;}
case 599:{return rt.Call(f,"forge/game/card/Card","addAlternateState","(Lforge/card/CardStateName;Z)V","invokevirtual",602);}
case 602:{f.Push(f.Locals[3]);f.Pc=603;continue;}
case 603:{if(!rt.StaticReady(f,"forge/card/CardStateName","LeftSplit","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","LeftSplit","Lforge/card/CardStateName;"));f.Pc=606;continue;}
case 606:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",609);}
case 609:{f.Push(f.Locals[0]);f.Pc=610;continue;}
case 610:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=613;continue;}
case 613:{if(!rt.StaticReady(f,"forge/card/CardStateName","LeftSplit","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","LeftSplit","Lforge/card/CardStateName;"));f.Pc=616;continue;}
case 616:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",619);}
case 619:{f.Push(JValue.I(1));f.Pc=620;continue;}
case 620:{return rt.Call(f,"forge/game/card/CardState","copyFrom","(Lforge/game/card/CardState;Z)V","invokevirtual",623);}
case 623:{f.Push(f.Locals[3]);f.Pc=624;continue;}
case 624:{if(!rt.StaticReady(f,"forge/card/CardStateName","RightSplit","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","RightSplit","Lforge/card/CardStateName;"));f.Pc=627;continue;}
case 627:{f.Push(JValue.I(0));f.Pc=628;continue;}
case 628:{return rt.Call(f,"forge/game/card/Card","addAlternateState","(Lforge/card/CardStateName;Z)V","invokevirtual",631);}
case 631:{f.Push(f.Locals[3]);f.Pc=632;continue;}
case 632:{if(!rt.StaticReady(f,"forge/card/CardStateName","RightSplit","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","RightSplit","Lforge/card/CardStateName;"));f.Pc=635;continue;}
case 635:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",638);}
case 638:{f.Push(f.Locals[0]);f.Pc=639;continue;}
case 639:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=642;continue;}
case 642:{if(!rt.StaticReady(f,"forge/card/CardStateName","RightSplit","Lforge/card/CardStateName;"))return JStep.Continue;f.Push(rt.GetStatic("forge/card/CardStateName","RightSplit","Lforge/card/CardStateName;"));f.Pc=645;continue;}
case 645:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",648);}
case 648:{f.Push(JValue.I(1));f.Pc=649;continue;}
case 649:{return rt.Call(f,"forge/game/card/CardState","copyFrom","(Lforge/game/card/CardState;Z)V","invokevirtual",652);}
case 652:{f.Pc=677;continue;}
case 655:{f.Push(f.Locals[3]);f.Pc=656;continue;}
case 656:{return rt.Call(f,"forge/game/card/Card","getCurrentState","()Lforge/game/card/CardState;","invokevirtual",659);}
case 659:{f.Push(f.Locals[0]);f.Pc=660;continue;}
case 660:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=663;continue;}
case 663:{f.Push(f.Locals[0]);f.Pc=664;continue;}
case 664:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=667;continue;}
case 667:{return rt.Call(f,"forge/game/card/Card","getFaceupCardStateName","()Lforge/card/CardStateName;","invokevirtual",670);}
case 670:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",673);}
case 673:{f.Push(JValue.I(1));f.Pc=674;continue;}
case 674:{return rt.Call(f,"forge/game/card/CardState","copyFrom","(Lforge/game/card/CardState;Z)V","invokevirtual",677);}
case 677:{f.Push(f.Locals[3]);f.Pc=678;continue;}
case 678:{f.Push(f.Locals[0]);f.Pc=679;continue;}
case 679:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=682;continue;}
case 682:{return rt.Call(f,"forge/game/card/Card","isFlipped","()Z","invokevirtual",685);}
case 685:{return rt.Call(f,"forge/game/card/Card","setFlipped","(Z)V","invokevirtual",688);}
case 688:{f.Push(f.Locals[3]);f.Pc=689;continue;}
case 689:{f.Push(f.Locals[0]);f.Pc=690;continue;}
case 690:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=693;continue;}
case 693:{return rt.Call(f,"forge/game/card/Card","isBackSide","()Z","invokevirtual",696);}
case 696:{return rt.Call(f,"forge/game/card/Card","setBackSide","(Z)V","invokevirtual",699);}
case 699:{f.Push(f.Locals[3]);f.Pc=700;continue;}
case 700:{return rt.Call(f,"forge/game/card/Card","hasAlternateState","()Z","invokevirtual",703);}
case 703:{f.Pc=f.Pop().Int==0?720:706;continue;}
case 706:{f.Push(f.Locals[3]);f.Pc=707;continue;}
case 707:{f.Push(f.Locals[0]);f.Pc=708;continue;}
case 708:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=711;continue;}
case 711:{return rt.Call(f,"forge/game/card/Card","getCurrentStateName","()Lforge/card/CardStateName;","invokevirtual",714);}
case 714:{f.Push(JValue.I(0));f.Pc=715;continue;}
case 715:{f.Push(JValue.I(1));f.Pc=716;continue;}
case 716:{return rt.Call(f,"forge/game/card/Card","setState","(Lforge/card/CardStateName;ZZ)Z","invokevirtual",719);}
case 719:{f.StackOp("pop");f.Pc=720;continue;}
case 720:{f.Push(f.Locals[0]);f.Pc=721;continue;}
case 721:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=724;continue;}
case 724:{return rt.Call(f,"forge/game/card/Card","isFaceDown","()Z","invokevirtual",727);}
case 727:{f.Pc=f.Pop().Int==0?756:730;continue;}
case 730:{f.Push(f.Locals[3]);f.Pc=731;continue;}
case 731:{return rt.Call(f,"forge/game/card/Card","turnFaceDownNoUpdate","()Z","invokevirtual",734);}
case 734:{f.StackOp("pop");f.Pc=735;continue;}
case 735:{f.Push(f.Locals[3]);f.Pc=736;continue;}
case 736:{if(!rt.EnsureInitialized(f,"forge/card/CardType"))return JStep.Continue;f.Push(JValue.R(rt.Allocate("forge/card/CardType")));f.Pc=739;continue;}
case 739:{f.StackOp("dup");f.Pc=740;continue;}
case 740:{f.Push(f.Locals[0]);f.Pc=741;continue;}
case 741:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=744;continue;}
case 744:{return rt.Call(f,"forge/game/card/Card","getFaceDownState","()Lforge/game/card/CardState;","invokevirtual",747);}
case 747:{return rt.Call(f,"forge/game/card/CardState","getType","()Lforge/card/CardTypeView;","invokevirtual",750);}
case 750:{return rt.Call(f,"forge/card/CardType","<init>","(Lforge/card/CardTypeView;)V","invokespecial",753);}
case 753:{return rt.Call(f,"forge/game/card/Card","setType","(Lforge/card/CardType;)V","invokevirtual",756);}
case 756:{f.Push(f.Locals[3]);f.Pc=757;continue;}
case 757:{return rt.Call(f,"forge/game/card/Card","updateStateForView","()V","invokevirtual",760);}
case 760:{f.Push(f.Locals[0]);f.Pc=761;continue;}
case 761:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=764;continue;}
case 764:{return rt.Call(f,"forge/game/card/Card","getView","()Lforge/game/card/CardView;","invokevirtual",767);}
case 767:{f.Push(f.Locals[3]);f.Pc=768;continue;}
case 768:{return rt.Call(f,"forge/game/card/Card","getView","()Lforge/game/card/CardView;","invokevirtual",771);}
case 771:{return rt.Call(f,"forge/game/card/CardCopyService","copyAbilityText","(Lforge/game/card/CardView;Lforge/game/card/CardView;)V","invokestatic",774);}
case 774:{f.Push(f.Locals[3]);f.Pc=775;continue;}
case 775:{f.Push(f.Locals[0]);f.Pc=776;continue;}
case 776:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=779;continue;}
case 779:{return rt.Call(f,"forge/game/card/Card","getGamePieceType","()Lforge/card/GamePieceType;","invokevirtual",782);}
case 782:{return rt.Call(f,"forge/game/card/Card","setGamePieceType","(Lforge/card/GamePieceType;)V","invokevirtual",785);}
case 785:{f.Push(f.Locals[3]);f.Pc=786;continue;}
case 786:{f.Push(f.Locals[0]);f.Pc=787;continue;}
case 787:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=790;continue;}
case 790:{return rt.Call(f,"forge/game/card/Card","isTokenCard","()Z","invokevirtual",793);}
case 793:{return rt.Call(f,"forge/game/card/Card","setTokenCard","(Z)V","invokevirtual",796);}
case 796:{f.Push(f.Locals[3]);f.Pc=797;continue;}
case 797:{f.Push(f.Locals[0]);f.Pc=798;continue;}
case 798:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=801;continue;}
case 801:{return rt.Call(f,"forge/game/card/Card","isEmblem","()Z","invokevirtual",804);}
case 804:{return rt.Call(f,"forge/game/card/Card","setEmblem","(Z)V","invokevirtual",807);}
case 807:{f.Push(f.Locals[3]);f.Pc=808;continue;}
case 808:{f.Push(f.Locals[0]);f.Pc=809;continue;}
case 809:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=812;continue;}
case 812:{return rt.Call(f,"forge/game/card/Card","getCurrentPower","()I","invokevirtual",815);}
case 815:{return rt.Call(f,"forge/game/card/Card","setBasePower","(I)V","invokevirtual",818);}
case 818:{f.Push(f.Locals[3]);f.Pc=819;continue;}
case 819:{f.Push(f.Locals[0]);f.Pc=820;continue;}
case 820:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=823;continue;}
case 823:{return rt.Call(f,"forge/game/card/Card","getCurrentToughness","()I","invokevirtual",826);}
case 826:{return rt.Call(f,"forge/game/card/Card","setBaseToughness","(I)V","invokevirtual",829);}
case 829:{f.Push(f.Locals[0]);f.Pc=830;continue;}
case 830:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=833;continue;}
case 833:{return rt.Call(f,"forge/game/card/Card","getPTBoostTable","()Lcom/google/common/collect/Table;","invokevirtual",836);}
case 836:{return rt.Call(f,"com/google/common/collect/Table","isEmpty","()Z","invokeinterface",841);}
case 841:{f.Pc=f.Pop().Int!=0?855:844;continue;}
case 844:{f.Push(f.Locals[3]);f.Pc=845;continue;}
case 845:{f.Push(f.Locals[0]);f.Pc=846;continue;}
case 846:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=849;continue;}
case 849:{return rt.Call(f,"forge/game/card/Card","getPTBoostTable","()Lcom/google/common/collect/Table;","invokevirtual",852);}
case 852:{return rt.Call(f,"forge/game/card/Card","setPTBoost","(Lcom/google/common/collect/Table;)V","invokevirtual",855);}
case 855:{f.Push(f.Locals[3]);f.Pc=856;continue;}
case 856:{f.Push(f.Locals[0]);f.Pc=857;continue;}
case 857:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=860;continue;}
case 860:{return rt.Call(f,"forge/game/card/Card","copyFrom","(Lforge/game/card/Card;)V","invokevirtual",863);}
case 863:{f.Push(f.Locals[0]);f.Pc=864;continue;}
case 864:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=867;continue;}
case 867:{return rt.Call(f,"forge/game/card/Card","hasCounters","()Z","invokevirtual",870);}
case 870:{f.Pc=f.Pop().Int==0?890:873;continue;}
case 873:{f.Push(f.Locals[3]);f.Pc=874;continue;}
case 874:{f.Push(f.Locals[0]);f.Pc=875;continue;}
case 875:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=878;continue;}
case 878:{return rt.Call(f,"forge/game/card/Card","getCounters","()Lcom/google/common/collect/Multiset;","invokevirtual",881);}
case 881:{return rt.Call(f,"com/google/common/collect/HashMultiset","create","(Ljava/lang/Iterable;)Lcom/google/common/collect/HashMultiset;","invokestatic",884);}
case 884:{return rt.Call(f,"forge/game/card/Card","setCounters","(Lcom/google/common/collect/Multiset;)V","invokevirtual",887);}
case 887:{f.Pc=898;continue;}
case 890:{f.Push(f.Locals[3]);f.Pc=891;continue;}
case 891:{return rt.Call(f,"forge/game/card/Card","getView","()Lforge/game/card/CardView;","invokevirtual",894);}
case 894:{f.Push(f.Locals[3]);f.Pc=895;continue;}
case 895:{return rt.Call(f,"forge/game/card/CardView","updateCounters","(Lforge/game/card/Card;)V","invokevirtual",898);}
case 898:{f.Push(f.Locals[3]);f.Pc=899;continue;}
case 899:{f.Push(f.Locals[0]);f.Pc=900;continue;}
case 900:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=903;continue;}
case 903:{return rt.Call(f,"forge/game/card/Card","getColor","()Lforge/card/ColorSet;","invokevirtual",906);}
case 906:{return rt.Call(f,"forge/game/card/Card","setColor","(Lforge/card/ColorSet;)V","invokevirtual",909);}
case 909:{f.Push(f.Locals[3]);f.Pc=910;continue;}
case 910:{f.Push(f.Locals[0]);f.Pc=911;continue;}
case 911:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=914;continue;}
case 914:{return rt.Call(f,"forge/game/card/Card","getPhasedOut","()Lforge/game/player/Player;","invokevirtual",917);}
case 917:{return rt.Call(f,"forge/game/card/Card","setPhasedOut","(Lforge/game/player/Player;)V","invokevirtual",920);}
case 920:{f.Push(f.Locals[3]);f.Pc=921;continue;}
case 921:{f.Push(f.Locals[0]);f.Pc=922;continue;}
case 922:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=925;continue;}
case 925:{return rt.Call(f,"forge/game/card/Card","isTapped","()Z","invokevirtual",928);}
case 928:{return rt.Call(f,"forge/game/card/Card","setTapped","(Z)V","invokevirtual",931);}
case 931:{f.Push(f.Locals[3]);f.Pc=932;continue;}
case 932:{f.Push(f.Locals[0]);f.Pc=933;continue;}
case 933:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=936;continue;}
case 936:{return rt.Call(f,"forge/game/card/Card","isTributed","()Z","invokevirtual",939);}
case 939:{return rt.Call(f,"forge/game/card/Card","setTributed","(Z)V","invokevirtual",942);}
case 942:{f.Push(f.Locals[3]);f.Pc=943;continue;}
case 943:{f.Push(f.Locals[0]);f.Pc=944;continue;}
case 944:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=947;continue;}
case 947:{return rt.Call(f,"forge/game/card/Card","isUnearthed","()Z","invokevirtual",950);}
case 950:{return rt.Call(f,"forge/game/card/Card","setUnearthed","(Z)V","invokevirtual",953);}
case 953:{f.Push(f.Locals[3]);f.Pc=954;continue;}
case 954:{f.Push(f.Locals[0]);f.Pc=955;continue;}
case 955:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=958;continue;}
case 958:{return rt.Call(f,"forge/game/card/Card","isMonstrous","()Z","invokevirtual",961);}
case 961:{return rt.Call(f,"forge/game/card/Card","setMonstrous","(Z)V","invokevirtual",964);}
case 964:{f.Push(f.Locals[3]);f.Pc=965;continue;}
case 965:{f.Push(f.Locals[0]);f.Pc=966;continue;}
case 966:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=969;continue;}
case 969:{return rt.Call(f,"forge/game/card/Card","isRenowned","()Z","invokevirtual",972);}
case 972:{return rt.Call(f,"forge/game/card/Card","setRenowned","(Z)V","invokevirtual",975);}
case 975:{f.Push(f.Locals[3]);f.Pc=976;continue;}
case 976:{f.Push(f.Locals[0]);f.Pc=977;continue;}
case 977:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=980;continue;}
case 980:{return rt.Call(f,"forge/game/card/Card","isSolved","()Z","invokevirtual",983);}
case 983:{return rt.Call(f,"forge/game/card/Card","setSolved","(Z)Z","invokevirtual",986);}
case 986:{f.StackOp("pop");f.Pc=987;continue;}
case 987:{f.Push(f.Locals[3]);f.Pc=988;continue;}
case 988:{f.Push(f.Locals[0]);f.Pc=989;continue;}
case 989:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=992;continue;}
case 992:{return rt.Call(f,"forge/game/card/Card","getPromisedGift","()Lforge/game/player/Player;","invokevirtual",995);}
case 995:{return rt.Call(f,"forge/game/card/Card","setPromisedGift","(Lforge/game/player/Player;)V","invokevirtual",998);}
case 998:{f.Push(f.Locals[3]);f.Pc=999;continue;}
case 999:{f.Push(f.Locals[0]);f.Pc=1000;continue;}
case 1000:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1003;continue;}
case 1003:{return rt.Call(f,"forge/game/card/Card","isSaddled","()Z","invokevirtual",1006);}
case 1006:{return rt.Call(f,"forge/game/card/Card","setSaddled","(Z)Z","invokevirtual",1009);}
case 1009:{f.StackOp("pop");f.Pc=1010;continue;}
case 1010:{f.Push(f.Locals[3]);f.Pc=1011;continue;}
case 1011:{return rt.Call(f,"forge/game/card/Card","isSaddled","()Z","invokevirtual",1014);}
case 1014:{f.Pc=f.Pop().Int==0?1028:1017;continue;}
case 1017:{f.Push(f.Locals[3]);f.Pc=1018;continue;}
case 1018:{f.Push(f.Locals[0]);f.Pc=1019;continue;}
case 1019:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1022;continue;}
case 1022:{return rt.Call(f,"forge/game/card/Card","getSaddledByThisTurn","()Lforge/game/card/CardCollection;","invokevirtual",1025);}
case 1025:{return rt.Call(f,"forge/game/card/Card","setSaddledByThisTurn","(Lforge/game/card/CardCollection;)V","invokevirtual",1028);}
case 1028:{f.Push(f.Locals[0]);f.Pc=1029;continue;}
case 1029:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1032;continue;}
case 1032:{return rt.Call(f,"forge/game/card/Card","isSuspected","()Z","invokevirtual",1035);}
case 1035:{f.Pc=f.Pop().Int==0?1054:1038;continue;}
case 1038:{f.Push(f.Locals[3]);f.Pc=1039;continue;}
case 1039:{f.Push(f.Locals[0]);f.Pc=1040;continue;}
case 1040:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1043;continue;}
case 1043:{return rt.Call(f,"forge/game/card/Card","getSuspectedStatic","()Lforge/game/staticability/StaticAbility;","invokevirtual",1046);}
case 1046:{f.Push(f.Locals[3]);f.Pc=1047;continue;}
case 1047:{f.Push(JValue.I(1));f.Pc=1048;continue;}
case 1048:{return rt.Call(f,"forge/game/staticability/StaticAbility","copy","(Lforge/game/card/Card;Z)Lforge/game/staticability/StaticAbility;","invokevirtual",1051);}
case 1051:{return rt.Call(f,"forge/game/card/Card","setSuspectedStatic","(Lforge/game/staticability/StaticAbility;)V","invokevirtual",1054);}
case 1054:{f.Push(f.Locals[3]);f.Pc=1055;continue;}
case 1055:{f.Push(f.Locals[0]);f.Pc=1056;continue;}
case 1056:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1059;continue;}
case 1059:{return rt.Call(f,"forge/game/card/Card","getDamageHistory","()Lforge/game/card/CardDamageHistory;","invokevirtual",1062);}
case 1062:{return rt.Call(f,"forge/game/card/Card","setDamageHistory","(Lforge/game/card/CardDamageHistory;)V","invokevirtual",1065);}
case 1065:{f.Push(f.Locals[3]);f.Pc=1066;continue;}
case 1066:{f.Push(f.Locals[0]);f.Pc=1067;continue;}
case 1067:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1070;continue;}
case 1070:{return rt.Call(f,"forge/game/card/Card","getDamageReceivedThisTurn","()Ljava/util/List;","invokevirtual",1073);}
case 1073:{return rt.Call(f,"forge/game/card/Card","setDamageReceivedThisTurn","(Ljava/util/List;)V","invokevirtual",1076);}
case 1076:{f.Push(f.Locals[3]);f.Pc=1077;continue;}
case 1077:{f.Push(f.Locals[0]);f.Pc=1078;continue;}
case 1078:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1081;continue;}
case 1081:{return rt.Call(f,"forge/game/card/Card","getExcessDamageThisTurn","()I","invokevirtual",1084);}
case 1084:{return rt.Call(f,"forge/game/card/Card","setExcessDamageReceivedThisTurn","(I)V","invokevirtual",1087);}
case 1087:{f.Push(f.Locals[3]);f.Pc=1088;continue;}
case 1088:{return rt.Call(f,"forge/game/card/Card","getBlockedThisTurn","()Ljava/util/List;","invokevirtual",1091);}
case 1091:{f.Push(f.Locals[0]);f.Pc=1092;continue;}
case 1092:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1095;continue;}
case 1095:{return rt.Call(f,"forge/game/card/Card","getBlockedThisTurn","()Ljava/util/List;","invokevirtual",1098);}
case 1098:{return rt.Call(f,"java/util/List","addAll","(Ljava/util/Collection;)Z","invokeinterface",1103);}
case 1103:{f.StackOp("pop");f.Pc=1104;continue;}
case 1104:{f.Push(f.Locals[3]);f.Pc=1105;continue;}
case 1105:{return rt.Call(f,"forge/game/card/Card","getBlockedByThisTurn","()Ljava/util/List;","invokevirtual",1108);}
case 1108:{f.Push(f.Locals[0]);f.Pc=1109;continue;}
case 1109:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1112;continue;}
case 1112:{return rt.Call(f,"forge/game/card/Card","getBlockedByThisTurn","()Ljava/util/List;","invokevirtual",1115);}
case 1115:{return rt.Call(f,"java/util/List","addAll","(Ljava/util/Collection;)Z","invokeinterface",1120);}
case 1120:{f.StackOp("pop");f.Pc=1121;continue;}
case 1121:{f.Push(f.Locals[0]);f.Pc=1122;continue;}
case 1122:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1125;continue;}
case 1125:{return rt.Call(f,"forge/game/card/Card","getAllAttachedCards","()Lforge/game/card/CardCollectionView;","invokevirtual",1128);}
case 1128:{return rt.Call(f,"forge/game/card/CardCollectionView","isEmpty","()Z","invokeinterface",1133);}
case 1133:{f.Pc=f.Pop().Int!=0?1151:1136;continue;}
case 1136:{f.Push(f.Locals[3]);f.Pc=1137;continue;}
case 1137:{f.Push(f.Locals[0]);f.Pc=1138;continue;}
case 1138:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1141;continue;}
case 1141:{return rt.Call(f,"forge/game/card/Card","getAttachedCards","()Lforge/game/card/CardCollectionView;","invokevirtual",1144);}
case 1144:{f.Push(f.Locals[1]);f.Pc=1145;continue;}
case 1145:{return rt.Call(f,"forge/game/card/CardCopyService","getLKICopyList","(Ljava/lang/Iterable;Ljava/util/Map;)Ljava/util/List;","invokestatic",1148);}
case 1148:{return rt.Call(f,"forge/game/card/Card","setAttachedCards","(Ljava/lang/Iterable;)V","invokevirtual",1151);}
case 1151:{f.Push(f.Locals[0]);f.Pc=1152;continue;}
case 1152:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1155;continue;}
case 1155:{return rt.Call(f,"forge/game/card/Card","isAttachedToEntity","()Z","invokevirtual",1158);}
case 1158:{f.Pc=f.Pop().Int==0?1176:1161;continue;}
case 1161:{f.Push(f.Locals[3]);f.Pc=1162;continue;}
case 1162:{f.Push(f.Locals[0]);f.Pc=1163;continue;}
case 1163:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1166;continue;}
case 1166:{return rt.Call(f,"forge/game/card/Card","getEntityAttachedTo","()Lforge/game/GameEntity;","invokevirtual",1169);}
case 1169:{f.Push(f.Locals[1]);f.Pc=1170;continue;}
case 1170:{return rt.Call(f,"forge/game/card/CardCopyService","getLKICopy","(Lforge/game/GameEntity;Ljava/util/Map;)Lforge/game/GameEntity;","invokestatic",1173);}
case 1173:{return rt.Call(f,"forge/game/card/Card","setEntityAttachedTo","(Lforge/game/GameEntity;)V","invokevirtual",1176);}
case 1176:{f.Push(f.Locals[3]);f.Pc=1177;continue;}
case 1177:{f.Push(f.Locals[0]);f.Pc=1178;continue;}
case 1178:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1181;continue;}
case 1181:{return rt.Call(f,"forge/game/card/Card","getCopiedPermanent","()Lforge/game/card/Card;","invokevirtual",1184);}
case 1184:{return rt.Call(f,"forge/game/card/Card","setCopiedPermanent","(Lforge/game/card/Card;)V","invokevirtual",1187);}
case 1187:{f.Push(f.Locals[3]);f.Pc=1188;continue;}
case 1188:{f.Push(f.Locals[0]);f.Pc=1189;continue;}
case 1189:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1192;continue;}
case 1192:{return rt.Call(f,"forge/game/card/Card","getHaunting","()Lforge/game/card/Card;","invokevirtual",1195);}
case 1195:{return rt.Call(f,"forge/game/card/Card","setHaunting","(Lforge/game/card/Card;)V","invokevirtual",1198);}
case 1198:{f.Push(f.Locals[0]);f.Pc=1199;continue;}
case 1199:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1202;continue;}
case 1202:{return rt.Call(f,"forge/game/card/Card","getHauntedBy","()Lforge/game/card/CardCollectionView;","invokevirtual",1205);}
case 1205:{return rt.Call(f,"forge/game/card/CardCollectionView","iterator","()Ljava/util/Iterator;","invokeinterface",1210);}
case 1210:{f.Locals[5]=f.Pop();f.Pc=1212;continue;}
case 1212:{f.Push(f.Locals[5]);f.Pc=1214;continue;}
case 1214:{return rt.Call(f,"java/util/Iterator","hasNext","()Z","invokeinterface",1219);}
case 1219:{f.Pc=f.Pop().Int==0?1244:1222;continue;}
case 1222:{f.Push(f.Locals[5]);f.Pc=1224;continue;}
case 1224:{return rt.Call(f,"java/util/Iterator","next","()Ljava/lang/Object;","invokeinterface",1229);}
case 1229:{var value=f.Pop();if(value.Reference!=null&&!rt.IsInstance(value.Reference,"forge/game/card/Card"))throw rt.Fault("java/lang/ClassCastException");f.Push(value);f.Pc=1232;continue;}
case 1232:{f.Locals[6]=f.Pop();f.Pc=1234;continue;}
case 1234:{f.Push(f.Locals[3]);f.Pc=1235;continue;}
case 1235:{f.Push(f.Locals[6]);f.Pc=1237;continue;}
case 1237:{f.Push(JValue.I(0));f.Pc=1238;continue;}
case 1238:{return rt.Call(f,"forge/game/card/Card","addHauntedBy","(Lforge/game/card/Card;Z)V","invokevirtual",1241);}
case 1241:{f.Pc=1212;continue;}
case 1244:{f.Push(f.Locals[3]);f.Pc=1245;continue;}
case 1245:{f.Push(f.Locals[0]);f.Pc=1246;continue;}
case 1246:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1249;continue;}
case 1249:{f.Push(JValue.I(0));f.Pc=1250;continue;}
case 1250:{return rt.Call(f,"forge/game/card/Card","getIntensity","(Z)I","invokevirtual",1253);}
case 1253:{return rt.Call(f,"forge/game/card/Card","setIntensity","(I)V","invokevirtual",1256);}
case 1256:{f.Push(f.Locals[3]);f.Pc=1257;continue;}
case 1257:{f.Push(f.Locals[0]);f.Pc=1258;continue;}
case 1258:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1261;continue;}
case 1261:{f.Push(JValue.I(0));f.Pc=1262;continue;}
case 1262:{return rt.Call(f,"forge/game/card/Card","setPerpetual","(Lforge/game/card/Card;Z)V","invokevirtual",1265);}
case 1265:{f.Push(f.Locals[0]);f.Pc=1266;continue;}
case 1266:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1269;continue;}
case 1269:{return rt.Call(f,"forge/game/card/Card","hasRemembered","()Z","invokevirtual",1272);}
case 1272:{f.Pc=f.Pop().Int==0?1286:1275;continue;}
case 1275:{f.Push(f.Locals[3]);f.Pc=1276;continue;}
case 1276:{f.Push(f.Locals[0]);f.Pc=1277;continue;}
case 1277:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1280;continue;}
case 1280:{return rt.Call(f,"forge/game/card/Card","getRemembered","()Ljava/lang/Iterable;","invokevirtual",1283);}
case 1283:{return rt.Call(f,"forge/game/card/Card","addRemembered","(Ljava/lang/Iterable;)V","invokevirtual",1286);}
case 1286:{f.Push(f.Locals[0]);f.Pc=1287;continue;}
case 1287:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1290;continue;}
case 1290:{return rt.Call(f,"forge/game/card/Card","hasImprintedCard","()Z","invokevirtual",1293);}
case 1293:{f.Pc=f.Pop().Int==0?1307:1296;continue;}
case 1296:{f.Push(f.Locals[3]);f.Pc=1297;continue;}
case 1297:{f.Push(f.Locals[0]);f.Pc=1298;continue;}
case 1298:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1301;continue;}
case 1301:{return rt.Call(f,"forge/game/card/Card","getImprintedCards","()Lforge/game/card/CardCollectionView;","invokevirtual",1304);}
case 1304:{return rt.Call(f,"forge/game/card/Card","addImprintedCards","(Ljava/lang/Iterable;)V","invokevirtual",1307);}
case 1307:{f.Push(f.Locals[0]);f.Pc=1308;continue;}
case 1308:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1311;continue;}
case 1311:{return rt.Call(f,"forge/game/card/Card","hasChosenCard","()Z","invokevirtual",1314);}
case 1314:{f.Pc=f.Pop().Int==0?1328:1317;continue;}
case 1317:{f.Push(f.Locals[3]);f.Pc=1318;continue;}
case 1318:{f.Push(f.Locals[0]);f.Pc=1319;continue;}
case 1319:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1322;continue;}
case 1322:{return rt.Call(f,"forge/game/card/Card","getChosenCards","()Lforge/game/card/CardCollectionView;","invokevirtual",1325);}
case 1325:{return rt.Call(f,"forge/game/card/Card","setChosenCards","(Ljava/lang/Iterable;)V","invokevirtual",1328);}
case 1328:{f.Push(f.Locals[3]);f.Pc=1329;continue;}
case 1329:{f.Push(f.Locals[0]);f.Pc=1330;continue;}
case 1330:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1333;continue;}
case 1333:{return rt.Call(f,"forge/game/card/Card","getChosenType","()Ljava/lang/String;","invokevirtual",1336);}
case 1336:{return rt.Call(f,"forge/game/card/Card","setChosenType","(Ljava/lang/String;)V","invokevirtual",1339);}
case 1339:{f.Push(f.Locals[3]);f.Pc=1340;continue;}
case 1340:{f.Push(f.Locals[0]);f.Pc=1341;continue;}
case 1341:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1344;continue;}
case 1344:{return rt.Call(f,"forge/game/card/Card","getChosenType2","()Ljava/lang/String;","invokevirtual",1347);}
case 1347:{return rt.Call(f,"forge/game/card/Card","setChosenType2","(Ljava/lang/String;)V","invokevirtual",1350);}
case 1350:{f.Push(f.Locals[3]);f.Pc=1351;continue;}
case 1351:{f.Push(f.Locals[0]);f.Pc=1352;continue;}
case 1352:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1355;continue;}
case 1355:{return rt.Call(f,"forge/game/card/Card","getNamedCards","()Ljava/util/List;","invokevirtual",1358);}
case 1358:{return rt.Call(f,"com/google/common/collect/Lists","newArrayList","(Ljava/lang/Iterable;)Ljava/util/ArrayList;","invokestatic",1361);}
case 1361:{return rt.Call(f,"forge/game/card/Card","setNamedCards","(Ljava/util/List;)V","invokevirtual",1364);}
case 1364:{f.Push(f.Locals[3]);f.Pc=1365;continue;}
case 1365:{f.Push(f.Locals[0]);f.Pc=1366;continue;}
case 1366:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1369;continue;}
case 1369:{return rt.Call(f,"forge/game/card/Card","getChosenColors","()Ljava/lang/Iterable;","invokevirtual",1372);}
case 1372:{return rt.Call(f,"com/google/common/collect/Lists","newArrayList","(Ljava/lang/Iterable;)Ljava/util/ArrayList;","invokestatic",1375);}
case 1375:{return rt.Call(f,"forge/game/card/Card","setChosenColors","(Ljava/util/List;)V","invokevirtual",1378);}
case 1378:{f.Push(f.Locals[0]);f.Pc=1379;continue;}
case 1379:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1382;continue;}
case 1382:{return rt.Call(f,"forge/game/card/Card","hasChosenNumber","()Z","invokevirtual",1385);}
case 1385:{f.Pc=f.Pop().Int==0?1402:1388;continue;}
case 1388:{f.Push(f.Locals[3]);f.Pc=1389;continue;}
case 1389:{f.Push(f.Locals[0]);f.Pc=1390;continue;}
case 1390:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1393;continue;}
case 1393:{return rt.Call(f,"forge/game/card/Card","getChosenNumber","()Ljava/lang/Integer;","invokevirtual",1396);}
case 1396:{return rt.Call(f,"java/lang/Integer","intValue","()I","invokevirtual",1399);}
case 1399:{return rt.Call(f,"forge/game/card/Card","setChosenNumber","(I)V","invokevirtual",1402);}
case 1402:{f.Push(f.Locals[3]);f.Pc=1403;continue;}
case 1403:{f.Push(f.Locals[0]);f.Pc=1404;continue;}
case 1404:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1407;continue;}
case 1407:{return rt.Call(f,"forge/game/card/Card","getChosenEvenOdd","()Lforge/game/EvenOdd;","invokevirtual",1410);}
case 1410:{return rt.Call(f,"forge/game/card/Card","setChosenEvenOdd","(Lforge/game/EvenOdd;)V","invokevirtual",1413);}
case 1413:{f.Push(f.Locals[0]);f.Pc=1414;continue;}
case 1414:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1417;continue;}
case 1417:{return rt.Call(f,"forge/game/card/Card","getStoredKeywords","()Ljava/util/Map;","invokevirtual",1420);}
case 1420:{return rt.Call(f,"java/util/Map","isEmpty","()Z","invokeinterface",1425);}
case 1425:{f.Pc=f.Pop().Int!=0?1440:1428;continue;}
case 1428:{f.Push(f.Locals[3]);f.Pc=1429;continue;}
case 1429:{f.Push(f.Locals[0]);f.Pc=1430;continue;}
case 1430:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1433;continue;}
case 1433:{return rt.Call(f,"forge/game/card/Card","getStoredKeywords","()Ljava/util/Map;","invokevirtual",1436);}
case 1436:{f.Push(JValue.I(1));f.Pc=1437;continue;}
case 1437:{return rt.Call(f,"forge/game/card/Card","setStoredKeywords","(Ljava/util/Map;Z)V","invokevirtual",1440);}
case 1440:{f.Push(f.Locals[0]);f.Pc=1441;continue;}
case 1441:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1444;continue;}
case 1444:{return rt.Call(f,"forge/game/card/Card","getStoredReplacements","()Lcom/google/common/collect/Table;","invokevirtual",1447);}
case 1447:{return rt.Call(f,"com/google/common/collect/Table","isEmpty","()Z","invokeinterface",1452);}
case 1452:{f.Pc=f.Pop().Int!=0?1466:1455;continue;}
case 1455:{f.Push(f.Locals[3]);f.Pc=1456;continue;}
case 1456:{f.Push(f.Locals[0]);f.Pc=1457;continue;}
case 1457:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1460;continue;}
case 1460:{return rt.Call(f,"forge/game/card/Card","getStoredReplacements","()Lcom/google/common/collect/Table;","invokevirtual",1463);}
case 1463:{return rt.Call(f,"forge/game/card/Card","setStoredReplacements","(Lcom/google/common/collect/Table;)V","invokevirtual",1466);}
case 1466:{f.Push(f.Locals[3]);f.Pc=1467;continue;}
case 1467:{f.Push(f.Locals[0]);f.Pc=1468;continue;}
case 1468:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1471;continue;}
case 1471:{return rt.Call(f,"forge/game/card/Card","copyChangedTextFrom","(Lforge/game/card/Card;)V","invokevirtual",1474);}
case 1474:{f.Push(f.Locals[3]);f.Pc=1475;continue;}
case 1475:{f.Push(f.Locals[0]);f.Pc=1476;continue;}
case 1476:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1479;continue;}
case 1479:{f.Push(rt.GetField(f.Pop(),"forge/game/card/Card","changedCardKeywordsByWord","Lforge/game/keyword/KeywordsChange;"));f.Pc=1482;continue;}
case 1482:{f.Push(f.Locals[3]);f.Pc=1483;continue;}
case 1483:{f.Push(JValue.I(1));f.Pc=1484;continue;}
case 1484:{return rt.Call(f,"forge/game/keyword/KeywordsChange","copy","(Lforge/game/card/Card;Z)Lforge/game/keyword/KeywordsChange;","invokevirtual",1487);}
case 1487:{var value=f.Pop();rt.PutField(f.Pop(),"forge/game/card/Card","changedCardKeywordsByWord","Lforge/game/keyword/KeywordsChange;",value);f.Pc=1490;continue;}
case 1490:{f.Push(f.Locals[3]);f.Pc=1491;continue;}
case 1491:{f.Push(f.Locals[0]);f.Pc=1492;continue;}
case 1492:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1495;continue;}
case 1495:{return rt.Call(f,"forge/game/card/Card","getGameTimestamp","()J","invokevirtual",1498);}
case 1498:{return rt.Call(f,"forge/game/card/Card","setGameTimestamp","(J)V","invokevirtual",1501);}
case 1501:{f.Push(f.Locals[3]);f.Pc=1502;continue;}
case 1502:{f.Push(f.Locals[0]);f.Pc=1503;continue;}
case 1503:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1506;continue;}
case 1506:{return rt.Call(f,"forge/game/card/Card","getLayerTimestamp","()J","invokevirtual",1509);}
case 1509:{return rt.Call(f,"forge/game/card/Card","setLayerTimestamp","(J)V","invokevirtual",1512);}
case 1512:{f.Push(f.Locals[3]);f.Pc=1513;continue;}
case 1513:{f.Push(f.Locals[0]);f.Pc=1514;continue;}
case 1514:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1517;continue;}
case 1517:{return rt.Call(f,"forge/game/card/Card","getBestowTimestamp","()J","invokevirtual",1520);}
case 1520:{return rt.Call(f,"forge/game/card/Card","setBestowTimestamp","(J)V","invokevirtual",1523);}
case 1523:{f.Push(f.Locals[3]);f.Pc=1524;continue;}
case 1524:{f.Push(f.Locals[0]);f.Pc=1525;continue;}
case 1525:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1528;continue;}
case 1528:{return rt.Call(f,"forge/game/card/Card","getTurnInZone","()I","invokevirtual",1531);}
case 1531:{return rt.Call(f,"forge/game/card/Card","setTurnInZone","(I)V","invokevirtual",1534);}
case 1534:{f.Push(f.Locals[3]);f.Pc=1535;continue;}
case 1535:{f.Push(f.Locals[0]);f.Pc=1536;continue;}
case 1536:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1539;continue;}
case 1539:{return rt.Call(f,"forge/game/card/Card","isForetold","()Z","invokevirtual",1542);}
case 1542:{return rt.Call(f,"forge/game/card/Card","setForetold","(Z)V","invokevirtual",1545);}
case 1545:{f.Push(f.Locals[3]);f.Pc=1546;continue;}
case 1546:{f.Push(f.Locals[0]);f.Pc=1547;continue;}
case 1547:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1550;continue;}
case 1550:{return rt.Call(f,"forge/game/card/Card","isForetoldCostByEffect","()Z","invokevirtual",1553);}
case 1553:{return rt.Call(f,"forge/game/card/Card","setForetoldCostByEffect","(Z)V","invokevirtual",1556);}
case 1556:{f.Push(f.Locals[3]);f.Pc=1557;continue;}
case 1557:{f.Push(f.Locals[0]);f.Pc=1558;continue;}
case 1558:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1561;continue;}
case 1561:{return rt.Call(f,"forge/game/card/Card","isPlotted","()Z","invokevirtual",1564);}
case 1564:{return rt.Call(f,"forge/game/card/Card","setPlotted","(Z)Z","invokevirtual",1567);}
case 1567:{f.StackOp("pop");f.Pc=1568;continue;}
case 1568:{f.Push(f.Locals[3]);f.Pc=1569;continue;}
case 1569:{f.Push(f.Locals[0]);f.Pc=1570;continue;}
case 1570:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1573;continue;}
case 1573:{return rt.Call(f,"forge/game/card/Card","getPrepared","()Lforge/game/card/Card;","invokevirtual",1576);}
case 1576:{return rt.Call(f,"forge/game/card/Card","setPrepared","(Lforge/game/card/Card;)V","invokevirtual",1579);}
case 1579:{f.Push(f.Locals[3]);f.Pc=1580;continue;}
case 1580:{f.Push(f.Locals[0]);f.Pc=1581;continue;}
case 1581:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1584;continue;}
case 1584:{return rt.Call(f,"forge/game/card/Card","getMeldedWith","()Lforge/game/card/Card;","invokevirtual",1587);}
case 1587:{f.Push(f.Locals[1]);f.Pc=1588;continue;}
case 1588:{return rt.Call(f,"forge/game/card/CardCopyService","getLKICopy","(Lforge/game/card/Card;Ljava/util/Map;)Lforge/game/card/Card;","invokestatic",1591);}
case 1591:{return rt.Call(f,"forge/game/card/Card","setMeldedWith","(Lforge/game/card/Card;)V","invokevirtual",1594);}
case 1594:{f.Push(f.Locals[3]);f.Pc=1595;continue;}
case 1595:{return rt.Call(f,"forge/game/card/Card","getStates","()Ljava/util/Set;","invokevirtual",1598);}
case 1598:{return rt.Call(f,"java/util/Set","iterator","()Ljava/util/Iterator;","invokeinterface",1603);}
case 1603:{f.Locals[5]=f.Pop();f.Pc=1605;continue;}
case 1605:{f.Push(f.Locals[5]);f.Pc=1607;continue;}
case 1607:{return rt.Call(f,"java/util/Iterator","hasNext","()Z","invokeinterface",1612);}
case 1612:{f.Pc=f.Pop().Int==0?1640:1615;continue;}
case 1615:{f.Push(f.Locals[5]);f.Pc=1617;continue;}
case 1617:{return rt.Call(f,"java/util/Iterator","next","()Ljava/lang/Object;","invokeinterface",1622);}
case 1622:{var value=f.Pop();if(value.Reference!=null&&!rt.IsInstance(value.Reference,"forge/card/CardStateName"))throw rt.Fault("java/lang/ClassCastException");f.Push(value);f.Pc=1625;continue;}
case 1625:{f.Locals[6]=f.Pop();f.Pc=1627;continue;}
case 1627:{f.Push(f.Locals[3]);f.Pc=1628;continue;}
case 1628:{f.Push(f.Locals[3]);f.Pc=1629;continue;}
case 1629:{f.Push(f.Locals[6]);f.Pc=1631;continue;}
case 1631:{return rt.Call(f,"forge/game/card/Card","getState","(Lforge/card/CardStateName;)Lforge/game/card/CardState;","invokevirtual",1634);}
case 1634:{return rt.Call(f,"forge/game/card/Card","updateKeywordsCache","(Lforge/game/card/CardState;)V","invokevirtual",1637);}
case 1637:{f.Pc=1605;continue;}
case 1640:{f.Push(f.Locals[0]);f.Pc=1641;continue;}
case 1641:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1644;continue;}
case 1644:{return rt.Call(f,"forge/game/card/Card","getCastSA","()Lforge/game/spellability/SpellAbility;","invokevirtual",1647);}
case 1647:{f.Pc=f.Pop().Reference==null?1686:1650;continue;}
case 1650:{f.Push(f.Locals[0]);f.Pc=1651;continue;}
case 1651:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1654;continue;}
case 1654:{return rt.Call(f,"forge/game/card/Card","getCastSA","()Lforge/game/spellability/SpellAbility;","invokevirtual",1657);}
case 1657:{f.Push(f.Locals[3]);f.Pc=1658;continue;}
case 1658:{f.Push(JValue.I(1));f.Pc=1659;continue;}
case 1659:{return rt.Call(f,"forge/game/spellability/SpellAbility","copy","(Lforge/game/card/Card;Z)Lforge/game/spellability/SpellAbility;","invokevirtual",1662);}
case 1662:{f.Locals[5]=f.Pop();f.Pc=1664;continue;}
case 1664:{f.Push(f.Locals[5]);f.Pc=1666;continue;}
case 1666:{if(!rt.StaticReady(f,"forge/game/card/CardCollection","EMPTY","Lforge/game/card/CardCollectionView;"))return JStep.Continue;f.Push(rt.GetStatic("forge/game/card/CardCollection","EMPTY","Lforge/game/card/CardCollectionView;"));f.Pc=1669;continue;}
case 1669:{return rt.Call(f,"forge/game/spellability/SpellAbility","setLastStateBattlefield","(Lforge/game/card/CardCollectionView;)V","invokevirtual",1672);}
case 1672:{f.Push(f.Locals[5]);f.Pc=1674;continue;}
case 1674:{if(!rt.StaticReady(f,"forge/game/card/CardCollection","EMPTY","Lforge/game/card/CardCollectionView;"))return JStep.Continue;f.Push(rt.GetStatic("forge/game/card/CardCollection","EMPTY","Lforge/game/card/CardCollectionView;"));f.Pc=1677;continue;}
case 1677:{return rt.Call(f,"forge/game/spellability/SpellAbility","setLastStateGraveyard","(Lforge/game/card/CardCollectionView;)V","invokevirtual",1680);}
case 1680:{f.Push(f.Locals[3]);f.Pc=1681;continue;}
case 1681:{f.Push(f.Locals[5]);f.Pc=1683;continue;}
case 1683:{return rt.Call(f,"forge/game/card/Card","setCastSA","(Lforge/game/spellability/SpellAbility;)V","invokevirtual",1686);}
case 1686:{f.Push(f.Locals[3]);f.Pc=1687;continue;}
case 1687:{f.Push(f.Locals[0]);f.Pc=1688;continue;}
case 1688:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1691;continue;}
case 1691:{return rt.Call(f,"forge/game/card/Card","getCastFrom","()Lforge/game/zone/Zone;","invokevirtual",1694);}
case 1694:{return rt.Call(f,"forge/game/card/Card","setCastFrom","(Lforge/game/zone/Zone;)V","invokevirtual",1697);}
case 1697:{f.Push(f.Locals[3]);f.Pc=1698;continue;}
case 1698:{f.Push(f.Locals[0]);f.Pc=1699;continue;}
case 1699:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1702;continue;}
case 1702:{return rt.Call(f,"forge/game/card/Card","getExiledBy","()Lforge/game/player/Player;","invokevirtual",1705);}
case 1705:{return rt.Call(f,"forge/game/card/Card","setExiledBy","(Lforge/game/player/Player;)V","invokevirtual",1708);}
case 1708:{f.Push(f.Locals[3]);f.Pc=1709;continue;}
case 1709:{f.Push(f.Locals[0]);f.Pc=1710;continue;}
case 1710:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1713;continue;}
case 1713:{return rt.Call(f,"forge/game/card/Card","getExiledWith","()Lforge/game/card/Card;","invokevirtual",1716);}
case 1716:{f.Push(f.Locals[1]);f.Pc=1717;continue;}
case 1717:{return rt.Call(f,"forge/game/card/CardCopyService","getLKICopy","(Lforge/game/card/Card;Ljava/util/Map;)Lforge/game/card/Card;","invokestatic",1720);}
case 1720:{return rt.Call(f,"forge/game/card/Card","setExiledWith","(Lforge/game/card/Card;)V","invokevirtual",1723);}
case 1723:{f.Push(f.Locals[3]);f.Pc=1724;continue;}
case 1724:{f.Push(f.Locals[0]);f.Pc=1725;continue;}
case 1725:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1728;continue;}
case 1728:{return rt.Call(f,"forge/game/card/Card","getExiledSA","()Lforge/game/spellability/SpellAbility;","invokevirtual",1731);}
case 1731:{return rt.Call(f,"forge/game/card/Card","setExiledSA","(Lforge/game/spellability/SpellAbility;)V","invokevirtual",1734);}
case 1734:{f.Push(f.Locals[0]);f.Pc=1735;continue;}
case 1735:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1738;continue;}
case 1738:{return rt.Call(f,"forge/game/card/Card","hasExiledCard","()Z","invokevirtual",1741);}
case 1741:{f.Pc=f.Pop().Int==0?1755:1744;continue;}
case 1744:{f.Push(f.Locals[3]);f.Pc=1745;continue;}
case 1745:{f.Push(f.Locals[0]);f.Pc=1746;continue;}
case 1746:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1749;continue;}
case 1749:{return rt.Call(f,"forge/game/card/Card","getExiledCards","()Lforge/game/card/CardCollectionView;","invokevirtual",1752);}
case 1752:{return rt.Call(f,"forge/game/card/Card","addExiledCards","(Ljava/lang/Iterable;)V","invokevirtual",1755);}
case 1755:{f.Push(f.Locals[3]);f.Pc=1756;continue;}
case 1756:{f.Push(f.Locals[0]);f.Pc=1757;continue;}
case 1757:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1760;continue;}
case 1760:{return rt.Call(f,"forge/game/card/Card","wasDiscarded","()Z","invokevirtual",1763);}
case 1763:{return rt.Call(f,"forge/game/card/Card","setDiscarded","(Z)V","invokevirtual",1766);}
case 1766:{f.Push(f.Locals[3]);f.Pc=1767;continue;}
case 1767:{f.Push(f.Locals[0]);f.Pc=1768;continue;}
case 1768:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1771;continue;}
case 1771:{return rt.Call(f,"forge/game/card/Card","wasMilled","()Z","invokevirtual",1774);}
case 1774:{return rt.Call(f,"forge/game/card/Card","setMilled","(Z)V","invokevirtual",1777);}
case 1777:{f.Push(f.Locals[3]);f.Pc=1778;continue;}
case 1778:{f.Push(f.Locals[0]);f.Pc=1779;continue;}
case 1779:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1782;continue;}
case 1782:{return rt.Call(f,"forge/game/card/Card","wasSurveilled","()Z","invokevirtual",1785);}
case 1785:{return rt.Call(f,"forge/game/card/Card","setSurveilled","(Z)V","invokevirtual",1788);}
case 1788:{f.Push(f.Locals[3]);f.Pc=1789;continue;}
case 1789:{return rt.Call(f,"forge/game/card/Card","getAbilityActivatedThisTurn","()Lforge/game/card/ActivationTable;","invokevirtual",1792);}
case 1792:{f.Push(f.Locals[0]);f.Pc=1793;continue;}
case 1793:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1796;continue;}
case 1796:{return rt.Call(f,"forge/game/card/Card","getAbilityActivatedThisTurn","()Lforge/game/card/ActivationTable;","invokevirtual",1799);}
case 1799:{return rt.Call(f,"forge/game/card/ActivationTable","putAll","(Lcom/google/common/collect/Table;)V","invokevirtual",1802);}
case 1802:{f.Push(f.Locals[3]);f.Pc=1803;continue;}
case 1803:{return rt.Call(f,"forge/game/card/Card","getAbilityActivatedThisGame","()Lforge/game/card/ActivationTable;","invokevirtual",1806);}
case 1806:{f.Push(f.Locals[0]);f.Pc=1807;continue;}
case 1807:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1810;continue;}
case 1810:{return rt.Call(f,"forge/game/card/Card","getAbilityActivatedThisGame","()Lforge/game/card/ActivationTable;","invokevirtual",1813);}
case 1813:{return rt.Call(f,"forge/game/card/ActivationTable","putAll","(Lcom/google/common/collect/Table;)V","invokevirtual",1816);}
case 1816:{f.Push(f.Locals[3]);f.Pc=1817;continue;}
case 1817:{return rt.Call(f,"forge/game/card/Card","getAbilityResolvedThisTurn","()Lforge/game/card/ActivationTable;","invokevirtual",1820);}
case 1820:{f.Push(f.Locals[0]);f.Pc=1821;continue;}
case 1821:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1824;continue;}
case 1824:{return rt.Call(f,"forge/game/card/Card","getAbilityResolvedThisTurn","()Lforge/game/card/ActivationTable;","invokevirtual",1827);}
case 1827:{return rt.Call(f,"forge/game/card/ActivationTable","putAll","(Lcom/google/common/collect/Table;)V","invokevirtual",1830);}
case 1830:{f.Push(f.Locals[0]);f.Pc=1831;continue;}
case 1831:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1834;continue;}
case 1834:{return rt.Call(f,"forge/game/card/Card","getGame","()Lforge/game/Game;","invokevirtual",1837);}
case 1837:{return rt.Call(f,"forge/game/Game","getCombat","()Lforge/game/combat/Combat;","invokevirtual",1840);}
case 1840:{f.Pc=f.Pop().Reference==null?1871:1843;continue;}
case 1843:{f.Push(f.Locals[0]);f.Pc=1844;continue;}
case 1844:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1847;continue;}
case 1847:{return rt.Call(f,"forge/game/card/Card","isPermanent","()Z","invokevirtual",1850);}
case 1850:{f.Pc=f.Pop().Int==0?1871:1853;continue;}
case 1853:{f.Push(f.Locals[3]);f.Pc=1854;continue;}
case 1854:{f.Push(f.Locals[0]);f.Pc=1855;continue;}
case 1855:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1858;continue;}
case 1858:{return rt.Call(f,"forge/game/card/Card","getGame","()Lforge/game/Game;","invokevirtual",1861);}
case 1861:{return rt.Call(f,"forge/game/Game","getCombat","()Lforge/game/combat/Combat;","invokevirtual",1864);}
case 1864:{f.Push(f.Locals[3]);f.Pc=1865;continue;}
case 1865:{return rt.Call(f,"forge/game/combat/Combat","saveLKI","(Lforge/game/card/Card;)Lforge/game/combat/CombatLki;","invokevirtual",1868);}
case 1868:{return rt.Call(f,"forge/game/card/Card","setCombatLKI","(Lforge/game/combat/CombatLki;)V","invokevirtual",1871);}
case 1871:{f.Push(f.Locals[3]);f.Pc=1872;continue;}
case 1872:{return rt.Call(f,"forge/game/card/Card","getGoadMap","()Ljava/util/Map;","invokevirtual",1875);}
case 1875:{f.Push(f.Locals[0]);f.Pc=1876;continue;}
case 1876:{f.Push(rt.GetField(f.Pop(),"forge/game/card/CardCopyService","copyFrom","Lforge/game/card/Card;"));f.Pc=1879;continue;}
case 1879:{return rt.Call(f,"forge/game/card/Card","getGoadMap","()Ljava/util/Map;","invokevirtual",1882);}
case 1882:{return rt.Call(f,"java/util/Map","putAll","(Ljava/util/Map;)V","invokeinterface",1887);}
case 1887:{f.Push(f.Locals[3]);f.Pc=1888;continue;}
case 1888:{return JStep.Return(f.Pop());}
default:throw new PortGap("Invalid generated program position");}}return JStep.Yield;
}
}}
