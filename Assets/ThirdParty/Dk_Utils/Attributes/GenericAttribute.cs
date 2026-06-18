using System;
using UnityEngine;

namespace Dk_Utils.Attributes {

    [AttributeUsage(AttributeTargets.Field)]
    public class GenericAttribute : PropertyAttribute {
        public bool allowOnlySerializedTypes = true;

        public GenericAttribute(bool allowOnlySerializedTypes = true) {
            this.allowOnlySerializedTypes = allowOnlySerializedTypes;
        }
    }
}
