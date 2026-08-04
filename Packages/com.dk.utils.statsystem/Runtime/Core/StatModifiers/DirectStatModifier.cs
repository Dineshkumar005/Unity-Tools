using Dk_Utils.Tools.Scheduling;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;


namespace Dk_Utils.StatSystem {
    [System.Serializable]
    public partial class DirectStatModifier : StatModifier {

        #region fields

        public bool interpolate = false;
        public float duration = 0;
        public float timeLeft = 0;

        private Handle updateTask;
        public bool isValueCalculated = false;
        public float calculatedValue = 0;

        #endregion

        #region ctors

        public DirectStatModifier() : base(true) { }

        public DirectStatModifier(string name, string statName, float value, ValueType valueType, StatusType category, int order, object source) : base(true) {
            this.name = name;
            this.statsName = statName;
            this.value = value;
            this.valueType = valueType;
            this.category = category;
            this.source = source;
            this.order = order;
        }

        public DirectStatModifier(string name, string statName, float value, ValueType valueType, StatusType category, object source) :
            this(name, statName, value, valueType, category, (int)valueType, source) {
        }

        #endregion

        #region cloning

        protected override void UpdateClone(Modifier clone) {
            base.UpdateClone(clone);

            if (clone is DirectStatModifier modifier) {
                modifier.timeLeft = 0;
                modifier.isValueCalculated = false;
                modifier.calculatedValue = 0;
                modifier.updateTask = null;
            }
        }

        #endregion

        #region life-cycle

        public override void Enable() {
            base.Enable();

            if (interpolate) {
                timeLeft = duration;

                if (updateTask != null) {
                    updateTask.Stop();
                }

                updateTask = Scheduler.Start(UpdateAsync());
            }
            else {
                SetDirty();
                Disable();
            }

        }

        protected virtual IEnumerator<Awaiter> UpdateAsync() {
            float rate = value / duration;
            float startTime = Time.realtimeSinceStartup;
            while (timeLeft >= 0) {
                SetDirty();
                timeLeft -= Time.deltaTime;
                yield return null;
            }

            Disable();
        }

        public override void Disable() {
            Reset();
            if (interpolate || updateTask != null) {
                updateTask.Stop();
                updateTask = null;
            }

            //cancellationTokenSource.Cancel();
            OnExpire();
        }

        public override float Calculate(float currenValue, float baseValue) {
            if (interpolate) {
                if (!isValueCalculated) {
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
            isValueCalculated = false;
            calculatedValue = 0;
            timeLeft = duration;

            if(updateTask != null) {
                updateTask.Stop();
                updateTask = null;
            }

            base.Reset();
        }

        #endregion

        #region data

        [System.Serializable]
        public partial struct DirectModifierData : IModifierData {
            public ulong id;
            public float timeLeft;
            public bool isValueCalculated;
            public float calculatedValue;

            public ulong GetID() {
                return id;
            }
        }

        public override IModifierData GetModifierData() {
            return new DirectModifierData() {
                id = ID,
                timeLeft = timeLeft,
                isValueCalculated = isValueCalculated,
                calculatedValue = calculatedValue
            };
        }

        public override IModifierData GetEmptyData() {
            return new DirectModifierData();
        }

        public override void ApplyData(IModifierData modifierData) {
            if (modifierData is DirectModifierData data) {
                timeLeft = data.timeLeft;
                isValueCalculated= data.isValueCalculated;
                calculatedValue = data.calculatedValue;
            }
        }

        #endregion

    }
}