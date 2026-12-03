namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private void InstallSpellDescriptionPaths()
        {
            const string ability="forge/game/spellability/SpellAbility";
            const string trait="forge/game/CardTraitBase";
            const string text="Ljava/lang/String;";
            const string translation="forge/util/CardTranslation";
            if(!Program.Classes.TryGetValue(ability,out var linked)||
               !linked.Methods.TryGetValue("getStackDescription()"+text,out var get)||get.Id!=9332||
               !linked.Methods.TryGetValue("setStackDescription("+text+")V",out var set)||set.Id!=9333||
               !linked.Methods.TryGetValue("toUnsuppressedString()"+text,out var describe)||describe.Id!=9341)return;

            Bind(ability,"getStackDescription","()"+text,(runtime,receiver,args)=>{
                if(runtime.CanReuseCallFrames&&runtime.GetField(receiver,ability,"stackDescription",text).Reference?.Text=="")
                    return Done(JValue.R(runtime.String("")));
                return JHostResult.Schedule(new JFrame(get,receiver,args));
            });
            Bind(ability,"setStackDescription","("+text+")V",(runtime,receiver,args)=>{
                // A nonempty description makes the full CardView text
                // irrelevant to the stock setter's only conditional write.
                if(runtime.CanReuseCallFrames&&PlainDescription(receiver)&&
                   runtime.GetField(receiver,ability,"description",text).Reference?.Text is { Length:>0 }){
                    runtime.PutField(receiver,ability,"originalStackDescription",text,args[0]);
                    runtime.PutField(receiver,ability,"stackDescription",text,args[0]);
                    return JHostResult.Complete();
                }
                return JHostResult.Schedule(new JFrame(set,receiver,args));
            });
            Bind(ability,"toUnsuppressedString","()"+text,(runtime,receiver,args)=>{
                if(runtime.CanReuseCallFrames&&PlainDescription(receiver)&&
                   runtime.GetField(receiver,ability,"subAbility","Lforge/game/spellability/AbilitySub;").Reference==null&&
                   runtime.GetField(receiver,ability,"description",text) is { Reference.Text: { } description } value){
                    if(description.Length==0||runtime.GetField(receiver,trait,"hostCard","Lforge/game/card/Card;").Reference==null)
                        return Done(JValue.R(runtime.String("")));
                    if(!description.Contains("CARDNAME")&&!description.Contains("NICKNAME")&&!description.Contains("ORIGINALHOST")&&
                       runtime.statics.ContainsKey(translation+".languageSelected:"+text)&&
                       runtime.GetStatic(translation,"languageSelected",text).Reference?.Text=="en-US")
                        return Done(value);
                }
                return JHostResult.Schedule(new JFrame(describe,receiver,args));
            });

            static bool PlainDescription(JValue receiver)=>receiver.Reference?.ClassName is
                "forge/game/ability/AbilityApiBased" or "forge/game/ability/SpellApiBased" or
                "forge/game/spellability/SpellPermanent" or "forge/game/spellability/AbilitySub";
        }
    }
}
