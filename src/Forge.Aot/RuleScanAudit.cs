using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private RuleScanAudit? ruleScanAudit;
        public void BeginRuleScanAudit() => ruleScanAudit = new RuleScanAudit(this);

        public object EndRuleScanAudit()
        {
            var audit = ruleScanAudit ?? throw new InvalidOperationException("Rule scan audit is inactive.");
            ruleScanAudit = null;
            return audit.Report(this);
        }

        private sealed class RuleScanAudit
        {
            private enum Kind : byte
            {
                None, CardStatic, StateStatic, StateReplacement, BuildStatic, BuildReplacement, EmptyCollection, CardKeyword,
                StateCheck, StaticScan, ReplacementScan, AlternativeCostScan
            }
            private readonly Kind[] methods;
            private readonly JMethod?[] methodNames;
            private readonly int[][] trackedCallers;
            private readonly long[] calls = new long[(int)Kind.AlternativeCostScan + 1];
            private readonly List<Pass> active = new();
            private readonly List<Pass> finished = new();
            private readonly long initialStaticNative, initialReplacementNative, initialReplacementSummary, initialPassiveNative;
            private readonly long initialReplacementFlags;
            private readonly int initialProofMisses;
            private readonly long initialIndexHits, initialIndexBuilds, initialIndexSkipped;
            private readonly long initialSbaLoops, initialSbaSkipped, initialSbaDirty, initialCorrections;
            private readonly long initialNonTokenRows;
            private readonly long initialModeQueries, initialModeBuilds;
            private readonly long initialDependencyShortcuts, initialPreviewDependencyShortcuts;
            private readonly long initialModeIterators;
            private readonly long initialReplacementIndexHits, initialReplacementIndexBuilds, initialReplacementSkipped, initialSparseReplacementSkipped;
            private long emptyStaticReturns;

            private sealed class Pass
            {
                internal readonly JFrame Frame;
                internal readonly Kind Kind;
                internal readonly long Started = Stopwatch.GetTimestamp();
                internal int CardStatics, StateStatics, StateReplacements, BattlefieldChecks;
                internal double Milliseconds;
                internal bool Changed;
                internal Pass(JFrame frame,Kind kind) { Frame = frame; Kind = kind; }
            }

            internal RuleScanAudit(JRuntime runtime)
            {
                initialStaticNative = runtime.NativeEmptyStaticAbilities;
                initialReplacementNative = runtime.NativeEmptyLiveReplacementSources;
                initialReplacementFlags = runtime.NativeZeroReplacementFlags;
                initialReplacementSummary = runtime.SnapshotReplacementSummaryHits;
                initialPassiveNative = runtime.NativePassivePriorityCards;
                initialProofMisses = runtime.SnapshotImageMisses.Values.Sum();
                initialIndexHits = runtime.StaticSourceIndexHits;
                initialIndexBuilds = runtime.StaticSourceIndexBuilds;
                initialIndexSkipped = runtime.StaticSourceIndexSkipped;
                initialSbaLoops = runtime.SbaIterators;
                initialSbaSkipped = runtime.SbaCleanCardsSkipped;
                initialSbaDirty = runtime.SbaDirtyProofs;
                initialCorrections = runtime.StaticCorrectionsSkipped;
                initialNonTokenRows = runtime.NonTokenSbaRowsSkipped;
                initialModeQueries = runtime.StaticModeSourceQueries;
                initialModeBuilds = runtime.StaticModeSourceRebuilds;
                initialDependencyShortcuts = runtime.PassiveKeywordDependencyShortcuts;
                initialPreviewDependencyShortcuts = runtime.PassiveKeywordPreviewShortcuts;
                initialModeIterators = runtime.StaticModeIterators;
                initialReplacementIndexHits = runtime.ReplacementSourceIndexHits;
                initialReplacementIndexBuilds = runtime.ReplacementSourceIndexBuilds;
                initialReplacementSkipped = runtime.ReplacementSourceIndexSkipped;
                initialSparseReplacementSkipped = runtime.SparseReplacementSourcesSkipped;
                var rows = runtime.Program.Classes.Values.SelectMany(type => type.Methods.Values).Where(m => m.Id >= 0).ToArray();
                methods = new Kind[rows.Max(m => m.Id) + 1];
                methodNames = new JMethod?[methods.Length];
                trackedCallers = new[] { new int[methods.Length], new int[methods.Length], new int[methods.Length] };
                foreach (var method in rows)
                {
                    methodNames[method.Id] = method;
                    methods[method.Id] = (method.Owner,method.Name,method.Descriptor) switch
                    {
                        ("forge/game/card/Card","getStaticAbilities","()Lforge/util/collect/FCollectionView;") => Kind.CardStatic,
                        ("forge/game/card/CardState","getStaticAbilities","()Lforge/util/collect/FCollectionView;") => Kind.StateStatic,
                        ("forge/game/card/CardState","getReplacementEffects","(Z)Lforge/util/collect/FCollectionView;") => Kind.StateReplacement,
                        ("forge/game/card/CardState","buildStaticAbilities",_) => Kind.BuildStatic,
                        ("forge/game/card/CardState","buildReplacementEffects",_) => Kind.BuildReplacement,
                        ("forge/util/collect/FCollection","getEmpty",_) => Kind.EmptyCollection,
                        ("forge/game/card/Card","hasKeyword","(Lforge/game/keyword/Keyword;)Z") => Kind.CardKeyword,
                        ("forge/game/GameAction","checkStateEffects","(ZLjava/util/Set;)Z") => Kind.StateCheck,
                        ("forge/game/GameAction","checkStaticAbilities","(ZLjava/util/Set;Lforge/game/card/CardCollectionView;Ljava/util/Set;)V") => Kind.StaticScan,
                        ("forge/game/replacement/ReplacementHandler","getReplacementList",_) => Kind.ReplacementScan,
                        ("forge/game/staticability/StaticAbilityAlternativeCost","alternativeCosts",_) => Kind.AlternativeCostScan,
                        _ => Kind.None
                    };
                }
            }

            private Kind Type(JMethod? method) => method != null && (uint)method.Id < (uint)methods.Length
                ? methods[method.Id] : Kind.None;

            internal void Enter(JFrame frame)
            {
                Kind kind = Type(frame.Method);
                if (kind >= Kind.StateCheck) active.Add(new Pass(frame,kind));
            }

            internal void Exit(JFrame frame,JValue result)
            {
                int index = active.Count - 1;
                if (index < 0 || !ReferenceEquals(active[index].Frame,frame)) return;
                var pass = active[index];
                pass.Milliseconds = (Stopwatch.GetTimestamp() - pass.Started) * 1000d / Stopwatch.Frequency;
                pass.Changed = pass.Kind == Kind.StateCheck && result.Int != 0;
                finished.Add(pass);
                active.RemoveAt(index);
            }

            internal void Call(JMethod? method,JFrame caller,JRuntime runtime)
            {
                Kind kind = Type(method);
                if (kind == Kind.None || kind >= Kind.StateCheck) return;
                if (kind is Kind.BuildStatic or Kind.BuildReplacement or Kind.EmptyCollection)
                {
                    Kind parent = Type(caller.Method);
                    if (kind == Kind.EmptyCollection && parent == Kind.StateStatic) emptyStaticReturns++;
                    if (kind == Kind.BuildStatic && parent == Kind.StateStatic ||
                        kind == Kind.BuildReplacement && parent == Kind.StateReplacement)
                        calls[(int)kind]++;
                    return;
                }
                if (kind == Kind.CardKeyword)
                {
                    if (active.Count > 0 && Type(caller.Method) == Kind.StateCheck &&
                        runtime.InspectEnumName(caller.Peek()) == "SPACE_SCULPTOR")
                        active[active.Count-1].BattlefieldChecks++;
                    return;
                }
                calls[(int)kind]++;
                if ((uint)caller.Method.Id < (uint)methodNames.Length)
                    trackedCallers[(int)kind-1][caller.Method.Id]++;
                for (int i = 0; i < active.Count; i++)
                {
                    var pass = active[i];
                    if (kind == Kind.CardStatic) pass.CardStatics++;
                    else if (kind == Kind.StateStatic) pass.StateStatics++;
                    else pass.StateReplacements++;
                }
            }

            internal object Report(JRuntime runtime)
            {
                long statics = calls[(int)Kind.StateStatic];
                long replacements = calls[(int)Kind.StateReplacement];
                long staticBuilds = calls[(int)Kind.BuildStatic];
                long replacementBuilds = calls[(int)Kind.BuildReplacement];
                return new
                {
                    CardGetStaticAbilities = calls[(int)Kind.CardStatic],
                    CardStateGetStaticAbilities = statics,
                    CardStateGetReplacementEffects = replacements,
                    StaticBuilt = staticBuilds,
                    StaticEmptyShortcut = emptyStaticReturns,
                    StaticCacheHits = statics - staticBuilds - emptyStaticReturns,
                    ReplacementBuilt = replacementBuilds,
                    ReplacementCacheHits = replacements - replacementBuilds,
                    NativeStaticEmpty = runtime.NativeEmptyStaticAbilities - initialStaticNative,
                    NativePassive = runtime.NativePassivePriorityCards - initialPassiveNative,
                    NativeReplacementEmpty = runtime.NativeEmptyLiveReplacementSources - initialReplacementNative,
                    NativeZeroReplacementFlags = runtime.NativeZeroReplacementFlags - initialReplacementFlags,
                    FrozenReplacementEmpty = runtime.SnapshotReplacementSummaryHits - initialReplacementSummary,
                    StaticSourceIndexHits = runtime.StaticSourceIndexHits - initialIndexHits,
                    StaticSourceIndexBuilds = runtime.StaticSourceIndexBuilds - initialIndexBuilds,
                    StaticSourceIndexSkipped = runtime.StaticSourceIndexSkipped - initialIndexSkipped,
                    SbaIterators = runtime.SbaIterators - initialSbaLoops,
                    SbaCleanCardsSkipped = runtime.SbaCleanCardsSkipped - initialSbaSkipped,
                    SbaDirtyProofs = runtime.SbaDirtyProofs - initialSbaDirty,
                    StaticCorrectionsSkipped = runtime.StaticCorrectionsSkipped - initialCorrections,
                    NonTokenSbaRowsSkipped = runtime.NonTokenSbaRowsSkipped - initialNonTokenRows,
                    StaticModeSourceQueries = runtime.StaticModeSourceQueries - initialModeQueries,
                    StaticModeSourceRebuilds = runtime.StaticModeSourceRebuilds - initialModeBuilds,
                    PassiveKeywordDependencyShortcuts = runtime.PassiveKeywordDependencyShortcuts - initialDependencyShortcuts,
                    PassiveKeywordPreviewShortcuts = runtime.PassiveKeywordPreviewShortcuts - initialPreviewDependencyShortcuts,
                    StaticModeIterators = runtime.StaticModeIterators - initialModeIterators,
                    ReplacementSourceIndexHits = runtime.ReplacementSourceIndexHits - initialReplacementIndexHits,
                    ReplacementSourceIndexBuilds = runtime.ReplacementSourceIndexBuilds - initialReplacementIndexBuilds,
                    ReplacementSourceIndexSkipped = runtime.ReplacementSourceIndexSkipped - initialReplacementSkipped,
                    SparseReplacementSourcesSkipped = runtime.SparseReplacementSourcesSkipped - initialSparseReplacementSkipped,
                    SnapshotProofMisses = runtime.SnapshotImageMisses.Values.Sum() - initialProofMisses,
                    StillActive = active.Count,
                    TopCallers = trackedCallers.Select((group,index) => new
                    {
                        Query = ((Kind)(index+1)).ToString(),
                        Sources = group.Select((count,id)=>(count,id)).Where(row=>row.count>0)
                            .OrderByDescending(row=>row.count).Take(10)
                            .Select(row=>new { Caller=methodNames[row.id]!.Key, Calls=row.count }).ToArray()
                    }).ToArray(),
                    Passes = finished.GroupBy(pass => pass.Kind).ToDictionary(group => group.Key.ToString(),group => group.Select(pass => new
                    {
                        pass.CardStatics, pass.StateStatics, pass.StateReplacements, pass.BattlefieldChecks, pass.Changed,
                        Ms = Math.Round(pass.Milliseconds,3)
                    }).ToArray())
                };
            }
        }
    }
}
