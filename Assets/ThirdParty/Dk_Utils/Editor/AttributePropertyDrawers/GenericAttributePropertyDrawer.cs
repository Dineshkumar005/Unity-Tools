using System;
using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.UIElements;
using Dk_Utils.Attributes;


namespace Dk_Utils.EditorTools
{
    [CustomPropertyDrawer(typeof(GenericAttribute))]
    public class GenericAttributePropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {

            var genericField = new GenericField();
            genericField.BindProperty(property);

            return genericField;
        }
    }
}