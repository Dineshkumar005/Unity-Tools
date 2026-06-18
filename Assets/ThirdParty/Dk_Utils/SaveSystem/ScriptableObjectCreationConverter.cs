using UnityEngine;
using System;
using Newtonsoft.Json.Converters;

namespace Dk_Utils.SaveSystem
{
    public class ScriptableObjectCreationConverter : CustomCreationConverter<ScriptableObject>
    {
        public override ScriptableObject Create(Type objectType) {
            return ScriptableObject.CreateInstance(objectType);
        }
    }
}