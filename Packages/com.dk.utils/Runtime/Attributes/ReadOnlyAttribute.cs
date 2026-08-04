using System;
using UnityEngine;

namespace Dk_Utils.Attributes {

    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
    public class ReadOnlyAttribute : PropertyAttribute {
        public bool nested = true;

        public ReadOnlyAttribute() : base(true){ }
        public ReadOnlyAttribute(bool nested) : base(true) {
            this.nested = nested;
        }
    }

}
