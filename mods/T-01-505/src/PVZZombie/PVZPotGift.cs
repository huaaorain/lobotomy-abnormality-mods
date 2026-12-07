using System.Collections.Generic;
using System.Reflection;
using Harmony;
using UnityEngine;
using WorkerSprite;

// Keep the existing additive gift and its save/display slot. Native replacement
// binds only HairFront, and would leave long rear hairstyles outside the pot.
internal static class PVZPotGift
{
    private const int PotId = 930123;
    private static bool installed;

    internal static void Install()
    {
        if (installed) return;
        var harmony = HarmonyInstance.Create("AbnormalityTemplate.PVZZombie.PotHair");
        var setter = typeof(WorkerSpriteSetter);
        harmony.Patch(setter.GetMethod("AddGift"), null, Hook("AfterShow"));
        harmony.Patch(setter.GetMethod("RemoveGiftModel"), null, Hook("AfterRemoval"));
        harmony.Patch(setter.GetMethod("Apply"), Hook("MaskHair"), null);
        installed = true;
    }

    private static HarmonyMethod Hook(string name)
    {
        return new HarmonyMethod(typeof(PVZPotGift).GetMethod(name, BindingFlags.Public | BindingFlags.Static));
    }

    public static void AfterShow(WorkerSpriteSetter __instance, EGOGiftRenderData renderData)
    {
        if (renderData.region != EGOgiftAttachRegion.HAIR) return;
        var state = __instance.GetComponent<PVZPotHairState>();
        if (renderData.metaId == PotId && renderData.renderer != null && renderData.renderer.enabled)
        {
            if (state == null) state = __instance.gameObject.AddComponent<PVZPotHairState>();
            state.SetVisible(__instance, true);
        }
        else if (state != null && renderData.attachType == EGOgiftAttachType.ADD)
            state.SetVisible(__instance, false);
    }

    public static void AfterRemoval(WorkerSpriteSetter __instance, EGOgiftModel gift)
    {
        if (gift == null || gift.metaInfo.id != PotId) return;
        var state = __instance.GetComponent<PVZPotHairState>();
        if (state == null || !state.PotVisible) return;
        // A stale RemoveGiftModel can also run after the region has been assigned to a new gift.
        EGOGiftRenderData rendered;
        if (__instance.TryGetGift(gift, out rendered) && rendered.metaId == PotId &&
            rendered.renderer != null && rendered.renderer.enabled && rendered.renderer.sprite != null)
            return;
        state.SetVisible(__instance, false);
    }

    public static void MaskHair(WorkerSpriteSetter __instance, List<SpineChangeData> data)
    {
        if (data.Count == 0) return;
        var state = __instance.GetComponent<PVZPotHairState>();
        if (state == null || !state.PotVisible) return;
        foreach (var item in data)
        {
            if (item.slot != WorkerBasicRegionKey.HairFront && item.slot != WorkerBasicRegionKey.HairBack) continue;
            // Each native change belongs to this setter's cloned skin. Its source sprite and color stay intact.
            item.isSettedColor = true;
            item.regionColor.a = 0f;
        }
    }
}

public sealed class PVZPotHairState : MonoBehaviour
{
    internal bool PotVisible { get; private set; }

    internal void SetVisible(WorkerSpriteSetter setter, bool visible)
    {
        if (PotVisible == visible) return;
        PotVisible = visible;
        // Includes visible native replacement gifts and the latest customized hair on removal.
        setter.InitBasicSet();
    }
}
