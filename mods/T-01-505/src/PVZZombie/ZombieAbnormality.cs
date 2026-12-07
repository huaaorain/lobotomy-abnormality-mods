using System.Collections.Generic;
using UnityEngine;

namespace AbnormalityTemplate
{
    public class ZombieAbnormality : TemplateCreatureBase
    {
        private readonly ZombieBehavior zombie = new ZombieBehavior();
        private readonly List<ChildCreatureModel> broodStep = new List<ChildCreatureModel>();

        public override void OnFixedUpdate(CreatureModel creature)
        {
            if (!zombie.StageActive)
                return;
            base.OnFixedUpdate(creature);
            // The game's shared notice loop aborts on the first throwing listener.
            // Tick this source's offspring from its model instead, using the full
            // native child step for command queues, delays, animation and movement.
            broodStep.AddRange(creature.GetAliveChilds());
            try
            {
                foreach (ChildCreatureModel child in broodStep)
                {
                    ZombieBrood brood = child.script as ZombieBrood;
                    if (brood != null && brood.OwnerDrivesUpdates && !child.destroied && !brood.Frozen)
                        child.OnFixedUpdate();
                }
            }
            finally
            {
                broodStep.Clear();
            }
        }

        public override void OnInit()
        {
            base.OnInit();
            ZombieIdentity.Install();
            ZombieFogDamage.Install();
        }

        public override void OnStageRelease()
        {
            // Restart, title and checkpoint use Release without running the normal day-end hook.
            zombie.OnStageEnd();
            base.OnStageRelease();
        }

        internal bool OutbreakActive { get { return model != null &&
            zombie.StageActive && (model.state == CreatureState.ESCAPE || zombie.BroodActive); } }

        internal void Incubate(WorkerModel worker, MovableObjectNode position)
        {
            zombie.Incubate(worker, position);
        }

        public override bool CanTakeDamage(UnitModel attacker, DamageInfo damage)
        {
            return !zombie.Form.BlocksHit(model, attacker) && base.CanTakeDamage(attacker, damage);
        }

        protected override AbnormalityBehaviorBase CreateBehavior()
        {
            return zombie;
        }

        // These two game hooks run in order for each PE box. A failed roll skips
        // ForcelySuccess. Roll once so staff bonuses cannot turn 0% into a success.
        public override bool ForcelyFail(UseSkill skill)
        {
            if (!HasFixedChance(skill))
            {
                return base.ForcelyFail(skill);
            }
            float chance = model.GetWorkSuccessProb(skill.agent, skill.skillTypeInfo);
            return chance <= 0f || Random.value >= chance;
        }

        public override bool ForcelySuccess(UseSkill skill)
        {
            return HasFixedChance(skill) || base.ForcelySuccess(skill);
        }

        private static bool HasFixedChance(UseSkill skill)
        {
            long type = WorkTypeIds.From(skill);
            return skill != null && skill.agent != null &&
                   (type == WorkTypeIds.Instinct || type == WorkTypeIds.Insight ||
                    type == WorkTypeIds.Attachment || type == WorkTypeIds.Repression);
        }
    }

    internal sealed class ZombieBehavior : AbnormalityBehaviorBase
    {
        private const float DoorWait = 2f;
        private const float IncubationSeconds = 8f;
        private const float CollapseSeconds = 2f;
        private sealed class Infection
        {
            public WorkerModel Worker;
            public MovableObjectNode Position;
            public float Due;
        }
        private readonly Queue<Infection> infections = new Queue<Infection>();
        private readonly ZombieFog fog = new ZombieFog();
        // A contained source can still have live offspring after instinct dispels the fog.
        internal bool BroodActive { get; private set; }
        internal bool StageActive { get; private set; }
        private float breachClock;
        private float collapseRemaining;
        private readonly TimedQliphothCounter counter =
            new TimedQliphothCounter(3, 3, secondsAtThree: 90f, secondsAtTwo: 60f, secondsAtOne: 45f);
        private readonly ZombieVisual visual = new ZombieVisual();
        private readonly ZombiePursuit pursuit = new ZombiePursuit();
        private UseSkill instinctWork;
        private ZombieForm form = ZombieForm.Get("normal");
        private float shapeTimer;
        private float doorTimer;
        private bool escaped;
        private bool atDoor;

        internal ZombieForm Form { get { return form; } }

        protected override void OnInitialized()
        {
            // A newly built or reloaded creature is visible during deployment, before StartGame.
            counter.Reset(Model);
            form.Apply(Model, true);
        }

