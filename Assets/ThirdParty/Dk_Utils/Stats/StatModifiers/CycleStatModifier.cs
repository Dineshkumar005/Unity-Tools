using UnityEngine;
using Dk_Utils.Tools.Scheduling;
using System.Collections.Generic;

namespace Dk_Utils.StatSystem {
    [System.Serializable]
    public class CycleStatModifier : StatModifier
    {
        public float cycleTime;
        public float cycleTimeLeft;
        public bool isActive;
        public float duration;
        public float timeLeft;
        private ChronosLeyLink updateTask;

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
            this(name, statName, valueType, category, (int) valueType, source, isActive, duration, cycleTime) {
        }

        public override void Enable() {
            active = true;
            updateTask = Chronos.Start(Update());
        }

        public IEnumerator<ChronosPulse> Update() {
            var waitForEOF = new Chronos.WaitForEndOfFrame();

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
            active = false;
            timeLeft = duration;
            cycleTimeLeft = 0;

            if (updateTask != null) {
                updateTask.Stop();
                updateTask = null;
            }
        }

        public override void Disable() {
            Reset();
            OnExpire();
        }
    }
}