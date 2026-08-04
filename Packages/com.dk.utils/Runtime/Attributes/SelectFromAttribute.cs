using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Dk_Utils.Attributes {

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    public class SelectFromAttribute : PropertyAttribute {

        public string sourceFieldName;

        public SelectFromAttribute(string sourceFieldName) : base(true) {
            this.sourceFieldName = sourceFieldName;
        }
    }
}
