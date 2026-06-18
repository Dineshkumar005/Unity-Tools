using Dk_Utils.Tools.Scheduling;
using Dk_Utils.Attributes;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.StatSystem {

    [System.Serializable]
    public class ActiveValueProcessor : ValueProcessor {
        public enum ProcessMode {
            Always,
            GreaterOrEqualToZero,
            LessThanZero
        }

        public float duration = 1f;

        [ReadOnly]
        public float timeLeft;
        public ProcessMode processMode = ProcessMode.Always;

        private ChronosLeyLink updateTask;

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


        public override void Enable() {
            active = true;
            updateTask = Chronos.Start(Update());
        }

        public IEnumerator<ChronosPulse> Update() {
            var waitForEOF = new Chronos.WaitForEndOfFrame();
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
                    if(originalValue < 0) {
                        return currenValue;
                    }
                    break;
                case ProcessMode.LessThanZero:
                    if(originalValue >= 0) {
                        return currenValue;
                    }
                    break;
            }

            return base.Calculate(currenValue, originalValue, baseValue);
        }

        public override void Disable() {
            Reset();
            OnExpire();
        }
    }
}
