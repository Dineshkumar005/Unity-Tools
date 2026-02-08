using UnityEditor;
using UnityEngine;
using System.Reflection;

namespace Dk_Utils.EditorTools
{

    public static class SerializedPropertyUtility
    {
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

        
    }
}