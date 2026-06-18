using UnityEngine;

namespace Dk_Utils.Attributes
{
    [System.AttributeUsage(System.AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public class RangeAttribute : PropertyAttribute {
        public float min;
        public float max;
        public string minPropertyName;
        public string maxPropertyName;

        public RangeAttribute(float min, float max) {
            this.min = min;
            this.max = max;
            this.minPropertyName = null;
            this.maxPropertyName = null;
        }

        public RangeAttribute(string minPropertyName, string maxPropertyName) {
            this.min = 0f; // Default value, will be set by the property
            this.max = 0f; // Default value, will be set by the property
            this.minPropertyName = minPropertyName;
            this.maxPropertyName = maxPropertyName;
        }

        public RangeAttribute(float min, string maxPropertyName) {
            this.min = min;
            this.max = 0f; // Default value, will be set by the property
            this.minPropertyName = null;
            this.maxPropertyName = maxPropertyName;
        }

        public RangeAttribute(string minPropertyName, float max) {
            this.min = 0f; // Default value, will be set by the property
            this.max = max;
            this.minPropertyName = minPropertyName;
            this.maxPropertyName = null;
        }
    }
}
