using System.Buffers.Binary;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Planeswalker.TableHost;

public enum BoosterFormat { Play42, Draft45 }

/// <summary>One playable slot. Name is the key accepted by DuelDeck.FromDraft.
/// Track ownership by pack and slot, not name: independent sheets may repeat a card.</summary>
public sealed record BoosterCard(string Name, string Printing, string Rarity, string Sheet, bool Foil);

/// <summary>Draw from embedded edition sheets with an explicit caller-owned RNG.
/// The default is 14 playable cards. Ancillary objects never enter the pool.</summary>
public static class BoosterGenerator
{
    internal const string Resource = "Planeswalker.Cards.Boosters";
    static readonly Lazy<Dictionary<string, Edition>> Catalogue = new(ReadEditions);

    public static IEnumerable<string> Editions => Catalogue.Value.Keys;

    public static BoosterCard[] Open(string edition, Random rng, BoosterFormat format = BoosterFormat.Play42)
    {
        if (rng == null) throw new ArgumentNullException(nameof(rng));
        if (!Catalogue.Value.TryGetValue(edition, out var table))
            throw new ArgumentException("No booster recipe for " + edition, nameof(edition));
        return table.Draw(rng, format);
    }

    /// <summary>Three waves of eight packs in opening-seat order. Uses the same
    /// format for every pack, including mixed-set drafts.</summary>
    public static BoosterCard[][] OpenPod(IReadOnlyList<string> waves, Random rng,
        BoosterFormat format = BoosterFormat.Play42)
    {
        if (waves == null || waves.Count != 3 || waves.Any(code => !Catalogue.Value.ContainsKey(code)))
            throw new ArgumentException("Three known editions are required", nameof(waves));
        var packs = new BoosterCard[24][];
        for (int i = 0; i < packs.Length; i++) packs[i] = Open(waves[i / 8], rng, format);
        return packs;
    }

    static Dictionary<string, Edition> ReadEditions()
    {
        using var stream = typeof(BoosterGenerator).Assembly.GetManifestResourceStream(Resource)
            ?? throw new InvalidDataException("Missing booster recipes");
        using var reader = new StreamReader(stream);
        using var json = new JsonTextReader(reader) { DateParseHandling = DateParseHandling.None };
        var doc = JObject.Load(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
        if ((int?)doc["version"] != 1) throw new InvalidDataException("Unsupported booster catalogue");
        return ((JObject)doc["sets"]!).Properties().ToDictionary(p => p.Name, p => new Edition(p.Value),
            StringComparer.OrdinalIgnoreCase);
    }

    // Keep integer weights, even when wildcard sheets exceed a billion tickets.
    static long Ticket(Random rng, long total)
    {
        ulong bound = (ulong)total;
        ulong threshold = unchecked(0UL - bound) % bound;
        Span<byte> buffer = stackalloc byte[8];
        while (true)
        {
            rng.NextBytes(buffer);
            ulong n = BinaryPrimitives.ReadUInt64LittleEndian(buffer);
            if (n >= threshold) return (long)(n % bound);
        }
    }

    static long Add(long total, long weight) => weight > 0 ? checked(total + weight) :
        throw new InvalidDataException("Non-positive sheet weight");

    sealed record Print(string Name, string Printing, string Rarity, string Color);

    sealed class Sheet
    {
        readonly BoosterCard[] cards;
        readonly long[] cumulative;
        readonly int[] colorStarts;
        readonly (long Start, long Weight)[] mono;
        public string Name { get; }
        long Total => cumulative[cumulative.Length - 1];

        public Sheet(string name, JToken sheet, Print[] prints)
        {
            Name = name;
            bool foil = (bool)sheet["foil"]!;
            var entries = sheet["cards"]!.Select(pair => (card: prints[(int)pair[0]!], weight: (long)pair[1]!));
            // Contiguous spans allow drawing within a single color using the
            // same ticket weights as the complete common sheet.
            if (name == "common")
                entries = entries.OrderBy(e => e.card.Color.Length == 0 ? 5 : "WUBRG".IndexOf(e.card.Color[0]));
            var rows = entries.ToArray();
            if (rows.Length == 0 || rows.Select(e => e.card.Printing).Distinct().Count() != rows.Length)
                throw new InvalidDataException("Empty sheet or repeated printing: " + name);
            cards = new BoosterCard[rows.Length];
            cumulative = new long[rows.Length];
            colorStarts = name == "common" ? new int[rows.Length] : Array.Empty<int>();
            long total = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                var (card, weight) = rows[i];
                cards[i] = new(card.Name, card.Printing, card.Rarity, name, foil);
                cumulative[i] = total = Add(total, weight);
                if (name == "common")
                    colorStarts[i] = i > 0 && rows[i-1].card.Color == card.Color ? colorStarts[i-1] : i;
            }
            if ((name == "common" && (total > long.MaxValue / 8 || rows.Any(e => e.weight > total / 8)))
                || (name == "uncommon" && rows.Length < 3))
                throw new InvalidDataException("Insufficient distinct weighted cards: " + name);
            mono = name == "common" ? "WUBRG".Select(color => {
                int first = Array.FindIndex(rows, e => e.card.Color == color.ToString());
                int last = Array.FindLastIndex(rows, e => e.card.Color == color.ToString());
                if (first < 0) throw new InvalidDataException("No common for " + color);
                long start = first == 0 ? 0 : cumulative[first - 1];
                return (start, cumulative[last] - start);
            }).ToArray() : Array.Empty<(long, long)>();
        }

        BoosterCard At(long ticket)
        {
            int offset = Array.BinarySearch(cumulative, ticket + 1);
            return cards[offset >= 0 ? offset : ~offset];
        }

        public BoosterCard Draw(Random rng) => At(Ticket(rng, Total));

        public void BalancedCommons(BoosterCard[] pack, int count, Random rng)
        {
            // One anchor per mono color. Multi/colorless commons remain
            // eligible in the unrestricted sixth and ordinary seventh slot.
            int i = 0;
            foreach (var (start, weight) in mono)
                pack[i++] = At(start + Ticket(rng, weight));
            while (i < count)
            {
                var card = Draw(rng);
                if (Array.IndexOf(pack, card, 0, i) < 0) pack[i++] = card;
            }
            // Leave slot seven in place, including when it is a guest.
            for (int k = 5; k > 0; k--)
            {
                int j = rng.Next(k + 1);
                (pack[j], pack[k]) = (pack[k], pack[j]);
            }
        }

        public void LegacyCommons(BoosterCard[] pack, int count, Random rng)
        {
            // Shuffle within each color on every pack to avoid persistent
            // co-occurrence between printings at the same sheet offsets.
            Span<int> order = stackalloc int[cards.Length];
            for (int i = 0; i < order.Length; i++)
            {
                int j = rng.Next(colorStarts[i], i + 1);
                if (i != j) order[i] = order[j];
                order[j] = i;
            }
            long start = Ticket(rng, Total);
            long end = 0;
            int next = 0;
            for (int i = 0; i < count; i++)
            {
                // Equivalent to even steps of Total / count without rounding the stride.
                long ticket = (start + i * Total) / count;
                while (end <= ticket)
                {
                    int index = order[next++];
                    end += cumulative[index] - (index == 0 ? 0 : cumulative[index-1]);
                }
                int j = rng.Next(i + 1);
                if (i != j) pack[i] = pack[j];
                pack[j] = cards[order[next-1]];
            }
        }

        public void Uncommons(BoosterCard[] pack, int first, Random rng)
        {
            for (int i = first; i < first + 3; i++)
            {
                BoosterCard card;
                do card = Draw(rng);
                while ((i > first && card == pack[first]) || (i > first + 1 && card == pack[first + 1]));
                pack[i] = card;
            }
        }
    }

