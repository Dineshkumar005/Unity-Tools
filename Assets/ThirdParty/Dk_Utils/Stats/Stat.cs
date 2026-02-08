using UnityEngine;
using System.Collections.Generic;
using System;
using System.Collections;
using System.Collections.ObjectModel;

namespace Dk_Utils.Stats
{
    public enum StatValueType {
        Value,
        Percentage
    }

    [System.Serializable]
    public class Stat
    {
        public Action<float, float> OnValueChange;
        
        public string name;

        [SerializeField] protected float baseValue = 0;
        [SerializeField] public StatValueType valueType;
        [SerializeField] protected bool clamped = false;
        [SerializeField] protected float minValue = 0;
        [SerializeField] protected float maxValue = 0;
        [SerializeField] protected bool isDynamic = false;
        [SerializeField] protected float _currentValue;

        [SerializeReference]
        protected List<StatModifier> statModifiers = new List<StatModifier>();

        public ReadOnlyCollection<StatModifier> StatModifiers => statModifiers.AsReadOnly();

        public virtual float currentValue {
            get => _currentValue;
            set {
                if(isDynamic) {
                    FinalizeValue(value);
                }
                else {
                    Debug.LogWarning($"Cannot directly modify currentValue for non-dynamic stat: {name}");
                }
            }
        }

        public int intValue => Mathf.RoundToInt(_currentValue);

        public float min {
            get {
                if(!clamped) {
                    return float.MinValue;
                }

                return minValue;
            }

            set {
                if(!clamped) {
                    Debug.LogWarning($"Cannot set min value for non-clamped stat: {name}");
                    return;
                }

                if (value > maxValue) {
                    Debug.LogWarning($"Cannot set min value greater than max value for stat: {name}");
                    return;
                }

                minValue = value;
                if (_currentValue < minValue) {
                    FinalizeValue(minValue);
                }
            }
        }

        public float max {
            get {
                if(!clamped) {
                    return float.MaxValue;
                }
                return maxValue;
            }
            set {
                if(!clamped) {
                    Debug.LogWarning($"Cannot set max value for non-clamped stat: {name}");
                    return;
                }

                if (value < minValue) {
                    Debug.LogWarning($"Cannot set max value less than min value for stat: {name}");
                    return;
                }

                maxValue = value;
                if (_currentValue > maxValue) {
                    FinalizeValue(maxValue);
                }
            }
        }

        public virtual void Initialize() {
            if(isDynamic) {
                FinalizeValue(baseValue);
            }
            else {
                RecalculateAll();
            }
        }

        public StatData GetStatData() {
            return new StatData() {
                name = name,
                baseValue = baseValue,
                clamped = clamped,
                minValue = minValue,
                maxValue = maxValue,
                isDynamic = isDynamic,
                currentValue = _currentValue,
                statModifiers = new List<StatModifier>(statModifiers)
            };
        }

        public bool IsDynamic() {
            return isDynamic;
        }

        public virtual void ApplyStatData(StatData statData) {
            name = statData.name;
            valueType = statData.valueType;
            baseValue = statData.baseValue;
            clamped = statData.clamped;
            minValue = statData.minValue;
            maxValue = statData.maxValue;
            isDynamic = statData.isDynamic;
            _currentValue = statData.currentValue;
            RemoveAllStatsModifiers();
            foreach (var statModifier in statData.statModifiers) {
                AddStatModifier(statModifier);
            }
        }

        public virtual bool AddStatModifier(StatModifier statModifier) {
            if (statModifiers.Contains(statModifier) || statModifier.isDynamicModifier != isDynamic) {
                return false;
            }

            statModifier.OnExpired += OnExpired;
            statModifier.OnDirty += OnDirty;

            statModifier.SetOrder();
            statModifiers.Add(statModifier);
            statModifiers.Sort((a, b) => a.order.CompareTo(b.order));

            statModifier.Enable();
            return true;
        }

        public void OnDirty(StatModifier statModifier) {
            if (isDynamic) {
                RecalculateDynamic(statModifier);
            }
            else {
                RecalculateAll();
            }
        }

        public virtual void OnExpired(StatModifier statModifier) {
            RemoveStatModifier(statModifier);
        }


        public virtual bool RemoveStatModifier(StatModifier statModifier) {
            if (statModifier == null || !statModifiers.Contains(statModifier)) {
                return false;
            }

            statModifiers.Remove(statModifier);
            for(int i = 0; i < statModifiers.Count; i++) {
                if (statModifiers[i] == null) {
                    statModifiers.RemoveAt(i);
                    i--;
                }
            }

            statModifier.OnExpired -= OnExpired;
            statModifier.OnDirty -= OnDirty;

            if(!isDynamic) {
                RecalculateAll();
            }
            return true;
        }

        public void RemoveAllStatsModifiers() {
            foreach(var statModifier in statModifiers) {
                if (statModifier == null) {
                    continue;
                }

                statModifier.Disable();
            }
            statModifiers.Clear();
        }

        public void RemoveStatsModifierBySource(object source) {
            foreach (var statModifier in statModifiers) {
                if (statModifier.source == source) {
                    if (statModifier == null || !statModifiers.Contains(statModifier)) {
                        continue;
                    }

                    statModifier.Disable();
                }
            }
        }


        public virtual void RecalculateDynamic(StatModifier statModifier) {
            if(isDynamic) {
                FinalizeValue(statModifier.Calculate(currentValue, clamped ? maxValue : baseValue));
            }
        }

        protected virtual void RecalculateAll() {
            float finalValue = baseValue;
            foreach (var statModifier in statModifiers) {
                finalValue = statModifier.Calculate(finalValue, clamped ? maxValue : baseValue);
            }

            FinalizeValue(finalValue);
        }

        protected virtual void FinalizeValue(float value) {
            if (clamped) {
                value = Mathf.Clamp(value, minValue, maxValue);
            }
            value = (float)Math.Round(value, 4);
            if (!Mathf.Approximately(_currentValue, value)) {
                OnValueChange?.Invoke(_currentValue, value);
                _currentValue = value;
            }
        }

        public virtual void SetBaseValue(float value) {
            
            // for maintaining the ratio between the current value and the base value
            //float ratio = _currentValue / baseValue; // Preserve the current percentage
            //float finalValue = currentValue * ratio; // Adjust the current value proportionally

            if (clamped && maxValue < value) {
                value = maxValue;
            }


            baseValue = value;

            if (!isDynamic) {
                RecalculateAll();
            }
        }

        public virtual void SetMaxValue(float value, bool updateCurrentValue = true) {
            if (!clamped) {
                return;
            }

            if (updateCurrentValue) {
                float difference = value - baseValue;
                maxValue = value;
                FinalizeValue(_currentValue + difference);
            }
            else {
                maxValue = value;
            }
            if (isDynamic) {
                baseValue = maxValue;
            }
        }

        public virtual void Add(float value) {
            SetBaseValue((isDynamic ? _currentValue : baseValue) + value);
        }

        public virtual void Reset() {
            RemoveAllStatsModifiers();
            FinalizeValue(baseValue);
        }
    }
}