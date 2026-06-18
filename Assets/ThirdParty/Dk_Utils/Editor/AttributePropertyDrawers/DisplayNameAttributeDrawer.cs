using UnityEngine;
using UnityEditor;
using Dk_Utils.Attributes;


namespace Dk_Utils.EditorTools
{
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