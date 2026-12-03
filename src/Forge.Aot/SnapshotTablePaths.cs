namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private JField? sortedSnapshotData;
        public long EquivalentSnapshotTables { get; private set; }

        private bool SameFrozenTableMember(JField field,JValue current,JValue saved)
        {
            const string type="forge/util/collect/FSnapshotTable";
            const string sorted=type+"$SortedSnap";
            if(field.StorageKey!=type+".snap:L"+type+"$Snap;"||
               current.Reference is not { ClassName:sorted } left||
               saved.Reference is not { ClassName:sorted } right)return false;
            if(sortedSnapshotData==null&&(!Program.Classes.TryGetValue(sorted,out var linked)||
               !linked.Fields.TryGetValue("d:[Ljava/lang/Object;",out sortedSnapshotData)))return false;
            if(Raw(left,sortedSnapshotData).Reference is not JArray a||Raw(right,sortedSnapshotData).Reference is not JArray b||
               a.Items.Length!=b.Items.Length||a.Items.Length%3!=0||a.Items.Length>96)return false;
            for(int i=0;i<a.Items.Length;i+=3){
                if(!SameKey(a.Items[i],b.Items[i])||!SameKey(a.Items[i+1],b.Items[i+1])||
                   !ReferenceEquals(a.Items[i+2].Reference,b.Items[i+2].Reference))return false;
            }
            EquivalentSnapshotTables++;
            return true;

            static bool SameKey(JValue a,JValue b) =>
                ReferenceEquals(a.Reference,b.Reference)||
                a.Reference?.ClassName==b.Reference?.ClassName&&
                a.Reference?.Boxed is { Kind:JKind.Long or JKind.Int } key&&
                b.Reference?.Boxed is {} other&&key.Kind==other.Kind&&key.Bits==other.Bits;
        }

        private void InstallSnapshotTablePaths()
        {
            const string type = "forge/util/collect/FSnapshotTable";
            const string snapType = "L" + type + "$Snap;";
            const string treeType = type + "$SortedSnap";
            const string hashType = type + "$HashSnap";
            const string tableType = "Lcom/google/common/collect/Table;";

            if (!Program.Classes.TryGetValue(type, out var table) ||
                !Program.Classes.TryGetValue(treeType, out var sortedSnap) ||
                !Program.Classes.TryGetValue(hashType, out var hashSnap) ||
                !table.Fields.TryGetValue("sorted:Z", out var sorted) ||
                !table.Fields.TryGetValue("snap:" + snapType, out var snapshot) ||
                !table.Fields.TryGetValue("INITIAL_TREE:L" + treeType + ";", out var initialTree) ||
                !table.Fields.TryGetValue("INITIAL_HASH:L" + hashType + ";", out var initialHash) ||
                !sortedSnap.Fields.TryGetValue("n:I", out var count) ||
                !hashSnap.Fields.TryGetValue("table:" + tableType, out var hashTable))
                return;

            bool CanInline() => CanReuseCallFrames;

            BindFactory("createTree", initialTree, 1);
            BindFactory("createHash", initialHash, 0);
            void BindFactory(string name, JField initialSnapshot, int sortFlag)
            {
                string descriptor = "()L" + type + ";";
                if (!table.Methods.TryGetValue(name + descriptor, out var original))
                    return;
                Bind(type, name, descriptor, (runtime, receiver, args) =>
                {
                    if (!CanInline() ||
                        !runtime.initialized.TryGetValue(type, out int state) || state != 3 ||
                        !runtime.statics.TryGetValue(initialSnapshot.StorageKey, out var initial) ||
                        initial.Reference == null)
                        return JHostResult.Schedule(new JFrame(original, receiver, args) { InitializeOnEntry = true });

                    // All tables own their wrapper. The original factory shares
                    // only its immutable initial snapshot.
                    var instance = runtime.Allocate(type);
                    TrySetDeclaredInstanceField(instance, sorted, JValue.I(sortFlag));
                    TrySetDeclaredInstanceField(instance, snapshot, initial);
                    return JHostResult.Complete(JValue.R(instance));
                });
            }

            int? Count(JValue receiver)
            {
                if (receiver.Reference?.ClassName != type || !TryGetInstanceField(receiver.Reference, snapshot, out var current))
                    return null;
                var instance = current.Reference;
                if (instance?.ClassName == treeType && TryGetInstanceField(instance, count, out var length))
                    return length.Int;
                if (instance?.ClassName == hashType && TryGetInstanceField(instance, hashTable, out var hash) &&
                    hash.Reference?.Payload is JavaTable native)
                    return native.Entries.Count;
                return null;
            }

            BindCount("size", "()I");
            BindCount("isEmpty", "()Z");
            const string versionOf = "(" + tableType + ")Ljava/lang/Object;";
            if (table.Methods.TryGetValue("versionOf" + versionOf,out var stockVersionOf))
                Bind(type,"versionOf",versionOf,(_,receiver,args)=>
                {
                    var input=args[0];
                    if (CanInline()&&initialized.TryGetValue(type,out int state)&&state==3&&
                        statics.TryGetValue(initialTree.StorageKey,out var emptyTree)&&
                        statics.TryGetValue(initialHash.StorageKey,out var emptyHash))
                    {
                        if (input.Reference?.ClassName==type&&TryGetInstanceField(input.Reference,snapshot,out var current))
                            return Done(ReferenceEquals(current.Reference,emptyTree.Reference)||
                                ReferenceEquals(current.Reference,emptyHash.Reference)?input:current);
                        if (!IsInstance(input.Reference,type)) return Done(JValue.R(null));
                    }
                    return JHostResult.Schedule(new JFrame(stockVersionOf,receiver,args){InitializeOnEntry=true});
                });
            void BindCount(string name, string descriptor)
            {
                if (table.Methods.TryGetValue(name + descriptor, out var original))
                    Bind(type, name, descriptor, (_, receiver, args) =>
                        CanInline() && Count(receiver) is int size
                        ? JHostResult.Complete(JValue.I(name == "size" ? size : size == 0 ? 1 : 0))
                        : JHostResult.Schedule(new JFrame(original, receiver, args)));
            }

            BindCardCopies();
            void BindCardCopies()
            {
                const string cardType = "forge/game/card/Card";
                const string stateType = "forge/game/card/CardState";
                const string printedType = "forge/card/CardType";
                const string copyDescriptor = "(L" + cardType + ";)V";
                const string updateDescriptor = "()V";
                if (!Program.Classes.TryGetValue(cardType, out var card) ||
                    !Program.Classes.TryGetValue(stateType, out var state) ||
                    !card.Fields.TryGetValue("currentState:L" + stateType + ";", out var currentState) ||
                    !card.Fields.TryGetValue("counterTypeKeywordStatic:Ljava/util/Map;", out var counterKeywords) ||
                    !state.Fields.TryGetValue("card:L" + cardType + ";", out var owner) ||
                    !state.Fields.TryGetValue("type:L" + printedType + ";", out var baseType) ||
                    !state.Fields.TryGetValue("changedType:Lforge/card/CardTypeView;", out var changedType) ||
                    !card.Methods.TryGetValue("copyFrom" + copyDescriptor, out var originalCopy) ||
                    !state.Methods.TryGetValue("updateTypes" + updateDescriptor, out var originalUpdate))
                    return;

                JField[]? TableFields(params string[] names)
                {
                    var fields = new JField[names.Length];
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (!card.Fields.TryGetValue(names[i] + ":" + tableType, out var field))
                            return null;
                        fields[i] = field;
                    }
                    return fields;
                }

                var typeChanges = TableFields(
                    "changedCardTypesByText", "changedCardTypesCharacterDefining", "changedCardTypes");
                var copiedChanges = TableFields(
                    "changedCardColors", "changedCardColorsCharacterDefining",
                    "changedCardKeywords", "hiddenExtrinsicKeywords", "changedCardNames", "changedCardTraits",
                    "changedCardTraitsByText", "changedCardKeywordsByText");
                if (typeChanges == null || copiedChanges == null)
                    return;

                bool AllEmpty(JObject instance, JField[] fields)
                {
                    foreach (var field in fields)
                        if (!TryGetInstanceField(instance, field, out var value) || Count(value) != 0)
                            return false;
                    return true;
                }

                bool ResetDerivedType(JValue stateValue, JObject destination)
                {
                    var instance = stateValue.Reference;
                    return instance?.ClassName == stateType &&
                        AllEmpty(destination, typeChanges) &&
                        TryGetInstanceField(instance, baseType, out var typeValue) &&
                        typeValue.Reference?.ClassName == printedType &&
                        TrySetDeclaredInstanceField(instance, changedType, typeValue);
                }

                Bind(stateType, "updateTypes", updateDescriptor, (_, receiver, args) =>
                {
                    var stateObject = receiver.Reference;
                    if (CanInline() && stateObject?.ClassName == stateType &&
                        TryGetInstanceField(stateObject, owner, out var source) &&
                        source.Reference?.ClassName == cardType && ResetDerivedType(receiver, source.Reference))
                        return JHostResult.Complete();
                    return JHostResult.Schedule(new JFrame(originalUpdate, receiver, args));
                });

                Bind(cardType, "copyFrom", copyDescriptor, (_, receiver, args) =>
                {
                    var destination = receiver.Reference;
                    var source = args[0].Reference;
                    // Empty copies and clears leave their table versions intact.
                    // The only write in this case is the usual type-cache reset.
                    if (CanInline() && destination?.ClassName == cardType && source?.ClassName == cardType &&
                        AllEmpty(source, typeChanges) && AllEmpty(source, copiedChanges) &&
                        AllEmpty(destination, copiedChanges) &&
                        TryGetInstanceField(source, counterKeywords, out var keywords) &&
                        keywords.Reference?.Payload is JavaMap { Entries.Count: 0 } &&
                        TryGetInstanceField(destination, currentState, out var targetState) &&
                        ResetDerivedType(targetState, destination))
                        return JHostResult.Complete();
                    return JHostResult.Schedule(new JFrame(originalCopy, receiver, args));
                });
            }
        }
    }
}
