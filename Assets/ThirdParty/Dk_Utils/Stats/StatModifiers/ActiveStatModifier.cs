using Dk_Utils.Tools;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

namespace Dk_Utils.Stats
{
    [System.Serializable]
    public class ActiveStatModifier : StatModifier
    {
        public float duration;
        public float timeLeft;
        private Awaitable updateTask;

        public ActiveStatModifier() : base(false) { }

        public ActiveStatModifier(string name, string statName, StatModifierValueType valueType, StatModifierCategory category, int order, object source, float duration) : base(false) {
            this.name = name;
            this.statsName = statName;
            this.valueType = valueType;
            this.category = category;
            this.source = source;
            this.duration = duration;
            this.order = order;
        }

        public ActiveStatModifier(string name, string statName, StatModifierValueType valueType, StatModifierCategory category, object source, float duration) :
                    this(name, statName, valueType, category, (int)valueType, source, duration) {
        }

        public override void Enable() {
            active = true;
            OnDirty?.Invoke(this);
            updateTask = UpdateAsync();
        }

        public override void Reset() {
            active = false;
            timeLeft = duration;
            if(updateTask != null) {
                updateTask.Cancel();
                updateTask = null;
            }
        }


        public async Awaitable UpdateAsync() {
            while (timeLeft > 0) {
                await Awaitable.NextFrameAsync();
                timeLeft -= Time.deltaTime;
            }
            Disable();
        }

        public override void Disable() {
            Reset();
            OnExpired?.Invoke(this);
        }
    }
}