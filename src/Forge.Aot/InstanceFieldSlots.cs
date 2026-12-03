using System;
using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    internal sealed class JInstanceLayout
    {
        internal readonly JField[] Fields;
        internal readonly JValue[] Defaults;

        internal JInstanceLayout(List<JField> fields)
        {
            Fields=fields.ToArray();
            Defaults=new JValue[Fields.Length];
            for(int i=0;i<Fields.Length;i++){
                Fields[i].InstanceSlot=i;
                Defaults[i]=JValue.Default(Fields[i].Descriptor);
            }
        }

        internal int Slot(JField field)
        {
            int index=field.InstanceSlot;
            return (uint)index<(uint)Fields.Length&&ReferenceEquals(Fields[index],field)?index:-1;
        }
    }

    public sealed partial class JRuntime
    {
        readonly Dictionary<string,JInstanceLayout> instanceLayouts=new(StringComparer.Ordinal);

        private bool AddIndexedInstanceFields(JObject target)
        {
            if(!CacheLinkedMembers||!target.ClassName.StartsWith("forge/",StringComparison.Ordinal))return false;

            if(!instanceLayouts.TryGetValue(target.ClassName,out var layout)){
                var fields=new List<JField>();
                var ancestors=new HashSet<string>(StringComparer.Ordinal);
                void Collect(string name){
                    if(!ancestors.Add(name))throw new PortGap("Cyclic class hierarchy: "+name);
                    if(!Program.Classes.TryGetValue(name,out var type)){
                        if(name=="java/lang/Object")return;
                        throw new PortGap("Unlinked class: "+name);
                    }
                    if(type.Super.Length!=0)Collect(type.Super);
                    foreach(var field in type.Fields.Values)if(!field.Static)fields.Add(field);
                }
                Collect(target.ClassName);
                layout=new JInstanceLayout(fields);
                instanceLayouts.Add(target.ClassName,layout);
            }
            target.InstanceLayout=layout;
            target.AttachIndexedFields(layout.Defaults.Length==0?Array.Empty<JValue>():(JValue[])layout.Defaults.Clone());
            return true;
        }

        private bool TryGetInstanceField(JObject target,JField field,out JValue value)
        {
            if(target.SnapshotProjection is { } projected) {
                if(projected.ReadSummary(field,out value)) { ObserveSnapshotField(target,field,value,true);return true; }
                projected.Materialize();
            }
            int index=target.InstanceLayout?.Slot(field)??-1;
            if(index>=0){
                value=target.IndexedField(index);ObserveSnapshotField(target,field,value,true);
                return true;
            }
            if(!target.Fields.TryGetValue(field.StorageKey,out value))return false;ObserveSnapshotField(target,field,value,true);return true;
        }

        private bool TrySetDeclaredInstanceField(JObject target,JField field,JValue value)
        {
            target.SnapshotProjection?.Materialize();
            var narrowed=JNumbers.Narrow(field.Descriptor,value);
            int index=target.InstanceLayout?.Slot(field)??-1;
            if(index>=0){
                ObserveSnapshotWrite(target,field,narrowed);WriteIndexedField(target,index,narrowed);
                return true;
            }
            if(!target.Fields.ContainsKey(field.StorageKey))return false;
            ObserveSnapshotWrite(target,field,narrowed);target.Fields[field.StorageKey]=narrowed;
            return true;
        }

        private static Dictionary<string,JValue> ExposeInstanceFields(JObject target)
        {
            target.SnapshotProjection?.Materialize();if(target.InstanceLayout is { } layout){
                target.SnapshotMemberWatch?.BeforeStorageChange(true);
                target.SnapshotMemberWatch=null;
                for(int i=0;i<layout.Fields.Length;i++)target.Fields[layout.Fields[i].StorageKey]=target.IndexedField(i);
                target.InstanceLayout=null;
                target.AttachIndexedFields(null);
            }
            return target.Fields;
        }

        private void CopyInstanceFields(JObject source,JObject copy)
        {
            copy.SnapshotMemberWatch?.BeforeStorageChange(false);
            source.SnapshotProjection?.Materialize();copy.SnapshotProjection?.Materialize();ObserveSnapshotObjectClone(source);if(source.InstanceLayout is { } layout&&ReferenceEquals(layout,copy.InstanceLayout)){
                source.CopyIndexedFieldsTo(copy);
                foreach(var field in source.Fields)copy.Fields[field.Key]=field.Value;
                return;
            }
            var sourceFields=ExposeInstanceFields(source);
            var copyFields=ExposeInstanceFields(copy);
            foreach(var field in sourceFields)copyFields[field.Key]=field.Value;
        }

        public bool UseFrozenCloneFields { get; set; } = true;
        public long SharedCloneFieldBlocks { get; private set; }
        public long DetachedCloneFieldBlocks { get; private set; }

        private void WriteIndexedField(JObject target,int slot,JValue value)
        {
            if (target.SetIndexedField(slot,value)) DetachedCloneFieldBlocks++;
        }

        private JObject CloneInstanceObject(JObject source)
        {
            if (UseFrozenCloneFields && CanReuseCallFrames && source.SnapshotProjection == null &&
                source.InstanceLayout is { } layout && source.ExistingFields is not { Count: > 0 })
            {
                // java.lang.Object.clone is a shallow field copy. Capture the
                // current immutable buffer now, after observing the exact reads.
                var copy = new JObject(source.ClassName,++identity) { InstanceLayout = layout };
                ObserveSnapshotObjectClone(source);
                source.ShareIndexedFieldsWith(copy);
                SharedCloneFieldBlocks++;
                return copy;
            }
            var stock = Allocate(source.ClassName);
            CopyInstanceFields(source,stock);
            return stock;
        }
    }
}
