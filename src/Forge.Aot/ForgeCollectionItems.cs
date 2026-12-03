using System;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private void InstallForgeCollectionPaths()
        {
            const string type="forge/util/collect/FCollection";
            const string listType="Ljava/util/ArrayList;";
            if(!Program.Classes.TryGetValue(type,out var collection))return;
            bool Fast()=>CacheLinkedMembers&&!CollectCoverage&&Trace==null&&MethodEntered==null&&MethodReturned==null;

            foreach(string descriptor in new[]{"()V","(I)V"}){
                if(!collection.Methods.TryGetValue("<init>"+descriptor,out var original))continue;
                Bind(type,"<init>",descriptor,(runtime,receiver,args)=>{
                    if(!Fast())return JHostResult.Schedule(new JFrame(original,receiver,args));
                    int capacity=args.Length==0?0:args[0].Int;
                    if(capacity<0)throw runtime.Fault("java/lang/IllegalArgumentException");
                    var storage=new JavaList(new ListStorage(new System.Collections.Generic.List<JValue>(capacity)));
                    var list=JValue.R(runtime.HostObject("java/util/ArrayList",storage));
                    runtime.PutField(receiver,type,"list",listType,list);
                    return JHostResult.Complete();
                });
            }

            void Read(string name,string descriptor,Func<JValue,JavaList,JValue,JValue[],JValue> read){
                if(!collection.Methods.TryGetValue(name+descriptor,out var original))return;
                Bind(type,name,descriptor,(runtime,receiver,args)=>{
                    if(!Fast())return JHostResult.Schedule(new JFrame(original,receiver,args));
                    var list=runtime.GetField(receiver,type,"list",listType);
                    return list.Reference?.Payload is JavaList storage
                        ?JHostResult.Complete(read(list,storage,receiver,args))
                        :JHostResult.Schedule(new JFrame(original,receiver,args));
                });
            }

            Read("size","()I",(_,storage,_,_)=>JValue.I(storage.Values.Count));
            Read("isEmpty","()Z",(_,storage,_,_)=>JValue.I(storage.Values.Count==0?1:0));
            Read("get","(I)Ljava/lang/Object;",(_,storage,_,args)=>{
                int index=args[0].Int;
                ListBounds(storage,index);
                return storage.Values[index];
            });
            const string find="(Ljava/lang/Object;)Ljava/lang/Object;";
            const string card="forge/game/card/Card";
            if(collection.Methods.TryGetValue("get"+find,out var findOriginal)&&
               collection.Fields.TryGetValue("list:"+listType,out var storageField)&&
               Program.Classes["forge/game/GameEntity"].Fields.TryGetValue("id:I",out var id))
                Bind(type,"get",find,(_,receiver,args)=>{
                    if(CanReuseCallFrames&&observation==null&&receiver.Reference is { ClassName:"forge/game/card/CardCollection" } source&&
                       args[0].Reference is { ClassName:card } requested&&ReadPriority(source,storageField).Reference?.Payload is JavaList
                           { Storage.ExternalVersion:null, Values:System.Collections.Generic.List<JValue> rows }){
                        if(rows.Count==0)return Done(args[0]);
                        if(rows.Count==1&&rows[0].Reference is { ClassName:card } stored&&
                           TryGetInstanceField(stored,id,out var left)&&TryGetInstanceField(requested,id,out var right))
                            return Done(left.Int==right.Int?rows[0]:args[0]);
                    }
                    return JHostResult.Schedule(new JFrame(findOriginal,receiver,args));
                });
            Read("shareCopy","()Lforge/util/collect/FCollection;",(list,_,receiver,_)=>ShareForgeCollection(receiver,list));
            InstallForgeSnapshotIterator();
        }

        private void InstallForgeSnapshotIterator()
        {
            const string collection="forge/util/collect/FCollection";
            const string owner=collection+"$Itr";
            const string constructor="(L"+collection+";)V";
            const string objectResult="()Ljava/lang/Object;";
            if(!Program.Classes.TryGetValue(owner,out var type)||
                !Program.Classes.TryGetValue(collection,out var sourceType)||
                !sourceType.Fields.TryGetValue("list:Ljava/util/ArrayList;",out var list)||
                !sourceType.Fields.TryGetValue("liveIterators:I",out var liveIterators)||
                !type.Fields.TryGetValue("this$0:L"+collection+";",out var sourceField)||
                !type.Fields.TryGetValue("snapshot:Ljava/util/ArrayList;",out var snapshot)||
                !type.Fields.TryGetValue("size:I",out var size)||
                !type.Fields.TryGetValue("cursor:I",out var cursor)||
                !type.Fields.TryGetValue("lastReturned:Ljava/lang/Object;",out var last)||
                !type.Fields.TryGetValue("released:Z",out var released)||
                !type.Methods.TryGetValue("<init>"+constructor,out var initialize)||
                !type.Methods.TryGetValue("release()V",out var release)||
                !type.Methods.TryGetValue("hasNext()Z",out var hasNext)||
                !type.Methods.TryGetValue("next"+objectResult,out var next))
                return;

            bool TryReadPosition(JValue receiver,out int position)
            {
                position=0;
                if(!CanReuseCallFrames||receiver.Reference is not { ClassName: owner } source||
                    !TryGetInstanceField(source,cursor,out var index)||
                    !TryGetInstanceField(source,size,out var count))
                    return false;
                position=index.Int;
                return (uint)position<(uint)count.Int;
            }

            Bind(owner,"<init>",constructor,(_,receiver,args)=>{
                if(!CanReuseCallFrames||receiver.Reference is not { ClassName: owner } iterator||
                    args[0].Reference is not { } source||
                    !TryGetInstanceField(source,list,out var backing)||
                    backing.Reference?.Payload is not JavaList storage||
                    !TryGetInstanceField(source,liveIterators,out var active))
                    return JHostResult.Schedule(new JFrame(initialize,receiver,args));
                TrySetDeclaredInstanceField(iterator,sourceField,args[0]);
                TrySetDeclaredInstanceField(iterator,snapshot,backing);
                TrySetDeclaredInstanceField(iterator,size,JValue.I(storage.Values.Count));
                TrySetDeclaredInstanceField(source,liveIterators,JValue.I(unchecked(active.Int+1)));
                return JHostResult.Complete();
            });

            Bind(owner,"release","()V",(_,receiver,args)=>{
                if(!CanReuseCallFrames||receiver.Reference is not { ClassName: owner } iterator||
                    !TryGetInstanceField(iterator,released,out var ended))
                    return JHostResult.Schedule(new JFrame(release,receiver,args));
                if(ended.Int!=0)return JHostResult.Complete();
                if(!TryGetInstanceField(iterator,sourceField,out var sourceValue)||
                    sourceValue.Reference is not { } source||
                    !TryGetInstanceField(source,list,out var liveList)||
                    !TryGetInstanceField(source,liveIterators,out var active)||
                    !TryGetInstanceField(iterator,snapshot,out var savedList))
                    return JHostResult.Schedule(new JFrame(release,receiver,args));
                TrySetDeclaredInstanceField(iterator,released,JValue.I(1));
                if(ReferenceEquals(liveList.Reference,savedList.Reference)&&active.Int>0)
                    TrySetDeclaredInstanceField(source,liveIterators,JValue.I(active.Int-1));
                return JHostResult.Complete();
            });

            // The regular branches retain exhaustion and exception behavior.
            // Successful reads use the same snapshot and last-returned value as
            // the generated iterator, so remove() still updates its owner.
            Bind(owner,"hasNext","()Z",(runtime,receiver,args)=>
                TryReadPosition(receiver,out _) ? JHostResult.Complete(JValue.I(1))
                    : JHostResult.Schedule(new JFrame(hasNext,receiver,args)));
            Bind(owner,"next",objectResult,(_,receiver,args)=>{
                if(!TryReadPosition(receiver,out int position)||
                    !TryGetInstanceField(receiver.Reference!,snapshot,out var backing)||
                    backing.Reference?.Payload is not JavaList storage||position>=storage.Values.Count)
                    return JHostResult.Schedule(new JFrame(next,receiver,args));
                var value=storage.Values[position];
                TrySetDeclaredInstanceField(receiver.Reference!,cursor,JValue.I(position+1));
                TrySetDeclaredInstanceField(receiver.Reference!,last,value);
                return JHostResult.Complete(value);
            });
        }

        private bool TryAppendUniqueCards(JValue receiver,JValue input,bool checkedMerge,out JValue result)
        {
            result=default;
            const string cardCollection="forge/game/card/CardCollection";
            if (!CanReuseCallFrames||observation!=null||receiver.Reference is not { ClassName:cardCollection } destination||
                input.Reference is not { ClassName:cardCollection } source) return false;
            if (ReferenceEquals(destination,source)){result=JValue.I(0);return !checkedMerge;}
            var fields=priorityCardFields ??= new PriorityCardFields(Program);
            if (ReadPriority(source,fields.CollectionList).Reference?.Payload is not JavaList
                { Storage.ExternalVersion:null, Values:System.Collections.Generic.List<JValue> sourceRows })return false;
            if(sourceRows.Count==0){result=JValue.I(0);return true;}
            var definition=Program.Classes["forge/util/collect/FCollection"].Fields;
            if (!definition.TryGetValue("sharedList:Z",out var shared)||ReadPriority(destination,shared).Int!=0||
                !definition.TryGetValue("liveIterators:I",out var live)||ReadPriority(destination,live).Int!=0||
                !definition.TryGetValue("hashTable:[Ljava/lang/Object;",out var table)||
                ReadPriority(destination,table) is not { Kind:JKind.Reference, Reference:null }||
                fields.CollectionMod==null||ReadPriority(destination,fields.CollectionMod) is not { Kind:JKind.Int } version||
                ReadPriority(destination,fields.CollectionList).Reference?.Payload is not JavaList {
                    Storage.ExternalVersion:null, Immutable:false, FixedSize:false,
                    Values:System.Collections.Generic.List<JValue> destinationRows } target||ReferenceEquals(sourceRows,destinationRows))return false;

            int before=destinationRows.Count;
            // FCollection.addAllInternal can bulk-copy from another FCollection
            // only into an empty, untabled destination. The public addAll wrapper
            // commits modCount afterwards. Nonempty destinations still deduplicate.
            if(checkedMerge&&before!=0)return false;
            foreach(var row in sourceRows)
                if(row.Reference!=null)destinationRows.Add(row);
            int count=destinationRows.Count-before;
            if (count!=0){
                target.Version+=count;
                if(!checkedMerge)TrySetDeclaredInstanceField(destination,fields.CollectionMod,JValue.I(unchecked(version.Int+1)));
            }
            result=JValue.I(count==0?0:1);
            return true;
        }

        private JValue ShareForgeCollection(JValue source,JValue list)
        {
            const string type="forge/util/collect/FCollection";
            PutField(source,type,"sharedList","Z",JValue.I(1));
            var copy=JValue.R(Allocate(type));
            PutField(copy,type,"list","Ljava/util/ArrayList;",list);
            PutField(copy,type,"sharedList","Z",JValue.I(1));
            return copy;
        }

        private JValue[]? TryCopyForgeCollection(JValue collection)
        {
            const string baseType="forge/util/collect/FCollection";
            string? type=collection.Reference?.ClassName;
            if(type is not (baseType or "forge/game/card/CardCollection" or "forge/game/player/PlayerCollection"))
                return null;
            if(CollectCoverage||Trace!=null||MethodEntered!=null||MethodReturned!=null||
                bindings.ContainsKey(baseType+".iterator()Ljava/util/Iterator;"))
                return null;

            // These classes share FCollection's ordered snapshot iterator. Copying
            // the backing list now has the same sequence without a frame per item.
            if(GetField(collection,baseType,"list","Ljava/util/ArrayList;").Reference?.Payload is not JavaList storage)
                return null;
            int count=storage.Values.Count;
            if(count>1000000)
                throw new PortGap("Collection materialization exceeds development runtime bound");
            if(count==0)return Array.Empty<JValue>();
            var result=new JValue[count];
            storage.Values.CopyTo(result,0);
            return result;
        }
    }
}
