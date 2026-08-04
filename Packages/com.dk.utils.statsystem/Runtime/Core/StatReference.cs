using Dk_Utils.Events;
using System;
using UnityEngine;

namespace Dk_Utils.StatSystem {
    [System.Serializable]
    public class StatReference {
        public enum InitializeMode {
            Direct,
            EventChannel
        }

        public string name;
        public InitializeMode initializeMode;
        public EventChannelReference channel;


        public event Action<float, float> OnValueChange {
            add {
                if (stat != null)
                    stat.OnValueChange += value;
            }
            remove {
                if (stat != null)
                    stat.OnValueChange -= value;
            }
        }

        [SerializeField]
        private Stat stat = null;

        public StatReference() {

        }

        public StatReference(string name, InitializeMode mode = InitializeMode.Direct) {
            this.name = name;
            this.initializeMode = mode;
        }

        public float value {
            get {
                if (stat == null) {
                    if (initializeMode == InitializeMode.EventChannel) {
                        Initialize();
                    }
                }
                return stat?.currentValue ?? 0;
            }
            set {
                if (stat == null) {
                    if (initializeMode == InitializeMode.EventChannel) {
                        Initialize();
                    }
                }
                stat?.SetDynamicValue(value);
            }
        }

        public int intValue => stat?.intValue ?? 0;

        public float minValue => stat?.min ?? 0;
        public float maxValue => stat?.min ?? 0;
        public StatValueType valueType => stat?.ValueType ?? StatValueType.Value;


        public void Initialize() {
            if (initializeMode == InitializeMode.Direct) {
                return;
            }

            if (channel != null) {
                channel.Initialize();
                var cc = channel?.GetChannel()?.RequestServiceProvider(
                    new EventServiceRequestParameters {
                        ServiceType = typeof(Stat),
                        Sender = this,
                        Parameter = name,
                        DataFilter = (data) => data is Stat s && s.Name == name
                    });

                cc.TryGetValue(0, out stat);
            }
        }

        public void SetStat(Stat value) {
            if (name == value.Name) {
                stat = value;
            }
        }

        public bool IsValid() => stat != null;

        public static implicit operator float(StatReference reference) {
            return reference.value;
        }

        public static implicit operator int(StatReference reference) {
            return reference.intValue;
        }
    }
}