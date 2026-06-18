using UnityEngine;
using UnityEditor;
using System.Linq;

namespace Dk_Utils.StatSystem.EditorTools
{
    [CustomPropertyDrawer(typeof(ActiveStatModifier), true)]
    public class ActiveStatModifierPropertyDrawer : PropertyDrawer
    {
        private string[] disableProperties = { "timeLeft" };

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            EditorGUI.BeginProperty(position, label, property);

            var iterator = property.Copy();
            var end = property.GetEndProperty();
            iterator.NextVisible(true);

            GUIStyle foldoutStyle = new GUIStyle(EditorStyles.foldout);

            if (property.isExpanded = EditorGUI.Foldout(position, property.isExpanded, label, foldoutStyle)) {
                while (!SerializedProperty.EqualContents(iterator, end)) {
                    using (new EditorGUI.DisabledScope(disableProperties.Contains(iterator.name))) {
                        EditorGUILayout.PropertyField(iterator, true);
                    }
                    iterator.NextVisible(false);
                }
            }
            EditorGUI.EndProperty();
        }
    }
}