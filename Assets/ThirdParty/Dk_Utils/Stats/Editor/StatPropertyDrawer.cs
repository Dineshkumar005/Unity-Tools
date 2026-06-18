using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Dk_Utils.StatSystem.EditorTools
{
    //[CustomPropertyDrawer(typeof(Stat), true)]
    public class StatPropertyDrawer : PropertyDrawer
    {
        private string[] hiddenProperties = { "statModifiers" };

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            EditorGUI.BeginProperty(position, label, property);

            var iterator = property.Copy();
            var end = property.GetEndProperty();

            iterator.NextVisible(true);

            Rect fieldRect = position;
            fieldRect.height = EditorGUIUtility.singleLineHeight;

            GUIStyle foldoutStyle = new GUIStyle(EditorStyles.foldout);
            if (property.isExpanded = EditorGUI.Foldout(fieldRect, property.isExpanded, label, foldoutStyle)) {

                SerializedProperty isDynamicProp = property.FindPropertyRelative("isDynamic");
                SerializedProperty currentValProp = property.FindPropertyRelative("_currentValue");

                while (!SerializedProperty.EqualContents(iterator, end)) {
                    if (hiddenProperties.Contains(iterator.name)) {
                        iterator.NextVisible(false);
                        continue;
                    }

                    fieldRect.y += fieldRect.height + EditorGUIUtility.standardVerticalSpacing;
                    fieldRect.height = EditorGUI.GetPropertyHeight(iterator, true);

                    GUI.enabled = iterator.name != "_currentValue" || isDynamicProp.boolValue;
                    EditorGUI.PropertyField(fieldRect, iterator, true);
                    GUI.enabled = true;
                    iterator.NextVisible(false);
                }
            }
            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
            float height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

            if (property.isExpanded) {
                SerializedProperty iterator = property.Copy();
                SerializedProperty end = property.GetEndProperty();

                bool enterChildren = true;
                while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, end)) {
                    if (hiddenProperties.Contains(iterator.name)) {
                        continue;
                    }

                    height += EditorGUI.GetPropertyHeight(iterator, true) + EditorGUIUtility.standardVerticalSpacing;
                    enterChildren = false;
                }
            }

            return height;
        }
    }
}