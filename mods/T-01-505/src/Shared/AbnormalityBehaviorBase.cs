using System.Collections.Generic;

namespace AbnormalityTemplate
{
    /// <summary>
    /// Replaceable behaviour layer. A special ability can live in a subclass and override only
    /// the lifecycle hooks it needs.
    /// </summary>
    public abstract class AbnormalityBehaviorBase
    {
        protected TemplateCreatureBase Owner { get; private set; }

        protected CreatureModel Model
        {
            get { return Owner.TemplateModel; }
        }

        protected CreatureUnit ViewUnit
        {
            get { return Owner.ViewUnit; }
        }

        public void Initialize(TemplateCreatureBase owner)
        {
            Owner = owner;
            Configure();
            OnInitialized();
        }

        protected virtual void Configure()
        {
        }

        protected virtual void OnInitialized()
        {
        }

        public virtual void OnStageStart()
        {
        }

        public virtual void OnViewInit(CreatureUnit creatureUnit)
        {
        }

        public virtual void OnFixedUpdate(CreatureModel creatureModel, float deltaTime)
        {
        }

        public virtual void OnEnterRoom(UseSkill useSkill)
        {
        }

        public virtual void OnReleaseWork(UseSkill useSkill)
        {
        }

        public virtual void OnFinishWork(UseSkill useSkill)
        {
        }

        public virtual void OnTakeDamage(UnitModel attacker, DamageInfo damage, float damageAmount)
        {
        }

        public virtual void OnReturn()
        {
        }

        public virtual void OnSuppressed()
        {
        }

        public virtual void OnUniqueEscape()
        {
        }

        public virtual void SaveData(Dictionary<string, object> data)
        {
        }

        public virtual void LoadData(Dictionary<string, object> data)
        {
        }

        public virtual void OnStageEnd()
        {
        }
    }
}