    sealed class Edition
    {
        readonly List<(long End, Sheet[] Slots)> variants = new();
        readonly long total;

        public Edition(JToken data)
        {
            var prints = data["cards"]!.Select(c => new Print(
                ((string)c["name"]!).Split(new[] { " // " }, StringSplitOptions.None)[0],
                (string)c["printing"]!, (string)c["rarity"]!, (string)c["color"]!)).ToArray();
            var sheets = ((JObject)data["sheets"]!).Properties()
                .ToDictionary(p => p.Name, p => new Sheet(p.Name, p.Value, prints));
            foreach (var variant in data["variants"]!)
            {
                var slots = variant["sheets"]!.Select(slot => sheets[(string)slot!]).ToArray();
                if (slots.Length != 14 || slots.Take(6).Any(s => s.Name != "common") ||
                    (slots[6].Name != "common" && slots[6].Name != "specialGuest") ||
                    slots.Skip(7).Take(3).Any(s => s.Name != "uncommon"))
                    throw new InvalidDataException("Malformed Play Booster layout");
                total = Add(total, (long)variant["weight"]!);
                variants.Add((total, slots));
            }
            if (total == 0) throw new InvalidDataException("Missing pack variants");
        }

        public BoosterCard[] Draw(Random rng, BoosterFormat format)
        {
            int extra = format switch {
                BoosterFormat.Play42 => 0,
                BoosterFormat.Draft45 => 1,
                _ => throw new ArgumentOutOfRangeException(nameof(format))
            };
            long ticket = Ticket(rng, total);
            var pack = new BoosterCard[14 + extra];
            foreach (var (end, slots) in variants)
            {
                if (ticket >= end) continue;
                bool guest = slots[6].Name == "specialGuest";
                if (format == BoosterFormat.Play42)
                    slots[0].BalancedCommons(pack, guest ? 6 : 7, rng);
                else
                    slots[0].LegacyCommons(pack, (guest ? 6 : 7) + extra, rng);
                if (guest) pack[6 + extra] = slots[6].Draw(rng);
                slots[7].Uncommons(pack, 7 + extra, rng);
                for (int i = 10; i < slots.Length; i++) pack[i + extra] = slots[i].Draw(rng);
                return pack;
            }
            throw new InvalidDataException("Unreachable booster ticket");
        }
    }
}
