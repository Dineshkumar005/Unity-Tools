using Dk_Utils.EditorTool;
using Dk_Utils.Events;
using Dk_Utils.Stats;
using System;
using UnityEngine;

namespace Dk_Utils.Quests 
{
    [System.Serializable ]
    public class StatTask : Task {
        protected enum Operator {
            GreaterThan,
            GreaterThanOrEqual,
            LessThan,
            LessThanOrEqual,
        }


        public enum InitMode {
            Service,
            Target
        }

        [Header("Stat Info")]
        public string statName;
        public InitMode initMode;

        [ShowIf(nameof(initMode), InitMode.Service)]
        public EventChannelReference channelReference;

        private StatReference statReference;


        [Header("Track Info")]
        [SerializeField] protected Operator @operator;
        public float value;


        public override void Track(QuestTrackInfo questTrackInfo) {
            trackInfo = questTrackInfo;

            if (!IsValid()) {
                Fail();
                return;
            }

            if (statReference == null) {
                statReference = new StatReference(statName);

                if (initMode == InitMode.Target) {
                    InitStatWithTarget();
                }
                else {
                    InitStatWithService();
                }

                statReference.Initialize();
            }
            if (!statReference.IsValid()) {
                Fail();
                return;
            }

            statReference.OnValueChange = Process;
            Status = Status.Waiting;

            UpdateProgress();
            return;
        }

        private void InitStatWithTarget() {
            if (trackInfo == null || trackInfo.target == null) {
                return;
            }

            statReference.initializeMode = StatReference.InitializeMode.Direct;
            if (trackInfo.target.TryGetComponent(out StatsManager statsManager) && statsManager.TryGetStat(statName, out var stat)) {
                statReference.SetStat(stat);
            }
        }

        private void InitStatWithService() {
            statReference.initializeMode = StatReference.InitializeMode.EventChannel;
            statReference.channel = channelReference;
        }

        public override void Untrack() {
            if (statReference == null) {
                return;
            }

            statReference.OnValueChange -= Process;
        }


        public virtual void Process(float oldVal, float newVal) {
            UpdateProgress();
        }


        protected static bool Validate<T>(T left, T right, Operator op) where T : IComparable<T> {
            int result = left.CompareTo(right);

            return op switch {
                Operator.GreaterThan => result > 0,
                Operator.GreaterThanOrEqual => result >= 0,
                Operator.LessThan => result < 0,
                Operator.LessThanOrEqual => result <= 0,
                _ => throw new ArgumentOutOfRangeException(nameof(op), op, "Invalid operator")
            };
        }

        protected override void UpdateProgress() {
            if (statReference == null) {
                return;
            }

            if (statReference.IsValid()) {
                if(Validate(statReference.value, value, @operator)) {
                    Progress = 100;
                    Success();
                    return;
                }
            }

            Progress = 0f;
        }

        public override bool IsCompleted() {
            return Status == Status.Success;
        }
    }
}