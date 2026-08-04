using Dk_Utils.Tools.Scheduling;
using System.Collections.Generic;
using UnityEngine;
using static Dk_Utils.StatSystem.ActiveStatModifier;

namespace Dk_Utils.StatSystem {
    [System.Serializable]
    public partial class CycleStatModifier : StatModifier {

        #region fields

        public float cycleTime;
        public float cycleTimeLeft;
        public bool isActive;
        public float duration;
        public float timeLeft;
        private Handle updateTask;

        #endregion

        #region ctor

        public CycleStatModifier() : base(true) { }

        public CycleStatModifier(string name, string statName, ValueType valueType, StatusType category, int order, object source, bool isActive, float duration, float cycleTime) : base(true) {
            this.name = name;
            this.statsName = statName;
            this.valueType = valueType;
            this.category = category;
            this.source = source;
            this.isActive = isActive;
            this.duration = duration;
            this.cycleTime = cycleTime;
            this.order = order;
        }

        public CycleStatModifier(string name, string statName, ValueType valueType, StatusType category, object source, bool isActive, float duration, float cycleTime) :
            this(name, statName, valueType, category, (int)valueType, source, isActive, duration, cycleTime) {
        }

        #endregion

        #region cloning

        protected override void UpdateClone(Modifier clone) {
            base.UpdateClone(clone);

            if (clone is CycleStatModifier modifier) {
                modifier.timeLeft = 0;
                modifier.cycleTimeLeft = 0;
                modifier.updateTask = null;
            }
        }

        #endregion

        #region life-cycle

        public override void Enable() {
            base.Enable();
            updateTask = Scheduler.Start(Update());
        }

        public IEnumerator<Awaiter> Update() {
            var waitForEOF = new Scheduler.WaitForEndOfFrame();

            if (isActive) {
                timeLeft = duration;
                bool isInfinite = duration == -1;
                cycleTimeLeft = 0;

                while (isInfinite || timeLeft > 0) {
                    if (cycleTimeLeft <= 0) {
                        cycleTimeLeft = cycleTime;
                        SetDirty();
                    }

                    yield return waitForEOF;
                    timeLeft -= Time.deltaTime;
                    cycleTimeLeft -= Time.deltaTime;
                }
                Disable();
            }
            else {
                cycleTimeLeft = 0;
                while (true) {
                    if (cycleTimeLeft <= 0) {
                        cycleTimeLeft = cycleTime;
                        SetDirty();
                    }
                    yield return waitForEOF;
                    cycleTimeLeft -= Time.deltaTime;
                }
            }
        }

        public override void Reset() {
            timeLeft = duration;
            cycleTimeLeft = 0;

            if (updateTask != null) {
                updateTask.Stop();
                updateTask = null;
            }

            base.Reset();
        }

        public override void Disable() {
            OnExpire();
            Reset();
        }

        #endregion

        #region data

        [System.Serializable]
        public partial struct CycleModifierData : IModifierData {
            public ulong id;
            public float cycleTimeLeft;
            public float timeLeft;

            public ulong GetID() {
                return id;
            }
        }

        public override IModifierData GetModifierData() {
            return new CycleModifierData() {
                id = ID,
                cycleTimeLeft = cycleTimeLeft,
                timeLeft = timeLeft
            };
        }

        public override IModifierData GetEmptyData() {
            return new CycleModifierData();
        }

        public override void ApplyData(IModifierData modifierData) {
            if (modifierData is CycleModifierData data) {
                timeLeft = data.timeLeft;
                cycleTimeLeft = data.cycleTimeLeft;
            }
        }

        #endregion

    }
}