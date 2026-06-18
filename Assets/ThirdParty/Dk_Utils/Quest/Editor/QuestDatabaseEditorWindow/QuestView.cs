using Dk_Utils.EditorTools;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Dk_Utils.Quests {
    internal class QuestView : VisualElement {
        private SerializedObject serializedObject;
        private QuestSO questSO;
        private ScrollView scrollView;


        private readonly HashSet<string> ignoredProperties = new HashSet<string>() {
            "m_Script", "Icon", "Tags",
            "Description", "Objective",
            "removeOnComplete", "unTrackOnComplete",
            "QuestName", "QuestID",
            "Prerequisites"
        };

        public QuestView() {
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
            var iterator = serializedObject.FindProperty("info");
            var endProperty = iterator.GetEndProperty();
            bool enterChildren = true;

            while (iterator.NextVisible(enterChildren)) {

                if (enterChildren) {
                    enterChildren = false;
                }

                if (ignoredProperties.Contains(iterator.name))
                    continue;

                var field = new PropertyField();
                field.BindProperty(iterator.Copy());
                field.label = ObjectNames.NicifyVariableName(iterator.name);

                scrollView.Add(field);

                if (SerializedProperty.EqualContents(iterator, endProperty)) {
                    break;
                }
            }
        }

        public void UpdateSelection(QuestSO questSO, SerializedObject serializedObject) {
            if (questSO && this.questSO == questSO) {
                serializedObject.UpdateIfRequiredOrScript();
                return;
            }

            ClearAll();

            this.questSO = questSO;
            this.serializedObject = serializedObject;

            if (questSO)
                Rebuild();
        }

        private void ClearAll() {
            scrollView.Clear();
        }
    }
}
