using System;
using UnityEditor;
using UnityEngine;

namespace Dk_Utils.EditorTools
{
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
    public class TagSelectorAttribute : PropertyAttribute { }

    [CustomPropertyDrawer(typeof(TagSelectorAttribute))]
    public class TagSelectorAttributeDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            if (property.propertyType == SerializedPropertyType.String) {
                string[] tags = UnityEditorInternal.InternalEditorUtility.tags;
                int selectedIndex = System.Array.IndexOf(tags, property.stringValue);
                selectedIndex = EditorGUI.Popup(position, label.text, selectedIndex, tags);
                if (selectedIndex >= 0 && selectedIndex < tags.Length) {
                    property.stringValue = tags[selectedIndex];
                }

                EditorGUI.PropertyField(position, property, label, true);
            }
            else {
                EditorGUI.LabelField(position, label.text, "Use TagSelector with string.");
            }
        }
    }
}