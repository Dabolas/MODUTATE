using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private const string livePlayers="forge/game/player/PlayerCollection";
        private const string livePlayer="forge/game/player/Player";
        private const string zoneEnum="forge/game/zone/ZoneType";
        private const string physicalZone="forge/game/zone/Zone";
        private const string battleZone="forge/game/zone/PlayerZoneBattlefield";
        private const string physicalGame="forge/game/Game";
        private ZoneCollectionFields? zoneCollections;
        public long NativeLiveZoneReads { get; private set; }

        private sealed class ZoneCollectionFields
        {
            internal readonly JField? Players,Zones,Cards,Stack,Phased,ZoneOrder;
            internal ZoneCollectionFields(JProgram program)
            {
                JField? Field(string owner,string name)=>program.Classes.TryGetValue(owner,out var type)&&
                    type.Fields.TryGetValue(name,out var field)?field:null;
                Players=Field(physicalGame,"ingamePlayers:L"+livePlayers+";");
                Zones=Field(livePlayer,"zones:Ljava/util/Map;");
                Cards=Field(physicalZone,"cardList:L"+staticSourceCollection+";");
                Stack=Field(physicalGame,"stackZone:L"+physicalZone+";");
                Phased=Field(priorityCard,"phasedOut:L"+livePlayer+";");
                ZoneOrder=Field(physicalGame,"ALL_ZONE_TYPES:[L"+zoneEnum+";");
            }
        }

        private bool TryReadLiveZones(int method,JValue receiver,JValue parameter,out JValue result)
        {
            result=default;
            if (!CanReuseCallFrames||observation!=null||receiver.Reference is not { } owner||
                owner.ClassName!=(method==8449?livePlayers:physicalGame))return false;
            var fields=zoneCollections??=new ZoneCollectionFields(Program);
            var proof=priorityCardFields??=new PriorityCardFields(Program);
            var collection=method==8449?owner:ReadPriority(owner,fields.Players).Reference;
            if(ReadPriority(collection,proof.CollectionList).Reference?.Payload is not JavaList
                { Storage.ExternalVersion:null, Values:List<JValue> players }||proof.CollectionList==null||proof.CollectionMod==null)
                return false;
            if(method is 1954 or 1955&&InspectEnumName(parameter)=="Stack"){
                result=ReadPriority(ReadPriority(owner,fields.Stack).Reference,fields.Cards);
                return result.Reference?.ClassName==staticSourceCollection;
            }
            var rows=new List<JValue>();
            int addedGroups=0;
            if(method==1957){
                if(parameter.Reference?.Payload is not JavaList { EnumClass:zoneEnum,Storage.ExternalVersion:null } selected||
                   fields.ZoneOrder==null||!statics.TryGetValue(fields.ZoneOrder.StorageKey,out var order)||
                   order.Reference is not JArray ordered)return false;
                foreach(var zone in ordered.Items)
                    if(NativeContains(selected,zone)&&!AppendZone(zone,true))return false;
            }else if(!AppendZone(parameter,method!=1955))return false;

            var combined=Allocate(staticSourceCollection);
            var data=new JavaList { Storage=new ListStorage { Values=rows,Version=rows.Count } };
            TrySetDeclaredInstanceField(combined,proof.CollectionList,JValue.R(HostObject("java/util/ArrayList",data)));
            TrySetDeclaredInstanceField(combined,proof.CollectionMod,JValue.I(addedGroups));
            NativeLiveZoneReads++;
            result=JValue.R(combined);
            return true;

            bool AppendZone(JValue zone,bool filterPhasing)
            {
                if(zone.Reference?.ClassName!=zoneEnum||InspectEnumName(zone) is not { } name||name=="Flashback")return false;
                if(name=="Stack"){
                    if(method==8449)return false;
                    return Append(ReadPriority(owner,fields.Stack).Reference,false);
                }
                foreach(var seat in players){
                    if(seat.Reference?.ClassName!=livePlayer||ReadPriority(seat.Reference,fields.Zones).Reference?.Payload
                       is not JavaMap { EnumClass:zoneEnum } zones||!TryEnumMapPosition(zones,zone.Reference,out int index))return false;
                    if(index<0||zones.Entries[index].Value.Reference==null)continue;
                    if(!Append(zones.Entries[index].Value.Reference,filterPhasing))return false;
                }
                return true;
            }

            bool Append(JObject? zone,bool filterPhasing)
            {
                if(zone?.ClassName is not (physicalZone or "forge/game/zone/PlayerZone" or battleZone)||
                   ReadPriority(ReadPriority(zone,fields.Cards).Reference,proof.CollectionList).Reference?.Payload is not
                       JavaList { Storage.ExternalVersion:null, Values:List<JValue> cards })return false;
                if(cards.Count==0)return true;
                int before=rows.Count;
                if(filterPhasing&&zone.ClassName==battleZone){
                    foreach(var value in cards){
                        if(value.Reference is not { ClassName:priorityCard,SnapshotProjection:null } card||
                           ReadPriority(card,fields.Phased) is not { Kind:JKind.Reference } phase)return false;
                        if(phase.Reference==null)rows.Add(value);
                    }
                }else rows.AddRange(cards);
                if(rows.Count!=before)addedGroups++;
                return true;
            }
        }
    }
}
