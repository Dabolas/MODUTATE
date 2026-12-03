using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private const string sbaIterator = "aot/StateBasedIterator";
        private const string correctionIterable = "aot/ControllerCorrectionIterable";
        private JMethod? sbaLoop;
        private DirtySbaFields? sbaFields;
        private readonly ConditionalWeakTable<JObject,IdleSbaProof> idleSbaCards = new();
        private readonly ConditionalWeakTable<object,SbaStorageWatch> sbaStorages = new();
        public bool UseDirtyStateBasedActions { get; set; } = true;
        public long SbaIterators { get; private set; }
        public long SbaCleanCardsSkipped { get; private set; }
        public long SbaDirtyProofs { get; private set; }
        public long StaticCorrectionsSkipped { get; private set; }
        public long NonTokenSbaRowsSkipped { get; private set; }

        private sealed class IdleSbaProof : ISnapshotMemberSubscriber
        {
            internal bool Dirty;
            internal readonly WeakReference<ISnapshotMemberSubscriber> Reader;
            internal IdleSbaProof()=>Reader=new WeakReference<ISnapshotMemberSubscriber>(this);
            public void InvalidateMemberReads(bool escaped) => Dirty = true;
        }

        private sealed class SbaStorageWatch
        {
            private readonly List<WeakReference<ISnapshotMemberSubscriber>> subscribers = new();
            internal readonly Action Changed;
            internal SbaStorageWatch() => Changed = Notify;
            internal void Add(IdleSbaProof proof)
            {
                for (int i = subscribers.Count - 1; i >= 0; i--)
                    if (!subscribers[i].TryGetTarget(out var old)) subscribers.RemoveAt(i);
                    else if (ReferenceEquals(old,proof)) return;
                subscribers.Add(proof.Reader);
            }
            private void Notify()
            {
                for (int i = subscribers.Count - 1; i >= 0; i--)
                    if (subscribers[i].TryGetTarget(out var proof)) proof.InvalidateMemberReads(false);
                    else subscribers.RemoveAt(i);
            }
        }

        private sealed class DirtySbaFields
        {
            internal readonly JField? BasePower, BaseToughness, Damage, Deathtouch, Counters, AttachedTo, AttachedCards, Controller,
                TemporaryControllers, ControllerTimestamp, Zone, PhasedOut, HiddenKeywords, NewTextPT, NewCdaPT, NewPT,
                Boost, Incomplete, Owner, PairedWith, GamePiece;
            internal DirtySbaFields(JProgram program)
            {
                JField? Field(string owner,string member) => program.Classes.TryGetValue(owner,out var type) &&
                    type.Fields.TryGetValue(member,out var field) ? field : null;
                JField? Card(string member) => Field(priorityCard,member);
                const string table = ":Lcom/google/common/collect/Table;";
                BaseToughness = Field(priorityState,"baseToughness:I");
                BasePower = Field(priorityState,"basePower:I");
                Damage = Card("damage:Ljava/util/Map;");
                Deathtouch = Card("hasBeenDealtDeathtouchDamage:Z");
                Counters = Field("forge/game/GameEntity","counters:Lcom/google/common/collect/Multiset;");
                AttachedTo = Card("entityAttachedTo:Lforge/game/GameEntity;");
                AttachedCards = Field("forge/game/GameEntity","attachedCards:Lforge/game/card/CardCollection;");
                Controller = Card("controller:Lforge/game/player/Player;");
                TemporaryControllers = Card("tempControllers:Ljava/util/NavigableMap;");
                ControllerTimestamp = Card("controllerTimestamp:J");
                Zone = Card("currentZone:Lforge/game/zone/Zone;");
                PhasedOut = Card("phasedOut:Lforge/game/player/Player;");
                HiddenKeywords = Card("hiddenExtrinsicKeywords"+table);
                NewTextPT = Card("newPTText"+table);
                NewCdaPT = Card("newPTCharacterDefining"+table);
                NewPT = Card("newPT"+table);
                Boost = Card("boostPT"+table);
                Incomplete = Field("forge/card/CardType","incomplete:Z");
                Owner = Card("owner:Lforge/game/player/Player;");
                PairedWith = Card("pairedWith:Lforge/game/card/Card;");
                GamePiece = Card("gamePieceType:Lforge/card/GamePieceType;");
            }
        }

        private sealed class SbaCursor
        {
            internal readonly JValue[] Cards;
            internal readonly JObject? Controller;
            internal readonly bool OnlyTokens;
            internal int Position;
            internal int Accepted = -1;
            internal SbaCursor(JValue[] cards,JObject? controller = null,bool onlyTokens = false)
            { Cards = cards; Controller = controller; OnlyTokens = onlyTokens; }
        }

        private void InstallDirtyStateBasedActions()
        {
            if (!Program.Classes.TryGetValue(staticSourceAction,out var action) ||
                !action.Methods.TryGetValue("checkStateEffects(ZLjava/util/Set;)Z",out var method) ||
                method.Id != 2080 || method.MaxLocals != 24) return;
            sbaLoop = method;
            sbaFields = new DirtySbaFields(Program);
            NativeClass(sbaIterator,"java/lang/Object","java/util/Iterator");
            NativeClass(correctionIterable,"java/lang/Object","java/lang/Iterable");
            StandardBind(correctionIterable,"iterator","()Ljava/util/Iterator;",(r,s,_) =>
                Done(JValue.R(r.HostObject(sbaIterator,r.HostPayload<SbaCursor>(s)))));
            StandardBind(sbaIterator,"hasNext","()Z",(r,s,_) =>
                Done(JValue.I(r.FindDirtySbaCard(r.HostPayload<SbaCursor>(s)) ? 1 : 0)));
            StandardBind(sbaIterator,"next","()Ljava/lang/Object;",(r,s,_) =>
            {
                var cursor = r.HostPayload<SbaCursor>(s);
                if (!r.FindDirtySbaCard(cursor)) throw r.Fault("java/util/NoSuchElementException");
                return Done(cursor.Cards[cursor.Position++]);
            });
        }

        private bool TryMakeStateCheckIterable(JFrame caller,JValue receiver,out JValue result)
        {
            result = default;
            if (!UseDirtyStateBasedActions || !CanReuseCallFrames || observation != null ||
                caller.Method.Owner != staticSourceAction ||
                receiver.Reference is not { ClassName: staticSourceCollection } collection) return false;
            bool tokens = ReferenceEquals(caller.Method,sbaLoop) && caller.Pc == 218 &&
                InspectEnumName(caller.Locals[18]) is { } zone && zone != "Command";
            JObject? player = null;
            if (!tokens && (caller.Method.Id != 2076 || caller.Pc != 926 ||
                (player = caller.Locals[11].Reference)?.ClassName != "forge/game/player/Player")) return false;
            var proof = priorityCardFields!;
            if (ReadPriority(collection,proof.CollectionList).Reference?.Payload is not JavaList
                { Storage.ExternalVersion: null, Values: List<JValue> rows }) return false;
            result = JValue.R(HostObject(correctionIterable,new SbaCursor(rows.ToArray(),player,tokens)));
            return true;
        }

        private bool TryMakeSbaIterator(JFrame caller,JValue receiver,out JValue result)
        {
            result = default;
            if (!UseDirtyStateBasedActions || !ReferenceEquals(caller.Method,sbaLoop) || caller.Pc != 344 ||
                !CanReuseCallFrames || observation != null || receiver.Reference is not { ClassName: staticSourceCollection } list)
                return false;
            var fields = priorityCardFields ??= new PriorityCardFields(Program);
            if (ReadPriority(list,fields.CollectionList).Reference?.Payload is not JavaList
                { Storage.ExternalVersion: null, Values: List<JValue> rows }) return false;
            // This is only the main battlefield loop of the pinned generated
            // method. The Beeble count, legends, World and other global rules
            // still receive their normal unfiltered collections.
            SbaIterators++;
            result = JValue.R(HostObject(sbaIterator,new SbaCursor(rows.ToArray())));
            return true;
        }

        private bool FindDirtySbaCard(SbaCursor cursor)
        {
            if (cursor.Accepted == cursor.Position) return true;
            var fields = priorityCardFields!;
            while (cursor.Position < cursor.Cards.Length)
            {
                var value = cursor.Cards[cursor.Position];
                var card = value.Reference;
                if (cursor.OnlyTokens)
                {
                    // Command-zone Dungeon and Scheme checks use their
                    // normal iterable. Other zones here only check real tokens.
                    if (card?.ClassName != priorityCard ||
                        InspectEnumName(ReadPriority(card,sbaFields!.GamePiece)) is null or "TOKEN")
                    {
                        cursor.Accepted = cursor.Position;
                        return true;
                    }
                    NonTokenSbaRowsSkipped++;
                    cursor.Position++;
                    continue;
                }
                if (cursor.Controller is { } player)
                {
                    if (RequiresCorrection(card,player,sbaFields!))
                    {
                        cursor.Accepted = cursor.Position;
                        return true;
                    }
                    StaticCorrectionsSkipped++;
                    cursor.Position++;
                    continue;
                }
                if (card != null && idleSbaCards.TryGetValue(card,out var proof) && !proof.Dirty)
                {
                    SbaCleanCardsSkipped++;
                    cursor.Position++;
                    continue;
                }
                if (card != null)
                {
                    idleSbaCards.Remove(card);
                    if (TryWatchIdleSbaCard(value,fields,sbaFields!,out var watched))
                    {
                        idleSbaCards.Add(card,watched);
                        SbaDirtyProofs++;
                    }
                }
                // New, changed and uncertified objects still execute the
                // original rule loop in battlefield order.
                cursor.Accepted = cursor.Position;
                return true;
            }
            return false;
        }

        private bool RequiresCorrection(JObject? card,JObject player,DirtySbaFields fields)
        {
            if (card?.ClassName != priorityCard || fields.Owner == null || fields.PairedWith == null ||
                ReadPriority(card,fields.PairedWith).Reference != null ||
                ReadPriority(card,fields.TemporaryControllers).Reference?.Payload is not JavaMap { Entries.Count: 0 })
                return true;
            var controller = ReadPriority(card,fields.Controller).Reference ?? ReadPriority(card,fields.Owner).Reference;
            return !ReferenceEquals(controller,player);
        }

        private bool TryWatchIdleSbaCard(JValue value,PriorityCardFields p,DirtySbaFields f,out IdleSbaProof proof)
        {
            proof = null!;
            var source = value.Reference!;
            var state = PlainPriorityState(value,p);
            if (state == null || !ReferenceEquals(ReadPriority(state,p.StateOwner).Reference,source) ||
                !EmptyPriorityTraits(source,p.ChangedTypes,p) || !EmptyPriorityTraits(source,f.HiddenKeywords,p) ||
                !EmptyPriorityTraits(source,f.NewTextPT,p) || !EmptyPriorityTraits(source,f.NewCdaPT,p) ||
                !EmptyPriorityTraits(source,f.NewPT,p) || !EmptyPriorityTraits(source,f.Boost,p) ||
                ReadPriority(source,f.Damage).Reference?.Payload is not JavaMap { Entries.Count: 0, Inverse: null } damage ||
                ReadPriority(source,f.Deathtouch) is not { Kind: JKind.Int, Int: 0 } ||
                f.AttachedTo == null || ReadPriority(source,f.AttachedTo).Reference != null ||
                ReadPriority(source,f.TemporaryControllers).Reference?.Payload is not JavaMap { Inverse: null } controllers ||
                ReadPriority(source,f.Counters).Reference?.Payload is not JavaMap { Inverse: null } counters)
                return false;

            var attached = ReadPriority(source,f.AttachedCards).Reference;
            var keywords = ReadPriority(state,p.CachedKeywords).Reference;
            var type = ReadPriority(state,p.ChangedType).Reference ?? ReadPriority(state,p.PrintedType).Reference;
            if (ReadPriority(attached,p.CollectionList).Reference?.Payload is not JavaList { Values.Count: 0, Storage.ExternalVersion: null } attachments ||
                ReadPriority(keywords,p.KeywordMap).Reference?.Payload is not JavaMultimap keywordMap ||
                type?.ClassName != "forge/card/CardType" ||
                ReadPriority(type,p.AllCreatureTypes) is not { Kind: JKind.Int, Int: 0 } ||
                ReadPriority(type,f.Incomplete) is not { Kind: JKind.Int, Int: 0 } ||
                ReadPriority(type,p.CoreTypes).Reference?.Payload is not JavaList { Storage.ExternalVersion: null } core ||
                ReadPriority(type,p.Subtypes).Reference?.Payload is not JavaList { Storage.ExternalVersion: null } subtypes)
                return false;

            bool creature = false;
            foreach (var item in core.Values)
            {
                string? name = InspectEnumName(item);
                if (name is null or "Battle") return false;
                creature |= name == "Creature";
            }
            foreach (var item in subtypes.Values)
                if (item.Reference?.Text is null or "Aura" or "Saga" or "Contraption") return false;
            foreach (var entry in keywordMap.Entries)
                if (entry.Value.Reference?.ClassName != "forge/game/keyword/SimpleKeyword" ||
                    InspectEnumName(entry.Key) is not ("FLYING" or "INDESTRUCTIBLE" or "HASTE" or "HEXPROOF" or "LIFELINK" or
                        "DEATHTOUCH" or "FIRST_STRIKE" or "DOUBLE_STRIKE" or "VIGILANCE" or "TRAMPLE" or "REACH" or "MENACE" or "DEFENDER"))
                    return false;
            int plus = 0;
            foreach (var entry in counters.Entries)
            {
                if (InspectEnumName(entry.Key) != "P1P1" || entry.Value is not { Kind: JKind.Int, Int: >= 0 })
                    return false;
                plus = entry.Value.Int;
            }
            if (creature && (ReadPriority(state,f.BaseToughness) is not { Kind: JKind.Int } baseToughness ||
                unchecked(baseToughness.Int + plus) <= 0)) return false;
            if (ReadPriority(source,p.States).Reference?.Payload is not JavaMap { Inverse: null } states ||
                ReadPriority(source,p.Cloned).Reference?.Payload is not JavaMap { Inverse: null } clones) return false;

            var watcher = new IdleSbaProof();
            if (!Watch(source,p.Current,p.States,p.Cloned,p.Changed,p.ChangedText,p.ChangedTypes,f.HiddenKeywords,
                    f.NewTextPT,f.NewCdaPT,f.NewPT,f.Boost,f.Damage,f.Deathtouch,f.Counters,f.AttachedTo,f.AttachedCards,
                    f.Controller,f.TemporaryControllers,f.ControllerTimestamp,f.Zone,f.PhasedOut) ||
                !Watch(state,p.StateOwner,p.CachedKeywords,p.PrintedType,p.ChangedType,f.BasePower,f.BaseToughness) ||
                !Watch(type,p.AllCreatureTypes,f.Incomplete,p.CoreTypes,p.Subtypes) ||
                !Watch(keywords,p.KeywordMap) || !Watch(attached,p.CollectionList)) return false;
            foreach (var field in new[]{p.Changed,p.ChangedText,p.ChangedTypes,f.HiddenKeywords,f.NewTextPT,f.NewCdaPT,f.NewPT,f.Boost})
                if (!Watch(ReadPriority(source,field).Reference,p.Snap)) return false;

            foreach (var bucket in new[]{damage.Storage,counters.Storage,states.Storage,clones.Storage,controllers.Storage})
                bucket.SbaChanged = Register(bucket,watcher);
            foreach (var bucket in new[]{attachments.Storage,core.Storage,subtypes.Storage})
                bucket.SbaChanged = Register(bucket,watcher);
            keywordMap.SbaChanged = Register(keywordMap,watcher);
            proof = watcher;
            return true;

            bool Watch(JObject? owner,params JField?[] fields)
            {
                if (owner?.InstanceLayout == null) return false;
                var slots = new List<int>(fields.Length);
                foreach (var field in fields)
                {
                    if (field == null) return false;
                    int slot = owner.InstanceLayout.Slot(field);
                    if (slot < 0) return false;
                    slots.Add(slot);
                }
                (owner.SnapshotMemberWatch ??= new SnapshotMemberWatch()).Add(watcher.Reader,slots);
                return true;
            }
        }

        private Action Register(object storage,IdleSbaProof proof)
        {
            var watch = sbaStorages.GetValue(storage,_ => new SbaStorageWatch());
            watch.Add(proof);
            return watch.Changed;
        }
    }
}
