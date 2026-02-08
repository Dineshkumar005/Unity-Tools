using System.Reflection;
using Unity.Plastic.Newtonsoft.Json;
using Unity.Plastic.Newtonsoft.Json.Serialization;
using System;
using UnityEngine;

namespace Dk_Utils.SaveSystem
{
    public class IgnoreUnityPropertiesResolver : DefaultContractResolver
    {
        protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization) {
            JsonProperty property = base.CreateProperty(member, memberSerialization);

            // Ignore deprecated or problematic Unity properties
            if (property.PropertyName == "rigidbody" || property.PropertyName == "rigidbody2D") {
                property.ShouldSerialize = _ => false;
            }

            return property;
        }

        protected override JsonContract CreateContract(Type objectType) {
            return base.CreateContract(objectType);
        }
    }
}