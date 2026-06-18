using System;
using UnityEngine;

namespace Dk_Utils.Attributes {

    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
    public class ShowIfAttribute : PropertyAttribute {
        public string fieldName;
        public object[] values;

        public ShowIfAttribute(string field, params object[] values) {
            this.fieldName = field;
            this.values = values;
        }

        public ShowIfAttribute(string field, object value) {
            this.fieldName = field;
            this.values = new object[] { value };
        }

        public ShowIfAttribute(string field) {
            this.fieldName = field;
            this.values = null;
        }
    }
}
