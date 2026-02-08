using Dk_Utils.Tools;
using Unity.Plastic.Newtonsoft.Json;
using System;
using System.Collections;
using UnityEngine;

namespace Dk_Utils.Stats
{
    [System.Serializable]
    public abstract class StatModifier
    {
        [Tooltip("Name of the modifier. Used for debugging and identification. Should be unique")]
        public string name;
        public string statsName;
        public float value;
        public StatModifierValueType valueType = StatModifierValueType.Flat;
        public StatModifierCategory category = StatModifierCategory.Buff;
        public object source;
        public int order = -1;

        public bool active { get; protected set; } = false;

        public readonly bool isDynamicModifier = false;


        protected StatModifier(bool isDynamicModifier) {
            this.isDynamicModifier = isDynamicModifier;
        }

        [JsonIgnore] public Action<StatModifier> OnDirty;
        [JsonIgnore] public Action<StatModifier> OnExpired;


        public virtual void Enable() {
            active = true;
            OnDirty?.Invoke(this);
        }

        public virtual void SetOrder() {
            if(order == -1) {
                order = (int)valueType;
            }
        }

        public void SetActive(bool active) {
            this.active = active;
        }

        public virtual float Calculate(float currenValue, float baseValue) {
            if (!active) {
                return currenValue;
            }

            switch (valueType) {
                case StatModifierValueType.Flat:
                    return value + currenValue;
                case StatModifierValueType.PercentAdd:
                    return currenValue + baseValue * value / 100f;
                case StatModifierValueType.PercentMultiple:
                    return currenValue * (1 + value / 100f);
                default:
                    return value;
            }
        }

        public virtual void Reset() {
            active = false;
        }

        public virtual void Disable() {
            active = false;
            OnExpired?.Invoke(this);
        }

        public override bool Equals(object obj) {
            if(GetType() != obj.GetType()) {
                return false;
            }

            if (obj is StatModifier other) {
                return name == other.name;
            }
            return false;
        }

        public override int GetHashCode() {
            return name.GetHashCode();
        }
    }
}