using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        public long NativePassiveKeywordApplications { get; private set; }
        public long NativePassiveKeywordRemovals { get; private set; }
        public long ReusedPassiveKeywordChanges { get; private set; }
        public long ReusedKeywordCaches { get; private set; }

        private sealed class PassiveKeywordChange(JObject table,JavaMap store,int version,long time,string names,JValue value)
        {
            internal readonly JObject Table=table;
            internal readonly JavaMap Store=store;
            internal readonly int Version=version;
            internal readonly long Time=time;
            internal readonly string Names=names;
            internal readonly JValue Value=value;
        }

        private void InstallPassiveKeywordApplication()
        {
            const string continuous = "forge/game/staticability/StaticAbilityContinuous";
            const string ability = "forge/game/staticability/StaticAbility";
            const string layer = "forge/game/staticability/StaticAbilityLayer";
            const string effect = "forge/game/StaticEffect";
            const string effects = "forge/game/StaticEffects";
            const string card = "forge/game/card/Card";
            const string collection = "forge/game/card/CardCollectionView";
            const string game = "forge/game/Game";
            const string map = "Ljava/util/Map;";
            const string list = "Ljava/util/List;";
            const string layerValue = "L" + layer + ";";
            const string abilityValue = "L" + ability + ";";
            const string collectionValue = "L" + collection + ";";
            const string apply = "(" + abilityValue + collectionValue + layerValue + ")" + collectionValue;
            const string remove = "(" + map + list + ")" + collectionValue;

            JField? Field(string owner,string key) => Program.Classes.TryGetValue(owner,out var type) &&
                type.Fields.TryGetValue(key,out var field) ? field : null;
            var paramField = Field("forge/game/CardTraitBase","mapParams:" + map);
            var effectParamField = Field(effect,"mapParams:" + map);
            var storedKeywords=Field(card,"storedKeywords:"+map);
            var changedKeywords=Field(card,"changedCardKeywords:Lcom/google/common/collect/Table;");
            var prohibited=Field(card,"cantHaveKeywords:Lcom/google/common/collect/Multimap;");
            const string changeType="forge/game/keyword/KeywordsChange", keywordType="forge/game/keyword/KeywordCollection";
            var keywordsField=Field(changeType,"keywords:L"+keywordType+";");
            var removedField=Field(changeType,"removeKeywordInterfaces:L"+keywordType+";");
            var removedNames=Field(changeType,"removeKeywords:"+list);
            var removeAll=Field(changeType,"removeAllKeywords:Z");
            var keywordMap=Field(keywordType,"map:Lcom/google/common/collect/Multimap;");
            var originalName=Field("forge/game/keyword/KeywordInstance","original:Ljava/lang/String;");
            var textKeywords=Field(card,"changedCardKeywordsByText:Lcom/google/common/collect/Table;");
            var wordKeywords=Field(card,"changedCardKeywordsByWord:L"+changeType+";");
            const string snapshot="forge/util/collect/FSnapshotTable", sorted=snapshot+"$SortedSnap";
            var snapshotData=Field(sorted,"d:[Ljava/lang/Object;");
            var intrinsicKeywords=Field(priorityState,"intrinsicKeywords:L"+keywordType+";");
            var reuseChanges=new ConditionalWeakTable<JObject,ConditionalWeakTable<JObject,PassiveKeywordChange>>();
            if (paramField == null || effectParamField == null ||
                !Program.Classes[continuous].Methods.TryGetValue("applyContinuousAbility" + apply,out var stockApply) ||
                !Program.Classes[effect].Methods.TryGetValue("remove" + remove,out var stockRemove)) return;

            const string cacheSignature="(L"+priorityState+";)V";
            if(Program.Classes[card].Methods.TryGetValue("updateKeywordsCache"+cacheSignature,out var stockCache)&&stockCache.Id==4436)
                Bind(card,"updateKeywordsCache",cacheSignature,(runtime,receiver,args)=>{
                    if(runtime.CanReuseCallFrames&&observation==null&&SameKeywordCache(receiver,args[0])){
                        ReusedKeywordCaches++;
                        return JHostResult.Complete();
                    }
                    return JHostResult.Schedule(new JFrame(stockCache,receiver,args));
                });

            Bind(continuous,"applyContinuousAbility",apply,(runtime,receiver,args) =>
            {
                var parameters = ReadPriority(args[0].Reference,paramField);
                if (!CanReuseCallFrames || observation != null || InspectEnumName(args[2]) != "ABILITIES" ||
                    args[0].Reference is not { ClassName: ability } || !TryPassiveKeywords(parameters,out var keywords) ||
                    ReadNativeCards(args[1]) is not { } cards)
                    return JHostResult.Schedule(new JFrame(stockApply,receiver,args) { InitializeOnEntry = true });
                NativePassiveKeywordApplications++;
                if (cards.Count == 0) return Done(args[1]);

                var host = Invoke(ability,"getHostCard","()L" + card + ";",args[0]);
                var hostGame = Invoke(card,"getGame","()L" + game + ";",host);
                var store = Invoke(game,"getStaticEffects","()L" + effects + ";",hostGame);
                var applied = Invoke(effects,"getStaticEffect","(" + abilityValue + ")L" + effect + ";",store,args[0]);
                var time = Invoke(ability,"getTimestamp","()J",args[0]);
                Invoke(effect,"setAffectedCards","(" + collectionValue + ")V",applied,args[1]);
                Invoke(effect,"setAffectedPlayers","(" + list + ")V",applied,ListOf(Array.Empty<JValue>()));
                Invoke(effect,"setParams","(" + map + ")V",applied,parameters);
                Invoke(effect,"setTimestamp","(J)V",applied,time);

                var values = keywords == "Menace & Lifelink"
                    ? ListOf(new[]{JValue.R(String("Menace")),JValue.R(String("Lifelink"))}) : ListOf(new[]{JValue.R(String(keywords))});
                foreach (var target in cards.ToArray())
                {
                    if(!ReuseChange(target,args[0],time,keywords))
                    {
                        Invoke(card,"addChangedCardKeywords","(" + list + list + "ZJ" + abilityValue + "Z)V",target,
                            values,JValue.R(null),JValue.I(0),time,args[0],JValue.I(0));
                        SaveChange(target,args[0],time,keywords);
                    }
                    Invoke(card,"updateKeywordsCache","()V",target);
                }
                return Done(args[1]);
            });

            bool ReuseChange(JValue target,JValue trait,JValue time,string names)
            {
                if(names=="Cascade"||target.Reference is not {ClassName:card,SnapshotProjection:null} obj||
                   !reuseChanges.TryGetValue(obj,out var rules)||!rules.TryGetValue(trait.Reference!,out var saved)||
                   saved.Time!=time.Long||saved.Names!=names||
                   !ReferenceEquals(ReadPriority(obj,changedKeywords).Reference,saved.Table)||
                   !ReferenceEquals(ReadPriority(obj,storedKeywords).Reference?.Payload,saved.Store)||
                   saved.Store.Storage.Version!=saved.Version||!OrdinaryChange(saved.Value,names)||
                   ReadPriority(obj,prohibited).Reference?.Payload is not JavaMultimap { Entries.Count:0 })
                    return false;
                var id=Invoke(ability,"getId","()I",trait).Int;
                Invoke("com/google/common/collect/Table","put","(Ljava/lang/Object;Ljava/lang/Object;Ljava/lang/Object;)Ljava/lang/Object;",
                    JValue.R(saved.Table),BoxLong(time.Long),BoxLong(id),saved.Value);
                ReusedPassiveKeywordChanges++;
                return true;
            }

            void SaveChange(JValue target,JValue trait,JValue time,string names)
            {
                if(names=="Cascade"||target.Reference is not {ClassName:card,SnapshotProjection:null} obj||
                   ReadPriority(obj,changedKeywords).Reference is not {ClassName:"forge/util/collect/FSnapshotTable"} table||
                   ReadPriority(obj,storedKeywords).Reference?.Payload is not JavaMap { Inverse:null } store)return;
                var id=Invoke(ability,"getId","()I",trait).Int;
                if(id<=0)return;
                var value=Invoke("com/google/common/collect/Table","get","(Ljava/lang/Object;Ljava/lang/Object;)Ljava/lang/Object;",
                    JValue.R(table),BoxLong(time.Long),BoxLong(id));
                if(!OrdinaryChange(value,names))return;
                var rules=reuseChanges.GetOrCreateValue(obj);
                rules.Remove(trait.Reference!);
                rules.Add(trait.Reference!,new PassiveKeywordChange(table,store,store.Storage.Version,time.Long,names,value));
            }

            bool OrdinaryChange(JValue value,string names)
            {
                if(!ReadChange(value,out var adding))return false;
                if(names=="Menace & Lifelink")
                    return adding.Entries.Count==2&&Is(adding.Entries[0].Value,"Menace")&&Is(adding.Entries[1].Value,"Lifelink");
                return adding.Entries.Count==1&&Is(adding.Entries[0].Value,names);

                bool Is(JValue keyword,string name)=>keyword.Reference?.ClassName=="forge/game/keyword/SimpleKeyword"&&
                    ReadPriority(keyword.Reference,originalName).Reference?.Text==name;
            }

            bool SameKeywordCache(JValue target,JValue face)
            {
                var fields=priorityCardFields??=new PriorityCardFields(Program);
                if(PlainPriorityState(target,fields) is not {} state||!ReferenceEquals(state,face.Reference)||
                   target.Reference is not {} source||
                   !EmptyPriorityTraits(source,fields.ChangedTypes,fields)||!EmptyPriorityTraits(source,textKeywords,fields)||
                   ReadPriority(source,prohibited).Reference?.Payload is not JavaMultimap { Entries.Count:0 }||
                   ReadPriority(ReadPriority(state,intrinsicKeywords).Reference,keywordMap).Reference?.Payload is not JavaMultimap printed||
                   ReadPriority(ReadPriority(state,fields.CachedKeywords).Reference,keywordMap).Reference?.Payload is not JavaMultimap existing||
                   ReferenceEquals(printed,existing)||existing.Entries.Count>12)
                    return false;
                if(ReadPriority(state,fields.LandTraits).Reference?.Payload is not JavaList { Values.Count:1 } entries||
                   !ReferenceEquals(ReadPriority(entries.Values[0].Reference,fields.LandTraitState).Reference,state)||
                   entries.Values[0].Reference?.ClassName!=priorityState+"$LandTraitChanges")return false;
                var table=ReadPriority(source,changedKeywords).Reference;
                if(ReadPriority(table,fields.Snap).Reference is not {ClassName:sorted} snapshotView||
                   ReadPriority(snapshotView,snapshotData).Reference is not JArray effects||effects.Items.Length>18)return false;
                if(!ReadChange(ReadPriority(source,wordKeywords),out var text)||text.Entries.Count!=0)return false;
                int position=0;
                if(!Matches(printed))return false;
                for(int i=2;i<effects.Items.Length;i+=3)
                    if(!ReadChange(effects.Items[i],out var change)||!Matches(change))return false;
                return position==existing.Entries.Count;

                bool Matches(JavaMultimap keywords)
                {
                    foreach(var pair in keywords.Entries){
                        if(pair.Value.Reference?.ClassName!="forge/game/keyword/SimpleKeyword"||position>=existing.Entries.Count)
                            return false;
                        var present=existing.Entries[position];
                        if(!ReferenceEquals(present.Key.Reference,pair.Key.Reference)||!ReferenceEquals(present.Value.Reference,pair.Value.Reference))
                            return false;
                        for(int i=0;i<position;i++)
                            if(ReferenceEquals(existing.Entries[i].Key.Reference,pair.Key.Reference))return false;
                        position++;
                    }
                    return true;
                }
            }

            bool ReadChange(JValue value,out JavaMultimap adding)
            {
                adding=null!;
                if(value.Reference is not {ClassName:changeType} change||
                   ReadPriority(change,removeAll).Int!=0||
                   ReadPriority(change,removedNames).Reference?.Payload is not JavaList {Values.Count:0}||
                   ReadPriority(ReadPriority(change,removedField).Reference,keywordMap).Reference?.Payload is not
                       JavaMultimap {Entries.Count:0}||
                   ReadPriority(ReadPriority(change,keywordsField).Reference,keywordMap).Reference?.Payload is not JavaMultimap map)
                    return false;
                adding=map;
                return true;
            }

            Bind(effect,"remove",remove,(runtime,receiver,args) =>
            {
                JHostResult Stock() => JHostResult.Schedule(new JFrame(stockRemove,receiver,args));
                if (!CanReuseCallFrames || observation != null || receiver.Reference is not { ClassName: effect } instance ||
                    !TryPassiveKeywords(ReadPriority(instance,effectParamField),out _) ||
                    args[1].Reference?.Payload is not JavaList { Storage.ExternalVersion: null } requested) return Stock();
                var affected = Invoke(effect,"getAffectedCards","()" + collectionValue,receiver);
                if (ReadNativeCards(affected) is not { } cards) return Stock();
                bool strip = false, recordRules = false;
                JValue abilityLayer = default, rulesLayer = default;
                foreach (var value in requested.Values)
                {
                    if (InspectEnumName(value) is not { } name) return Stock();
                    if (name == "ABILITIES") { strip = true; abilityLayer = value; }
                    if (name == "RULES") { recordRules = true; rulesLayer = value; }
                }
                var affectedPlayers = Invoke(effect,"getAffectedPlayers","()" + list,receiver);
                if (affectedPlayers.Reference?.Payload is not JavaList { Values.Count: 0 }) return Stock();
                const string addCard = "(" + map + layerValue + "L" + card + ";)V";
                var time = Invoke(effect,"getTimestamp","()J",receiver);
                var originalAbility = Field(effect,"ability:" + abilityValue);
                if (ReadPriority(instance,originalAbility).Reference is not { ClassName: ability } trait) return Stock();
                var id = Invoke(ability,"getId","()I",JValue.R(trait));
                var wideId = JValue.L(id.Int);
                NativePassiveKeywordRemovals++;
                foreach (var target in cards.ToArray())
                {
                    if (strip)
                    {
                        var changed = Invoke(card,"removeChangedCardKeywords","(JJZ)Z",target,time,wideId,JValue.I(0));
                        Invoke(card,"removeChangedSVars","(JJ)V",target,time,wideId);
                        if (changed.Int != 0)
                            InvokeSynchronous(effect,"addCard",addCard,default,new[]{args[0],abilityLayer,target},"invokestatic");
                    }
                    if (recordRules)
                        InvokeSynchronous(effect,"addCard",addCard,default,new[]{args[0],rulesLayer,target},"invokestatic");
                }
                return Done(affected);
            });

            JValue Invoke(string owner,string method,string descriptor,JValue receiver,params JValue[] args) =>
                InvokeSynchronous(owner,method,descriptor,receiver,args);

            List<JValue>? ReadNativeCards(JValue value)
            {
                var fields = priorityCardFields ??= new PriorityCardFields(Program);
                return value.Reference is { ClassName: staticSourceCollection } cards &&
                    ReadPriority(cards,fields.CollectionList).Reference?.Payload is JavaList
                        { Storage.ExternalVersion: null, Values: List<JValue> rows }
                    ? rows : null;
            }
        }

        private static bool TryPassiveKeywords(JValue parameters,out string keywords)
        {
            keywords = "";
            if (parameters.Reference?.Payload is not JavaMap { Inverse: null, CaseInsensitive: false } map) return false;
            string? selector = null;
            bool continuous = false;
            foreach (var pair in map.Entries)
            {
                if (pair.Value.Reference?.Text is not { } value) return false;
                switch (pair.Key.Reference?.Text)
                {
                    case "Mode" when value == "Continuous": continuous = true; break;
                    case "Affected": selector = value; break;
                    case "AffectedZone": case "EffectZone": case "Description": break;
                    case "AddKeyword": keywords = value; break;
                    default: return false;
                }
            }
            return continuous && (selector,keywords) is
                ("Card.YouCtrl+cmcGE6+wasCast","Cascade") or
                ("Creature.modified+YouCtrl","Trample") or
                ("Card.Horror+YouCtrl","Menace" or "Menace & Lifelink");
        }
    }
}
