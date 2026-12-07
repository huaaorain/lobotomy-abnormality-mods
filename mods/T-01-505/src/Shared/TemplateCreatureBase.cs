using System.Collections.Generic;

namespace AbnormalityTemplate
{
    /// <summary>
    /// Stable adapter between Lobotomy Corporation callbacks and replaceable behaviour code.
    /// New abnormalities should normally derive from this class, not override CreatureBase directly.
    /// </summary>
    public abstract class TemplateCreatureBase : CreatureBase
    {
        private AbnormalityBehaviorBase behavior;
        private Dictionary<string, object> pendingData;

        public CreatureUnit ViewUnit { get; private set; }

        internal CreatureModel TemplateModel
        {
            get { return model; }
        }

        protected abstract AbnormalityBehaviorBase CreateBehavior();

        public override void OnInit()
        {
            base.OnInit();
            behavior = CreateBehavior();
            behavior.Initialize(this);

            if (pendingData != null)
            {
                behavior.LoadData(pendingData);
            }
        }

        public override void OnStageStart()
        {
            base.OnStageStart();
            if (behavior != null)
            {
                behavior.OnStageStart();
            }
        }

        public override void OnViewInit(CreatureUnit creatureUnit)
        {
            base.OnViewInit(creatureUnit);
            ViewUnit = creatureUnit;
            if (behavior != null)
            {
                behavior.OnViewInit(creatureUnit);
            }
        }

        public override void OnFixedUpdate(CreatureModel creatureModel)
        {
            base.OnFixedUpdate(creatureModel);
            if (behavior != null)
            {
                // Use the running build's step and cap a pathological frame.
                float deltaTime = UnityEngine.Mathf.Min(
                    UnityEngine.Time.deltaTime,
                    0.25f);
                behavior.OnFixedUpdate(creatureModel, deltaTime);
            }
        }

        public override void OnEnterRoom(UseSkill useSkill)
        {
            base.OnEnterRoom(useSkill);
            if (behavior != null)
            {
                behavior.OnEnterRoom(useSkill);
            }
        }

        public override void OnReleaseWork(UseSkill useSkill)
        {
            base.OnReleaseWork(useSkill);
            if (behavior != null)
            {
                behavior.OnReleaseWork(useSkill);
            }
        }

        public override void OnFinishWork(UseSkill useSkill)
        {
            base.OnFinishWork(useSkill);
            if (behavior != null)
            {
                behavior.OnFinishWork(useSkill);
            }
        }

        public override void OnTakeDamage(UnitModel attacker, DamageInfo damage, float damageAmount)
        {
            base.OnTakeDamage(attacker, damage, damageAmount);
            if (behavior != null)
            {
                behavior.OnTakeDamage(attacker, damage, damageAmount);
            }
        }

        public override void OnReturn()
        {
            base.OnReturn();
            if (behavior != null)
            {
                behavior.OnReturn();
            }
        }

        public override void OnSuppressed()
        {
            base.OnSuppressed();
            if (behavior != null)
            {
                behavior.OnSuppressed();
            }
        }

        public override void UniqueEscape()
        {
            base.UniqueEscape();
            if (behavior != null)
            {
                behavior.OnUniqueEscape();
            }
        }

        public override Dictionary<string, object> GetSaveData()
        {
            Dictionary<string, object> data = base.GetSaveData();
            if (data == null)
            {
                data = new Dictionary<string, object>();
            }
            if (behavior != null)
            {
                behavior.SaveData(data);
            }
            return data;
        }

        public override void LoadData(Dictionary<string, object> data)
        {
            base.LoadData(data);
            pendingData = data;
            if (behavior != null)
            {
                behavior.LoadData(data);
            }
        }

        public override void OnStageEnd()
        {
            if (behavior != null)
            {
                behavior.OnStageEnd();
            }
            ViewUnit = null;
            base.OnStageEnd();
        }
    }
}
