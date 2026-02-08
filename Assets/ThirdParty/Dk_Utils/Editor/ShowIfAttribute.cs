using System;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.EditorTool {
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
    public class ShowIfAttribute : PropertyAttribute {
        public string fieldName;
        public object[] values;

        public ShowIfAttribute(string field, params object[] values) {
            this.fieldName = field;
            this.values = values;
        }

        public ShowIfAttribute(string field, object value) {
            this.fieldName = field;
            this.values = new object[] { value };
        }

        public ShowIfAttribute(string field) {
            this.fieldName = field;
            this.values = null;
        }
    }

    [CustomPropertyDrawer(typeof(ShowIfAttribute))]
    public class ShowIfAttributePropertyDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var root = new VisualElement();
            var field = new PropertyField(property);
            root.Add(field);

            var showIf = (ShowIfAttribute)attribute;

            string path = property.propertyPath;
            int lastDot = path.LastIndexOf('.');
            string parentPath = lastDot > 0 ? path.Substring(0, lastDot) : "";
            string conditionPath = string.IsNullOrEmpty(parentPath)
                ? showIf.fieldName
                : parentPath + "." + showIf.fieldName;

            SerializedProperty conditionProperty =
                property.serializedObject.FindProperty(conditionPath);

            if (conditionProperty == null) {
                root.style.display = DisplayStyle.None;
                return root;
            }

            void UpdateVisibility() {
                bool visible = EvaluateCondition(conditionProperty, showIf.values);
                root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }

            field.TrackPropertyValue(conditionProperty, _ => UpdateVisibility());

            UpdateVisibility();
            return root;
        }

        private bool EvaluateCondition(SerializedProperty conditionProperty, object[] values) {
            switch (conditionProperty.propertyType) {
                case SerializedPropertyType.Boolean:
                    if (values == null || values.Length == 0)
                        return conditionProperty.boolValue;
                    return values.Contains(conditionProperty.boolValue);

                case SerializedPropertyType.Enum:
                    int enumIndex = conditionProperty.enumValueIndex;
                    if (values == null || values.Length == 0)
                        return true;

                    return values.Any(v => Convert.ToInt32(v) == enumIndex);

                case SerializedPropertyType.Integer:
                    return values == null || values.Contains(conditionProperty.intValue);

                case SerializedPropertyType.Float:
                    return values == null || values.Contains(conditionProperty.floatValue);

                case SerializedPropertyType.String:
                    return values == null || values.Contains(conditionProperty.stringValue);

                case SerializedPropertyType.ObjectReference:
                    return values == null
                        ? conditionProperty.objectReferenceValue != null
                        : values.Contains(conditionProperty.objectReferenceValue);
            }

            return true;
        }
    }
}
