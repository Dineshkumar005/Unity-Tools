using Dk_Utils.Attributes;
using UnityEditor;
using UnityEngine;


namespace Dk_Utils.Attributes.Editor {
    [CustomPropertyDrawer(typeof(DisplayNameAttribute))]
    public class DisplayNameAttributeDrawer : PropertyDrawer {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            DisplayNameAttribute displayNameAttribute = (DisplayNameAttribute)attribute;
            label.text = displayNameAttribute.displayName;
            EditorGUI.PropertyField(position, property, label, true);
        }
    }
}