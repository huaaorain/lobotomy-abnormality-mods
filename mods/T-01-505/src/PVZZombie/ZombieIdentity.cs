using System.Reflection;
using CommandWindow;
using Harmony;

namespace AbnormalityTemplate
{
    internal static class ZombieIdentity
    {
        private static bool installed;
        private static readonly FieldInfo TargetField = typeof(CreatureSuppressRegion)
            .GetField("_currentModel", BindingFlags.NonPublic | BindingFlags.Instance);

        internal static void Install()
        {
            if (installed)
                return;
            var self = typeof(ZombieIdentity);
            HarmonyInstance.Create("AbnormalityTemplate.PVZZombie.Identity").Patch(
                typeof(CreatureSuppressRegion).GetMethod("SetData", new[] { typeof(UnitModel) }),
                new HarmonyMethod(self.GetMethod("ShowSharedDossier")),
                new HarmonyMethod(self.GetMethod("RestoreSelection")));
            installed = true;
        }

        public static void ShowSharedDossier(ref UnitModel target, out ChildCreatureModel __state)
        {
            var child = target as ChildCreatureModel;
            __state = child != null && child.script is ZombieBrood ? child : null;
            if (__state != null)
                target = child.parent;
        }

        public static void RestoreSelection(CreatureSuppressRegion __instance, ref UnitModel target,
                                            ChildCreatureModel __state)
        {
            if (__state == null)
                return;
            // Only the dossier comes from the source. Suppression must target the clicked unit.
            target = __state;
            TargetField.SetValue(__instance, __state);
        }
    }
}
