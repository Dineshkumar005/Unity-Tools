using UnityEngine;
using Dk_Utils.Tools;
using System.Collections;

namespace Dk_Utils.Stats
{
    [System.Serializable]
    public class CycleStatModifier : StatModifier
    {
        public float cycleTime;
        public float cycleTimeLeft;
        public bool isActive;
        public float duration;
        public float timeLeft;
        private Awaitable updateTask;

        public CycleStatModifier() : base(true) { }

        public CycleStatModifier(string name, string statName, StatModifierValueType valueType, StatModifierCategory category, int order, object source, bool isActive, float duration, float cycleTime) : base(true) {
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

        public CycleStatModifier(string name, string statName, StatModifierValueType valueType, StatModifierCategory category, object source, bool isActive, float duration, float cycleTime) :
            this(name, statName, valueType, category, (int) valueType, source, isActive, duration, cycleTime) {
        }

        public override void Enable() {
            active = true;
            updateTask = UpdateAsync();
        }

        public async Awaitable UpdateAsync() {
            if (isActive) {
                timeLeft = duration;
                cycleTimeLeft = 0;

                while (timeLeft > 0) {
                    if (cycleTimeLeft <= 0) {
                        cycleTimeLeft = cycleTime;
                        OnDirty?.Invoke(this);
                    }

                    await Awaitable.NextFrameAsync();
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
                        OnDirty?.Invoke(this);
                    }
                    await Awaitable.NextFrameAsync();
                    cycleTimeLeft -= Time.deltaTime;
                }
            }
        }

        public override void Reset() {
            active = false;
            timeLeft = duration;
            cycleTimeLeft = 0;

            if (updateTask != null) {
                updateTask.Cancel();
                updateTask = null;
            }
        }

        public override void Disable() {
            Reset();
            OnExpired?.Invoke(this);
        }
    }
}