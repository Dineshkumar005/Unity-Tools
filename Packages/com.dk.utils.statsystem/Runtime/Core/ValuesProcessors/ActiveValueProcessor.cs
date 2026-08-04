using Dk_Utils.Attributes;
using Dk_Utils.Tools.Scheduling;
using System.Collections.Generic;
using UnityEngine;
using static Dk_Utils.StatSystem.ActiveStatModifier;

namespace Dk_Utils.StatSystem {

    [System.Serializable]
    public partial class ActiveValueProcessor : ValueProcessor {
        public enum ProcessMode {
            Always,
            GreaterOrEqualToZero,
            LessThanZero
        }

        #region fields

        public float duration = 1f;

        [ReadOnly]
        public float timeLeft;
        public ProcessMode processMode = ProcessMode.Always;

        private Handle updateTask;

        #endregion


        #region ctors

        public ActiveValueProcessor() { }

        public ActiveValueProcessor(string name, string statName, float value, ValueType valueType, StatusType category, int order, object source, float duration, ProcessMode processMode = ProcessMode.Always) {
            this.name = name;
            this.statsName = statName;
            this.value = value;
            this.valueType = valueType;
            this.category = category;
            this.source = source;
            this.duration = duration;
            this.order = order;
            this.processMode = processMode;
        }

        public ActiveValueProcessor(string name, string statName, float value, ValueType valueType, StatusType category, object source, float duration, ProcessMode processMode = ProcessMode.Always) :
            this(name, statName, value, valueType, category, (int)valueType, source, duration, processMode) {
        }

        #endregion

        #region cloning

        protected override void UpdateClone(Modifier clone) {
            if (clone == null) {
                return;
            }

            base.UpdateClone(clone);
            if (clone is ActiveValueProcessor modifier) {
                modifier.updateTask = null;
                modifier.timeLeft = 0;
            }
        }

        #endregion

        #region life-cycle

        public override void Enable() {
            active = true;
            updateTask = Scheduler.Start(Update());
        }

        public IEnumerator<Awaiter> Update() {
            var waitForEOF = new Scheduler.WaitForEndOfFrame();
            timeLeft = duration;
            bool isInfinite = duration == -1;

            while (isInfinite || timeLeft > 0) {
                waitForEOF.Reset();
                yield return waitForEOF;
                timeLeft -= Time.deltaTime;
            }
            Disable();

        }

        public override void Reset() {
            active = false;

            if (updateTask != null) {
                updateTask.Stop();
                updateTask = null;
            }
        }

        public override float Calculate(float currenValue, float originalValue, float baseValue) {
            switch (processMode) {
                case ProcessMode.Always:
                    break;
                case ProcessMode.GreaterOrEqualToZero:
                    if (originalValue < 0) {
                        return currenValue;
                    }
                    break;
                case ProcessMode.LessThanZero:
                    if (originalValue >= 0) {
                        return currenValue;
                    }
                    break;
            }

            return base.Calculate(currenValue, originalValue, baseValue);
        }

        public override void Disable() {
            OnExpire();
            Reset();
        }

        #endregion


        #region data

        [System.Serializable]
        public partial struct ActiveProcessData : IModifierData{
            public ulong id;
            public float timeLeft;

            public ulong GetID() {
                return id;
            }
        }

        public override IModifierData GetModifierData() {
            return new ActiveProcessData() {
                id = ID,
                timeLeft = timeLeft
            };
        }

        public override IModifierData GetEmptyData() {
            return new ActiveProcessData();
        }
        public override void ApplyData(IModifierData modifierData) {
            if (modifierData is ActiveModifierData data) {
                timeLeft = data.timeLeft;
            }
        }


        #endregion

    }
}
