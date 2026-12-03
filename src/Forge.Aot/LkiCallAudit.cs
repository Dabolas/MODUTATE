using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private const string auditCard = "forge/game/card/Card";
        private const string auditCopy = "forge/game/card/CardCopyService";
        private LkiCallAudit? lkiAudit;

        public void BeginLkiCallAudit(bool countCopies=true) => lkiAudit = new LkiCallAudit(Program,countCopies);

        public void SetLkiAuditPlayers(JValue[] players,JValue[] hands) =>
            (lkiAudit ?? throw new InvalidOperationException("LKI audit is inactive.")).SetParticipants(players,hands);

        public object EndLkiCallAudit()
        {
            var audit = lkiAudit ?? throw new InvalidOperationException("LKI audit is inactive.");
            lkiAudit = null;
            return audit.Report();
        }

        private sealed class LkiCallAudit
        {
            private readonly JField source, cardId, currentZone, zoneType;
            private readonly Dictionary<int,int> copyIds = new();
            private readonly Dictionary<int,int> historicalIds = new();
            private readonly Dictionary<string,int> copyKinds = new(StringComparer.Ordinal);
            private readonly Dictionary<string,int> moveKinds = new(StringComparer.Ordinal);
            private readonly Dictionary<string,int> materializedCopies = new(StringComparer.Ordinal);
            private readonly HashSet<JFrame> priorityFrames = new();
            private long priorityTicks;
            private readonly List<object> orderedMoves = new();
            private readonly List<object> orderedResolutions = new();
            private readonly HashSet<int> movedIds = new();
            private readonly bool countCopies;
            private int entryCount, captured, unchanged, initialPlacements;
            private readonly JField life, cards, collectionValues, stack, abilityId;
            private JValue[]? seats, handZones;

            internal LkiCallAudit(JProgram program,bool countCopies)
            {
                this.countCopies = countCopies;
                source = program.Classes[auditCopy].Fields["copyFrom:L" + auditCard + ";"];
                cardId = program.Classes["forge/game/GameEntity"].Fields["id:I"];
                currentZone = program.Classes[auditCard].Fields["currentZone:Lforge/game/zone/Zone;"];
                zoneType = program.Classes["forge/game/zone/Zone"].Fields["zoneType:Lforge/game/zone/ZoneType;"];
                life = program.Classes["forge/game/player/Player"].Fields["life:I"];
                cards = program.Classes["forge/game/zone/Zone"].Fields["cardList:Lforge/game/card/CardCollection;"];
                collectionValues = program.Classes["forge/util/collect/FCollection"].Fields["list:Ljava/util/ArrayList;"];
                stack = program.Classes["forge/game/zone/MagicStack"].Fields["stack:Ljava/util/Deque;"];
                abilityId = program.Classes["forge/game/spellability/SpellAbility"].Fields["id:I"];
            }

            private static void Add<T>(Dictionary<T,int> counts,T key) where T : notnull
            { counts.TryGetValue(key,out int prior); counts[key] = prior + 1; }

            private static JValue Read(JObject? obj,JField field)
            {
                if (obj?.SnapshotProjection is { } projection && projection.ReadSummary(field,out var summary)) return summary;
                if (obj?.InstanceLayout is { } layout && layout.Slot(field) is int index && index >= 0)
                    return obj.IndexedField(index);
                return default; // Audit only known layout fields, without hydrating copies.
            }

            internal void SetParticipants(JValue[] players,JValue[] hands)
            {
                if (players.Length != 2 || hands.Length != 2) throw new InvalidOperationException("The trace needs two fixed seats.");
                seats = (JValue[])players.Clone();
                handZones = (JValue[])hands.Clone();
            }

            private static int IntField(JObject? owner,JField field)
            {
                var value = Read(owner,field);
                if (value.Kind != JKind.Int) throw new InvalidOperationException("Missing trace field " + field.StorageKey);
                return value.Int;
            }

            private int[] HandIds(JValue zone)
            {
                if (Read(Read(zone.Reference,cards).Reference,collectionValues).Reference?.Payload is not JavaList list)
                    throw new InvalidOperationException("Could not read the original hand collection.");
                return list.Values.Select(value => IntField(value.Reference,cardId)).ToArray();
            }

            private void Resolution(JFrame frame)
            {
                if (seats == null || handZones == null) return;
                if (Read(frame.Locals[0].Reference,stack).Reference?.Payload is not JavaList remaining)
                    throw new InvalidOperationException("Could not read the original stack collection.");
                orderedResolutions.Add(new { Sequence = orderedResolutions.Count + 1,
                    SourceCard = IntField(frame.Locals[2].Reference,cardId),
                    Ability = IntField(frame.Locals[1].Reference,abilityId),
                    Fizzled = frame.Locals[3].Int != 0, Remaining = remaining.Values.Count,
                    Life = seats.Select(value => IntField(value.Reference,life)).ToArray(),
                    Hand = handZones.Select(HandIds).ToArray() });
            }

            internal void Entry(List<JFrame> frames,JFrame frame)
            {
                if (!countCopies || frame.Pc != 0 || frame.Method.Owner != auditCopy || frame.Method.Name != "getLKICopy" ||
                    frame.Method.Descriptor != "(Ljava/util/Map;)L" + auditCard + ";")
                    return;
                entryCount++;
                var card = Read(frame.Locals[0].Reference,source).Reference;
                if (Read(card,cardId) is not { Kind: JKind.Int } id) return;

                string path = "Other";
                for (int i = frames.Count - 2; i >= 0; i--)
                {
                    var caller = frames[i].Method;
                    if (caller.Owner == "forge/game/Game" && caller.Name == "copyLastState")
                    { path = "Prior-state collection"; break; }
                    if (caller.Owner == "forge/game/replacement/ReplacementHandler" && caller.Name == "getReplacementList")
                    { path = "Replacement evaluation"; break; }
                    if (caller.Owner == "forge/game/GameAction" && caller.Name == "changeZone")
                    { path = "Zone transition path"; break; }
                }
                captured++;
                Add(copyIds,id.Int);
                if (path == "Prior-state collection") Add(historicalIds,id.Int);
                Add(copyKinds,path);
            }

            internal long BeginPriorityStep(JFrame frame)
            {
                priorityFrames.Add(frame);
                return Stopwatch.GetTimestamp();
            }

            internal void EndPriorityStep(long started) => priorityTicks += Stopwatch.GetTimestamp() - started;

            internal void CompletedCopyConstructor(List<JFrame> frames,JFrame frame)
            {
                if (frames.Count < 2 || frame.Method.Name != "<init>" ||
                    frame.Method.Owner is not (auditCard or "forge/game/card/DetachedCardEffect")) return;
                var caller = frames[frames.Count - 2].Method;
                if (caller.Owner != auditCopy || caller.Name != "getLKICopy" ||
                    caller.Descriptor != "(Ljava/util/Map;)L" + auditCard + ";") return;
                string at = "Other";
                for (int i = frames.Count - 3; i >= 0; i--)
                {
                    var scope = frames[i].Method;
                    if (scope.Owner == "forge/game/Game" && scope.Name == "copyLastState") { at = "Prior state"; break; }
                    if (scope.Owner == "forge/game/replacement/ReplacementHandler" && scope.Name == "getReplacementList")
                    { at = "Replacement"; break; }
                    if (scope.Owner == "forge/game/GameAction" && scope.Name == "changeZone") { at = "Zone change"; break; }
                }
                Add(materializedCopies,at);
            }

            internal void Return(JFrame frame,JValue result,JRuntime runtime)
            {
                // Generated M11062 holds the selected ability, host and fizzle flag in locals 1–3.
                if (frame.Method is { Owner: "forge/game/zone/MagicStack", Name: "resolveStack", Id: 11062 })
                { Resolution(frame); return; }
                if (frame.Method.Owner != "forge/game/GameAction" || frame.Method.Name != "changeZone" ||
                    frame.Method.Parameters.Length != 6 || result.Reference == null)
                    return;
                var origin = frame.Locals[1].Reference;
                var final = Read(result.Reference,currentZone).Reference;
                if (ReferenceEquals(origin,final) || final == null) { unchanged++; return; }
                if (origin == null) { initialPlacements++; return; }
                var previous = runtime.InspectEnumName(Read(origin,zoneType));
                var destination = runtime.InspectEnumName(Read(final,zoneType));
                if (previous == null || destination == null || previous == destination) { unchanged++; return; }
                Add(moveKinds,previous + "->" + destination);
                var moved = Read(result.Reference,cardId);
                if (moved.Kind == JKind.Int) movedIds.Add(moved.Int);
                orderedMoves.Add(new { Sequence = orderedMoves.Count + 1,
                    CardId = moved.Kind == JKind.Int ? (int?)moved.Int : null,
                    From = previous, To = destination });
            }

            internal object Report() => new
            {
                GeneratedCopyEntries = entryCount, ClassifiedCopyEntries = captured,
                DeepCopies = materializedCopies.Values.Sum(), DeepCopiesByContext = materializedCopies,
                PriorityCalls = priorityFrames.Count, PriorityMs = priorityTicks * 1000d / Stopwatch.Frequency,
                UniqueCopiedIds = copyIds.Count, Contexts = copyKinds,
                RuleZoneTransitions = moveKinds.Values.Sum(), RuleZoneTransitionsByZone = moveKinds,
                OrderedMoves = orderedMoves,
                OrderedResolutions = orderedResolutions,
                DistinctMovedIds = movedIds.Count, NonZoneTypeChanges = unchanged, FirstPlacements = initialPlacements,
                CopyEntriesWithMovedId = copyIds.Where(x => movedIds.Contains(x.Key)).Sum(x => x.Value),
                PriorStateEntriesWithMovedId = historicalIds.Where(x => movedIds.Contains(x.Key)).Sum(x => x.Value)
            };
        }
    }
}
