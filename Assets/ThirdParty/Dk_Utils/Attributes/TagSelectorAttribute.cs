using System;
using UnityEngine;

namespace Dk_Utils.Attributes {

    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
    public class TagSelectorAttribute : PropertyAttribute { }
}