        internal void Incubate(WorkerModel worker, MovableObjectNode position)
        {
            if (StageActive && (escaped || BroodActive) && collapseRemaining <= 0f && ZombieCorpses.Incubating.Add(worker))
                infections.Enqueue(new Infection { Worker = worker, Position = position, Due = breachClock + IncubationSeconds });
        }

        private void CancelIncubations()
        {
            while (infections.Count > 0)
                ZombieCorpses.Incubating.Remove(infections.Dequeue().Worker);
        }

        public override void OnStageStart()
        {
            ResetDailyState();
            StageActive = true;
            visual.Update(ViewUnit, form.Key, ZombieMotion.Idle, 0f);
        }

        private void ResetDailyState()
        {
            StageActive = false;
            fog.Clear();
            BroodActive = false;
            CancelIncubations();
            ZombieBrood.ClearForStage(Model);
            breachClock = 0f;
            collapseRemaining = 0f;
            instinctWork = null;
            escaped = false;
            atDoor = false;
            doorTimer = 0f;
            shapeTimer = 0f;
            pursuit.Stop(Model);
            visual.Clear();
            form = ZombieForm.Get("normal");
            // Release can also occur during deployment, before the next stage begins.
            if (Model == null || Model.metaInfo == null) return;
            Model.ClearCommand();
            if (Model.GetMovableNode() != null)
                Model.GetMovableNode().StopMoving();
            Model.ResetAttackDelay(0f);
            counter.Reset(Model);
            form.Apply(Model, true);
        }

        public override void OnViewInit(CreatureUnit unit)
        {
            visual.Clear();
            visual.Update(unit, form.Key, ZombieMotion.Idle, 0f);
        }

        public override void OnFixedUpdate(CreatureModel model, float deltaTime)
        {
            if (collapseRemaining > 0f)
            {
                collapseRemaining -= deltaTime;
                if (collapseRemaining <= 0.0001f)
                    FinishCollapse();
                return;
            }
            if (model.state == CreatureState.SUPPRESSED || model.state == CreatureState.SUPPRESSED_RETURN ||
                (model.state == CreatureState.ESCAPE && model.hp <= 0f))
                return;

            if (model.state != CreatureState.ESCAPE)
            {
                if (escaped)
                    StopPursuit();
                SyncContainmentCounter(model);
                if (counter.Value > 0 && instinctWork == null)
                    counter.Tick(model, deltaTime, null);
                if (counter.Value == 0 && !fog.Releasing)
                {
                    fog.Start(model);
                    if (fog.Releasing)
                        BroodActive = true;
                }
            }
            else if (fog.Releasing)
                fog.Dissipate();

            fog.Tick(model, deltaTime);
            if (BroodActive || model.state == CreatureState.ESCAPE)
            {
                breachClock += deltaTime;
                while (infections.Count > 0 && infections.Peek().Due <= breachClock + 0.0001f)
                {
                    var infection = infections.Dequeue();
                    ZombieCorpses.Incubating.Remove(infection.Worker);
                    if (infection.Worker.IsDead() && ZombieBrood.SpawnAt(model, infection.Position))
                        ZombieCorpses.Consume(infection.Worker, infection.Position);
                }
                if (!fog.Releasing && model.state != CreatureState.ESCAPE &&
                    infections.Count == 0 && model.GetAliveChilds().Count == 0)
                    BroodActive = false;
            }

            if (model.state == CreatureState.ESCAPE)
            {
                if (!escaped)
                    BeginEscape(model);
                if (atDoor)
                {
                    doorTimer -= deltaTime;
                    if (doorTimer <= 0.0001f)
                    {
                        if (pursuit.TryTeleport(model))
                            atDoor = false;
                        else
                            doorTimer = 0.25f;
                    }
                    visual.Update(ViewUnit, form.Key, ZombieMotion.Idle, deltaTime);
                    return;
                }
            }

            shapeTimer += deltaTime;
            bool changeDue = shapeTimer + 0.0001f >= form.Duration;
            if (escaped)
            {
                pursuit.Tick(model, form, deltaTime, form.CanStartAttack(shapeTimer));
                if (model.state != CreatureState.ESCAPE || model.hp <= 0f)
                    return;
            }
            if (changeDue && (!escaped || pursuit.BiteProgress < 0f))
            {
                form = ZombieForm.RandomOther(form.Key, true);
                shapeTimer = 0f;
                form.Apply(model, false);
                if (escaped)
                {
                    pursuit.OnShapeChanged(model, form);
                }
            }
            ZombieMotion motion = ZombieMotion.Idle;
            if (escaped && pursuit.BiteProgress >= 0f)
                motion = ZombieMotion.Bite;
            else if (escaped && model.GetMovableNode().IsMoving())
                motion = ZombieMotion.Walk;
            visual.Update(ViewUnit, form.Key, motion, deltaTime, pursuit.BiteProgress);
        }

