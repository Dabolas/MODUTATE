namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private void InstallUntrackedCardView()
        {
            const string owner="forge/trackable/TrackableObject";
            const string propertyType="forge/trackable/TrackableProperty";
            const string property="L"+propertyType+";";
            const string valueType="forge/trackable/TrackableTypes$TrackableType";
            const string get="("+property+")Ljava/lang/Object;";
            const string set="("+property+"Ljava/lang/Object;)V";
            if(!Program.Classes.TryGetValue(owner,out var type)||!type.Methods.TryGetValue("get"+get,out var getter)||
                !type.Methods.TryGetValue("set"+set,out var setter)||
                !type.Fields.TryGetValue("props:Ljava/util/Map;",out var props)||
                !type.Fields.TryGetValue("tracker:Lforge/trackable/Tracker;",out var tracker)||
                !type.Fields.TryGetValue("consumers:Ljava/util/Map;",out var consumers)||
                !Program.Classes.TryGetValue(propertyType,out var propertyClass)||
                !propertyClass.Fields.TryGetValue("type:L"+valueType+";",out var propertyValueType)||
                !Program.Classes.TryGetValue(valueType,out var valueClass)||
                !valueClass.Fields.TryGetValue("defaultValue:Ljava/lang/Object;",out var defaultField))return;

            bool CanRead() => CacheLinkedMembers && !CollectCoverage && Trace == null &&
                MethodEntered == null && MethodReturned == null;
            bool TryReadDefault(JObject propertyObject,out JValue value)
            {
                value=default;
                return TryGetInstanceField(propertyObject,propertyValueType,out var typed) &&
                    typed.Reference is { } setting && TryGetInstanceField(setting,defaultField,out value);
            }

            Bind(owner,"get",get,(runtime,receiver,args)=>{
                if(!CanRead()||receiver.Reference is not { } view||
                    args[0].Reference is not { ClassName: propertyType } key||
                    !TryGetInstanceField(view,props,out var stored)||stored.Reference?.Payload is not JavaMap map)
                    return JHostResult.Schedule(new JFrame(getter,receiver,args));

                // The Java getter reads the currently committed properties even
                // if the view is tracked and updates are waiting for unfreeze.
                lock(map.Storage){
                    int index=runtime.MapIndex(map,args[0]);
                    if(index>=0&&map.Entries[index].Value.Reference!=null)
                        return JHostResult.Complete(map.Entries[index].Value);
                    return TryReadDefault(key,out var value)
                        ?JHostResult.Complete(value):JHostResult.Schedule(new JFrame(getter,receiver,args));
                }
            });
            Bind(owner,"set",set,(runtime,receiver,args)=>{
                var value=args[1];
                if(!CanRead()||
                    receiver.Reference is not { ClassName: "forge/game/card/DummyCardView" or "forge/game/card/DummyCardView$DummyCardStateView" } view||
                    args[0].Reference is not { ClassName: propertyType } key||
                    !TryGetInstanceField(view,tracker,out var ownerTracker)||ownerTracker.Reference!=null||
                    !TryGetInstanceField(view,consumers,out var watchers)||watchers.Reference!=null||
                    !TryGetInstanceField(view,props,out var stored)||stored.Reference?.Payload is not JavaMap map||
                    value.Reference is { } reference&&reference.ClassName is not
                    ("java/lang/String" or "java/lang/Integer" or "java/lang/Boolean")||
                    !TryReadDefault(key,out var fallback))
                    return JHostResult.Schedule(new JFrame(setter,receiver,args));

                // A scalar write to an LKI view has no live tracker or
                // consumers to notify. Keep the map's default elision.
                lock(map.Storage){
                    if(value.Reference==null||runtime.NativeEqual(value,fallback)){
                        int index=runtime.MapIndex(map,args[0]);
                        if(index>=0)runtime.RemoveMapAt(map,index);
                    }else runtime.PutNativeMap(map,args[0],value);
                }
                return JHostResult.Complete();
            });
        }

    }
}
