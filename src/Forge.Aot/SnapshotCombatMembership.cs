namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private sealed class SnapshotCombatFields
        {
            internal readonly JField? Phase, Combat, Attacked, Blocked, BandAttackers, Rows, Id, CombatLki, LkiCmc;

            internal SnapshotCombatFields(JProgram program)
            {
                const string game="forge/game/Game", combat="forge/game/combat/Combat";
                const string phase="forge/game/phase/PhaseHandler", card="forge/game/card/Card";
                const string supplier="Lcom/google/common/base/Supplier;";
                Phase=Find(game,"phaseHandler:L"+phase+";");
                Combat=Find(phase,"combat:L"+combat+";");
                Attacked=Find(combat,"attackedByBands:"+supplier);
                Blocked=Find(combat,"blockedBands:"+supplier);
                BandAttackers=Find("forge/game/combat/AttackingBand","attackers:Lforge/game/card/CardCollection;");
                Rows=Find("forge/util/collect/FCollection","list:Ljava/util/ArrayList;");
                Id=Find("forge/game/GameEntity","id:I");
                CombatLki=Find(card,"combatLKI:Lforge/game/combat/CombatLki;");
                LkiCmc=Find(card,"lkiCMC:I");

                JField? Find(string owner,string member) => program.Classes.TryGetValue(owner,out var cls)&&
                    cls.Fields.TryGetValue(member,out var field)?field:null;
            }
        }

        private SnapshotCombatFields? snapshotCombatFields;

        private bool TrySkipNoncombatantSnapshot(JFrame caller,JValue receiver)
        {
            if(!CanReuseCallFrames||caller.Method.Id!=4935||caller.Method.MaxLocals!=7||caller.Pc!=1837||
               receiver.Reference is not { ClassName:"forge/game/Game" } game||
               caller.Locals[3].Reference is not { ClassName:"forge/game/card/Card" } copy)return false;
            var fields=snapshotCombatFields??=new SnapshotCombatFields(Program);
            if(ReadPriority(copy,fields.LkiCmc) is not { Kind:JKind.Int, Int:>=0 }||
               ReadPriority(copy,fields.CombatLki) is not { Kind:JKind.Reference,Reference:null }||
               ReadPriority(copy,fields.Id) is not { Kind:JKind.Int } number||
               !OutsideCombat(game,fields,number.Int))return false;
            // saveLKI returns null for a card in neither of the current combat
            // groups, even if it was previously present in the combat cache.
            // Replays can reuse this result across phase changes only while
            // the same card is still outside those groups.
            if(observation is {} capture&&!capture.Stop)
                capture.PayloadReads.Add(new object(),()=>OutsideCombat(game,fields,number.Int));
            return true;
        }

        private static bool OutsideCombat(JObject match,SnapshotCombatFields fields,int number)
        {
            if(Raw(match,fields.Phase).Reference is not { ClassName:"forge/game/phase/PhaseHandler" } phase||
               Raw(phase,fields.Combat) is not { Kind:JKind.Reference } current)return false;
            if(current.Reference==null)return true;
            if(current.Reference.ClassName!="forge/game/combat/Combat"||
               Raw(current.Reference,fields.Attacked).Reference?.Payload is not
                   MemoizedSupplier { Computed:true, Value.Reference.Payload:JavaMultimap attacked }||
               Raw(current.Reference,fields.Blocked).Reference?.Payload is not
                   MemoizedSupplier { Computed:true, Value.Reference.Payload:JavaMultimap blocked })return false;
            foreach(var relation in attacked.Entries){
                if(relation.Value.Reference is not { ClassName:"forge/game/combat/AttackingBand" } band||
                   Raw(Raw(band,fields.BandAttackers).Reference,fields.Rows).Reference?.Payload is not
                       JavaList { Storage.ExternalVersion:null } members)return false;
                foreach(var attacker in members.Values)
                    if(!DifferentCard(attacker))return false;
            }
            foreach(var block in blocked.Entries)
                if(!DifferentCard(block.Value))return false;
            return true;

            bool DifferentCard(JValue value) =>
                value.Reference is { ClassName:"forge/game/card/Card" } &&
                Raw(value.Reference,fields.Id) is { Kind:JKind.Int } id&&id.Int!=number;
        }

        private static JValue Raw(JObject? value,JField? field)
        {
            if(value==null||field==null||value.SnapshotProjection!=null)return default;
            int slot=value.InstanceLayout?.Slot(field)??-1;
            if(slot>=0)return value.IndexedField(slot);
            return value.ExistingFields!=null&&value.ExistingFields.TryGetValue(field.StorageKey,out var result)?result:default;
        }
    }
}
