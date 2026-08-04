using Newtonsoft.Json.Converters;
using System;
using UnityEngine;

namespace Dk_Utils.Saves {
    public class ScriptableObjectCreationConverter : CustomCreationConverter<ScriptableObject> {
        public override ScriptableObject Create(Type objectType) {
            return ScriptableObject.CreateInstance(objectType);
        }
    }
}