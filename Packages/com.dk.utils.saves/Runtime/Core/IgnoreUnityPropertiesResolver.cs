using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.Reflection;

namespace Dk_Utils.Saves {
    public class IgnoreUnityPropertiesResolver : DefaultContractResolver {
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