namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private JField? snapshotEntityId;

        private void InstallSnapshotEntityEquality()
        {
            const string owner = "forge/game/GameEntity";
            const string descriptor = "(Ljava/lang/Object;)Z";
            if (!Program.Classes.TryGetValue(owner, out var entity) ||
                !entity.Fields.TryGetValue("id:I", out var id) ||
                !entity.Methods.TryGetValue("equals" + descriptor, out var method) ||
                (method.Access & 0x10) == 0)
                return;

            snapshotEntityId = id;
            Bind(owner, "equals", descriptor, (runtime, receiver, args) =>
            {
                if (runtime.CanReuseCallFrames && runtime.TryFastSnapshotEntityEquality(receiver.Reference, args[0].Reference, out bool equal))
                    return JHostResult.Complete(JValue.I(equal ? 1 : 0));
                return JHostResult.Schedule(new JFrame(method, receiver, args));
            });
        }

        private bool TryFastSnapshotEntityEquality(JObject? left, JObject? right, out bool equal)
        {
            equal = false;
            if (left?.ClassName != "forge/game/card/Card" ||
                right?.ClassName != "forge/game/card/Card" ||
                snapshotEntityId is not { } id ||
                !TryGetInstanceField(left, id, out var leftId) ||
                !TryGetInstanceField(right, id, out var rightId))
                return false;

            // GameEntity.equals compares the concrete classes and invokes the
            // final GameEntity.hashCode implementation, which returns id.
            equal = leftId.Int == rightId.Int;
            return true;
        }
    }
}
