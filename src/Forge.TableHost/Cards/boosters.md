# Limited packs in Forge.TableHost

```csharp
using Planeswalker.TableHost;

var rng = new Random(2026);
BoosterCard[] pack = BoosterGenerator.Open("BLB", rng); // 14 playable slots
var pod = BoosterGenerator.OpenPod(new[] { "GRN", "ELD", "IKO" }, rng);
var fifteen = BoosterGenerator.Open("DOM", rng, BoosterFormat.Draft45);
```

`OpenPod` returns 24 packs in wave order, eight opening seats per wave.
Retain the original pack and slot as the identity of each copy. Send
`BoosterCard.Name` to `DuelDeck.FromDraft` after picks and deckbuilding.
Names use the mounted rules key. Keep `Printing` for art, and `Sheet`,
`Rarity` and `Foil` for display. Unknown editions fail closed. Use separate
RNGs for dealing and player policies.

The bundled `boosters.json` catalogue uses [MTGJSON set data](https://mtgjson.com/)
under the [MIT license](../../../LICENSES/MTGJSON.txt). The product SHA-256
is over the source booster object serialized with sorted keys and compact UTF-8 JSON.
Modern BLB, DSK, FDN, TDM and EOE use the set's Play Booster variant
and weighted printing sheets. GRN, ELD, IKO, M21, ZNR, KHM and DOM use
a simulated 14-slot template over their own printings. This template
offers seven commons, three uncommons, a rare/mythic, a wildcard, a
traditional foil wildcard and a land. The main rare slot uses a 6:1
rarity ratio. Both wildcards use 48/36/13.5/2.5 percent C/U/R/M.
Land sheets retain the older edition's gates, snow lands or gain lands
where applicable. Without guests the template has at most three rares.
The explicit 15-slot interface
adds one common to the layout. Historical print-run odds are outside
that compatibility mode.

In version 1, each variant's `sheets` array has 14 entries in slot
order, and each sheet lists zero-based [printing index, integer weight]
pairs. The sampler chooses a weighted variant, shuffles within each
color group, then uses one random offset through the common tickets.
This spreads colors while
preserving expected printing counts. It models color balance without
claiming a physical factory print run. Uncommons use successive
weighted draws without replacement. Independent slots, including the
foil and nonfoil wildcards, may repeat a name. A guest can replace
common seven where the table provides such a variant.

From the repository root, run the embedded checks with

```powershell
dotnet run --project tests/EmbeddedLibrary -c Release -- . --boosters-only
```

The regular EmbeddedLibrary run also executes these checks.
