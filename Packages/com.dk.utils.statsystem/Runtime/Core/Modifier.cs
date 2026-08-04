using NCalc;
using System;
using UnityEngine;

namespace Dk_Utils.StatSystem {
    [System.Serializable]
    public abstract class Modifier { 

        #region callbacks

        public event Action<Modifier> OnExpired;

        #endregion

        #region fields

        [SerializeField] private ulong id;

        public string name;
        public string statsName;
        public float value;
        public ValueType valueType = ValueType.Flat;
        public StatusType category = StatusType.Buff;
        public string formula;
        [NonSerialized] public object source;
        public int order = -1;
        public string[] tags;

        protected Stat targetStat;
        protected DerivedStatTracker tracker;

        #endregion

        #region properties

        public bool active { get; protected set; } = false;
        public ulong ID {
            get { return id; }
        }
        internal void SetID(ulong id) {
            this.id = id;
        }

        #endregion

        #region cloning

        public Modifier Clone() {
            var clone = (Modifier)MemberwiseClone();

            clone.active = false;
            clone.targetStat = null;
            clone.tracker = null;

            clone.OnExpired = null;

            UpdateClone(clone);
            return clone;
        }

        protected virtual void UpdateClone(Modifier clone) {
            if(clone == null || tags == null) {
                return;
            }

            clone.tags = new string[tags.Length];
            Array.Copy(tags, clone.tags, tags.Length);
        }

        #endregion

        #region life-cycle
        public void Initialize(Stat stat, StatFormulaEvaluator evaluator) {
            targetStat = stat;
            tracker = new DerivedStatTracker(evaluator, valueType == ValueType.FormulaDynamic);
        }


        public virtual void Enable() {
            active = true;
            if(valueType == ValueType.Formula || valueType == ValueType.FormulaDynamic) {
                tracker.Initialize(formula);

                if(valueType == ValueType.FormulaDynamic) {
                    tracker.onStatValueChange += OnDerivedStatChange;
                }
            }
        }

        protected virtual void OnDerivedStatChange() {
            
        }


        public void SetActive(bool active) {
            this.active = active;
        }



        public virtual void Reset() {
            active = false;
            targetStat = null;
            
            if(tracker != null) {
                tracker.Dispose();
                tracker = null;
            }

            OnExpired = null;
        }

        public virtual void Disable() {
            OnExpired?.Invoke(this);
            Reset();
        }

        protected void OnExpire() {
            OnExpired?.Invoke(this);
        }

        #endregion

        #region utils

        public override bool Equals(object obj) {
            if (GetType() != obj.GetType()) {
                return false;
            }

            if (obj is Modifier other) {
                return id == other.id;
            }
            return false;
        }

        public override int GetHashCode() {
            return name.GetHashCode();
        }

        public virtual void SetOrder() {
            if (order == -1) {
                order = (int)valueType;
            }
        }

        #endregion

        #region data

        public abstract IModifierData GetModifierData();
        public abstract IModifierData GetEmptyData();
        public abstract void ApplyData(IModifierData modifierData);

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