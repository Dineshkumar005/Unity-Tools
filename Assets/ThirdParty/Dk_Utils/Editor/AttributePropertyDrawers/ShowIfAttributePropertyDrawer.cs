using System;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Dk_Utils.Attributes;

namespace Dk_Utils.EditorTools {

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


/*

// using reflection

using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Dk_Utils.Attributes;

namespace Dk_Utils.EditorTools {
    [CustomPropertyDrawer(typeof(ShowIfAttribute))]
    public class ShowIfAttributePropertyDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var root = new VisualElement();
            var field = new PropertyField(property);
            root.Add(field);

            var showIf = (ShowIfAttribute)attribute;

            void UpdateVisibility() {
                object parent = GetParentObject(property);

                if (parent == null) {
                    root.style.display = DisplayStyle.None;
                    return;
                }

                object conditionValue = GetMemberValue(parent, showIf.fieldName);

                bool visible = EvaluateCondition(conditionValue, showIf.values);

                root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }



            field.RegisterCallback<AttachToPanelEvent>(_ => UpdateVisibility());

            root.schedule.Execute(UpdateVisibility).Every(100);

            UpdateVisibility();

            return root;
        }

        private static bool EvaluateCondition(object value, object[] values) {
            if (value == null)
                return false;

            if (values == null || values.Length == 0) {
                if (value is bool b)
                    return b;

                return true;
            }

            return values.Any(v => Equals(v, value));
        }

        private static object GetParentObject(SerializedProperty property) {
            string path = property.propertyPath.Replace(".Array.data[", "[");
            object obj = property.serializedObject.targetObject;

            string[] elements = path.Split('.');

            for (int i = 0; i < elements.Length - 1; i++) {
                string element = elements[i];

                if (element.Contains("[")) {
                    string name = element.Substring(0, element.IndexOf("["));
                    int index = Convert.ToInt32(
                        element.Substring(element.IndexOf("[") + 1).Replace("]", "")
                    );

                    obj = GetIndexedValue(obj, name, index);
                }
                else {
                    obj = GetMemberValue(obj, element);
                }

                if (obj == null)
                    return null;
            }

            return obj;
        }

        private static object GetMemberValue(object source, string name) {
            if (source == null)
                return null;

            var type = source.GetType();

            FieldInfo field = type.GetField(
                name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
            );

            if (field != null)
                return field.GetValue(source);

            PropertyInfo prop = type.GetProperty(
                name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
            );

            if (prop != null)
                return prop.GetValue(source);

            return null;
        }

        private static object GetIndexedValue(object source, string name, int index) {
            var enumerable = GetMemberValue(source, name) as System.Collections.IEnumerable;

            if (enumerable == null)
                return null;

            var en = enumerable.GetEnumerator();

            for (int i = 0; i <= index; i++) {
                if (!en.MoveNext())
                    return null;
            }

            return en.Current;
        }
    }
}

*/