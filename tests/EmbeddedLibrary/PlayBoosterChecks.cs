using Newtonsoft.Json.Linq;
using Planeswalker.ForgeConsole;
using Planeswalker.TableHost;

internal static class PlayBoosterChecks
{
    static void Check(bool pass, string what)
    {
        if (!pass) throw new InvalidDataException("Booster check failed: " + what);
    }

    // Compute expected gold-count probabilities directly from the recipe,
    // independently of the sampler, including variants with a special guest.
    static double[] Expected(JToken set)
    {
        var variants = set["variants"]!.ToArray();
        double total = variants.Sum(v => (long)v["weight"]!);
        var expected = new double[5];
        foreach (var v in variants)
        {
            double[] p = [1, 0, 0, 0, 0];
            foreach (var slot in v["sheets"]!)
            {
                double gold = 0, all = 0;
                foreach (var pair in set["sheets"]![(string)slot!]!["cards"]!)
                {
                    all += (long)pair[1]!;
                    if (set["cards"]![(int)pair[0]!]!["rarity"]!.ToString() is "R" or "M")
                        gold += (long)pair[1]!;
                }
                double rate = gold / all;
                for (int i = 4; i >= 0; i--)
                    p[i] = p[i] * (1 - rate) + (i == 0 ? 0 : p[i - 1] * rate);
            }
            for (int i = 0; i <= 4; i++) expected[i] += p[i] * (long)v["weight"]! / total;
        }
        return expected;
    }

    static void CheckSet(CardDatabase db, string code, JToken set, Random rng)
    {
        var cards = set["cards"]!.ToArray();
        foreach (var c in cards)
        {
            string name = ((string)c["name"]!).Split(" // ")[0];
            Check(db.ContainsCard(name), code + " not in catalogue: " + name);
        }
        var sheets = ((JObject)set["sheets"]!).Properties().ToDictionary(p => p.Name,
            p => p.Value["cards"]!.Select(t => {
                var c = cards[(int)t[0]!];
                return new BoosterCard(((string)c["name"]!).Split(" // ")[0],
                    (string)c["printing"]!, (string)c["rarity"]!, p.Name, (bool)p.Value["foil"]!);
            }).ToHashSet());
        var variants = set["variants"]!.Select(v => v["sheets"]!.Values<string>().ToArray()).ToArray();
        int[] counts = new int[5];
        const int n = 20_000;
        for (int j = 0; j < n; j++)
        {
            var pack = BoosterGenerator.Open(code, rng);
            Check(pack.Length == 14, code);
            Check(variants.Any(v => pack.Select(c => c.Sheet).SequenceEqual(v)), code);
            Check(pack.All(c => sheets[c.Sheet].Contains(c)), code);
            Check(pack.Take(6).All(c => c.Rarity == "C"), code);
            Check(pack.Skip(7).Take(3).All(c => c.Rarity == "U"), code);
            Check(pack[10].Rarity is "R" or "M", code);
            Check(!pack[11].Foil && pack[12].Foil, code);
            foreach (var sheet in new[]{"common", "uncommon"})
            {
                var draws = pack.Where(c => c.Sheet == sheet).Select(c => c.Printing).ToArray();
                Check(draws.Distinct().Count() == draws.Length, code);
            }
            int gold = pack.Count(c => c.Rarity is "R" or "M");
            Check(gold is >= 1 and <= 4, code);
            counts[gold]++;
        }
        double[] expected = Expected(set);
        for (int i = 1; i <= 4; i++)
        {
            double p = expected[i];
            double tolerance = p == 0 || p == 1 ? 0 : 6 * Math.Sqrt(n * p * (1 - p)) + 2;
            Check(Math.Abs(counts[i] - n * p) <= tolerance, $"{code} {i} rare/mythic frequency");
        }
        double mean = counts.Select((count, i) => i * count).Sum() / (double)n;
        Console.WriteLine($"{code}: {n} Play Boosters, 1-4 rare/mythic = {string.Join("/", counts.Skip(1))}, mean {mean:F5}");
    }

    public static void Run(CardDatabase db)
    {
        using var stream = typeof(BoosterGenerator).Assembly.GetManifestResourceStream(BoosterGenerator.Resource)!;
        using var text = new StreamReader(stream);
        var sets = JObject.Parse(text.ReadToEnd())["sets"]!;
        var rng = new Random(739201);
        string[] expected = ["GRN","ELD","IKO","M21","ZNR","KHM","DOM","BLB","DSK","FDN","TDM","EOE"];
        Check(expected.ToHashSet().SetEquals(BoosterGenerator.Editions), "known editions");
        foreach (string code in expected) CheckSet(db, code, sets[code]!, rng);
        string[] waves = ["DOM", "FDN", "EOE"];
        foreach (var format in new[] {BoosterFormat.Play42, BoosterFormat.Draft45})
        {
            int size = format == BoosterFormat.Play42 ? 14 : 15;
            var pod = BoosterGenerator.OpenPod(waves, new Random(888), format);
            Check(pod.Length == 24 && pod.All(p => p.Length == size), "pod size");
            var replay = new Random(888);
            for (int i = 0; i < pod.Length; i++)
                Check(pod[i].SequenceEqual(BoosterGenerator.Open(waves[i/8], replay, format)), "seed replay");
        }
        try { BoosterGenerator.Open("???", rng); }
        catch (ArgumentException) { return; }
        throw new InvalidDataException("Unknown edition must fail closed");
    }
}
