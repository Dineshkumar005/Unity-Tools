using UnityEngine;

namespace Dk_Utils.Attributes {
    public class DisplayNameAttribute : PropertyAttribute {
        public string displayName;
        public DisplayNameAttribute(string displayName) {
            this.displayName = displayName;
        }
    }
}
