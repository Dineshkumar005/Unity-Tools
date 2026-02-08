using UnityEngine;
using Unity.Plastic.Newtonsoft.Json;
using Unity.Plastic.Newtonsoft.Json.Utilities;
using System;
using Unity.Plastic.Newtonsoft.Json.Converters;
using System.Globalization;
using System.IO;
using System.Text;

namespace Dk_Utils.SaveSystem
{
    public class ScriptableObjectCreationConverter : CustomCreationConverter<ScriptableObject>
    {
        public override ScriptableObject Create(Type objectType) {
            return ScriptableObject.CreateInstance(objectType);
        }
    }
}