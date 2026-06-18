using UnityEditor;
using System;
using System.Linq;
using System.Collections.Generic;

namespace Dk_Utils.EditorTools {
    public static class TypeUtility {
        public static IEnumerable<Type> GetDerivedSerializableTypes(Type baseType) {
            return TypeCache
                .GetTypesDerivedFrom(baseType);
                //.Where(t => t.IsDefined(typeof(SerializableAttribute), false) || t.IsAssignableFrom(typeof(UnityEngine.Object)));
        }

        public static string GetNiceTypeName(Type type) {
            if (!type.IsGenericType)
                return type.Name;

            string name = type.Name;
            int index = name.IndexOf('`');
            if (index >= 0)
                name = name.Substring(0, index);

            var args = type.GetGenericArguments()
                           .Select(GetNiceTypeName);

            return $"{name}<{string.Join(", ", args)}>";
        }
    }
}