using System;
using UnityEngine;

namespace Dk_Utils.Attributes {
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class GenericListAttribute : PropertyAttribute {
        public string fieldName;
        public Type baseType;
        public bool allowAddOrRemove = true;

        public GenericListAttribute() : base(true) {

        }

        public GenericListAttribute(string fieldName) : base(true) {
            this.fieldName = fieldName;
        }

        public GenericListAttribute(Type baseType) : base(true) {
            this.baseType = baseType;
        }

        public GenericListAttribute(bool allowAddOrRemove) : base(true) {
            this.allowAddOrRemove = allowAddOrRemove;
        }
        public GenericListAttribute(Type baseType, bool allowAddOrRemove) : base(true) {
            this.baseType = baseType;
            this.allowAddOrRemove = allowAddOrRemove;
        }
    }

}
