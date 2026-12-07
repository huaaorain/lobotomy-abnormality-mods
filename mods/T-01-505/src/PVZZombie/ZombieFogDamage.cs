using System.Collections.Generic;
using System.Reflection.Emit;
using Harmony;

namespace AbnormalityTemplate
{
    // The native hit routine copies DamageInfo before equipment, resistance and shields run.
    // Keep the original hit identity local to this invocation, including during nested hits.
    internal sealed class ZombieFogDamage : DamageInfo
    {
        private static bool installed;

        internal ZombieFogDamage() : base(RwbpType.W, 10, 15) { }

        internal static void Install()
        {
            if (installed)
                return;
            HarmonyInstance.Create("AbnormalityTemplate.PVZZombie.FogDamage").Patch(
                typeof(WorkerModel).GetMethod("TakeDamage", new[] { typeof(UnitModel), typeof(DamageInfo) }),
                null, null, new HarmonyMethod(typeof(ZombieFogDamage).GetMethod("KeepMovement")));
            installed = true;
        }

        public static IEnumerable<CodeInstruction> KeepMovement(IEnumerable<CodeInstruction> instructions,
                                                                  ILGenerator generator)
        {
            var code = new List<CodeInstruction>(instructions);
            var constructor = typeof(UnderAttackBuf).GetConstructor(System.Type.EmptyTypes);
            var addBuff = typeof(UnitModel).GetMethod("AddUnitBuf", new[] { typeof(UnitBuf) });
            var originalHit = generator.DeclareLocal(typeof(DamageInfo));
            yield return new CodeInstruction(OpCodes.Ldarg_2);
            yield return new CodeInstruction(OpCodes.Stloc, originalHit);
            for (int i = 0; i < code.Count; i++)
            {
                // Only replace the game's vulnerable-hit slowdown. Ordinary hits still call
                // AddUnitBuf, and fog never touches any existing movement modifier or timer.
                if (code[i].opcode == OpCodes.Newobj && Equals(code[i].operand, constructor) &&
                    i + 1 < code.Count && Equals(code[i + 1].operand, addBuff))
                {
                    code[i].opcode = OpCodes.Ldloc;
                    code[i].operand = originalHit;
                    code[i + 1].opcode = OpCodes.Call;
                    code[i + 1].operand = typeof(ZombieFogDamage).GetMethod("ApplyHitSlow");
                }
                yield return code[i];
            }
        }

        public static UnitBuf ApplyHitSlow(UnitModel target, DamageInfo originalHit)
        {
            return originalHit is ZombieFogDamage ? null : target.AddUnitBuf(new UnderAttackBuf());
        }
    }
}
