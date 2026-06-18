using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

namespace Dk_Utils.StatSystem {
    [System.Serializable]
    public class ActiveStatModifier : StatModifier
    {
        public float duration;
        public float timeLeft;
        private Awaitable updateTask;

        public ActiveStatModifier() : base(false) { }

        public ActiveStatModifier(string name, string statName, ValueType valueType, StatusType category, int order, object source, float duration) : base(false) {
            this.name = name;
            this.statsName = statName;
            this.valueType = valueType;
            this.category = category;
            this.source = source;
            this.duration = duration;
            this.order = order;
        }

        public ActiveStatModifier(string name, string statName, ValueType valueType, StatusType category, object source, float duration) :
                    this(name, statName, valueType, category, (int)valueType, source, duration) {
        }

        public override void Enable() {
            active = true;
            SetDirty();

            updateTask = UpdateAsync();
        }

        public override void Reset() {
            active = false;
            targetStat = null;
            timeLeft = 0;

            if(updateTask != null) {
                updateTask.Cancel();
                updateTask = null;
            }
        }


        public async Awaitable UpdateAsync() {
            timeLeft = duration;
            bool isInfinite = duration == -1;

            while (isInfinite || timeLeft > 0) {
                await Awaitable.NextFrameAsync();
                timeLeft -= Time.deltaTime;
            }
            Disable();
        }

        public override void Disable() {
            Reset();
            OnExpire();
        }
    }
}