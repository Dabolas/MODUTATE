using System;
using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private void InstallCardTraitReads()
        {
            const string card = "forge/game/card/Card";
            const string state = "forge/game/card/CardState";
            const string stateName = "forge/card/CardStateName";
            const string view = "forge/game/card/CardView$CardStateView";
            const string table = "com/google/common/collect/Table";
            const string snapshotTable = "forge/util/collect/FSnapshotTable";
            const string sortedSnapshot = snapshotTable + "$SortedSnap";
            const string collection = "forge/util/collect/FCollection";
            const string collectionView = "()Lforge/util/collect/FCollectionView;";
            const string keywords = "forge/game/keyword/KeywordCollection";

            JField? Field(string owner, string name, string descriptor)
            {
                return Program.Classes.TryGetValue(owner, out var type) &&
                    type.Fields.TryGetValue(name + ":" + descriptor, out var field) ? field : null;
            }
            JValue Read(JObject? instance, JField? field)
            {
                return instance != null && field != null && TryGetInstanceField(instance, field, out var value)
                    ? value : default;
            }

            var viewField = Field(state, "view", "L" + view + ";");
            var viewState = Field(view, "state", "L" + stateName + ";");
            var cardField = Field(state, "card", "L" + card + ";");
            var cachedKeywords = Field(state, "cachedKeywords", "L" + keywords + ";");
            var keywordMap = Field(keywords, "map", "Lcom/google/common/collect/Multimap;");
            var traits = Field(card, "changedCardTraits", "L" + table + ";");
            var textTraits = Field(card, "changedCardTraitsByText", "L" + table + ";");
            var snapshot = Field(snapshotTable, "snap", "L" + snapshotTable + "$Snap;");
            var snapshotCount = Field(sortedSnapshot, "n", "I");
            var states = Field(card, "states", "Ljava/util/Map;");
            var cloneStates = Field(card, "clonedStates", "Ljava/util/NavigableMap;");
            var list = Field(collection, "list", "Ljava/util/ArrayList;");

            int? SortedTableCount(JObject? holder, JField? field)
            {
                var tableObject = Read(holder, field).Reference;
                if (tableObject?.ClassName != snapshotTable)
                    return null;
                var snap = Read(tableObject, snapshot).Reference;
                if (snap?.ClassName != sortedSnapshot)
                    return null;
                var count = Read(snap, snapshotCount);
                return count.Kind == JKind.Int ? count.Int : null;
            }

            bool CanInline() => CacheLinkedMembers && !CollectCoverage && Trace == null &&
                MethodEntered == null && MethodReturned == null;

            if (Program.Classes.TryGetValue(card, out var cardClass) &&
                cardClass.Methods.TryGetValue("hasState(L" + stateName + ";)Z", out var hasState))
            {
                Bind(card, "hasState", "(L" + stateName + ";)Z", (runtime, receiver, args) =>
                {
                    var cardObject = receiver.Reference;
                    var key = args[0].Reference;
                    if (!CanInline() || cardObject == null || key?.ClassName != stateName ||
                        Read(cardObject, cloneStates).Reference?.Payload is not JavaMap { Entries.Count: 0 } ||
                        Read(cardObject, states).Reference?.Payload is not JavaMap { EnumClass: stateName } active ||
                        !TryEnumMapPosition(active, key, out int index))
                        return JHostResult.Schedule(new JFrame(hasState, receiver, args));

                    bool present = index >= 0 || runtime.InspectEnumName(args[0]) is "FaceDown" or "EmptyRoom";
                    return JHostResult.Complete(JValue.I(present ? 1 : 0));
                });
            }

            if (!Program.Classes.TryGetValue(state, out var stateClass))
                return;
            if (stateClass.Methods.TryGetValue("getStateName()L" + stateName + ";", out var getState))
            {
                Bind(state, "getStateName", "()L" + stateName + ";", (_, receiver, args) =>
                {
                    var stateView = Read(receiver.Reference, viewField).Reference;
                    var value = Read(stateView, viewState);
                    return CanInline() && value.Reference?.ClassName == stateName &&
                        stateView?.ClassName is view or "forge/game/card/DummyCardView$DummyCardStateView"
                        ? JHostResult.Complete(value)
                        : JHostResult.Schedule(new JFrame(getState, receiver, args));
                });
            }

            BindEmptyTraits("getStaticAbilities", "staticAbilities");
            BindEmptyTraits("getTriggers", "triggers");
            InstallCachedKeywordQueries();
            InstallTextKeywordQueries();
            InstallOrdinaryColorQuery();

            void InstallOrdinaryColorQuery()
            {
                const string color="Lforge/card/ColorSet;";
                const string signature="(L"+state+";)"+color;
                if(cardClass==null||!cardClass.Methods.TryGetValue("getColor"+signature,out var stock)||stock.Id!=4289)return;
                var faceColor=Field(state,"color",color);
                var textColors=Field(card,"changedCardColorsByText","L"+table+";");
                var defining=Field(card,"changedCardColorsCharacterDefining","L"+table+";");
                var changed=Field(card,"changedCardColors","L"+table+";");
                Bind(card,"getColor",signature,(runtime,receiver,args)=>{
                    if(runtime.CanReuseCallFrames&&receiver.Reference is { ClassName:card, SnapshotProjection:null } source&&
                       args[0].Reference is { ClassName:state } face&&
                       SortedTableCount(source,textColors)==0&&SortedTableCount(source,defining)==0&&
                       SortedTableCount(source,changed)==0&&Read(face,faceColor) is { Reference.ClassName:"forge/card/ColorSet" } printed)
                        return Done(printed);
                    return JHostResult.Schedule(new JFrame(stock,receiver,args));
                });
            }

            void InstallCachedKeywordQueries()
            {
                const string keyword="forge/game/keyword/Keyword";
                const string signature="(L"+keyword+";)Z";
                var current=Field(card,"currentState","L"+state+";");
                if(current==null||cachedKeywords==null||keywordMap==null||cardClass==null||
                   !cardClass.Methods.TryGetValue("hasKeyword"+signature,out var query)||query.Id!=4412)return;
                Bind(card,"hasKeyword",signature,(runtime,receiver,args)=>{
                    if(runtime.CanReuseCallFrames&&observation==null&&args[0].Reference is { ClassName:keyword } key&&
                       TryRead(receiver,key,out bool set))return Done(JValue.I(set?1:0));
                    return JHostResult.Schedule(new JFrame(query,receiver,args));
                });

                const string any="(Ljava/util/function/Predicate;)Z";
                if(!Program.Classes[collection].Methods.TryGetValue("anyMatch"+any,out var stockAny))return;
                Bind(collection,"anyMatch",any,(runtime,receiver,args)=>{
                    JHostResult Stock()=>JHostResult.Schedule(new JFrame(stockAny,receiver,args));
                    if(!runtime.CanReuseCallFrames||observation!=null||
                       args[0].Reference?.ClassName!="aot/lambda/S222"||
                       receiver.Reference?.ClassName!="forge/game/card/CardCollection"||
                       Read(receiver.Reference,list).Reference?.Payload is not JavaList { Storage.ExternalVersion:null } rows||
                       !statics.TryGetValue(keyword+".START_YOUR_ENGINES:L"+keyword+";",out var engine)||engine.Reference==null)return Stock();
                    // GameAction's SBA predicate at bytecode 1181 only reads
                    // this keyword. Query the same current-state cache in order.
                    foreach(var entry in rows.Values){
                        if(!TryRead(entry,engine.Reference,out bool found))return Stock();
                        if(found)return Done(JValue.I(1));
                    }
                    return Done(JValue.I(0));
                });

                bool TryRead(JValue input,JObject key,out bool hasKeyword)
                {
                    hasKeyword=false;
                    if(input.Reference is not { ClassName:card, SnapshotProjection:null } source||
                       Read(source,current).Reference is not { ClassName:state } face||
                       Read(Read(face,cachedKeywords).Reference,keywordMap).Reference?.Payload is not JavaMultimap instances)
                        return false;
                    foreach(var entry in instances.Entries)
                        if(ReferenceEquals(entry.Key.Reference,key)){hasKeyword=true;break;}
                    return true;
                }
            }

            void InstallTextKeywordQueries()
            {
                const string keywordInstance="forge/game/keyword/KeywordInstance";
                const string stringValue="Ljava/lang/String;";
                const string count="getAmountOfKeyword";
                var hiddenField=Field(card,"hiddenExtrinsicKeywords","L"+table+";");
                var originalText=Field(keywordInstance,"original",stringValue);
                if(cardClass==null||hiddenField==null||originalText==null)return;
                var knownOrigins=new Dictionary<string,bool>(StringComparer.Ordinal);
                foreach(string name in new[]{count,"hasKeyword","hasStartOfKeyword","hasStartOfUnHiddenKeyword"}){
                    string signature="("+stringValue+"L"+state+";)"+(name==count?"I":"Z");
                    if(!cardClass.Methods.TryGetValue(name+signature,out var stock))continue;
                    bool includeHidden=name!="hasStartOfUnHiddenKeyword";
                    bool starts=name is "hasStartOfKeyword" or "hasStartOfUnHiddenKeyword";
                    Bind(card,name,signature,(runtime,receiver,args)=>{
                        JHostResult Stock()=>JHostResult.Schedule(new JFrame(stock,receiver,args));
                        if(!runtime.CanReuseCallFrames||
                           receiver.Reference is not { ClassName:card, SnapshotProjection:null } source||
                           args[0].Reference?.Text is not {} target||args[1].Reference is not { ClassName:state } face||
                           includeHidden&&!EmptyPriorityTraits(source,hiddenField,priorityCardFields??=new PriorityCardFields(Program))||
                           Read(Read(face,cachedKeywords).Reference,keywordMap).Reference?.Payload is not JavaMultimap keywordsMap)
                            return Stock();
                        if(name=="hasKeyword"&&target.StartsWith("HIDDEN",StringComparison.Ordinal)){
                            if(target.Length<7)return Stock();
                            target=target.Substring(7);
                        }
                        int matches=0;
                        foreach(var entry in keywordsMap.Entries){
                            if(entry.Value.Reference is not {} instance||!UsesPlainOriginal(instance.ClassName)||
                               Read(instance,originalText).Reference?.Text is not {} original)return Stock();
                            if(starts?original.StartsWith(target,StringComparison.Ordinal):original==target){
                                if(name!=count)return Done(JValue.I(1));
                                matches++;
                            }
                        }
                        return Done(JValue.I(matches));
                    });
                }

                bool UsesPlainOriginal(string type)
                {
                    if(!knownOrigins.TryGetValue(type,out bool plain)){
                        plain=Resolve(type,"getOriginal","()"+stringValue)?.Owner==keywordInstance;
                        knownOrigins.Add(type,plain);
                    }
                    return plain;
                }
            }

            void BindEmptyTraits(string name, string intrinsicName)
            {
                if (!stateClass.Methods.TryGetValue(name + collectionView, out var original))
                    return;
                var intrinsic = Field(state, intrinsicName, "L" + collection + ";");
                Bind(state, name, collectionView, (runtime, receiver, args) =>
                {
                    if (CanInline() && receiver.Reference is { } current &&
                        Read(current, intrinsic) is var stored && stored.Reference?.ClassName == collection &&
                        Read(stored.Reference, list) is var backing &&
                        backing.Reference?.Payload is JavaList { Values.Count: 0 } &&
                        Read(Read(current, cachedKeywords).Reference, keywordMap).Reference?.Payload is JavaMultimap { Entries.Count: 0 } &&
                        Read(current, cardField).Reference is { ClassName: card } source &&
                        SortedTableCount(source, traits) == 0 && SortedTableCount(source, textTraits) == 0 &&
                        Read(Read(current, viewField).Reference, viewState) is var currentName &&
                        runtime.InspectEnumName(currentName) is string face &&
                        (face != "Original" || HasOnlyOriginalState(source)))
                    {
                        // Land trait changes can remove entries but cannot add
                        // triggers or static abilities. Preserve the mutable
                        // result without copying the empty backing list.
                        return JHostResult.Complete(runtime.ShareForgeCollection(stored, backing));
                    }
                    return JHostResult.Schedule(new JFrame(original, receiver, args));
                });
            }

            bool HasOnlyOriginalState(JObject source)
            {
                return Read(source, cloneStates).Reference?.Payload is JavaMap { Entries.Count: 0 } &&
                    Read(source, states).Reference?.Payload is JavaMap { Entries.Count: 1 } variants &&
                    InspectEnumName(variants.Entries[0].Key) == "Original";
            }
        }

    }
}
