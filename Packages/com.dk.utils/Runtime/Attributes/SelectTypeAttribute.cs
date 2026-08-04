using System;
using UnityEngine;

namespace Dk_Utils.Attributes {
    public class SelectTypeAttribute : PropertyAttribute {
        public enum NameType {
            Name,
            FullName,
            AssemblyQualifiedName
        }

        public Type[] types;
        public NameType nameType;

        public SelectTypeAttribute(NameType nameType, params Type[] types) : base(true) {
            this.types = types;
            this.nameType = nameType;
        }

        public SelectTypeAttribute(params Type[] types) : base(true) {
            this.types = types;
            nameType = NameType.AssemblyQualifiedName;
        }
    }
}
