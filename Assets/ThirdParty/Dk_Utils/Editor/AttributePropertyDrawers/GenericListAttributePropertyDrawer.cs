using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Dk_Utils.Attributes;

namespace Dk_Utils.EditorTools
{
    [CustomPropertyDrawer(typeof(GenericListAttribute))]
    public class GenericListAttributePropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var attr = attribute as GenericListAttribute;
            var list = new GenericListField();
            list.BindProperty(property, attr.baseType);
            return list;
        }
    }
}