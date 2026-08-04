using NCalc;
using System;
using System.Collections.Generic;

namespace Dk_Utils.StatSystem{
    public class DerivedStatTracker {
        public Expression expression { get; protected set; }
        public bool track { get; protected set; }

        private HashSet<Stat> dependencies = new HashSet<Stat>();
        private StatFormulaEvaluator evaluator;

        public float currentValue {
            get => Evaluate();
        }
        public event Action onStatValueChange;


        public DerivedStatTracker(StatFormulaEvaluator evaluator, bool track) {
            this.evaluator = evaluator;
            this.track = track;
        }

        internal void Initialize(string formula) {
            expression = evaluator.GetExpression(formula);

            if (track) {
                dependencies = evaluator.GetStatDependencies(formula);
    
                foreach (var stat in dependencies)
                    stat.OnValueChange += OnDependencyDirty;
            }

            Evaluate();
        }

        public float Evaluate() {
            return Convert.ToSingle(expression.Evaluate());
        }

        private void OnDependencyDirty(float arg1, float arg2) {
            SetDirty();
        }

        private void SetDirty() {
            onStatValueChange?.Invoke();
        }

        public void Dispose() {
            if (track) {
                foreach (var stat in dependencies)
                    stat.OnValueChange -= OnDependencyDirty;

                dependencies.Clear();
            }

            onStatValueChange = null;
        }
    }
}
