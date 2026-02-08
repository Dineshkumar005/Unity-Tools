using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

[System.AttributeUsage(System.AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public class RangeAttribute : PropertyAttribute
{
    public float min;
    public float max;
    public string minPropertyName;
    public string maxPropertyName;

    public RangeAttribute(float min, float max)
    {
        this.min = min;
        this.max = max;
        this.minPropertyName = null;
        this.maxPropertyName = null;
    }

    public RangeAttribute(string minPropertyName, string maxPropertyName)
    {
        this.min = 0f; // Default value, will be set by the property
        this.max = 0f; // Default value, will be set by the property
        this.minPropertyName = minPropertyName;
        this.maxPropertyName = maxPropertyName;
    }

    public RangeAttribute(float min, string maxPropertyName)
    {
        this.min = min;
        this.max = 0f; // Default value, will be set by the property
        this.minPropertyName = null;
        this.maxPropertyName = maxPropertyName;
    }

    public RangeAttribute(string minPropertyName, float max)
    {
        this.min = 0f; // Default value, will be set by the property
        this.max = max;
        this.minPropertyName = minPropertyName;
        this.maxPropertyName = null;
    }
}

[CustomPropertyDrawer(typeof(RangeAttribute))]
public class RangeAttributePropertyDrawer : PropertyDrawer
{
    public override VisualElement CreatePropertyGUI(SerializedProperty property) {
        VisualElement baseElement = new VisualElement();

        baseElement.style.flexDirection = FlexDirection.Row;

        Slider slider = new Slider(property.displayName);
        slider.style.flexGrow = 2;
        baseElement.Add(slider);

        TextField field = new();
        field.style.flexGrow = 1;
        field.style.overflow = Overflow.Hidden;
        baseElement.Add(field);

        RangeAttribute rangeAttribute = attribute as RangeAttribute;
        bool isInt = fieldInfo.FieldType == typeof(int);

        slider.lowValue = rangeAttribute.min;
        slider.highValue = rangeAttribute.max;
        slider.value = isInt ? property.intValue : property.floatValue;
        slider.MarkDirtyRepaint();

        field.BindProperty(property);

        if (!string.IsNullOrEmpty(rangeAttribute.minPropertyName)) {
            SerializedProperty minProperty = property.serializedObject.FindProperty(rangeAttribute.minPropertyName);
            if (minProperty != null) {
                if(minProperty.propertyType == SerializedPropertyType.Float){
                    slider.lowValue = minProperty.floatValue;
                }
                else if(minProperty.propertyType == SerializedPropertyType.Integer) {
                    slider.lowValue = minProperty.intValue;
                }
            }
        }

        if (!string.IsNullOrEmpty(rangeAttribute.maxPropertyName)) {
            SerializedProperty maxProperty = property.serializedObject.FindProperty(rangeAttribute.maxPropertyName);

            if (maxProperty != null) {
                if (maxProperty.propertyType == SerializedPropertyType.Float) {
                    slider.highValue = maxProperty.floatValue;
                }
                else if (maxProperty.propertyType == SerializedPropertyType.Integer) {
                    slider.highValue = maxProperty.intValue;
                }
            }
        }

        slider.RegisterValueChangedCallback(
            (e) => {
                if (isInt) {
                    property.intValue = Mathf.RoundToInt(e.newValue);
                    field.SetValueWithoutNotify(property.intValue.ToString());
                }
                else {
                    property.floatValue = e.newValue;
                    field.SetValueWithoutNotify(property.floatValue.ToString());
                }
                property.serializedObject.ApplyModifiedProperties();
            }
        );

        field.RegisterValueChangedCallback(
            (e) => {
                //float value = (float)Convert.ToDouble(e.newValue);

                if(float.TryParse(e.newValue, out var value)){ 
                    field.value = Mathf.Clamp(value, slider.lowValue, slider.highValue).ToString();
                    slider.value = value;
                    slider.MarkDirtyRepaint();
                }
            }
        );

        return baseElement;
    }

}