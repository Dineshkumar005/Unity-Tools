using UnityEngine;
using System.Collections.Generic;
using System;
using System.Collections;
using System.Collections.ObjectModel;
using Dk_Utils.Attributes;
using Newtonsoft.Json;

namespace Dk_Utils.StatSystem {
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

        [SerializeReference, GenericList]
        protected List<StatModifier> statModifiers = new();

        [SerializeReference, ShowIf(nameof(isDynamic)), GenericList]
        protected List<ValueProcessor> valueProcessors = new();


        // use single list on build and calculate processor in-between modifiers
        private readonly List<Modifier> modifiers = new List<Modifier>();

        public ReadOnlyCollection<StatModifier> StatModifiers => statModifiers.AsReadOnly();
        public ReadOnlyCollection<ValueProcessor> ValueProcessors => valueProcessors.AsReadOnly();

        public virtual float currentValue {
            get => _currentValue;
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
            InitializeModifiers();

            if(isDynamic) {
                //FinalizeValue(baseValue);
            }
            else {
                RecalculateAll();
            }
        }

        private void InitializeModifiers() {
            foreach(var modifier in statModifiers) {
                if (!modifier.active) {
                    EnableModifier(modifier);
                }
            }

            foreach(var modifier in valueProcessors) {
                if (!modifier.active) {
                    EnableModifier(modifier);
                }
            }
        }

        public void SetDynamicValue(float value) {
            if (isDynamic) {
                FinalizeValue(value);
            }
            else {
                Debug.LogWarning($"Cannot directly modify currentValue for non-dynamic stat: {name}");
            }
        }

        public StatData GetStatData() {
            var data = new StatData() {
                name = name,
                baseValue = baseValue,
                clamped = clamped,
                minValue = minValue,
                maxValue = maxValue,
                isDynamic = isDynamic,
                currentValue = _currentValue,
                statModifiers = new List<StatModifier>(statModifiers),
                valueProcessors = new List<ValueProcessor>(valueProcessors),
                valueType = valueType
            };

            return data;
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
            _currentValue = statData.isDynamic ? statData.currentValue : statData.baseValue;

            RemoveAllModifiers();
            foreach (var statModifier in statData.statModifiers) {
                AddModifier(statModifier);
            }

            foreach (var valueProcessor in statData.valueProcessors) {
                AddModifier(valueProcessor);
            }
        }

        private static int CompareModifier(Modifier a, Modifier b){
            return a.order.CompareTo(b.order);
        }

        public virtual bool AddModifier(Modifier modifier) {

            modifier.SetOrder();

            if(modifier is StatModifier statModifier) {
                if (statModifiers.Contains(statModifier) || statModifier.isDynamicModifier != isDynamic) {
                    return false;
                }

                statModifiers.Add(statModifier);
                statModifiers.Sort(CompareModifier);

                statModifier.OnDirty += OnDirty;
            }
            else if(modifier is ValueProcessor valueProcessor) {
                if (!IsDynamic() || valueProcessors.Contains(valueProcessor)) {
                    return false;
                }

                valueProcessors.Add(valueProcessor);
                valueProcessors.Sort(CompareModifier);
            }

            EnableModifier(modifier);
            return true;
        }

        private void EnableModifier(Modifier modifier) {
            modifier.OnExpired += OnExpired;

            modifier.SetTargetStat(this);
            modifier.Enable();
        }

        public void OnDirty(Modifier modifier) {
            if (modifier is StatModifier statModifier) {
                if (isDynamic) {
                    RecalculateDynamic(statModifier);
                }
                else {
                    RecalculateAll();
                }
            }
        }

        public virtual void OnExpired(Modifier modifier) {
            RemoveModifier(modifier);
        }


        public virtual bool RemoveModifier(Modifier modifier) {
            if(modifier ==  null) return false;

            if (modifier is StatModifier statModifier) {

                if (!statModifiers.Remove(statModifier)) {
                    return false;
                }

                /*
                for (int i = 0; i < statModifiers.Count; i++) {
                    if (statModifiers[i] == null) {
                        statModifiers.RemoveAt(i);
                        i--;
                    }
                }
                */

                if(!isDynamic) {
                    RecalculateAll();
                }

                statModifier.OnDirty -= OnDirty;
            }
            else if(modifier is ValueProcessor valueProcessor) {
                if (!valueProcessors.Remove(valueProcessor)) {
                    return false;
                }
            }

            modifier.OnExpired -= OnExpired;

            return true;
        }

        public void RemoveAllModifiers() {

            for (int i = statModifiers.Count - 1; i >= 0; i--) {
                if (statModifiers[i] == null) {
                    continue;
                }

                statModifiers[i].Disable();
            }

            for (int i = valueProcessors.Count - 1; i >= 0; i--) {
                if (valueProcessors[i] == null) { 
                    continue;
                }
                valueProcessors[i].Disable();
            }


            statModifiers.Clear();
            valueProcessors.Clear();
        }

        public void RemoveModifiersBySource(object source) {

            for (int i = statModifiers.Count - 1; i >= 0; i--) {
                statModifiers[i].Disable();

                if (statModifiers[i] == source) {
                    statModifiers.RemoveAt(i);
                }
            }

            for (int i = valueProcessors.Count - 1; i >= 0; i--) {
                valueProcessors[i].Disable();

                if (valueProcessors[i] == source) {
                    valueProcessors.RemoveAt(i);
                }
            }
        }


        public virtual void RecalculateDynamic(StatModifier statModifier) {
            if(isDynamic) {
                var calculatedValue = statModifier.Calculate(currentValue, clamped ? maxValue : baseValue);
                var processedValue = ProcessValue(calculatedValue - currentValue);
                var newValue = currentValue + processedValue;
                FinalizeValue(newValue);
            }
        }

        protected virtual void RecalculateAll() {
            if (isDynamic) {
                FinalizeValue(clamped ? maxValue : currentValue);
                return;
            }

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
            SetBaseValue((isDynamic ? _currentValue : baseValue) + ProcessValue(value));
        }

        public virtual void Reset() {
            RemoveAllModifiers();
            FinalizeValue(baseValue);
        }

        public float ProcessValue(float value) {
            if (!isDynamic) {
                return value;
            }

            float finalValue = value;
            foreach (var valueProcessor in valueProcessors) {
                finalValue = valueProcessor.Calculate(finalValue, value, clamped ? maxValue : baseValue);
            }

            return finalValue;
        }

        public float GetBaseValue() {
            return baseValue;
        }
    }
}