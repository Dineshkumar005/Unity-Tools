using System.Threading;
using System.Threading.Tasks;
using UnityEngine;


namespace Dk_Utils.Stats
{
    [System.Serializable]
    public class DirectStatModifier : StatModifier
    {
        public bool interpolate = false;
        public float duration = 0;
        public float timeLeft = 0;

        private Awaitable updateTask;
        private CancellationTokenSource cancellationTokenSource;
        public bool isValueCalculated = false;
        public float calculatedValue = 0;

        public DirectStatModifier() : base(true) { }

        public DirectStatModifier(string name, string statName, StatModifierValueType valueType, StatModifierCategory category, int order, object source) : base(true) {
            this.name = name;
            this.statsName = statName;
            this.valueType = valueType;
            this.category = category;
            this.source = source;
            this.order = order;
        }

        public DirectStatModifier(string name, string statName, StatModifierValueType valueType, StatModifierCategory category, object source) :
            this(name, statName, valueType, category, (int)valueType, source) {
        }

        public override void Enable() {
            active = true;
            if (interpolate) {
                timeLeft = duration;

                if(cancellationTokenSource != null) {
                    cancellationTokenSource?.Cancel();
                    cancellationTokenSource?.Dispose();
                }

                cancellationTokenSource = new CancellationTokenSource();
                updateTask = UpdateAsync();
            }
            else {
                OnDirty?.Invoke(this);
                Disable();
            }

        }

        public virtual async Awaitable UpdateAsync() {
            float rate = value/duration;
            float startTime = Time.realtimeSinceStartup;
            while (timeLeft >= 0 && !cancellationTokenSource.Token.IsCancellationRequested) {
                OnDirty?.Invoke(this);
                await Awaitable.NextFrameAsync(cancellationTokenSource.Token);
                timeLeft -= Time.deltaTime;
            }
            Debug.Log(Time.realtimeSinceStartup - startTime);
            Disable();
        }

        public override void Disable() {
            Reset();
            if (interpolate) {
                updateTask.Cancel();
            }

            //cancellationTokenSource.Cancel();
            OnExpired?.Invoke(this);
        }

        public override float Calculate(float currenValue, float baseValue) {
            if (interpolate) {
                if(!isValueCalculated) {
                    calculatedValue = base.Calculate(currenValue, baseValue) - currenValue;
                    isValueCalculated = true;
                }
                return currenValue + (calculatedValue / duration) * Time.deltaTime;
            }
            else {
                return base.Calculate(currenValue, baseValue);
            }
        }

        public override void Reset() {
            active = false;
            isValueCalculated = false;
            calculatedValue = 0;
            timeLeft = duration;
        }
    }
}