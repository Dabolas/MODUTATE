using System;
using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private void InstallCardSubtypePaths()
        {
            InstallEnchantmentFilter();
            const string type = "forge/card/CardType";
            const string constants = type + "$Constant";
            const string setField = ":Ljava/util/Set;";
            if (!Program.Classes.TryGetValue(type, out var cls) ||
                !Program.Classes.TryGetValue(constants, out var constantClass) ||
                !cls.Fields.TryGetValue("incomplete:Z", out var incompleteField) ||
                !cls.Fields.TryGetValue("allCreatureTypes:Z", out var allCreatureTypesField) ||
                !cls.Fields.TryGetValue("coreTypes" + setField, out var coreField) ||
                !cls.Fields.TryGetValue("subtypes" + setField, out var subtypeField) ||
                !cls.Methods.TryGetValue("sanisfySubtypes()V", out var sanitize))
                return;

            string[] registryNames = {
                "CREATURE_TYPES", "LAND_TYPES", "BASIC_TYPES", "ARTIFACT_TYPES", "ENCHANTMENT_TYPES",
                "SPELL_TYPES", "WALKER_TYPES", "DUNGEON_TYPES", "BATTLE_TYPES", "PLANAR_TYPES"
            };
            for (int i = 0; i < registryNames.Length; i++)
            {
                if (!constantClass.Fields.TryGetValue(registryNames[i] + setField, out var registryField) || !registryField.Static)
                    return;
                registryNames[i] = registryField.StorageKey;
            }
            var registries = new JavaList[registryNames.Length];

            bool TrySanitize(JObject cardType)
            {
                if (!TryGetInstanceField(cardType, incompleteField, out var incomplete))
                    return false;
                if (incomplete.Int != 0)
                    return true;
                if (!TryGetInstanceField(cardType, coreField, out var coreTypes) ||
                    coreTypes.Reference?.Payload is not JavaList { EnumClass: type + "$CoreType" } core ||
                    !TryGetInstanceField(cardType, subtypeField, out var subtypes) ||
                    subtypes.Reference is not { ClassName: "java/util/LinkedHashSet", Payload: JavaList } subtypeObject)
                    return false;
                var ownedSubtypes = (JavaList)subtypeObject.Payload!;
                if (ownedSubtypes.Immutable || ownedSubtypes.FixedSize || ownedSubtypes.Storage.ExternalVersion != null ||
                    ownedSubtypes.Values is not List<JValue> values)
                    return false;

                int allowed = 0;
                foreach (var item in core.Values)
                {
                    allowed |= InspectEnumName(item) switch {
                        "Creature" or "Kindred" => 1,
                        "Land" => 6,
                        "Artifact" => 8,
                        "Enchantment" => 16,
                        "Instant" or "Sorcery" => 32,
                        "Planeswalker" => 64,
                        "Dungeon" => 128,
                        "Battle" => 256,
                        "Plane" => 512,
                        "Conspiracy" or "Phenomenon" or "Scheme" or "Stickers" or "Vanguard" => 0,
                        _ => -1
                    };
                }
                if (allowed < 0)
                    return false;

                int used = 0;
                if (values.Count != 0)
                {
                    if (allowed != 0 && (!initialized.TryGetValue(constants, out int state) || state != 3))
                        return false;
                    for (int i = 0; i < registries.Length; i++)
                    {
                        if ((allowed & (1 << i)) == 0)
                            continue;
                        if (!statics.TryGetValue(registryNames[i], out var registry) ||
                            registry.Reference?.Payload is not JavaList current)
                            return false;
                        registries[used++] = current;
                    }
                }
                if ((allowed & 1) == 0 && !TrySetDeclaredInstanceField(cardType, allCreatureTypesField, JValue.I(0)))
                    return false;

                int index = 0;
                while (index < values.Count)
                {
                    var value = values[index];
                    int kind = 0;
                    while (kind < used && !NativeContains(registries[kind], value))
                        kind++;
                    if (kind != used)
                        index++;
                    else
                    {
                        // LinkedHashSet.removeIf applies each matching removal
                        // immediately and increments the native list version.
                        values.RemoveAt(index);
                        ownedSubtypes.Version++;
                    }
                }
                return true;
            }

            Bind(type, "sanisfySubtypes", "()V", (rt, receiver, args) =>
                rt.CanReuseCallFrames && receiver.Reference is { ClassName: type } cardType && TrySanitize(cardType)
                    ? Done() : JHostResult.Schedule(new JFrame(sanitize, receiver, args)));
        }

        public long DirectPropertyReads { get; private set; }

        private bool TryReadCommonCardProperty(string binding, JValue[] args, out JValue result)
        {
            const string card = "forge/game/card/Card";
            const string property = "forge/game/card/CardProperty";
            const string cardType = "forge/card/CardTypeView";
            const string stringArg = "Ljava/lang/String;";
            const string signature = "(L" + card + ";" + stringArg + "Lforge/game/player/Player;L" +
                card + ";Lforge/game/CardTraitBase;)Z";
            result = default;
            // These stock restrictions use the live type or modification state and
            // never read the controller of the zone-change snapshot.
            if (binding != property + ".cardHasProperty" + signature || !CanReuseCallFrames || observation != null ||
                args[1].Reference?.Text is not ("Horror" or "modified") ||
                args[0].Reference is not { ClassName: card } source ||
                !Program.Classes.TryGetValue(card, out var cardClass) ||
                !cardClass.Fields.TryGetValue("phasedOut:Lforge/game/player/Player;", out var phasedOut) ||
                !cardClass.Fields.TryGetValue("game:Lforge/game/Game;", out var game) ||
                !TryGetInstanceField(source, phasedOut, out var phased) ||
                !TryGetInstanceField(source, game, out var owner) || owner.Reference == null) return false;

            DirectPropertyReads++;
            if (phased.Reference != null) result = JValue.I(0);
            else if (args[1].Reference!.Text == "modified")
                result = InvokeSynchronous(card, "isModified", "()Z", args[0], Array.Empty<JValue>());
            else
            {
                var type = InvokeSynchronous(card, "getType", "()L" + cardType + ";", args[0], Array.Empty<JValue>());
                result = InvokeSynchronous(cardType, "hasStringType", "(" + stringArg + ")Z", type,
                    new[] { args[1] }, "invokeinterface");
            }
            return true;
        }
    }
}
