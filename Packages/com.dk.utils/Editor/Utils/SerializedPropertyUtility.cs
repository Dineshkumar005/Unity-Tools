using System;
using System.Reflection;
using UnityEditor;

namespace Dk_Utils.Editor {

    public static class SerializedPropertyUtility {
        public static System.Type GetPropertyType(SerializedProperty property) {
            object obj = property.serializedObject.targetObject;
            var type = obj.GetType();
            var field = type.GetField(property.propertyPath, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);

            if (field != null) {
                return field.FieldType;
            }

            // Handle nested or array properties if needed
            return null;
        }

        public static FieldInfo GetFieldInfo(this SerializedProperty property) {
            if (property == null) return null;

            // Start at the root object (e.g., the MonoBehaviour)
            object currentObject = property.serializedObject.targetObject;
            Type currentType = currentObject.GetType();
            FieldInfo finalField = null;

            // Clean the path to handle arrays
            string path = property.propertyPath.Replace(".Array.data[", "[");
            string[] elements = path.Split('.');

            foreach (var element in elements) {
                if (element.Contains("[")) {
                    // 1. Handle Array/List Element
                    string name = element.Substring(0, element.IndexOf("["));
                    int index = int.Parse(element.Substring(element.IndexOf("[") + 1).Replace("]", ""));

                    finalField = GetField(currentType, name);
                    if (finalField == null) return null;

                    // Get the actual list/array object to find the element's runtime type
                    currentObject = GetValue(currentObject, finalField);
                    currentObject = GetElementAtIndex(currentObject, index);

                    if (currentObject != null) {
                        currentType = currentObject.GetType();
                    }
                    else {
                        currentType = GetElementType(finalField.FieldType);
                    }
                }
                else {
                    // 2. Handle Standard Field
                    finalField = GetField(currentType, element);
                    if (finalField == null) return null;

                    currentType = finalField.FieldType;

                    // If we have an object instance, get it to handle [SerializeReference] 
                    // or derived types (like Parameter<T> inside IParameter)
                    if (currentObject != null) {
                        currentObject = GetValue(currentObject, finalField);
                        if (currentObject != null) {
                            currentType = currentObject.GetType();
                        }
                    }
                }
            }

            return finalField;
        }

        private static object GetValue(object source, FieldInfo field) {
            if (source == null) return null;
            return field.GetValue(source);
        }

        private static object GetElementAtIndex(object array, int index) {
            if (array is System.Collections.IList list) {
                if (index < list.Count) return list[index];
            }
            return null;
        }

        // Ensure your GetField handles private fields and inheritance
        private static FieldInfo GetField(Type type, string name) {
            while (type != null) {
                var f = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                if (f != null) return f;
                type = type.BaseType;
            }
            return null;
        }

        static Type GetElementType(Type type) {
            if (type.IsArray)
                return type.GetElementType();

            if (type.IsGenericType)
                return type.GetGenericArguments()[0];

            return type;
        }

        public static bool IsPropertyValid(SerializedProperty prop) {
            if (prop == null) return false;

            try {
                // Just attempting to read serializedObject will throw if it has "disappeared"
                var so = prop.serializedObject;
                return so != null && so.targetObject != null && !string.IsNullOrEmpty(prop.propertyPath);
            }
            catch (System.ObjectDisposedException) {
                return false;
            }
            catch (System.NullReferenceException) {
                return false;
            }
        }
    }
}