using UnityEngine;

namespace AbnormalityTemplate
{
    internal sealed class ZombieForm
    {
        public readonly string Key;
        public readonly int MaxHp;
        public readonly float Speed;
        public readonly float AttackInterval;
        public readonly int DamageMin;
        public readonly int DamageMax;

        private ZombieForm(string key, int hp, float speed, float interval, int min, int max)
        {
            Key = key;
            MaxHp = hp;
            Speed = speed;
            AttackInterval = interval;
            DamageMin = min;
            DamageMax = max;
        }

        private static readonly ZombieForm[] Forms = {
            new ZombieForm("normal",   900, 3, 1.5f, 12, 20),
            new ZombieForm("cone",     1200, 3, 1.5f, 12, 20),
            new ZombieForm("bucket",   1800, 3, 1.5f, 12, 20),
            new ZombieForm("football", 2700, 4.8f, 1.5f, 30, 40),
            new ZombieForm("door",     1500, 3, 1.5f, 12, 20),
            new ZombieForm("imp",       480,7.2f, 1f, 8, 16),
            new ZombieForm("bungee",   1200, 0, 0f, 0, 0),
            new ZombieForm("ice_car",  1800, 1.8f, 0f, 0, 0),
            new ZombieForm("dolphin",  600, 4.2f, 1.5f, 8, 16),
            new ZombieForm("lifebuoy", 600, 3, 1.5f, 8, 16),
            new ZombieForm("clown",    900, 0, 0f, 0, 0),
            new ZombieForm("snorkel",  600, 3, 1.5f, 8, 16)
        };

        public float Duration { get { return Key == "imp" ? 3f : 30f; } }

        public bool CanStartAttack(float age)
        {
            // Leave enough time for both the hit and its recovery before changing skin.
            if (AttackInterval > 0f)
                return Duration - age >= ZombiePursuit.BiteDuration - 0.0001f;
            return age + 0.0001f < Duration;
        }

        public static ZombieForm Get(string key)
        {
            foreach (ZombieForm form in Forms)
                if (form.Key == key)
                    return form;
            return Forms[0];
        }

        public static ZombieForm RandomOther(string current, bool allowImp)
        {
            ZombieForm chosen;
            do
                chosen = Forms[Random.Range(0, Forms.Length)];
            while (chosen.Key == current || (!allowImp && chosen.Key == "imp"));
            return chosen;
        }

        public void Apply(CreatureModel model, bool fullHealth)
        {
            float fraction = fullHealth ? 1f : Mathf.Clamp01(model.hp / Mathf.Max(1, model.maxHp));
            model.baseMaxHp = MaxHp;
            model.hp = model.maxHp * fraction;
            ChildCreatureModel child = model as ChildCreatureModel;
            if (child != null)
                child.SetSpeed(Speed);
            else
                model.movementScale = Speed / model.metaInfo.speed;
        }

        public bool BlocksHit(CreatureModel model, UnitModel attacker)
        {
            if (Key != "door")
                return false;
            // Only a source positioned behind the shield can damage this form.
            if (attacker == null || attacker == model || attacker.GetMovableNode() == null ||
                (attacker.GetMovableNode().currentNode == null && attacker.GetMovableNode().currentEdge == null))
                return true;
            return ZombiePursuit.IsFrontalHit(model, attacker);
        }
    }
}
