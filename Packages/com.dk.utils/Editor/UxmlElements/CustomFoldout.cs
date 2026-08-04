using Dk_Utils.Extensions;
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor {

    [UxmlElement]
    public partial class CustomFoldout : BindableElement, INotifyValueChanged<bool> {

        private Func<VisualElement> makeHeader;
        public Func<VisualElement> MakeHeader {
            get => makeHeader;
            set {
                makeHeader = value;
                RebuildHeader();
            }
        }

        private VisualElement headerContainer;
        private VisualElement bodyContainer;
        private VisualElement toggle;
        private VisualElement header;

        private SerializedProperty _boundProperty;

        private bool _isExpanded = true;

        public override VisualElement contentContainer => bodyContainer;

        public bool IsVisible => _isExpanded;

        private string _headerTitle;

        [UxmlAttribute]
        public string text {
            get => _headerTitle;
            set {
                _headerTitle = value;
                if (header is Label label) {
                    label.text = _headerTitle;
                }
                else {
                    var title = header?.Q<Label>("Title");
                    if (title != null) title.text = _headerTitle;
                }
            }
        }

        [UxmlAttribute]
        public bool value {
            get => _isExpanded;
            set {
                if (value == _isExpanded) return;
                var previous = _isExpanded;
                SetValueWithoutNotify(value);
                using (var evt = ChangeEvent<bool>.GetPooled(previous, value)) {
                    evt.target = this;
                    SendEvent(evt);
                }
            }
        }

        public VisualElement Header {
            get { return header; }
        }

        public CustomFoldout() : this(string.Empty) { }

        public CustomFoldout(string title) {
            _headerTitle = title;
            AddStyles();
            AddHeaderContainer();
            AddBodyContainer();
            AddToggle();
            AddDefaultHeader();
            RebuildHeader();

            SetExpandedState(true);
        }

        public void SetValueWithoutNotify(bool newValue) {
            SetExpandedState(newValue);
        }

        public void BindProperty(SerializedProperty property) {
            _boundProperty = property;
            if (_boundProperty == null) {
                //bindingPath = string.Empty;
                return;
            }

            //bindingPath = _boundProperty.propertyPath;

            if (string.IsNullOrEmpty(_headerTitle) || _headerTitle == "Foldout") {
                text = _boundProperty.displayName;
            }
            SetValueWithoutNotify(_boundProperty.isExpanded);
        }

        public void UnbindProperty() {
            _boundProperty = null;
            //bindingPath = string.Empty;
        }

        private void AddStyles() {
            style.flexGrow = 1;
        }

        private void AddBodyContainer() {
            bodyContainer = new VisualElement {
                name = "Body"
            };
            bodyContainer.style.flexGrow = 1;

            bodyContainer.style.backgroundColor = new Color(0f, 0f, 0f, 0.15f);

            bodyContainer.style.borderTopLeftRadius = 4f;
            bodyContainer.style.borderTopRightRadius = 4f;
            bodyContainer.style.borderBottomLeftRadius = 4f;
            bodyContainer.style.borderBottomRightRadius = 4f;

            bodyContainer.style.marginTop = 4f;
            bodyContainer.style.paddingTop = 6f;
            bodyContainer.style.paddingBottom = 6f;
            bodyContainer.style.paddingLeft = 8f;
            bodyContainer.style.paddingRight = 8f;

            hierarchy.Add(bodyContainer);
        }

        private void AddHeaderContainer() {
            VisualElement headerRoot = new VisualElement();
            headerRoot.style.flexDirection = FlexDirection.Row;
            headerRoot.style.alignItems = Align.Center;
            headerRoot.name = "CustomeFoldoutHeader";

            headerContainer = new VisualElement();
            headerContainer.style.flexDirection = FlexDirection.Row;
            headerContainer.style.alignItems = Align.Center;
            headerContainer.style.flexGrow = 1;

            headerRoot.Add(headerContainer);
            hierarchy.Add(headerRoot);
        }

        private void RebuildHeader() {
            if (header != null) {
                header.RemoveFromHierarchy();
            }

            if (makeHeader == null) {
                AddDefaultHeader();
                return;
            }

            header = makeHeader.Invoke();
            headerContainer.Add(header);
        }

        private void AddDefaultHeader() {
            header = new Label(_headerTitle) {
                name = "Title"
            };
            header.style.flexGrow = 1;
            header.style.paddingLeft = 2;
            header.style.unityTextAlign = TextAnchor.MiddleLeft;
            headerContainer.Add(header);
        }

        private void AddToggle() {
            Button viewBtn = VisualElementExtensions.CreateButton("ViewButton", "d_scenevis_visible");
            viewBtn.RegisterCallback<ClickEvent>((e) => {
                value = !_isExpanded;
            });

            this.toggle = viewBtn;

            VisualElement headerRoot = this.Q<VisualElement>("CustomeFoldoutHeader");
            headerRoot.Add(toggle);
        }

        private void SetExpandedState(bool expand) {
            _isExpanded = expand;

            bodyContainer.style.display = expand ? DisplayStyle.Flex : DisplayStyle.None;
            toggle.SetEditorIconBG(expand ? "d_scenevis_visible" : "d_scenevis_hidden");

            if (_boundProperty != null && _boundProperty.isExpanded != expand) {
                _boundProperty.isExpanded = expand;
                _boundProperty.serializedObject.ApplyModifiedProperties();
            }
        }

        public void ShowToggle() {
            toggle.Show();
        }

        public void HideToggle() {
            toggle.Hide();
        }
    }
}