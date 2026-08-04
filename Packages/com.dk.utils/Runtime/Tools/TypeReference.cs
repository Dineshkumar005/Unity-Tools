using Newtonsoft.Json;
using System;
using UnityEngine;

namespace Dk_Utils.Tools {

    public interface ITypeReference {
        public Type GetBaseType();
    }

    [Serializable]
    public class TypeReference : ITypeReference {
        [SerializeField, HideInInspector]
        private string TypeName;

        [JsonIgnore]
        private Type cachedType;

        public static implicit operator Type(TypeReference type) {
            if (type == null) return null;
            if (type.cachedType == null) {
                if (string.IsNullOrEmpty(type.TypeName)) {
                    return null;
                }

                type.cachedType = Type.GetType(type.TypeName);
            }

            return type.cachedType;
        }

        public Type GetBaseType() {
            return typeof(object);
        }
    }

    [Serializable]
    public class TypeReference<T> : ITypeReference {
        [SerializeField, HideInInspector]
        private string TypeName;

        [JsonIgnore]
        private Type cachedType;

        public static implicit operator Type(TypeReference<T> typeRef) {
            if (typeRef == null) return null;
            if (typeRef.cachedType == null) {
                if (string.IsNullOrEmpty(typeRef.TypeName)) {
                    return null;
                }

                var type = Type.GetType(typeRef.TypeName);
                if (type.IsAssignableFrom(typeof(T))) {
                    typeRef.cachedType = type;
                }
            }

            return typeRef.cachedType;
        }
        public Type GetBaseType() {
            return typeof(T);
        }

    }
}
