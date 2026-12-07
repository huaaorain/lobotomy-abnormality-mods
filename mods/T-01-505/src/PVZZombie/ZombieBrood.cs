using UnityEngine;

namespace AbnormalityTemplate
{
    // BaseMod instantiates this script for the parent's native child definition.
    public sealed class ZombieBrood : CreatureBase
    {
        private readonly ZombiePursuit pursuit = new ZombiePursuit();
        private readonly ZombieVisual visual = new ZombieVisual();
        private ZombieForm form = ZombieForm.Get("imp");
        private float age;
        private bool retiring;
        private ChildCreatureUnit view;
        internal bool OwnerDrivesUpdates { get; private set; }
        internal bool Frozen { get; private set; }

        internal void Freeze()
        {
            if (retiring || Frozen)
                return;
            Frozen = true;
            pursuit.Stop(model);
            model.GetMovableNode().StopMoving();
            ((ChildCreatureModel)model).SetSpeed(0f);
            // ZombieVisual advances its Spine track manually. Leaving its current
            // track untouched preserves the exact pose, including a half-finished bite.
        }

        internal static void ClearForStage(CreatureModel owner)
        {
            if (owner == null) return;
            var children = owner.GetAliveChilds();
            for (int i = children.Count - 1; i >= 0; --i)
            {
                var child = children[i];
                var brood = child == null ? null : child.script as ZombieBrood;
                if (brood == null) continue;
                // Teardown is not suppression. Disable the view and detach the model
                // immediately instead of waiting for Unity's deferred OnDestroy.
                brood.retiring = true;
                brood.OwnerDrivesUpdates = false;
                brood.pursuit.Stop(child);
                brood.visual.Clear();
                var unit = brood.view != null ? brood.view : child.Unit;
                children.RemoveAt(i);
                if (unit != null) unit.gameObject.SetActive(false);
                if (!child.destroied) child.SelfDestroy();
                if (unit != null) Object.Destroy(unit.gameObject);
            }
        }

        internal static bool SpawnAt(CreatureModel killer, MovableObjectNode deathPosition)
        {
            if (deathPosition == null || (deathPosition.currentNode == null && deathPosition.currentEdge == null))
                return false;
            return Spawn(killer, null, deathPosition);
        }

        internal static void SpawnAt(CreatureModel killer, MapNode deathNode)
        {
            if (deathNode != null)
                Spawn(killer, deathNode, null);
        }

        private static bool Spawn(CreatureModel killer, MapNode node, MovableObjectNode position)
        {
            if (killer == null)
                return false;
            ChildCreatureModel offspring = killer as ChildCreatureModel;
            CreatureModel owner = offspring == null ? killer : offspring.parent;
            var source = owner == null ? null : owner.script as ZombieAbnormality;
            if (source == null || !source.OutbreakActive)
                return false;
            // All generations belong to the containment model. Only its metadata owns
            // a child definition, and the engine clears its child collection at day end.
            long id = owner.AddChildCreatureModel();
            ChildCreatureModel child = owner.GetChildCreatureModel(id);
            ZombieBrood script = (ZombieBrood)child.script;
            Notice.instance.Remove(NoticeName.FixedUpdate, child);
            script.OwnerDrivesUpdates = true;
            script.view = child.Unit;
            child.RiskLevel = owner.metaInfo.GetRiskLevel();
            child.childMetaInfo.data.name = owner.GetUnitName();
            child.animAutoSet = false;
            if (position != null)
            {
                child.GetMovableNode().Assign(position);
                child.GetMovableNode().StopMoving();
            }
            else
                child.SetCurrentNode(node);
            child.Unit.init = true;
            child.SetActivatedState(true);
            child.Escape();
            script.form.Apply(child, true);
            script.pursuit.BeginForm(child, script.form);
            script.visual.Update(child.Unit, script.form.Key, ZombieMotion.Idle, 0f);
            return true;
        }

        public override string GetName()
        {
            return ((ChildCreatureModel)model).parent.script.GetName();
        }

        public override string GetRiskLevel()
        {
            return ((ChildCreatureModel)model).parent.script.GetRiskLevel();
        }

        public override bool CanTakeDamage(UnitModel attacker, DamageInfo dmg)
        {
            return !Frozen && !retiring && !form.BlocksHit(model, attacker) && base.CanTakeDamage(attacker, dmg);
        }

        public override void OnFixedUpdate(CreatureModel creature)
        {
            ChildCreatureModel child = (ChildCreatureModel)creature;
            if (retiring || Frozen || child.destroied)
                return;
            var source = child.parent == null ? null : child.parent.script as ZombieAbnormality;
            if (source == null || !source.OutbreakActive)
            {
                Retire(false);
                return;
            }
            if (child.state != CreatureState.ESCAPE)
                return;
            child.childMetaInfo.data.name = child.parent.GetUnitName();
            float delta = Mathf.Min(Time.deltaTime, 0.25f);
            age += delta;
            bool due = age + 0.0001f >= form.Duration;
            pursuit.Tick(child, form, delta, form.CanStartAttack(age));
            if (retiring || child.destroied || child.state != CreatureState.ESCAPE)
                return;
            if (due && pursuit.BiteProgress < 0f)
            {
                age = 0f;
                form = ZombieForm.RandomOther(form.Key, form.Key != "imp");
                form.Apply(child, false);
                pursuit.OnShapeChanged(child, form);
            }
            ZombieMotion motion = pursuit.BiteProgress >= 0f ? ZombieMotion.Bite :
                (child.GetMovableNode().IsMoving() ? ZombieMotion.Walk : ZombieMotion.Idle);
            visual.Update(view, form.Key, motion, delta, pursuit.BiteProgress);
        }

        public override void OnSuppressed()
        {
            Retire(true);
        }

        private void Retire(bool showDeath)
        {
            if (retiring)
                return;
            retiring = true;
            OwnerDrivesUpdates = false;
            pursuit.Stop(model);
            if (showDeath)
                ZombieEffects.Death(model, form.Key);
            // Let the active damage/suppression call finish before detaching its node.
            if (view != null)
                Object.Destroy(view.gameObject);
        }

        public override void OnViewDestroy()
        {
            var child = (ChildCreatureModel)model;
            retiring = true;
            visual.Clear();
            if (child.parent != null)
                child.parent.GetAliveChilds().Remove(child);
            if (child.GetMovableNode() != null)
                child.SelfDestroy();
            if (view != null)
                Object.Destroy(view.gameObject);
            view = null;
            base.OnViewDestroy();
        }
    }
}
