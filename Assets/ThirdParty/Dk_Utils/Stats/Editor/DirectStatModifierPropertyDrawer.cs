using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace Dk_Utils.StatSystem.EditorTools
{
    [CustomPropertyDrawer(typeof(DirectStatModifier), true)]
    public class DirectStatModifierPropertyDrawer : PropertyDrawer {
        private string[] interpolatePropertyNames = {"duration", "timeLeft" };
        private string[] disableProperties = { "isValueCalculated", "calculatedValue", "timeLeft" };

        SerializedProperty interpolateProperty;
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            EditorGUI.BeginProperty(position, label, property);
            interpolateProperty = property.FindPropertyRelative("interpolate");

            var iterator = property.Copy();
            var end = property.GetEndProperty();

            iterator.NextVisible(true);

            GUIStyle foldoutStyle = new GUIStyle(EditorStyles.foldout);

            if (property.isExpanded = EditorGUI.Foldout(position, property.isExpanded, label, foldoutStyle)) {
                while (!SerializedProperty.EqualContents(iterator, end)) {
                    using (new EditorGUI.DisabledScope(disableProperties.Contains(iterator.name))) {
                        if (interpolatePropertyNames.Contains(iterator.name)) {
                            if (interpolateProperty.boolValue) {
                                EditorGUI.indentLevel++;
                                EditorGUILayout.PropertyField(iterator, true);
                                EditorGUI.indentLevel--;
                            }
                        }
                        else {
                            EditorGUILayout.PropertyField(iterator, true);
                        }
                    }
                    iterator.NextVisible(false);
                }
            }
            EditorGUI.EndProperty();
        }
    }
}