using UnityEngine;

namespace Dk_Utils.StatSystem {
    [System.Serializable]
    public partial class ActiveStatModifier : StatModifier {
        #region fields

        public float duration;
        public float timeLeft;
        private Awaitable updateTask;

        #endregion

        #region ctors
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

        #endregion

        #region cloning

        protected override void UpdateClone(Modifier clone) {
            base.UpdateClone(clone);

            if (clone is ActiveStatModifier modifier) {
                modifier.timeLeft = 0;
                modifier.updateTask = null;
            }
        }

        #endregion

        #region life-cycle

        public override void Enable() {
            base.Enable();
            SetDirty();

            updateTask = UpdateAsync();
        }

        public override void Reset() {
            timeLeft = 0;

            if (updateTask != null) {
                updateTask.Cancel();
                updateTask = null;
            }

            base.Reset();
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
            OnExpire();
            Reset();
        }

        #endregion

        #region data

        [System.Serializable]
        public partial struct ActiveModifierData : IModifierData {
            public ulong id;
            public float timeLeft;

            public ulong GetID() {
                return id;
            }
        }

        public override IModifierData GetModifierData() {
            return new ActiveModifierData() {
                id = ID,
                timeLeft = timeLeft
            };
        }

        public override IModifierData GetEmptyData() {
            return new ActiveModifierData();
        }

        public override void ApplyData(IModifierData modifierData) {
            if (modifierData is ActiveModifierData data) {
                timeLeft = data.timeLeft;
            }
        }

        #endregion

    }
}