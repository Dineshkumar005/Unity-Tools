using Dk_Utils.Extensions;
using Dk_Utils.Inventory;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor.Inventory {
    internal class ItemView : VisualElement {

        private SerializedObject serializedObject;
        private Item item;
        private ScrollView scrollView;

        private readonly HashSet<string> ignoredProperties = new HashSet<string>() {
            "m_Script", "<ID>k__BackingField",
            "icon", "data", "categoryID",
            "dropActions", "useActions", "equipActions",
            "prefab", "dropPrefab", "equipPrefab"
        };

        public ItemView() {
            ApplyStyles();
            CreateScrollView();
        }

        private void ApplyStyles() {
            style.flexGrow = 1;
            style.flexShrink = 1;

            style.SetMargin(5, 5, 15, 5);
            style.SetPadding(5, 5, 5, 5);
            AddToClassList("dark-bg");
        }

        private void CreateScrollView() {
            scrollView = new ScrollView();
            scrollView.style.flexGrow = 1;
            scrollView.style.flexShrink = 1;

            Add(scrollView);
        }

        private void Rebuild() {
            var iterator = serializedObject.GetIterator();
            bool enterChildren = true;

            while (iterator.NextVisible(enterChildren)) {
                enterChildren = false;
                if (ignoredProperties.Contains(iterator.name))
                    continue;

                var field = new PropertyField();
                field.BindProperty(iterator.Copy());
                field.label = ObjectNames.NicifyVariableName(iterator.name);

                scrollView.Add(field);
            }
        }

        public void UpdateSelection(Item item, SerializedObject serializedObject) {
            if (item && this.item == item) {
                serializedObject.UpdateIfRequiredOrScript();
                return;
            }

            ClearAll();

            this.item = item;
            this.serializedObject = serializedObject;

            if (item)
                Rebuild();
        }

        private void ClearAll() {
            scrollView.Clear();
        }
    }
}
