using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Dk_Utils.StatSystem.EditorTools
{
    [CustomPropertyDrawer(typeof(CycleStatModifier), true)]
    public class CycleStatModifierPropertyDrawer : PropertyDrawer
    {
        private string[] disableProperties = { "cycleTimeLeft", "timeLeft" };
        private string[] activeProperties = { "duration" , "timeLeft"};
        private SerializedProperty isActiveProperty;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            EditorGUI.BeginProperty(position, label, property);
            isActiveProperty = property.FindPropertyRelative("isActive");

            var iterator = property.Copy();
            var end = property.GetEndProperty();

            iterator.NextVisible(true);
            GUIStyle foldoutStyle = new GUIStyle(EditorStyles.foldout);


            if (property.isExpanded = EditorGUI.Foldout(position, property.isExpanded, label, foldoutStyle)) {
                while (!SerializedProperty.EqualContents(iterator, end)) {
                    using (new EditorGUI.DisabledScope(disableProperties.Contains(iterator.name))) {
                        if (activeProperties.Contains(iterator.name)) {
                            if (isActiveProperty.boolValue) {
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