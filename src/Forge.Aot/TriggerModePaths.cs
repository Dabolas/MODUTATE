using System;
using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private void InstallTriggerModePaths()
        {
            const string handlerType = "forge/game/trigger/TriggerHandler";
            const string triggerType = "forge/game/trigger/Trigger";
            const string waitingType = "forge/game/trigger/TriggerWaiting";
            const string modeType = "forge/game/trigger/TriggerType";
            const string abilityKeyType = "forge/game/ability/AbilityKey";
            const string javaList = "Ljava/util/List;";
            const string javaMap = "Ljava/util/Map;";
            const string modeDescriptor = "L" + modeType + ";";
            const string modeGetter = "()" + modeDescriptor;

            if (!Program.Classes.TryGetValue(handlerType, out var handler) ||
                !Program.Classes.TryGetValue(triggerType, out var trigger) ||
                !Program.Classes.TryGetValue(waitingType, out var waiting) ||
                !handler.Fields.TryGetValue("activeTriggers:" + javaList, out var activeField) ||
                !handler.Fields.TryGetValue("delayedTriggers:" + javaList, out var delayedField) ||
                !trigger.Fields.TryGetValue("mode:" + modeDescriptor, out var triggerMode) ||
                !waiting.Fields.TryGetValue("mode:" + modeDescriptor, out var waitingMode) ||
                !waiting.Fields.TryGetValue("params:" + javaMap, out var waitingParams) ||
                !waiting.Fields.TryGetValue("triggers:" + javaMap, out var collectedField))
                return;

            var verifiedType = new Dictionary<string, bool>(StringComparer.Ordinal);

            JValue Read(JObject? source, JField field) =>
                source != null && TryGetInstanceField(source, field, out var value) ? value : default;
            bool CanSkip(JValue receiver, JObject? mode)
            {
                if (!CanReuseCallFrames || mode?.ClassName != modeType ||
                    Read(receiver.Reference, activeField).Reference?.Payload is not JavaList active)
                    return false;

                foreach (var value in active.Values)
                {
                    var source = value.Reference;
                    if (source == null)
                        return false;
                    if (!verifiedType.TryGetValue(source.ClassName, out bool useField))
                    {
                        var getter = Resolve(source.ClassName, "getMode", modeGetter);
                        useField = getter?.Owner == triggerType;
                        verifiedType.Add(source.ClassName, useField);
                    }
                    if (!useField || !TryGetInstanceField(source, triggerMode, out var currentMode) ||
                        ReferenceEquals(currentMode.Reference, mode))
                        return false;
                }
                return true;
            }

            // A mode mismatch is the first check in canRunTrigger. When all
            // the registered triggers fail that check, no cards are read or
            // choices made, and the ordering of those which do fire is untouched.
            if (handler.Methods.TryGetValue("runStateTrigger(" + javaMap + ")V", out var state))
                Bind(handlerType, "runStateTrigger", "(" + javaMap + ")V", (rt, receiver, args) =>
                {
                    rt.statics.TryGetValue(modeType + ".Always:" + modeDescriptor, out var always);
                    return CanSkip(receiver, always.Reference) ? JHostResult.Complete()
                        : JHostResult.Schedule(new JFrame(state, receiver, args));
                });

            string waitParams = "(L" + waitingType + ";)";
            if (handler.Methods.TryGetValue("getActiveTrigger" + waitParams + javaList, out var getActive))
                Bind(handlerType, "getActiveTrigger", waitParams + javaList, (rt, receiver, args) =>
                    args[0].Reference?.ClassName == waitingType &&
                    CanSkip(receiver, Read(args[0].Reference, waitingMode).Reference)
                    ? JHostResult.Complete(rt.ListOf(Array.Empty<JValue>()))
                    : JHostResult.Schedule(new JFrame(getActive, receiver, args)));

            if (handler.Methods.TryGetValue("runWaitingTrigger" + waitParams + "Z", out var runWaiting))
                Bind(handlerType, "runWaitingTrigger", waitParams + "Z", (_, receiver, args) =>
                {
                    var pending = args[0].Reference;
                    if (pending?.ClassName != waitingType || !CanSkip(receiver, Read(pending, waitingMode).Reference) ||
                        Read(receiver.Reference, delayedField).Reference?.Payload is not JavaList { Values.Count: 0 } ||
                        Read(pending, waitingParams).Reference?.Payload is not JavaMap parameters)
                        return JHostResult.Schedule(new JFrame(runWaiting, receiver, args));

                    var collected = Read(pending, collectedField);
                    if (collected.Kind != JKind.Reference ||
                        collected.Reference != null && collected.Reference.Payload is not JavaMap { Entries.Count: 0 })
                        return JHostResult.Schedule(new JFrame(runWaiting, receiver, args));

                    // Entering the battlefield can request a static recheck
                    // even when no trigger matches. Leave any destination to
                    // the original code.
                    foreach (var entry in parameters.Entries)
                    {
                        if (entry.Key.Reference?.ClassName != abilityKeyType ||
                            InspectEnumName(entry.Key) is not string name || name == "Destination")
                            return JHostResult.Schedule(new JFrame(runWaiting, receiver, args));
                    }
                    return JHostResult.Complete(JValue.I(0));
                });
        }
    }
}
