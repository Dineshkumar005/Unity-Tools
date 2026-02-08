using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;

namespace Dk_Utils.Inventory.Editor
{
    [CustomPropertyDrawer(typeof(BasicItemSlot), true)]
    [CustomPropertyDrawer(typeof(GenericItemSlot<>), true)]
    public class BasicItemSlotPropertyDrawer : PropertyDrawer
    {

        public override VisualElement CreatePropertyGUI(SerializedProperty property) {

            Foldout foldout = new Foldout();
            foldout.BindProperty(property);

            var itemProp = property.FindPropertyRelative("item");
            var itemField = new PropertyField(itemProp, "Item");
            foldout.Add(itemField);

            var itemDataProp = property.FindPropertyRelative("itemData");
            var itemDataField = new PropertyField(itemDataProp, "Data");
            foldout.Add(itemDataField);

            Func<object, object> deepGenerate = (data) => {
                if(data == null) {
                    return null;
                }

                var newDataInstance = Activator.CreateInstance(data.GetType());

                // Copy values from generatedData → newDataInstance (if needed)
                foreach (var field in data.GetType()
                                                   .GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)) {
                    field.SetValue(newDataInstance, field.GetValue(data));
                }
                return newDataInstance;
            };

            itemDataProp.boxedValue = deepGenerate(itemDataProp.boxedValue);
            itemDataProp.serializedObject.ApplyModifiedProperties();
            itemDataProp.serializedObject.Update();

            Action updateData = () => {
                if (itemProp.boxedValue is Item item) {
                    var data = item.GenerateData();
                    itemDataField.style.display = DisplayStyle.Flex;


                    if (itemDataProp.boxedValue == null || itemDataProp.boxedValue.GetType() != data.GetType()) {
                        itemDataProp.boxedValue = data;
                    }

                    foldout.text = item.name;
                }
                else {
                    itemDataField.style.display = DisplayStyle.None;
                    itemDataProp.boxedValue = null;

                    foldout.text = "Empty";
                }

                itemDataProp.serializedObject.ApplyModifiedProperties();
                itemDataProp.serializedObject.Update();
            };


            itemField.TrackPropertyValue(itemProp,
                _ => {
                    updateData();
                }
            );

            updateData();

            return foldout;
        }
    }
}