using NCalc;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.StatSystem {

    [System.Serializable]
    public class StatFormulaEvaluator {

        private StatsManager statsManager;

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

        public Expression GetExpression(string formula) {
            var exp = new Expression(formula);

            exp.EvaluateParameter += (name, args) => {
                if (name.Contains(":")) {
                    string[] parts = name.Split(':');
                    if (parts.Length == 2) {

                        if (statsManager.TryGetStat(parts[0], out var stat)) {
                            switch (parts[1]) {
                                case "Base":
                                    args.Result = stat.GetBaseValue();
                                    return;
                                case "Min":
                                    args.Result = stat.min;
                                    return;
                                case "Max":
                                    args.Result = stat.max;
                                    return;
                            }
                        }

                        throw new ArgumentException($"Invalid Parameter {name}");
                    }
                }

                args.Result = statsManager.GetValue(name);
            };

            return exp;
        }

        public HashSet<Stat> GetStatDependencies(string formula) {
            var exp = new Expression(formula);
            var dependencies = new HashSet<Stat>();

            exp.EvaluateParameter += (name, args) => {
                if (statsManager.TryGetStat(name, out var stat)) {
                    dependencies.Add(stat);
                    args.Result = stat.currentValue;
                }
                else {
                    args.Result = 0f;
                }
            };

            var currentValue = Convert.ToSingle(exp.Evaluate());
            return dependencies;
        }
    }
}
