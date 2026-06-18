using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.EditorTools
{
    [UxmlElement]
    public partial class SelectionField : VisualElement
    {
        [UxmlAttribute]
        public string label {
            get => labelElement.text;
            set => labelElement.text = value;
        }

        private string selectButtonText;

        [UxmlAttribute]
        public string buttonText {
            get => selectButton.text;
            set {
                selectButton.text = value;
                selectButtonText = value;
            }
        }

        //public Func<object, object> setValue;
        public Func<VisualElement> makeItem;
        public Action<VisualElement, int> bindItem;
        public Func<string, IList> filter;
        public Func<object, string> getLabel;

        private Label labelElement;  //=> this.Q<Label>("Label");
        private Button selectButton; //=> this.Q<Button>("SelectButton");


        private SerializedProperty property;
        public object value {
            get => GetValue();
            set => SetValue(value);
        }

        public SelectionField() {
            style.flexDirection = FlexDirection.Row;

            labelElement = new Label("Label");
            Add(labelElement);  

            selectButton = new Button();
            selectButton.name = "SelectButton";
            selectButton.text = "Select";

            //selectButton.style.SetPadding(0, 3, 3, 3);
            //selectButton.style.SetMargin(0, 2, 0, 2);
            selectButton.style.flexGrow = 1;
            selectButton.style.unityTextAlign = TextAnchor.UpperLeft;
            Add(selectButton);

            style.alignItems = Align.Center;



            // Defer popup content creation until button click to ensure delegates are set
            selectButton.clicked += () => {
                var customPickerWindow = CustomPickerWindow.GetInstance();
                customPickerWindow.useCustomizedListView = true; ;
                customPickerWindow.makeItem = makeItem;
                customPickerWindow.bindItem = bindItem;
                customPickerWindow.title = label;
                customPickerWindow.filter = filter;
                customPickerWindow.dataSource = dataSource;
                customPickerWindow.onSelection = (selectedObj) => {
                    SetValue(selectedObj);
                    selectButton.text = getLabel(selectedObj) ?? "Select";
                };
                customPickerWindow.Show(selectButton.worldBound, label);

                //CustomPopupWindowContent customPopupWindowContent = new CustomPopupWindowContent {
                //};
                //UnityEditor.PopupWindow.Show(selectButton.worldBound, customPopupWindowContent);
            };
        }

        public SelectionField(SerializedProperty property, string label = null) : this() {
            BindProperty(property, label);
        }

        public void BindProperty(SerializedProperty property, string label = null) {
            this.label = label ?? property.displayName;
            this.property = property;
            string buttonText = getLabel?.Invoke(GetValue());
            if (string.IsNullOrEmpty(buttonText)) {
                buttonText = selectButtonText;
            }
            selectButton.text = buttonText;
        }

        private object GetValue() {
            if (property.propertyType == SerializedPropertyType.ObjectReference) {
                return property.objectReferenceValue;
            }
            else if (property.propertyType == SerializedPropertyType.ManagedReference) {
                return property.managedReferenceValue;
            }
            else {
                return property.boxedValue;
            }
        }

        private void SetValue(object obj) {
            Undo.RecordObject(property.serializedObject.targetObject, "Set Selection Field Value");
            property.boxedValue = obj;
            property.serializedObject.ApplyModifiedProperties();

        }

        public void UnBind() {
            property = null;
            selectButton.text = "Select";
            labelElement.text = label;
        }
    }
}