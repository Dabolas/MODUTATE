using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Planeswalker.ForgeAot
{
    internal interface ISnapshotCardProjection
    {
        bool ExcludesLookback { get; }
        bool ExcludesReplacements { get; }
        bool ReadSummary(JField field, out JValue value);
        void SetInitialZone(JValue zone);
        void Materialize();
    }

    public sealed partial class JRuntime
    {
        private sealed class SnapshotImage
        {
            internal bool ExcludesLookback;
            internal bool ExcludesReplacements;
            internal bool IsPrivateAtCapture(JObject? value) =>
                value != null && (uint)(value.Identity - from) < (uint)count;
            private sealed class Node
            {
                internal int Offset;
                internal string Name = "";
                internal string? Component;
                internal JInstanceLayout? Layout;
                internal JValue[] Values = Array.Empty<JValue>();
                internal string[]? DynamicFields;
                internal (int At, int Target)[] References = Array.Empty<(int,int)>();
                internal bool Host;
                internal JValue? Boxed;
                internal string? Text;
                internal Func<JObject?[], object?>? Payload;

                internal JObject Allocate(int start) => Component == null
                    ? new JObject(Name, start + Offset)
                    { InstanceLayout = Layout, HostStorage = Host, Boxed = Boxed, Text = Text }
                    : new JArray(Component, Values.Length, start + Offset);

                internal void Attach(JObject target, JObject?[] objects,bool shareFields)
                {
                    if (shareFields && Layout != null && References.Length == 0)
                    {
                        target.AttachIndexedFields(Values,true);
                        target.Payload = Payload?.Invoke(objects);
                        return;
                    }
                    JValue[] values = target is JArray array ? array.Items :
                        Values.Length == 0 ? Array.Empty<JValue>() : (JValue[])Values.Clone();
                    if (target is JArray) Array.Copy(Values, values, values.Length);
                    foreach (var (at, destination) in References) values[at] = JValue.R(objects[destination]);
                    if (Layout != null) target.AttachIndexedFields(values);
                    else if (DynamicFields != null)
                        for (int i = 0; i < DynamicFields.Length; i++) target.Fields.Add(DynamicFields[i], values[i]);
                    target.Payload = Payload?.Invoke(objects);
                }
            }

            private readonly List<Node> nodes = new List<Node>();
            private readonly int from;
            private readonly int count;
            private readonly ImageValue card;
            private readonly ImageValue key;
            private readonly int keyIndex;
            private readonly JValue borrowedKey;
            private Dictionary<JObject,int> indexes = new Dictionary<JObject,int>();
            private HashSet<object> ownedPayloads = new HashSet<object>();
            private bool valid = true;
            internal string? Rejection { get; private set; }

            private void Reject(string reason)
            {
                valid = false;
                Rejection ??= reason;
            }

            internal SnapshotImage(int first, int size, JValue copied, JValue cacheKey)
            {
                from = first;
                count = size;
                card = Capture(copied);
                key = Capture(cacheKey);
                keyIndex = cacheKey.Reference != null && indexes.TryGetValue(cacheKey.Reference,out var index) ? index : -1;
                borrowedKey = keyIndex < 0 ? cacheKey : default;
                // Node data and its remapping functions own all captured values.
                indexes=null!;
                ownedPayloads=null!;
            }

            internal bool Valid => valid;

            internal (JValue Card, JValue Key) Instantiate(JRuntime runtime)
            {
                int start = checked(runtime.identity + 1);
                runtime.identity = checked(runtime.identity + count);
                var objects = new JObject?[nodes.Count];
                for (int i = 0; i < objects.Length; i++) objects[i] = nodes[i].Allocate(start);
                for (int i = 0; i < objects.Length; i++) nodes[i].Attach(objects[i]!, objects,runtime.UseFrozenCloneFields);
                return (card.Resolve(objects), key.Resolve(objects));
            }

            internal (JValue Card, JValue Key) Defer(JRuntime runtime)
            {
                // Projection is valid for the ordinary Card with its private
                // detached view. Both identities are assigned at capture time.
                int start = checked(runtime.identity + 1);
                runtime.identity = checked(runtime.identity + count);
                Node cardNode = nodes[0];
                var keyObject = keyIndex >= 0 ? nodes[keyIndex].Allocate(start) : null;
                var shell = new ProjectedCard(runtime,this,keyObject,start,cardNode.Name,cardNode.Offset);
                return (JValue.R(shell),keyObject == null ? borrowedKey : JValue.R(keyObject));
            }

            internal bool CanDefer(JRuntime runtime)
            {
                if (!Valid || nodes.Count == 0 || nodes[0].Name != "forge/game/card/Card" ||
                    runtime.snapshotZoneField is not { } zone ||
                    runtime.snapshotViewField is not { } view ||
                    nodes[0].Layout is not { } layout || layout.Slot(zone) < 0 || layout.Slot(view) < 0 ||
                    nodes[0].Values[layout.Slot(zone)].Reference != null)
                    return false;
                foreach(var item in nodes[0].References)
                    if(item.At == layout.Slot(view))
                    {
                        Node viewNode = nodes[item.Target];
                        return viewNode.Name == "forge/game/card/DummyCardView" &&
                            viewNode.Layout is { } viewLayout &&
                            runtime.snapshotTrackerField is { } tracker && viewLayout.Slot(tracker) >= 0 &&
                            runtime.snapshotViewConsumers is { } consumers && viewLayout.Slot(consumers) >= 0 &&
                            viewNode.Values[viewLayout.Slot(tracker)].Reference == null &&
                            viewNode.Values[viewLayout.Slot(consumers)].Reference == null &&
                            Array.FindIndex(viewNode.References, e => e.At == viewLayout.Slot(tracker) ||
                                e.At == viewLayout.Slot(consumers)) < 0;
                    }
                return false;
            }

            private sealed class ProjectedCard : JObject, ISnapshotCardProjection
            {
                private JRuntime? runtime;
                private SnapshotImage? image;
                private JObject? key;
                private readonly int start;
                private bool setZone;
                private JValue zone;

                internal ProjectedCard(JRuntime runtime, SnapshotImage image, JObject? key, int start,
                    string cardName, int cardOffset) : base(cardName,start + cardOffset)
                {
                    this.runtime = runtime;
                    this.image = image;
                    this.key = key;
                    this.start = start;
                    SnapshotProjection = this;
                }

                public void SetInitialZone(JValue location)
                { setZone = true; zone = location; }
                public bool ExcludesLookback => image!.ExcludesLookback;
                public bool ExcludesReplacements => image!.ExcludesReplacements;

                public bool ReadSummary(JField field, out JValue value)
                {
                    value = default;
                    if (field.StorageKey is not ("forge/game/GameEntity.id:I" or
                        "forge/game/card/Card.savedLastKnownZone:Lforge/game/zone/Zone;" or
                        "forge/game/card/Card.currentZone:Lforge/game/zone/Zone;" or
                        "forge/game/card/Card.game:Lforge/game/Game;" or
                        "forge/game/card/Card.gameTimestamp:J" or "forge/game/card/Card.layerTimestamp:J"))
                        return false;
                    Node card = image!.nodes[0];
                    int i = card.Layout!.Slot(field);
                    if (i < 0 || card.Values[i].Kind == JKind.Empty)
                        return false;
                    value = setZone && ReferenceEquals(field,runtime!.snapshotZoneField) ? zone : card.Values[i];
                    return true;
                }

                public void Materialize()
                {
                    var runtime = this.runtime!;
                    var image = this.image!;
                    int count=runtime.frames.Count;
                    if(count>0)
                    {
                        string site=runtime.frames[count-1].Method.Key;
                        if(count>1) site+=" ← "+runtime.frames[count-2].Method.Key;
                        SnapshotCount(runtime.SnapshotHydrationSites,site);
                    }
                    SnapshotProjection = null;
                    var objects = new JObject?[image.nodes.Count];
                    objects[0] = this;
                    InstanceLayout = image.nodes[0].Layout;
                    if (image.keyIndex >= 0) objects[image.keyIndex] = key;
                    for (int i = 1; i < objects.Length; i++)
                        if (objects[i] == null) objects[i] = image.nodes[i].Allocate(start);
                    for (int i = 0; i < objects.Length; i++) image.nodes[i].Attach(objects[i]!,objects,runtime.UseFrozenCloneFields);
                    if (setZone)
                        runtime.InvokeSynchronous("forge/game/card/Card","setZone",
                            "(Lforge/game/zone/Zone;)V",JValue.R(this),new[]{zone});
                    runtime.SnapshotMaterializations++;
                    this.runtime = null;
                    this.image = null;
                    key = null;
                    zone = default;
                }
            }

            private readonly struct ImageValue
            {
                private readonly JValue borrowed;
                private readonly int index;
                internal ImageValue(JValue value,int index)
                {
                    this.index=index;
                    borrowed=index<0?value:default;
                }
                internal JValue Resolve(JObject?[] objects)=>index<0?borrowed:JValue.R(objects[index]);
            }

            private ImageValue Capture(JValue value)
            {
                return new ImageValue(value,Visit(value.Reference));
            }

            private int Visit(JObject? value)
            {
                // Any canonical interning/class initialization during learning
                // disqualifies the image. Fresh String objects are copied too:
                // text equality never permits changing Java reference equality.
                if (!valid || value == null || value.Identity < from)
                    return -1;
                if (indexes.TryGetValue(value, out int index)) return index;
                if (value.Lambda != null || value.Factory != null ||
                    value.Boxed?.Kind == JKind.Reference || value.RepresentedClass != null ||
                    value.Payload is JavaEnumInfo || (uint)(value.Identity - from) >= (uint)count)
                {
                    Reject("private object " + value.ClassName);
                    return -1;
                }
                index = nodes.Count;
                indexes.Add(value, index);
                var node = new Node
                {
                    Offset = value.Identity - from,
                    Name = value.ClassName,
                    Layout = value.InstanceLayout,
                    Host = value.HostStorage,
                    Boxed = value.Boxed,
                    Text = value.Text
                };
                nodes.Add(node);
                bool sharedFields=false;
                if (value is JArray array)
                {
                    node.Component = array.Component;
                    node.Values = (JValue[])array.Items.Clone();
                }
                else if (value.InstanceLayout != null)
                {
                    node.Values = value.FreezeIndexedFields();
                    sharedFields = true;
                    if (value.ExistingFields is { Count: > 0 }) Reject("mixed field storage " + value.ClassName);
                }
                else if (value.ExistingFields is {Count: > 0} fields)
                {
                    node.DynamicFields = new string[fields.Count];
                    node.Values = new JValue[fields.Count];
                    int i = 0;
                    foreach (var entry in fields)
                    {
                        node.DynamicFields[i] = entry.Key;
                        node.Values[i++] = entry.Value;
                    }
                }
                List<(int,int)>? references = null;
                for (int i = 0; i < node.Values.Length; i++)
                {
                    int to = Visit(node.Values[i].Reference);
                    if (to >= 0)
                    {
                        if(sharedFields){node.Values=(JValue[])node.Values.Clone();sharedFields=false;}
                        (references??=new List<(int,int)>()).Add((i,to));
                        node.Values[i] = default;
                    }
                }
                if(references!=null)node.References = references.ToArray();
                node.Payload = FreezePayload(value.Payload);
                return index;
            }

            private Func<JObject?[],object?>? FreezePayload(object? payload)
            {
                if (payload == null) return null;
                if (payload is JavaOptional optional)
                {
                    // Keep borrowed references, as the stock copy does. A capture-owned
                    // reference must point into the materialized image instead.
                    if (optional.Value.Reference == null || optional.Value.Reference.Identity < from) return _ => optional;
                    var contained = Capture(optional.Value);
                    return objects => new JavaOptional(contained.Resolve(objects));
                }
                if (!ownedPayloads.Add(payload))
                {
                    Reject("aliased payload " + payload.GetType().Name);
                    return null;
                }
                if (payload is JavaList list && list.Values is List<JValue> items &&
                    list.Storage.ExternalVersion == null && ownedPayloads.Add(list.Storage))
                {
                    if(items.Count==0&&list.Storage.Version==0&&list.Comparator.Kind==JKind.Empty&&
                       !list.Unique&&!list.FixedSize&&!list.Sorted&&list.EnumClass==null){
                        return list.Immutable?static _=>new JavaList{Immutable=true}:static _=>new JavaList();
                    }
                    var source = items.ConvertAll(Capture);
                    var comparator = Capture(list.Comparator);
                    int version = list.Storage.Version;
                    bool immutable = list.Immutable, fixedSize = list.FixedSize, unique = list.Unique, sorted = list.Sorted;
                    string? enumClass = list.EnumClass;
                    return objects =>
                    {
                        var values = new List<JValue>(source.Count);
                        foreach (var resolve in source) values.Add(resolve.Resolve(objects));
                        return new JavaList(new ListStorage(values){Version=version})
                        {
                            Immutable = immutable, FixedSize = fixedSize, Unique = unique, Sorted = sorted,
                            Comparator = comparator.Resolve(objects), EnumClass = enumClass
                        };
                    };
                }
                if (payload is JavaList abstractList && abstractList.Values is OriginalAbstractList view &&
                    abstractList.Storage.ExternalVersion == null && ownedPayloads.Add(abstractList.Storage))
                {
                    var owner = Capture(view.Owner);
                    var comparator = Capture(abstractList.Comparator);
                    var runtime = view.Runtime;
                    int version = abstractList.Storage.Version;
                    bool immutable = abstractList.Immutable, fixedSize = abstractList.FixedSize, unique = abstractList.Unique,
                        sorted = abstractList.Sorted;
                    string? enumClass = abstractList.EnumClass;
                    // The wrapper has no element storage. Rebind it to the archived
                    // owner so inherited list methods visit the matching frozen graph.
                    return objects => new JavaList(new ListStorage(new OriginalAbstractList(runtime,owner.Resolve(objects))){Version=version})
                    {
                        Immutable = immutable, FixedSize = fixedSize, Unique = unique, Sorted = sorted,
                        Comparator = comparator.Resolve(objects), EnumClass = enumClass
                    };
                }
                if (payload is JavaMap map && map.Inverse == null && ownedPayloads.Add(map.Storage))
                {
                    if(map.Entries.Count==0&&map.Storage.Version==0&&map.Handle==null&&!map.Sorted&&!map.CaseInsensitive&&
                       !map.Concurrent&&!map.Identity&&map.EnumClass==null){
                        return map.Immutable?static _=>new JavaMap{Immutable=true}:static _=>new JavaMap();
                    }
                    var source = map.Entries.ConvertAll(e => (Capture(e.Key),Capture(e.Value)));
                    var handle = Capture(JValue.R(map.Handle));
                    int version = map.Storage.Version;
                    bool immutable = map.Immutable, sorted = map.Sorted, insensitive = map.CaseInsensitive,
                        concurrent = map.Concurrent, identityKeys = map.Identity;
                    string? enumClass = map.EnumClass;
                    return objects =>
                    {
                        var clone = new JavaMap
                        {
                            Immutable = immutable, Sorted = sorted, CaseInsensitive = insensitive, Concurrent = concurrent,
                            Identity = identityKeys, EnumClass = enumClass, Handle = handle.Resolve(objects).Reference
                        };
                        clone.Storage.Version = version;
                        foreach (var (getKey,getValue) in source)
                            clone.Entries.Add(new KeyValuePair<JValue,JValue>(getKey.Resolve(objects),getValue.Resolve(objects)));
                        return clone;
                    };
                }
                if (payload is JavaTable table)
                {
                    if(table.Entries.Count==0)
                        return table.Sorted?static _=>new JavaTable{Sorted=true}:static _=>new JavaTable();
                    var source = table.Entries.ConvertAll(e => (Capture(e.Row),Capture(e.Column),Capture(e.Value)));
                    bool sorted = table.Sorted;
                    return objects =>
                    {
                        var clone = new JavaTable { Sorted = sorted };
                        foreach (var (row,column,value) in source)
                            clone.Entries.Add((row.Resolve(objects),column.Resolve(objects),value.Resolve(objects)));
                        return clone;
                    };
                }
                if (payload is JavaMultimap multi)
                {
                    var source = multi.Entries.ConvertAll(e => (Capture(e.Key),Capture(e.Value)));
                    var version = multi.Version;
                    bool unique = multi.Unique;
                    string? enumClass = multi.EnumClass;
                    return objects =>
                    {
                        var clone = new JavaMultimap { Unique = unique, Version = version, EnumClass = enumClass };
                        foreach (var (getKey,getValue) in source) clone.Entries.Add((getKey.Resolve(objects),getValue.Resolve(objects)));
                        return clone;
                    };
                }
                if (payload is JavaPair pair)
                {
                    var left = Capture(pair.Left);
                    var right = Capture(pair.Right);
                    return objects => new JavaPair(left.Resolve(objects),right.Resolve(objects));
                }
                if (payload is TripleValue tuple)
                {
                    var left = Capture(tuple.Values[0]);
                    var middle = Capture(tuple.Values[1]);
                    var right = Capture(tuple.Values[2]);
                    return objects => new TripleValue(new[]{left.Resolve(objects),middle.Resolve(objects),right.Resolve(objects)});
                }
                Reject(payload is JavaList unsupported ?
                    "unsupported list storage " + unsupported.Values.GetType().Name :
                    "unsupported payload " + payload.GetType().Name);
                return null;
            }
        }
    }
}
