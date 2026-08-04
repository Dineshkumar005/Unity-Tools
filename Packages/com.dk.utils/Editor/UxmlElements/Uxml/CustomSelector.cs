using UnityEngine.UIElements;

namespace Dk_Utils.Editor {
    [UxmlElement]
    public partial class CustomSelector : VisualElement {
        private const string uxmlPath = "Packages/com.dk.utils.core/Editor/Tools/Uxml/CustomSelector.uxml";


        public VisualTreeAsset m_VisualTreeAsset;

        public Button selectButton => this.Q<Button>();
        public PopupWindow popupWindow;

        public CustomSelector() {
            m_VisualTreeAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(uxmlPath);
            m_VisualTreeAsset.CloneTree(this);

            if (selectButton != null) {
                selectButton.clicked += () => {
                    if (popupWindow == null) {
                        popupWindow = new PopupWindow();
                        popupWindow.style.position = Position.Absolute;
                        popupWindow.style.width = 200;
                        popupWindow.style.height = 300;
                        popupWindow.text = "Select an option";
                        popupWindow.Add(new Label("Option 1"));
                        popupWindow.Add(new Label("Option 2"));
                    }
                };
            }
        }

    }
}