        private void BeginEscape(CreatureModel model)
        {
            escaped = true;
            atDoor = true;
            doorTimer = DoorWait;
            shapeTimer = 0f;
            instinctWork = null;
            // Keep the visible containment form at breach unless it is the excluded imp.
            if (form.Key == "imp")
                form = ZombieForm.RandomOther(form.Key, false);
            form.Apply(model, true);
            pursuit.BeginForm(model, form);
            model.GetMovableNode().StopMoving();
            MapNode door = model.GetEntryNode();
            if (door != null)
                model.SetCurrentNode(door);
        }

        public override void OnEnterRoom(UseSkill skill)
        {
            if (StageActive && Model.currentSkill == skill && Model.state != CreatureState.ESCAPE &&
                WorkTypeIds.From(skill) == WorkTypeIds.Instinct)
            {
                instinctWork = skill;
                counter.ResetStageClock();
            }
        }

        public override void OnReleaseWork(UseSkill skill)
        {
            if (instinctWork == skill)
            {
                instinctWork = null;
            }
        }

        public override void OnFinishWork(UseSkill skill)
        {
            // The native finish callback runs before CloseWork clears currentSkill.
            if (!StageActive || skill == null || Model.currentSkill != skill) return;
            SyncContainmentCounter(Model);
            if (Model.IsEscaped())
            {
                return;
            }
            long type = WorkTypeIds.From(skill);
            if (type == WorkTypeIds.Instinct)
            {
                counter.ChangeBy(1, Model, null, true);
                if (fog.Releasing && Model.qliphothCounter > 0)
                    fog.Dissipate();
            }
            else if (type == WorkTypeIds.Attachment)
            {
                counter.ChangeBy(-1, Model, null, true);
            }
            else if (type == WorkTypeIds.Insight || type == WorkTypeIds.Repression ||
                     type == WorkTypeIds.Special)
            {
                counter.ChangeBy(-2, Model, null, true);
            }
        }

        private void SyncContainmentCounter(CreatureModel model)
        {
            if (model.qliphothCounter < 0 || counter.Value == model.qliphothCounter)
                return;
            // While mist is active, only finished instinct work can raise the displayed counter.
            if (fog.Releasing)
                model.SetQliphothCounter(counter.Value);
            else
                counter.Restore(model.qliphothCounter, 0f);
        }

        public override void OnSuppressed()
        {
            fog.Clear();
            BroodActive = false;
            if (escaped || Model.GetAliveChilds().Count > 0)
            {
                CancelIncubations();
                collapseRemaining = CollapseSeconds;
                Model.GetMovableNode().StopMoving();
                foreach (ChildCreatureModel child in Model.GetAliveChilds())
                {
                    var brood = child.script as ZombieBrood;
                    if (brood != null && !child.destroied)
                        brood.Freeze();
                }
            }
            StopPursuit();
            instinctWork = null;
        }

        private void FinishCollapse()
        {
            collapseRemaining = 0f;
            ZombieEffects.Death(Model, form.Key);
            foreach (ChildCreatureModel child in Model.GetAliveChilds().ToArray())
            {
                var brood = child.script as ZombieBrood;
                if (brood != null && brood.Frozen && !child.destroied)
                {
                    child.hp = 0f;
                    child.Suppressed();
                }
            }
        }

        public override void OnReturn()
        {
            fog.Clear();
            BroodActive = false;
            breachClock = 0f;
            if (collapseRemaining > 0f)
                FinishCollapse();
            CancelIncubations();
            StopPursuit();
            instinctWork = null;
            form = ZombieForm.Get("normal");
            shapeTimer = 0f;
            counter.Reset(Model);
            form.Apply(Model, true);
            visual.Update(ViewUnit, form.Key, ZombieMotion.Idle, 0f);
        }

        private void StopPursuit()
        {
            if (escaped)
            {
                pursuit.Stop(Model);
                escaped = false;
                atDoor = false;
            }
        }

        public override void OnStageEnd()
        {
            ResetDailyState();
        }
    }
}
