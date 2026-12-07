using Spine;
using Spine.Unity;
using UnityEngine;

namespace AbnormalityTemplate
{
    internal static class ZombieEffects
    {
        private static ZombieAnim GetView(CreatureModel model)
        {
            if (model == null)
                return null;
            var child = model as ChildCreatureModel;
            CreatureUnit unit = child == null ? model.Unit : child.Unit;
            return unit == null ? null : unit.animTarget as ZombieAnim;
        }

        public static void Teleport(CreatureModel model, Vector3 position)
        {
            var view = GetView(model);
            if (view == null)
                return;
            // Model positions carry map X/Y; the view supplies the scene's render depth.
            position.z = view.transform.position.z;
            Play(view, "Teleport", position);
        }

        public static void Death(CreatureModel model, string variantKey)
        {
            var view = GetView(model);
            if (view == null || view.hiddenByDeath)
                return;
            if (Play(view, "Death_" + variantKey, view.transform.position))
            {
                view.hiddenByDeath = true;
                view.GetComponent<MeshRenderer>().enabled = false;
            }
        }

        public static void Restore(CreatureModel model)
        {
            var view = GetView(model);
            if (view == null || !view.hiddenByDeath)
                return;
            view.GetComponent<MeshRenderer>().enabled = true;
            view.hiddenByDeath = false;
        }

        private static bool Play(ZombieAnim view, string name, Vector3 position)
        {
            return Create(view, name, position, false) != null;
        }

        internal static SkeletonAnimation BeginMist(CreatureModel owner)
        {
            var view = GetView(owner);
            return view == null ? null : Create(view, "Fog", view.transform.position, true);
        }

        private static SkeletonAnimation Create(ZombieAnim view, string name, Vector3 position, bool loop)
        {
            var source = view.GetComponent<SkeletonAnimation>();
            if (source == null || source.skeleton == null || source.skeletonDataAsset == null)
                return null;
            var clip = source.skeleton.Data.FindAnimation(name);
            if (clip == null)
                return null;
            // A standalone renderer shares the loaded atlas and survives the unit being
            // hidden or removed. Its mesh buffers are disposed by SkeletonRenderer.
            var effect = SkeletonAnimation.NewSkeletonAnimationGameObject(source.skeletonDataAsset);
            effect.gameObject.name = "PVZZombie " + name;
            effect.gameObject.AddComponent<ZombieStageObjects>();
            effect.gameObject.layer = view.gameObject.layer;
            effect.transform.position = position;
            effect.transform.rotation = view.transform.rotation;
            effect.transform.localScale = view.transform.lossyScale;
            var original = view.GetComponent<MeshRenderer>();
            var renderer = effect.GetComponent<MeshRenderer>();
            renderer.sortingLayerID = original.sortingLayerID;
            renderer.sortingOrder = original.sortingOrder + 1;
            effect.state.SetAnimation(0, clip, loop);
            effect.Update(0f);
            if (!loop)
                Object.Destroy(effect.gameObject, clip.Duration);
            return effect;
        }
    }
}
