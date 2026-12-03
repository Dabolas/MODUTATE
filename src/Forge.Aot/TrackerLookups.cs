using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private void InstallTrackerLookups()
        {
            const string owner = "forge/trackable/Tracker";
            const string key = "Lforge/trackable/TrackableTypes$TrackableType;Ljava/lang/Integer;";
            const string get = "(" + key + ")Ljava/lang/Object;";
            const string has = "(" + key + ")Z";
            const string put = "(" + key + "Ljava/lang/Object;)V";
            if (!Program.Classes.TryGetValue(owner, out var tracker) ||
                !tracker.Methods.ContainsKey("getObj" + get) ||
                !tracker.Methods.ContainsKey("hasObj" + has) ||
                !tracker.Methods.ContainsKey("putObj" + put))
                return;

            // These three methods are the only users of Tracker's private table.
            // TrackableType uses reference equality and Integer uses value equality.
            Bind(owner, "getObj", get, (runtime, receiver, args) =>
            {
                var lookups = runtime.TrackerObjects(receiver);
                if (args[0].Reference is { } type && args[1].Reference != null &&
                    lookups.TryGetValue((type, runtime.UnboxInt(args[1])), out var value))
                    return JHostResult.Complete(value);
                return JHostResult.Complete(JValue.R(null));
            });
            Bind(owner, "hasObj", has, (runtime, receiver, args) =>
            {
                var lookups = runtime.TrackerObjects(receiver);
                bool exists = args[0].Reference is { } type && args[1].Reference != null &&
                    lookups.ContainsKey((type, runtime.UnboxInt(args[1])));
                return JHostResult.Complete(JValue.I(exists ? 1 : 0));
            });
            Bind(owner, "putObj", put, (runtime, receiver, args) =>
            {
                var lookups = runtime.TrackerObjects(receiver);
                var type = runtime.NonNull(args[0]);
                int id = runtime.UnboxInt(args[1]);
                runtime.NonNull(args[2]);
                lookups[(type, id)] = args[2];
                return JHostResult.Complete();
            });
        }

        private Dictionary<(JObject Type, int Id), JValue> TrackerObjects(JValue tracker)
        {
            var instance = NonNull(tracker);
            if (instance.Payload is Dictionary<(JObject, int), JValue> existing)
                return existing;
            var lookups = new Dictionary<(JObject, int), JValue>();
            instance.Payload = lookups;
            return lookups;
        }
    }
}
