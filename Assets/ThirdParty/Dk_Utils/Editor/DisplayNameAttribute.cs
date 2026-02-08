using UnityEngine;
using UnityEditor;

namespace Dk_Utils.EditorTools
{
    public class DisplayNameAttribute : PropertyAttribute
    {
        public string displayName;
        public DisplayNameAttribute(string displayName) {
            this.displayName = displayName;
        }
    }

    [CustomPropertyDrawer(typeof(DisplayNameAttribute))]
    public class DisplayNameAttributeDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            DisplayNameAttribute displayNameAttribute = (DisplayNameAttribute)attribute;
            label.text = displayNameAttribute.displayName;
            EditorGUI.PropertyField(position, property, label, true);
        }
    }
}