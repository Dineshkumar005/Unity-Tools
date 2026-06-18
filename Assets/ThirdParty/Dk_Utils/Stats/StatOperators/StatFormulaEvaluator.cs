using Dk_Utils.StatSystem;
using System.Collections.Generic;
using System.Text;
using NCalc;
using System;

namespace Dk_Utils.Stats {

    [System.Serializable]
    internal class StatFormulaEvaluator {

        public StatsManager statsManager;

        public StatFormulaEvaluator(StatsManager statsManager) {
            this.statsManager = statsManager;
        }


        public float Evaluate(string formula) {
            var exp = new Expression(formula);

            exp.EvaluateParameter += (name, args) => {
                args.Result = statsManager.GetValue(name);
            };

            return Convert.ToSingle(exp.Evaluate());
        }
    }
}
