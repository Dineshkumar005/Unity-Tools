using Codice.Utils;
using Dk_Utils.EditorTools;
using Dk_Utils.Extensions;
using Dk_Utils.Tools;
using Dk_Utils.Tools.ComponentActions;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Inventory.Editor {
    internal class ItemActionsPanel : VisualElement {
        
        private ScrollView scrollView;
        private VisualElement prefabSetupContainer;

        private SerializedObject serializedObject;
        private Item item;

        private ItemDatabase itemDatabase;
        private string prefabPath = "Prefabs";

        private readonly List<string> actionOptions = new List<string>();
        private readonly Dictionary<string, SerializedProperty> actionsPropertyDictionary = new();
        private readonly List<SerializedProperty> prefabProperties = new List<SerializedProperty>();
        private readonly List<Type> prefabTypes = new List<Type>();

        public ItemActionsPanel() {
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
            CreatePrefabSetupContainer();
            DrawPrefabsList();
            DrawItemDataField();
            DrawActions();
        }

        #region Icon

        private void DrawIconField() {
            var iconField = new SpriteField();
            iconField.name = "IconField";
            iconField.spriteField.labelElement.style.minWidth = Length.Percent(38);
            iconField.spriteField.labelElement.style.width = Length.Percent(38);
            iconField.preview.style.height = 96;

            EventCallback<ChangeEvent<UnityEngine.Object>> iconChangeCallback = e => {
                Undo.RegisterCompleteObjectUndo(item, "Select Icon");
                item.icon = e.newValue as Sprite;
            };
            iconField.RegisterCallback(iconChangeCallback);

            scrollView.Add(iconField);
            AddBreakLine();
        }

        private void BindIconField() {
            var iconField = this.Q<SpriteField>("IconField");
            iconField.value = item.icon;
        }

        private void UnbindIconField() {
        }

        #endregion

        #region Prefabs

        private void CreatePrefabSetupContainer() {
            prefabSetupContainer = new VisualElement();
            prefabSetupContainer.style.alignItems = Align.Stretch;

            var sourceField = new ObjectField();
            sourceField.name = "SourceField";
            sourceField.label = "Source";
            sourceField.objectType = typeof(GameObject);
            sourceField.labelElement.style.minWidth = Length.Percent(38);
            sourceField.labelElement.style.width = Length.Percent(38);
            prefabSetupContainer.Add(sourceField);

            var templateField = new ObjectField();
            templateField.name = "TemplateField";
            templateField.label = "Template";
            templateField.objectType = typeof(GameObject);
            templateField.labelElement.style.width = Length.Percent(38);
            templateField.labelElement.style.minWidth = Length.Percent(38);
            prefabSetupContainer.Add(templateField);

            var label = new Label();
            label.name = "SetupMessageLabel";
            label.text = string.Empty;
            label.enableRichText = true;
            label.style.fontSize = 11;
            label.style.color = new Color(255, 67, 75);
            prefabSetupContainer.Add(label);

            var saveBtn = new Button();
            saveBtn.name = "SavePrefabButton";
            saveBtn.text = "Save";
            prefabSetupContainer.Add(saveBtn);
        }

        private void AddPrefabSetupContainer(VisualElement element, int index) {
            ResetPrefabSetupContainer();

            var sourceField = prefabSetupContainer.Q<ObjectField>("SourceField");
            var templateField = prefabSetupContainer.Q<ObjectField>("TemplateField");
            var saveBtn = prefabSetupContainer.Q<Button>("SavePrefabButton");
            var label = prefabSetupContainer.Q<Label>("SetupMessageLabel");

            var prefabField = element.Q<ObjectField>("PrefabField");

            element.Add(prefabSetupContainer);
            EventCallback<ClickEvent> saveCallback = element => {

                Type componentType = prefabTypes[index] == typeof(GameObject) ? null : prefabTypes[index];
                var itemName = $"{item.name}_{prefabProperties[index].name}";

                if(ItemPrefabUtility.SetupPrefab(sourceField.value as GameObject, templateField.value as GameObject, itemName, prefabPath, componentType, out string message, out GameObject go)) {
                    prefabProperties[index].boxedValue = componentType == null ? go : go.GetComponent(componentType);
                    prefabField.value = componentType == null ? go : go.GetComponent(componentType);
                    prefabProperties[index].serializedObject.ApplyModifiedProperties();
                    ResetPrefabSetupContainer();
                }
                else {
                    label.text = message;
                }
            };
            saveBtn.RegisterCallback(saveCallback);
            saveBtn.userData = saveCallback;

            prefabSetupContainer.userData = element;
        }

        private void ResetPrefabSetupContainer() {
            prefabSetupContainer.RemoveFromHierarchy();
            prefabSetupContainer.userData = null;

            if(prefabSetupContainer.userData is EventCallback<ClickEvent> saveCallback) {
                prefabSetupContainer.UnregisterCallback(saveCallback);
                prefabSetupContainer = null;
            }
        }

        private void DrawPrefabsList() {
            AddHeader("Prefabs");

            var prefabsListView = new ListView();
            prefabsListView.name = "PrefabsListView";
            prefabsListView.showAddRemoveFooter = false;
            prefabsListView.showFoldoutHeader = false;
            prefabsListView.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
            prefabsListView.itemsSource = prefabProperties;
            prefabsListView.makeItem = () => {
                var element = new VisualElement();

                var header = new VisualElement();
                header.style.flexDirection = FlexDirection.Row;
                header.style.alignItems = Align.Center;
                element.Add(header);

                var prefabField = new ObjectField();
                prefabField.name = "PrefabField";
                prefabField.labelElement.style.width = Length.Percent(38);
                prefabField.labelElement.style.minWidth = Length.Percent(38);
                prefabField.style.flexGrow = 1;
                prefabField.style.flexShrink = 1;
                prefabField.SetEnabled(false);
                header.Add(prefabField);

                var setupBtn = new Button();
                setupBtn.name = "SetupButton";
                setupBtn.text = "Setup";
                setupBtn.style.width = 50;
                setupBtn.style.height = 20;
                header.Add(setupBtn);

                return element;
            };

            prefabsListView.bindItem = (e, i) => {
                var prefabField = e.Q<ObjectField>("PrefabField");
                var setupBtn = e.Q<Button>("SetupButton");

                prefabField.objectType = prefabTypes[i];
                prefabField.label = prefabProperties[i].displayName;
                prefabField.value = prefabProperties[i].objectReferenceValue;

                setupBtn.RegisterCallbackSafe<ClickEvent>(_=> AddPrefabSetupContainer(e, i));
            };

            prefabsListView.unbindItem = (e, i) => {
                var setupBtn = e.Q<Button>("SetupButton");
                setupBtn.UnregisterCallbackSafe<ClickEvent>();
            };

            scrollView.Add(prefabsListView);
            AddBreakLine();
        }

        private void BindPrefabsList() {
            var actionsFieldInfoList = item.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < actionsFieldInfoList.Length; i++) {
                var fieldInfo = actionsFieldInfoList[i];
                if (fieldInfo.FieldType != typeof(GameObject) && !typeof(Component).IsAssignableFrom(fieldInfo.FieldType)) {
                    continue;
                }

                if(!fieldInfo.Name.EndsWith("prefab", System.StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }

                var property = serializedObject.FindProperty(actionsFieldInfoList[i].Name);
                if (property != null) {
                    prefabProperties.Add(property);
                    prefabTypes.Add(fieldInfo.FieldType);
                }
            }

            var prefabsListView = this.Q<ListView>("PrefabsListView");
            prefabsListView.Rebuild();
        }

        private void UnbindPrefabsList() {
            prefabProperties.Clear();
            prefabTypes.Clear();
        }

        #endregion

        #region Item Data

        private void DrawItemDataField() {

            AddHeader("Item Data");

            var element = new VisualElement();

            var propField = new PropertyField();
            propField.name = "ItemDataField";
            element.Add(propField);

            scrollView.Add(element);
            AddBreakLine();
        }

        private void BindItemData() {
            var propField = this.Q<PropertyField>("ItemDataField");
            propField.BindProperty(serializedObject.FindProperty("data"));
        }

        private void UnbindItemData() {
            var propField = this.Q<PropertyField>("ItemDataField");
            propField.Unbind();
        }

        private void ResetItemData() {
            item.data = item.CreateDataContainer();
        }

        #endregion

        #region Actions

        private void DrawActions() {
            AddHeader("Actions");

            var element = new VisualElement();
            
            var actionsDropDown = new DropdownField();
            actionsDropDown.choices = actionOptions;
            actionsDropDown.labelElement.style.minWidth = 0;
            actionsDropDown.labelElement.style.width = 0;
            actionsDropDown.name = "ActionsDropDown";
            element.Add(actionsDropDown);


            var propertyField = new PropertyField();
            propertyField.name = "ActionsField";
            element.Add(propertyField);

            actionsDropDown.RegisterCallback<ChangeEvent<string>>( e => {
                propertyField.Unbind();
                if(actionsPropertyDictionary.TryGetValue(e.newValue, out var actionProp)) {
                    propertyField.BindProperty(actionProp);
                }
            });

            scrollView.Add(element);
            AddBreakLine();
        }

        private void BindActions() {
            var actionsFieldInfoList = item.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < actionsFieldInfoList.Length; i++) {
                if (actionsFieldInfoList[i].FieldType != typeof(List<ComponentAction>)) {
                    continue;
                }

                var property = serializedObject.FindProperty(actionsFieldInfoList[i].Name);
                if (property != null) {
                    actionOptions.Add(property.displayName);
                    actionsPropertyDictionary.Add(property.displayName, property);
                }
            }

            var actionsDropDown = this.Q<DropdownField>("ActionsDropDown");
            actionsDropDown.value = actionsDropDown.choices[0];

            var actionsField = this.Q<PropertyField>("ActionsField");
            if (actionsPropertyDictionary.TryGetValue(actionsDropDown.value, out var actionProp)) {
                actionsField.BindProperty(actionProp);
            }

        }

        private void UnbindActions() {
            actionOptions.Clear();
            actionsPropertyDictionary.Clear();

            var actionsField = this.Q<PropertyField>("ActionsField");
            actionsField.Unbind();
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

        public void UpdateSelection(Item item, SerializedObject serializedObject) {
            if (item && this.item == item) {
                serializedObject.UpdateIfRequiredOrScript();
                return;
            }

            UnbindItem();

            this.item = item;
            this.serializedObject = serializedObject;

            if(item)
                BindItem();
        }

        private void BindItem() {
            BindIconField();
            BindPrefabsList();
            BindItemData();
            BindActions();
            ResetPrefabSetupContainer();
        }

        private void UnbindItem() {
            UnbindIconField();
            UnbindPrefabsList();
            UnbindItemData();
            UnbindActions();
        }

        public void BindItemDatabase(ItemDatabase database) {
            if (database == null) {
                return;
            }
            this.itemDatabase = database;

            string registryFolder = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(itemDatabase));
            prefabPath = System.IO.Path.Combine(registryFolder, "Prefabs");
        }

        public void UnbindItemDatabase() {
            itemDatabase = null;
            prefabPath = string.Empty;
        }

        #endregion
    }
}
