using System;
using UnityEngine;

namespace Dk_Utils.StatSystem {
    [System.Serializable]
    public abstract class Modifier {
        [Tooltip("Name of the modifier. Used for debugging and identification. Should be unique")]
        public string name;
        public string statsName;
        public float value;
        public ValueType valueType = ValueType.Flat;
        public StatusType category = StatusType.Buff;
        public object source;
        public int order = -1;

        public bool active { get; protected set; } = false;

        public event Action<Modifier> OnExpired;

        protected Stat targetStat;

        public virtual void Enable() {
            active = true;
        }

        public virtual void SetOrder() {
            if (order == -1) {
                order = (int)valueType;
            }
        }

        public void SetActive(bool active) {
            this.active = active;
        }

        

        public virtual void Reset() {
            active = false;
        }

        public void SetTargetStat(Stat stat) {
            targetStat = stat;
        }

        public virtual void Disable() {
            active = false;
            OnExpired?.Invoke(this);
            targetStat = null;
        }

        public override bool Equals(object obj) {
            if (GetType() != obj.GetType()) {
                return false;
            }

            if (obj is Modifier other) {
                return name == other.name;
            }
            return false;
        }

        public override int GetHashCode() {
            return name.GetHashCode();
        }

        protected void OnExpire() {
            OnExpired?.Invoke(this);
        }
    }
}