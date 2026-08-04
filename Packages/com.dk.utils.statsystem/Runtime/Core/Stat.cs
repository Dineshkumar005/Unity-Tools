using Dk_Utils.Attributes;
using NCalc;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace Dk_Utils.StatSystem {

    [System.Serializable]
    public sealed class Stat {

        #region callbacks

        public event Action<Modifier> onModifierAdd;
        public event Action<Modifier> onModifierRemove;
        public event Action<float, float> OnValueChange;

        #endregion

        #region fields

        [SerializeField] private ulong id;

        [SerializeField] private string name;
        [SerializeField] private float baseValue = 0;
        [SerializeField] private StatValueType valueType;
        [SerializeField] private bool clamped = false;
        [SerializeField] private float minValue = 0;
        [SerializeField] private float maxValue = 0;
        [SerializeField] private StatType statType = StatType.Static;
        [SerializeField] private string formula;
        [SerializeField] private float _currentValue;
        [SerializeField] private string[] tags;

        [SerializeReference, GenericList]
        private List<StatModifier> statModifiers = new();

        [SerializeReference, GenericList]
        private List<ValueProcessor> valueProcessors = new();

        private DerivedStatTracker derivedStatEvaluator;
        private StatFormulaEvaluator evaluator;

        private bool isInitialized = false;
        #endregion

        #region properties

        public ReadOnlyCollection<StatModifier> StatModifiers => statModifiers.AsReadOnly();
        public ReadOnlyCollection<ValueProcessor> ValueProcessors => valueProcessors.AsReadOnly();

        public string Name {
            get { return name; }
        }

        public float currentValue {
            get => _currentValue;
        }

        public int intValue => Mathf.RoundToInt(_currentValue);

        public float min {
            get {
                if (!clamped) {
                    return float.MinValue;
                }

                return minValue;
            }

            set {
                if (!clamped) {
                    Debug.LogWarning($"Cannot set min value for non-clamped stat: {Name}");
                    return;
                }

                if (value > maxValue) {
                    Debug.LogWarning($"Cannot set min value greater than max value for stat: {Name}");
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
                if (!clamped) {
                    return float.MaxValue;
                }
                return maxValue;
            }
            set {
                if (!clamped) {
                    Debug.LogWarning($"Cannot set max value for non-clamped stat: {Name}");
                    return;
                }

                if (value < minValue) {
                    Debug.LogWarning($"Cannot set max value less than min value for stat: {Name}");
                    return;
                }

                maxValue = value;
                if (_currentValue > maxValue) {
                    FinalizeValue(maxValue);
                }
            }
        }

        public StatValueType ValueType {
            get { return valueType; }
        }

        public string Formula {
            get => formula;
            set {
                formula = value;
                if(derivedStatEvaluator == null) {
                    return;
                }

                derivedStatEvaluator.Dispose();
                derivedStatEvaluator.Initialize(formula);
            }
        }

        public ulong ID {
            get { return id; }
        }

        public string[] Tags {
            get { return tags; }
        }

        internal void SetID(ulong id) {
            this.id = id;
        }

        #endregion

        #region Initialize

        public void InitializeStat(StatFormulaEvaluator evaluator) {
            this.evaluator = evaluator;
            Initialize();
        }

        private void Initialize() {
            switch (statType) {
                case StatType.Static:
                    RecalculateAll();
                    break;
                case StatType.Dynamic:
                    FinalizeValue(baseValue);
                    break;
                case StatType.Formula:
                    InitializeDerived(false);
                    break;
                case StatType.FormulaDynamic:
                    InitializeDerived(true);
                    break;
            }

            InitializeModifiers();
            isInitialized = true;
        }

        private void InitializeDerived(bool track) {
            derivedStatEvaluator = new(evaluator, track);
            derivedStatEvaluator.Initialize(Formula);
            derivedStatEvaluator.onStatValueChange += OnDerivedStatChange;
            RecalculateAll();
        }

        private void OnDerivedStatChange() {
            RecalculateAll();
        }

        private void InitializeModifiers() {
            SortModifiers(valueProcessors);
            SortModifiers(statModifiers);

            valueProcessors.Sort(CompareModifier);
            statModifiers.Sort(CompareModifier);
            
            foreach (var modifier in valueProcessors) {
                if (!modifier.active) {
                    EnableModifier(modifier);
                }
            }

            foreach (var modifier in statModifiers) {
                if (!modifier.active) {
                    modifier.OnDirty += OnDirty;
                    EnableModifier(modifier);
                }
            }
        }

        private void SortModifiers<T>(List<T> modifiers) where T : Modifier {
            foreach (var modifier in modifiers) {
                modifier.SetOrder();
            }
            modifiers.Sort(CompareModifier);
        }

        #endregion

        #region config

        public StatConfig GetStatConfig() {
            var data = new StatConfig() {
                id =id,
                name = Name,
                baseValue = baseValue,
                clamped = clamped,
                minValue = minValue,
                maxValue = maxValue,
                statType = statType,
                currentValue = _currentValue,
                formula = formula,
                tags = tags,
                statModifiers = new List<StatModifier>(statModifiers),
                valueProcessors = new List<ValueProcessor>(valueProcessors),
                valueType = valueType
            };

            //foreach (var modifier in statModifiers) {
            //    data.modifiersData.Add(modifier.GetModifierData());
            //}

            //foreach (var modifier in valueProcessors) {
            //    data.modifiersData.Add(modifier.GetModifierData());
            //}

            return data;
        }

        public void ApplyConfig(StatConfig statData) {
            Dispose();

            name = statData.name;
            valueType = statData.valueType;
            baseValue = statData.baseValue;
            clamped = statData.clamped;
            minValue = statData.minValue;
            maxValue = statData.maxValue;
            formula = statData.formula;
            statType = statData.statType;
            tags = statData.tags;
            _currentValue = statData.statType == StatType.Dynamic ? statData.currentValue : statData.baseValue;


            foreach (var statModifier in statData.statModifiers) {
                AddModifier(statModifier);
            }

            foreach (var valueProcessor in statData.valueProcessors) {
                AddModifier(valueProcessor);
            }

            Initialize();
        }

        #endregion

        #region data

        public StatData GetStatData() {
            var data = new StatData() {
                id = id,
                currentValue = currentValue,
                modifiers = new()
            };

            foreach (var valueProcessor in valueProcessors) {
                var modifierData = valueProcessor.GetModifierData();
                if (modifierData != null) {
                    data.modifiers.Add(modifierData);
                }
            }

            foreach (var statModifier in statModifiers) {
                var modifierData = statModifier.GetModifierData();
                if (modifierData != null) {
                    data.modifiers.Add(modifierData);
                }
            }

            return data;
        }

        public void ApplyStatData(StatData statData) {
            if (statData.id != id) {
                return;
            }

            foreach (var modifier in statData.modifiers) {
                AddModifier(StatFactory.GetModifier(modifier));
            }


            SetBaseValue(currentValue);
            if (IsDynamic()) {
                FinalizeValue(currentValue);
            }
        }

        #endregion

        #region cloning

        public Stat Clone() {
            var clone = (Stat)MemberwiseClone();

            clone.tags = new string[tags.Length];
            Array.Copy(tags, clone.tags, tags.Length);

            clone.statModifiers = new();
            foreach (var modifier in statModifiers) {
                clone.statModifiers.Add((StatModifier) modifier.Clone());
            }

            clone.valueProcessors = new();
            foreach (var modifier in valueProcessors) {
                clone.valueProcessors.Add((ValueProcessor) modifier.Clone());
            }

            derivedStatEvaluator = null;
            evaluator = null;
            isInitialized = false;

            onModifierAdd = null;
            onModifierRemove = null;
            OnValueChange = null;
            return clone;
        }

        #endregion

        #region modifier-hadling

        private static int CompareModifier(Modifier a, Modifier b) {
            bool aIsProcessor = a is ValueProcessor;
            bool bIsProcessor = b is ValueProcessor;

            if (aIsProcessor && !bIsProcessor)
                return -1;

            if (!aIsProcessor && bIsProcessor)
                return 1;

            return a.order.CompareTo(b.order);
        }

        public bool AddModifier(Modifier modifier) {

            modifier.SetOrder();

            if (modifier is StatModifier statModifier) {
                if (statModifiers.Contains(statModifier) || statModifier.isDynamicModifier != IsDynamic()) {
                    return false;
                }

                statModifiers.Add(statModifier);
                statModifiers.Sort(CompareModifier);

                statModifier.OnDirty += OnDirty;
            }
            else if (modifier is ValueProcessor valueProcessor) {
                if (!IsDynamic() || valueProcessors.Contains(valueProcessor)) {
                    return false;
                }

                valueProcessors.Add(valueProcessor);
                valueProcessors.Sort(CompareModifier);
            }

            if (isInitialized) {
                EnableModifier(modifier);
            }
            return true;
        }

        private void EnableModifier(Modifier modifier) {
            modifier.OnExpired += OnExpired;

            modifier.Initialize(this, evaluator);
            modifier.Enable();
            onModifierAdd?.Invoke(modifier);
        }

        public void OnDirty(Modifier modifier) {
            if (modifier is StatModifier statModifier) {
                if (IsDynamic()) {
                    RecalculateDynamic(statModifier);
                }
                else {
                    RecalculateAll();
                }
            }
        }

        public void OnExpired(Modifier modifier) {
            RemoveModifier(modifier);
        }


        public bool RemoveModifier(Modifier modifier) {
            if (modifier == null) return false;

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

                if (!IsDynamic()) {
                    RecalculateAll();
                }

                statModifier.OnDirty -= OnDirty;
            }
            else if (modifier is ValueProcessor valueProcessor) {
                if (!valueProcessors.Remove(valueProcessor)) {
                    return false;
                }
            }

            modifier.OnExpired -= OnExpired;
            if (modifier.active) {
                modifier.Disable();
            }

            onModifierRemove?.Invoke(modifier);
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

        #endregion

        #region calculation

        public void RecalculateDynamic(StatModifier statModifier) {
            if (IsDynamic()) {
                var calculatedValue = statModifier.Calculate(currentValue, clamped ? maxValue : baseValue);
                var processedValue = ProcessValue(calculatedValue - currentValue);
                var newValue = currentValue + processedValue;
                FinalizeValue(newValue);
            }
        }

        private void RecalculateAll() {
            if (statType == StatType.Dynamic) {
                FinalizeValue(clamped ? maxValue : currentValue);
                return;
            }

            float finalValue = statType == StatType.Static ? baseValue : derivedStatEvaluator.currentValue;
            foreach (var statModifier in statModifiers) {
                finalValue = statModifier.Calculate(finalValue, clamped ? maxValue : baseValue);
            }

            FinalizeValue(finalValue);
        }

        private void FinalizeValue(float value) {
            if (clamped) {
                value = Mathf.Clamp(value, minValue, maxValue);
            }
            value = (float)Math.Round(value, 4);
            if (!Mathf.Approximately(_currentValue, value)) {
                _currentValue = value;
                OnValueChange?.Invoke(_currentValue, value);
            }
        }

        public void SetBaseValue(float value) {

            // for maintaining the ratio between the current value and the base value
            //float ratio = _currentValue / baseValue; // Preserve the current percentage
            //float finalValue = currentValue * ratio; // Adjust the current value proportionally

            if (clamped && maxValue < value) {
                value = maxValue;
            }


            baseValue = value;

            if (!IsDynamic()) {
                RecalculateAll();
            }
        }

        public void SetMaxValue(float value, bool updateCurrentValue = true) {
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
            if (IsDynamic()) {
                baseValue = maxValue;
            }
        }

        //public void Add(float value) {
        //    SetBaseValue((IsDynamic() ? _currentValue : baseValue) + ProcessValue(value));
        //}


        public float ProcessValue(float value) {
            if (!IsDynamic()) {
                return value;
            }

            float finalValue = value;
            foreach (var valueProcessor in valueProcessors) {
                finalValue = valueProcessor.Calculate(finalValue, value, clamped ? maxValue : baseValue);
            }

            return finalValue;
        }

        #endregion

        #region utils
        public float GetBaseValue() {
            return baseValue;
        }

        public void SetDynamicValue(float value) {
            if (statType == StatType.Dynamic) {
                FinalizeValue(value);
            }
            else {
                Debug.LogWarning($"Cannot directly modify currentValue for non-dynamic stat: {Name}");
            }
        }

        public bool IsDynamic() {
            return statType == StatType.Dynamic;
        }

        #endregion
       
        #region life-cycle

        public void Reset() {
            RemoveAllModifiers();
            FinalizeValue(baseValue);
        }

        internal Expression GetExpression(string formula) {
            return evaluator.GetExpression(formula);
        }

        internal void Dispose() {
            isInitialized = false;

            RemoveAllModifiers();
            if(statType == StatType.Formula || statType == StatType.FormulaDynamic) {
                derivedStatEvaluator.onStatValueChange -= OnDerivedStatChange;
                derivedStatEvaluator?.Dispose();
            }
        }

        #endregion

        #region tags

        public bool HasTag(string tag) {
            if (tags == null || string.IsNullOrEmpty(tag)) {
                return false;
            }
            return System.Array.Exists(tags, element => element == tag);
        }

        public bool HasAnyTag(params string[] tagsToCheck) {
            if (tags == null || tagsToCheck == null) {
                return false;
            }
            foreach (var tag in tagsToCheck) {
                if (HasTag(tag)) {
                    return true;
                }
            }
            return false;
        }

        public bool HasAllTags(params string[] tagsToCheck) {
            if (tags == null || tagsToCheck == null || tagsToCheck.Length == 0) {
                return false;
            }

            foreach (var tag in tagsToCheck) {
                if (!HasTag(tag)) {
                    return false;
                }
            }
            return true;
        }

        #endregion
    }
}