using Spine;
using Spine.Unity;
using UnityEngine;

// BaseMod resolves the component by the name after "Custom/" in the stat XML.
public sealed class ZombieAnim : CreatureAnimScript
{
    internal bool hiddenByDeath;
    internal ChildCreatureUnit broodView;

    protected override void LateUpdate()
    {
        base.LateUpdate();
        if (broodView == null || broodView.escapeRisk == null)
            return;
        var child = broodView.model as ChildCreatureModel;
        if (child == null || child.parent == null || child.parent.observeInfo == null)
            return;
        var parent = child.parent;
        broodView.escapeRisk.color = parent.observeInfo.GetObserveState("stat")
            ? UIColorManager.instance.GetRiskColor(CreatureTypeInfo.GetRiskLevelStringToEnum(parent.metaInfo.riskLevelForce))
            : Color.white;
    }
}

namespace AbnormalityTemplate
{
    internal enum ZombieMotion { Idle, Walk, Bite }

    internal sealed class ZombieVisual
    {
        private CreatureAnimScript view;
        private SkeletonAnimation skeleton;
        private TrackEntry track;
        private string variant;
        private ZombieMotion motion;

        public void Clear()
        {
            view = null;
            skeleton = null;
            track = null;
            variant = null;
        }

        public void Update(CreatureUnit unit, string nextVariant, ZombieMotion nextMotion,
                           float deltaTime, float biteProgress = -1f)
        {
            CreatureAnimScript nextView = unit == null ? null : unit.animTarget;
            if (nextView == null)
            {
                Clear();
                return;
            }
            if (nextView != view)
            {
                Clear();
                view = nextView;
                var zombieAnim = view as ZombieAnim;
                if (zombieAnim != null)
                    zombieAnim.broodView = unit as ChildCreatureUnit;
                skeleton = view.GetComponent<SkeletonAnimation>();
            }
            if (skeleton == null || skeleton.state == null)
                return;

            var zombie = view as ZombieAnim;
            if (zombie != null && zombie.hiddenByDeath && unit.model != null &&
                unit.model.state != CreatureState.SUPPRESSED &&
                unit.model.state != CreatureState.SUPPRESSED_RETURN && unit.model.hp > 0)
                ZombieEffects.Restore(unit.model);

            if (track == null || nextVariant != variant || nextMotion != motion)
            {
                float phase = 0f;
                if (track != null && nextMotion == motion && track.Animation.Duration > 0f)
                    phase = track.AnimationTime / track.Animation.Duration;
                track = skeleton.state.SetAnimation(0, nextMotion + "_" + nextVariant,
                                                    nextMotion != ZombieMotion.Bite);
                track.MixDuration = 0f;
                track.TimeScale = 0f;
                track.TrackTime = phase * track.Animation.Duration;
                variant = nextVariant;
                motion = nextMotion;
            }
            // The gameplay clock owns the bite. A skin change at impact cannot replay it.
            if (motion == ZombieMotion.Bite && biteProgress >= 0f)
                track.TrackTime = Mathf.Clamp01(biteProgress) * track.Animation.Duration;
            else
                track.TrackTime += deltaTime;
        }
    }
}
