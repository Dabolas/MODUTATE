using Planeswalker.ForgeConsole;

TrainingHostChecks.Run();
if (args.Skip(1).Contains("--training-host-only")) return 0;
var root = args.Length == 0 ? Directory.GetCurrentDirectory() : Path.GetFullPath(args[0]);
var db = new CardDatabase();
foreach (var _ in CardDatabase.Mount(path => File.ReadAllBytes(Path.Combine(root, "data/forge", path)), db)) { }
PlayBoosterChecks.Run(db);
if (args.Skip(1).Contains("--boosters-only")) return 0;
var types = File.ReadAllBytes(Path.Combine(root, "src/Forge.ConsoleHost/Data/TypeLists.txt"));
var messages = File.ReadAllBytes(Path.Combine(root, "data/runtime/en-US.properties"));
foreach (int seed in new[] { 6142, 6157 })
{
    var schemes = HeadlessMatch.ChooseRaidSchemes(seed);
    if (schemes.Length != 45 || schemes.Distinct().Count() != 45 || !schemes.All(db.ContainsCard))
        throw new InvalidDataException($"Invalid scheme deck for seed {seed}");
}
TemporalInterventionChecks.Run(db, types, messages);
int result = RaidAttackChecks.Run(db, types, messages);
if (result == 0) result = NightmaresSchemeChecks.Run(db, types, messages);
if (result == 0) result = BotResourceChecks.Run(db, types, messages, false);
return result;
