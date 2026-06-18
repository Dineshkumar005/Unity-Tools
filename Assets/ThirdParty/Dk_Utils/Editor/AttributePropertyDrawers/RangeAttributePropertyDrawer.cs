using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Dk_Utils.Attributes;
using RangeAttribute = Dk_Utils.Attributes.RangeAttribute;

namespace Dk_Utils.EditorTools {

    [CustomPropertyDrawer(typeof(RangeAttribute))]
    public class RangeAttributePropertyDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var rangeField = new RangeField();
            rangeField.BindProperty(property);



            RangeAttribute rangeAttribute = attribute as RangeAttribute;

            if (!string.IsNullOrEmpty(rangeAttribute.minPropertyName)) {
                SerializedProperty minProperty = property.serializedObject.FindProperty(rangeAttribute.minPropertyName);
                if (minProperty != null) {
                    if (minProperty.propertyType == SerializedPropertyType.Float) {
                        //slider.lowValue = minProperty.floatValue;
                        rangeField.min = minProperty.floatValue;
                    }
                    else if (minProperty.propertyType == SerializedPropertyType.Integer) {
                        //slider.lowValue = minProperty.intValue;
                        rangeField.min = minProperty.intValue;
                    }
                }
            }
            else {
                rangeField.min = rangeAttribute.min;
            }

            if (!string.IsNullOrEmpty(rangeAttribute.maxPropertyName)) {
                SerializedProperty maxProperty = property.serializedObject.FindProperty(rangeAttribute.maxPropertyName);

                if (maxProperty != null) {
                    if (maxProperty.propertyType == SerializedPropertyType.Float) {
                        //slider.highValue = maxProperty.floatValue;
                        rangeField.max = maxProperty.floatValue;
                    }
                    else if (maxProperty.propertyType == SerializedPropertyType.Integer) {
                        //slider.highValue = maxProperty.intValue;
                        rangeField.max= maxProperty.intValue;
                    }
                }
            }
            else {
                rangeField.max = rangeAttribute.max;
            }

            return rangeField;
        }

    }
}