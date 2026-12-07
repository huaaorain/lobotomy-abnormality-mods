using System.Collections.Generic;
using Harmony;
using UnityEngine;

namespace AbnormalityTemplate
{
    // Standalone effects and brain projectiles have no scene parent. The worker models,
    // native corpses, and shared atlas assets they reference belong to the game.
    public sealed class ZombieStageObjects : MonoBehaviour
    {
        private static readonly HashSet<ZombieStageObjects> active = new HashSet<ZombieStageObjects>();
        private static bool installed;

        private void Awake() { active.Add(this); }
        private void OnDestroy() { active.Remove(this); }

        internal static void Install()
        {
            if (installed) return;
            var harmony = HarmonyInstance.Create("AbnormalityTemplate.PVZZombie.StageObjects");
            var hook = new HarmonyMethod(typeof(ZombieStageObjects).GetMethod("Clear"));
            foreach (string boundary in new[] { "OnStageStart", "OnStageEnd", "OnStageRelease" })
                harmony.Patch(typeof(CreatureManager).GetMethod(boundary), hook, null);
            installed = true;
        }

        public static void Clear(CreatureManager __instance)
        {
            ZombieCorpses.Incubating.Clear();
            if (active.Count > 0)
            {
                var pending = new List<ZombieStageObjects>(active);
                active.Clear();
                foreach (var item in pending)
                {
                    if (item == null) continue;
                    // Deactivation is immediate; a projectile one frame from impact
                    // cannot run Update while waiting for Destroy.
                    item.gameObject.SetActive(false);
                    Object.Destroy(item.gameObject);
                }
            }

            // Native stage start clears each child collection before the parent's
            // script callback. Detach leftover child models while the list still exists.
            foreach (var owner in __instance.GetCreatureList())
                if (owner != null && owner.script is ZombieAbnormality)
                    ZombieBrood.ClearForStage(owner);
        }
    }
}
