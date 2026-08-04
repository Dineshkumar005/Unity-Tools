using Dk_Utils.Extensions;
using Dk_Utils.Quests;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor.Quests {
    internal class QuestActionsPanel : VisualElement {

        private ScrollView scrollView;
        private SerializedObject serializedObject;
        private QuestSO questSO;

        private readonly List<string> customDrawnProps = new() {
            "removeOnComplete", "unTrackOnComplete"
        };

        public QuestActionsPanel() {
            ApplyStyles();
            AddScrollView();

            DrawFields();
        }

        private void ApplyStyles() {
            style.flexGrow = 2;
            style.flexShrink = 1;
            style.maxWidth = 300;
            style.minWidth = 300;

            style.SetMargin(5, 5, 8, 5);
            style.SetPadding(5, 5, 5, 5);
            AddToClassList("dark-bg");
        }

        private void AddScrollView() {
            scrollView = new ScrollView();

            scrollView.style.flexGrow = 1;
            scrollView.style.flexShrink = 1;

            Add(scrollView);
        }

        private void DrawFields() {
            DrawIconField();
            DrawDescriptionAndObjectiveFields();
            DrawCustomDrawnProps();
            DrawTagsField();
            DrawPrerequisitesField();
        }

        #region Icon

        private void DrawIconField() {
            var iconField = new SpriteField();
            iconField.name = "IconField";
            iconField.spriteField.labelElement.style.minWidth = Length.Percent(38);
            iconField.spriteField.labelElement.style.width = Length.Percent(38);
            iconField.preview.style.height = 96;

            EventCallback<ChangeEvent<UnityEngine.Object>> iconChangeCallback = e => {
                Undo.RegisterCompleteObjectUndo(questSO, "Select Icon");
                questSO.info.Icon = e.newValue as Sprite;
            };
            iconField.RegisterCallback(iconChangeCallback);

            scrollView.Add(iconField);
            AddBreakLine();
        }

        private void BindIconField() {
            var iconField = this.Q<SpriteField>("IconField");
            iconField.value = questSO.info.Icon;
        }

        private void UnbindIconField() {
        }

        #endregion

        #region Tags
        private void DrawTagsField() {
            AddHeader("Tags");
            var tagsField = new ListView();
            tagsField.name = "TagsField";
            tagsField.headerTitle = "Tags";
            tagsField.showAddRemoveFooter = true;
            tagsField.showFoldoutHeader = true;
            scrollView.Add(tagsField);
            AddBreakLine();
        }

        private void BindTagsField() {
            var tagsField = this.Q<ListView>("TagsField");
            tagsField.BindProperty(serializedObject.FindProperty("info").FindPropertyRelative("Tags"));
        }
        private void UnbindTagsField() {
            var tagsField = this.Q<ListView>("TagsField");
            tagsField.Unbind();
        }

        #endregion

        #region Description / Objectives

        private void DrawDescriptionAndObjectiveFields() {
            AddHeader("Description And Objective");

            var descriptionField = new TextField();
            descriptionField.name = "DescriptionField";
            descriptionField.label = "Description";
            descriptionField.multiline = true;
            descriptionField.style.whiteSpace = WhiteSpace.Normal;
            descriptionField.verticalScrollerVisibility = ScrollerVisibility.Auto;
            descriptionField.style.minHeight = 3 * 19;
            descriptionField.style.maxHeight = 6 * 19;
            descriptionField.style.flexDirection = FlexDirection.Column;
            scrollView.Add(descriptionField);

            var objectiveField = new TextField();
            objectiveField.name = "ObjectiveField";
            objectiveField.label = "Objective";
            objectiveField.multiline = true;
            objectiveField.style.marginTop = 5;
            objectiveField.style.whiteSpace = WhiteSpace.Normal;
            objectiveField.verticalScrollerVisibility = ScrollerVisibility.Auto;
            objectiveField.style.minHeight = 3 * 19;
            objectiveField.style.maxHeight = 6 * 19;
            objectiveField.style.flexDirection = FlexDirection.Column;
            scrollView.Add(objectiveField);

            AddBreakLine();
        }

        private void BindDescriptionAndObjectiveFields() {
            var descriptionField = this.Q<TextField>("DescriptionField");
            descriptionField.BindProperty(serializedObject.FindProperty("info").FindPropertyRelative("Description"));

            var objectiveField = this.Q<TextField>("ObjectiveField");
            objectiveField.BindProperty(serializedObject.FindProperty("info").FindPropertyRelative("Objective"));
        }

        private void UnbindDescriptionAndObjectiveFields() {
            var descriptionField = this.Q<TextField>("DescriptionField");
            descriptionField.Unbind();

            var objectiveField = this.Q<TextField>("ObjectiveField");
            objectiveField.Unbind();
        }

        #endregion

        #region Tags
        private void DrawCustomDrawnProps() {
            AddHeader("Properties");

            var container = new VisualElement();
            container.name = "CustomPropertiesContainer";
            container.style.flexGrow = 0;
            container.style.flexShrink = 0;
            scrollView.Add(container);
            AddBreakLine();
        }

        private void BindCustomDrawnProps() {
            var propContainer = this.Q<VisualElement>("CustomPropertiesContainer");
            var infoProp = serializedObject.FindProperty("info");

            foreach (var propName in customDrawnProps) {
                var field = new PropertyField();
                field.name = propName;
                field.BindProperty(infoProp.FindPropertyRelative(propName));
                propContainer.Add(field);
            }
        }

        private void UnbindCustomDrawnProps() {
            var propContainer = this.Q<VisualElement>("CustomPropertiesContainer");
            propContainer.Unbind();
            propContainer.Clear();
        }

        #endregion

        #region Tags
        private void DrawPrerequisitesField() {
            AddHeader("Prerequisites");
            var prerequisitesField = new ListView();
            prerequisitesField.name = "PrerequisitesField";
            prerequisitesField.headerTitle = "Prerequisites";
            prerequisitesField.showAddRemoveFooter = true;
            prerequisitesField.showFoldoutHeader = true;
            scrollView.Add(prerequisitesField);
            AddBreakLine();
        }

        private void BindPrerequisitesField() {
            var prerequisitesField = this.Q<ListView>("PrerequisitesField");
            prerequisitesField.BindProperty(serializedObject.FindProperty("info").FindPropertyRelative("Prerequisites"));
        }
        private void UnbindPrerequisitesField() {
            var prerequisitesField = this.Q<ListView>("PrerequisitesField");
            prerequisitesField.Unbind();
        }

        #endregion

        #region Header/BreakLine

        private void AddHeader(string title) {
            var label = new Label();
            label.text = title;
            label.style.color = Color.white;
            label.style.fontSize = 11;
            label.style.backgroundColor = new Color(0.28f, 0.28f, 0.28f, 1f);
            label.style.SetMargin(1, 0, 7, 0);
            label.style.SetPadding(2, 0, 2, 5);
            scrollView.Add(label);
        }

        private void AddBreakLine() {
            var breakLine = new VisualElement();
            breakLine.style.height = 1;
            breakLine.style.backgroundColor = new Color(0.33f, 0.33f, 0.33f, 1f);
            breakLine.style.SetMargin(10, 0, 1, 0);
            scrollView.Add(breakLine);
        }

        #endregion


        #region Bind/Unbind/Selection

        public void UpdateSelection(QuestSO questSO, SerializedObject serializedObject) {
            if (questSO && this.questSO == questSO) {
                serializedObject.UpdateIfRequiredOrScript();
                return;
            }

            UnbindItem();

            this.questSO = questSO;
            this.serializedObject = serializedObject;

            if (questSO)
                BindItem();
        }

        private void BindItem() {
            BindIconField();
            BindTagsField();
            BindDescriptionAndObjectiveFields();
            BindCustomDrawnProps();
            BindPrerequisitesField();
        }

        private void UnbindItem() {
            UnbindIconField();
            UnbindTagsField();
            UnbindDescriptionAndObjectiveFields();
            UnbindCustomDrawnProps();
            UnbindPrerequisitesField();
        }

        public void BindItemDatabase(QuestDatabase questDatabase) {
        }

        public void UnbindItemDatabase() {
        }

        #endregion

    }
}
