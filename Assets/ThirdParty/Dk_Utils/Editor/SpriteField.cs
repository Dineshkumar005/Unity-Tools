using Dk_Utils.EditorTool;
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.EditorTools
{
    [UxmlElement]
    public partial class SpriteField : VisualElement
    {
        [SerializeField]
        public VisualTreeAsset m_VisualTreeAsset;
        private Button selectButton;// => this.Q<Button>("SelectButton");
        private Label label;//=> this.Q<Label>("Label");
        private Label spriteName; //=> this.Q<Label>("SpriteName");
        //private Sprite _sprite;

        private SerializedProperty property;

        public Sprite value {
            get => property?.objectReferenceValue as Sprite;
            set {
                if(property != null) {
                    property.objectReferenceValue = value;
                }
                UpdateSpriteDisplay();
            }
        }

        public SpriteField() {
            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.flexGrow = 1;
            Add(header);

            label = new Label();
            header.Add(label);

            spriteName = new Label();
            spriteName.style.flexGrow = 1;
            header.Add(spriteName);

            VisualElement body = new VisualElement();
            body.style.flexGrow = 1;
            Add(body);

            selectButton = new Button();
            selectButton.style.flexGrow = 1;

            selectButton.style.SetMargin(2, 4, 2, 4);
            selectButton.style.SetPadding(10, 12, 10, 12);

            selectButton.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);

            selectButton.style.alignItems = Align.Auto;
            selectButton.style.justifyContent = Justify.FlexEnd;

            body.Add(selectButton);

            Label selectLabel = new Label("Select");

            selectLabel.style.SetPadding(4, 8, 4, 8);
            selectButton.Add(selectLabel);

            //m_VisualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Dk_Utils/Editor/SpriteField.uxml");
            //m_VisualTreeAsset.CloneTree(this);

            if (selectButton != null) {
                selectButton.clicked += () => {
                    UnityEditor.Search.SearchService.ShowObjectPicker(
                        (obj, b) => SetSprite(obj),
                        SetSprite,
                        "",
                        typeof(Sprite).Name,
                        typeof(Sprite));
                };
            }
            UpdateSpriteDisplay();
        }

        public SpriteField(SerializedProperty property, string label = null) : this() {
            Bind(property, label);
        }

        public void Bind(SerializedProperty property, string label = null) {
            if (IsSpriteReference(property)) {
                this.property = property;
                this.label.text = label ?? property.displayName;
                UpdateSpriteDisplay();
            }
        }

        public void UnBind() {
            UpdateSpriteDisplay();
        }

        private void SetSprite(object obj) {
            Undo.RecordObject(property.serializedObject.targetObject, "Set Sprite Field Value");
            Sprite sprite = obj as Sprite;
            property.boxedValue = sprite; // Use boxedValue to handle both ObjectReference and ManagedReference types
            property.serializedObject.ApplyModifiedProperties();
            UpdateSpriteDisplay();
        }

        private void UpdateSpriteDisplay() {
            Sprite sprite = property?.objectReferenceValue as Sprite;
            spriteName.text = sprite != null ? ObjectNames.NicifyVariableName(sprite.name) : string.Empty;
            selectButton.style.backgroundImage = sprite?.texture;
        }

        public bool IsSpriteReference(SerializedProperty property) {
            if (property.propertyType != SerializedPropertyType.ObjectReference)
                return false;

            var type = SerializedPropertyUtility.GetPropertyType(property);
            return type == typeof(Sprite);
        }
    }
}