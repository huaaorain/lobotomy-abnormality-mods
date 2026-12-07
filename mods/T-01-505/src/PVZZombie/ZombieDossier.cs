using System;
using System.Collections.Generic;
using System.Reflection;
using CreatureInfo;
using Harmony;
using UnityEngine;
using UnityEngine.UI;

// BaseMod loads this entry point even when the creature is only in the codex.
public sealed class Harmony_Patch
{
    public Harmony_Patch()
    {
        AbnormalityTemplate.ZombieDossier.Install();
        PVZPotGift.Install();
        AbnormalityTemplate.ZombieStageObjects.Install();
    }
}

namespace AbnormalityTemplate
{
    internal static class ZombieDossier
    {
        private const long CreatureId = 930101L;
        private static readonly string[] Numerals =
            { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII" };
        private static bool installed;

        internal static void Install()
        {
            if (installed) return;
            var harmony = HarmonyInstance.Create("AbnormalityTemplate.PVZZombie.Dossier");
            var root = typeof(CreatureInfoCaretakingRoot);
            const BindingFlags instance = BindingFlags.NonPublic | BindingFlags.Instance;
            harmony.Patch(root.GetMethod("ListInit", instance, null, Type.EmptyTypes, null),
                Hook("Prepare"), Hook("InitializeExtras"));
            harmony.Patch(root.GetMethod("ListInit", instance, null, new[] { typeof(CreatureModel) }, null),
                Hook("PrepareModel"), Hook("InitializeModelExtras"));
            harmony.Patch(typeof(CreatureInfoWindow).GetMethod("OnChangeCreature", instance),
                Hook("OnChange"), null);
            harmony.Patch(typeof(CreatureInfoCaretakingSlot).GetMethod("SetTitleText"), null, Hook("SetTitle"));
            harmony.Patch(typeof(CreatureInfoCaretakingSlot).GetMethod("OnSetText"), null, Hook("SetTitle"));
            harmony.Patch(typeof(CreatureObserveInfoModel).GetMethod("GetObservationLevel"), null, Hook("Observation"));
            installed = true;
        }

        private static HarmonyMethod Hook(string name)
        {
            return new HarmonyMethod(typeof(ZombieDossier).GetMethod(name));
        }

        public static void OnChange(CreatureInfoWindow __instance)
        {
            if (__instance.CurrentMetaId != CreatureId)
                Detach(__instance.caretakingRoot);
        }

        private static void Detach(CreatureInfoCaretakingRoot root)
        {
            if (root == null) return;
            var rows = root.GetComponent<ZombieDossierRows>();
            if (rows != null) rows.Detach(root);
        }

        public static void Prepare(CreatureInfoCaretakingRoot __instance)
        {
            PrepareFor(__instance, __instance.MetaInfo);
        }

        public static void PrepareModel(CreatureInfoCaretakingRoot __instance, CreatureModel creature)
        {
            PrepareFor(__instance, creature.metaInfo);
        }

        private static void PrepareFor(CreatureInfoCaretakingRoot root, CreatureTypeInfo meta)
        {
            if (meta == null || meta.id != CreatureId) { Detach(root); return; }
            var table = meta.specialSkillTable ?? CreatureTypeList.instance.GetSkillTipData(meta.id);
            if (table == null || table.descList.Count <= root.slots.Count) return;
            var rows = root.GetComponent<ZombieDossierRows>() ?? root.gameObject.AddComponent<ZombieDossierRows>();
            rows.Attach(root, table.descList.Count);
        }

        public static void InitializeExtras(CreatureInfoCaretakingRoot __instance)
        {
            Initialize(__instance, null);
        }

        public static void InitializeModelExtras(CreatureInfoCaretakingRoot __instance, CreatureModel creature)
        {
            Initialize(__instance, creature);
        }

        private static void Initialize(CreatureInfoCaretakingRoot root, CreatureModel creature)
        {
            var rows = root.GetComponent<ZombieDossierRows>();
            if (rows == null || !rows.Attached) return;
            // The native window built its controller list at scene start, before these rows existed.
            foreach (var slot in rows.Extras)
                if (creature == null) slot.Initialize(); else slot.Initialize(creature);
            LayoutRebuilder.ForceRebuildLayoutImmediate(root.listParent);
        }

        public static void SetTitle(CreatureInfoCaretakingSlot __instance)
        {
            var window = CreatureInfoWindow.CurrentWindow;
            if (window == null || window.CurrentMetaId != CreatureId) return;
            int index = window.caretakingRoot.GetIndex(__instance);
            if (index < 0 || index >= Numerals.Length) return;
            string title = LocalizeTextDataModel.instance.GetText("CreatureInfo_CareTakingSlot") + " " + Numerals[index];
            __instance.Title.text = title;
            __instance.Open.SetAreaText(title);
        }

        public static void Observation(CreatureObserveInfoModel __instance, ref int __result)
        {
            if (__instance.creatureTypeId != CreatureId || __result == 0) return;
            // The native score already withholds the management point while a stock row is locked.
            ObserveRegion region;
            foreach (string key in CreatureModel.careTakingRegion)
                if (__instance.GetObserveRegion(key, out region) && !region.isObserved) return;
            for (int i = 7; i < Numerals.Length; i++)
                if (__instance.GetObserveRegion("care_" + i, out region) && !region.isObserved)
                {
                    __result--;
                    return;
                }
        }
    }

    internal sealed class ZombieDossierRows : MonoBehaviour
    {
        internal readonly List<CreatureInfoCaretakingSlot> Extras = new List<CreatureInfoCaretakingSlot>();
        internal bool Attached { get; private set; }
        private float originalHeight;
        private bool resized;

        internal void Attach(CreatureInfoCaretakingRoot root, int count)
        {
            var slots = root.slots;
            int first = slots.Count;
            var last = slots[first - 1];
            var list = root.listParent;
            var layout = last.transform.parent.GetComponent<LayoutGroup>();
            Vector2 stride = last.RectTransform.anchoredPosition - slots[first - 2].RectTransform.anchoredPosition;
            if (Mathf.Abs(stride.y) < 1f)
                stride = new Vector2(0f, -last.RectTransform.rect.height);
            while (slots.Count < count)
            {
                int index = slots.Count;
                if (Extras.Count <= index - first)
                    Extras.Add(UnityEngine.Object.Instantiate(last, last.transform.parent, false));
                var slot = Extras[index - first];
                slot.SetArea("care_" + index);
                slot.Open.UniqueBlockedText = true;
                if (layout == null || !layout.enabled)
                    slot.RectTransform.anchoredPosition = last.RectTransform.anchoredPosition + stride * (index - first + 1);
                slots.Add(slot);
            }
            var fitter = list.GetComponent<ContentSizeFitter>();
            resized = fitter == null || !fitter.enabled || fitter.verticalFit == ContentSizeFitter.FitMode.Unconstrained;
            if (resized)
            {
                originalHeight = list.rect.height;
                list.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, originalHeight + Mathf.Abs(stride.y) * (count - first));
            }
            Attached = true;
        }

        internal void Detach(CreatureInfoCaretakingRoot root)
        {
            if (!Attached) return;
            foreach (var slot in Extras)
            {
                root.slots.Remove(slot);
                slot.gameObject.SetActive(false);
            }
            if (resized) root.listParent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, originalHeight);
            Attached = false;
        }
    }
}
