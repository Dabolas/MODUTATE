namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private JField? currentTraitParameters,originalTraitParameters;

        private bool TryReadTraitParameter(JMethod method,JFrame caller,JValue receiver,out JValue result)
        {
            result=default;
            const string owner="forge/game/CardTraitBase";
            if(!CanReuseCallFrames||observation!=null||method.Owner!=owner||
               receiver.Reference is not {SnapshotProjection:null} trait)return false;
            bool fallbackValue=method.Id==1780;
            var key=caller.Peek(fallbackValue?1:0).Reference;
            if(key?.ClassName!="java/lang/String"||key.Text==null)return false;
            ref var field=ref (method.Id==1782?ref originalTraitParameters:ref currentTraitParameters);
            if(field==null&&!Program.Classes[owner].Fields.TryGetValue(
                method.Id==1782?"originalMapParams:Ljava/util/Map;":"mapParams:Ljava/util/Map;",out field))return false;
            if(!TryGetInstanceField(trait,field,out var parameters) ||
               parameters.Reference is not {ClassName:"java/util/HashMap" or "java/util/LinkedHashMap",Payload:JavaMap map} ||
               map.Sorted||map.Identity||map.Inverse!=null||map.CaseInsensitive||map.EnumClass!=null||map.Concurrent)return false;
            // These four getters do only a string-key lookup. Keep custom map
            // equality, derived method overrides and non-string casts on the Java path.
            lock(map.Storage){
                foreach(var entry in map.Entries){
                    if(entry.Key.Reference is not {ClassName:"java/lang/String",Text:{} text})return false;
                    if(!string.Equals(text,key.Text,System.StringComparison.Ordinal))continue;
                    if(method.Id==1783){result=JValue.I(1);return true;}
                    if(entry.Value.Kind!=JKind.Reference||
                       entry.Value.Reference is {} item&&item.ClassName!="java/lang/String")return false;
                    result=fallbackValue&&entry.Value.Reference==null?caller.Peek():entry.Value;
                    return true;
                }
            }
            result=method.Id==1783?JValue.I(0):fallbackValue?caller.Peek():JValue.R(null);
            return true;
        }
    }
}
