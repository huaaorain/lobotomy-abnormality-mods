using System;

namespace AbnormalityTemplate
{
    /// <summary>
    /// Counter value plus stage-specific inactivity timing.
    /// The default thresholds are 60s at 3, 30s at 2 and 15s at 1.
    /// </summary>
    public sealed class TimedQliphothCounter
    {
        private readonly int initialValue;
        private readonly int maximumValue;
        private readonly float[] secondsByValue;
        private int value;
        private float stageTimer;
        private bool initialized;

        public TimedQliphothCounter(int initialValue, int maximumValue)
            : this(initialValue, maximumValue, 60f, 30f, 15f)
        {
        }

        public TimedQliphothCounter(int initialValue, int maximumValue,
                                    float secondsAtThree, float secondsAtTwo, float secondsAtOne)
        {
            secondsByValue = new[] { 0f, secondsAtOne, secondsAtTwo, secondsAtThree };
            this.initialValue = initialValue;
            this.maximumValue = maximumValue;
            value = initialValue;
        }

        public int Value
        {
            get { return value; }
        }

        public float StageTimer
        {
            get { return stageTimer; }
        }

        public void Initialize(CreatureModel model)
        {
            if (!initialized)
            {
                value = initialValue;
                stageTimer = 0.0f;
                initialized = true;
            }
            ApplyToModel(model);
        }

        public void Reset(CreatureModel model)
        {
            value = initialValue;
            stageTimer = 0.0f;
            initialized = true;
            ApplyToModel(model);
        }

        public void ResetStageClock()
        {
            stageTimer = 0.0f;
        }

        public void Tick(CreatureModel model, float deltaTime, Action onZero)
        {
            if (value <= 0 || deltaTime <= 0.0f)
            {
                return;
            }

            float limit = value < secondsByValue.Length ? secondsByValue[value] : 0f;
            if (limit <= 0.0f)
            {
                return;
            }

            stageTimer += deltaTime;
            if (stageTimer >= limit)
            {
                SetValue(value - 1, model, onZero);
            }
        }

        public void ChangeBy(
            int delta,
            CreatureModel model,
            Action onZero,
            bool resetStageClock)
        {
            if (resetStageClock)
            {
                stageTimer = 0.0f;
            }
            SetValue(value + delta, model, onZero);
        }

        public void Restore(int savedValue, float savedTimer)
        {
            value = Clamp(savedValue);
            stageTimer = savedTimer < 0.0f ? 0.0f : savedTimer;
            initialized = true;
        }

        private void SetValue(int newValue, CreatureModel model, Action onZero)
        {
            int previous = value;
            value = Clamp(newValue);
            stageTimer = 0.0f;
            ApplyToModel(model);

            if (previous > 0 && value == 0 && onZero != null)
            {
                onZero();
            }
        }

        private int Clamp(int candidate)
        {
            if (candidate < 0)
            {
                return 0;
            }
            if (candidate > maximumValue)
            {
                return maximumValue;
            }
            return candidate;
        }

        private void ApplyToModel(CreatureModel model)
        {
            if (model != null)
            {
                model.SetQliphothCounter(value);
            }
        }

    }
}
