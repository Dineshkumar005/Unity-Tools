using Dk_Utils.Editor;
using Dk_Utils.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.StateMachine.Editor {
    [System.Serializable]
    public class ContextProviderView {
        #region editor
        //[SerializeReference]
        //private StateMachine stateMachine;

        //[SerializeReference]
        //private RuntimeStateMachine runtimeStateMachine;

        //[SerializeField]
        private SerializedProperty property;

        public Action<SerializedProperty> OnRequestEdit;


        private ListView view;

        [SerializeField]
        private bool isExpanded = true;

        VisualElement container => view.Q<ScrollView>();


        #endregion

        private List<Type> contextProviderTypes;

        public void Initialize(ListView scrollView) {
            contextProviderTypes = GetContextProviders();
            this.view = scrollView;

            InitializeUI();
        }

        #region ui

        private void InitializeUI() {
            view.AddToClassList("clear-list");

            view.RegisterCallbackOnce<GeometryChangedEvent>(e => {
                var foldOut = view.Q<VisualElement>("ListFoldout");
                foldOut.RegisterCallback<ClickEvent>(_ => ToggleList(null));

                var headerLabel = view.Q<Label>("HeaderLabel");
                headerLabel.RegisterCallback<ClickEvent>(_ => ToggleList(null));

                //var noneContainer = container.Q<VisualElement>("unity-content-and-vertical-scroll-container");
                //noneContainer.Q<VisualElement>("unity-content-container").style.display = DisplayStyle.None;

                ToggleList(isExpanded);
            });

            view.showAddRemoveFooter = false;
        }

        private void ToggleList(Nullable<bool> toggle) {
            bool value = toggle ?? container.style.display.value != DisplayStyle.Flex;
            var foldOut = view.Q<VisualElement>("ListFoldout");

            if (value) {
                container.style.display = DisplayStyle.Flex;
                foldOut.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("In Foldout on").image as Texture2D);
            }
            else {
                container.style.display = DisplayStyle.None;
                foldOut.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("In Foldout").image as Texture2D);
            }

            isExpanded = value;
        }

        private void EnableAdd(bool enable) {
            var addButton = view.Q<VisualElement>("Header").Q<Button>("AddButton");
            addButton.SetEnabled(enable);
        }

        private Button CreateButton(string name, string bg_name = null) {
            Button button = new Button();
            button.name = name;

            button.style.width = 18;
            button.style.height = 18;

            button.style.SetPadding(0, 0, 0, 0);
            button.style.SetMargin(1, 0, 1, 1);

            button.style.SetBorderRadius(3, 3, 3, 3);
            button.style.SetBorder(1, 1, 1, 1);
            var borderColor = new Color(0.1411765f, 0.1411765f, 0.1411765f, 1);
            button.style.SetBorderColor(borderColor, borderColor, borderColor, borderColor);

            button.style.justifyContent = Justify.Center;
            button.style.alignItems = Align.Center;

            if (bg_name != null) {
                VisualElement label = new VisualElement();
                label.name = "BG";
                label.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent(bg_name).image as Texture2D);
                label.style.width = 16;
                label.style.height = 16;
                button.Add(label);
            }

            return button;
        }
        #endregion


        #region editor

        public void DrawDefaultView(SerializedProperty property) {
            this.property = property;
            //this.stateMachine = stateMachine;

            view.makeHeader = MakeHeader;

            view.makeItem = MakeItem;
            view.bindItem = BindItem;
            view.unbindItem = UnbindItem;

            EnableAdd(true);
            view.BindProperty(property);
            view.Rebuild();
        }

        public VisualElement MakeHeader() {
            var header = new VisualElement();
            header.AddToClassList("clear-list-header");
            header.name = "Header";

            VisualElement toggleImage = new();
            toggleImage.name = "ListFoldout";
            toggleImage.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("In Foldout on").image as Texture2D);
            toggleImage.style.width = 15;
            toggleImage.style.height = 15;
            header.Add(toggleImage);

            Label label = new Label();
            label.name = "HeaderLabel";
            label.text = "ContextProviders";
            label.focusable = false;
            label.AddToClassList("clear-list-header-label");


            header.Add(label);

            Button addButton = CreateButton("AddButton", "Toolbar Plus More@2x");
            addButton.style.SetBorder(0, 0, 0, 0);
            addButton.style.backgroundColor = header.style.backgroundColor;
            header.Add(addButton);

            addButton.RegisterCallback<ClickEvent>(OnAdd);

            return header;
        }

        private VisualElement MakeItem() {
            var item = new VisualElement();
            item.style.flexDirection = FlexDirection.Row;
            item.style.justifyContent = Justify.Center;
            item.name = "Item";
            item.style.SetMargin(2, 1, 2, 1);

            Label label = new Label();
            label.name = "ItemName";
            label.style.flexGrow = 1;
            label.style.flexShrink = 1;
            label.enableRichText = true;
            item.Add(label);

            var toggle = new Toggle();
            toggle.name = "Enable";
            item.Add(toggle);

            var editButton = CreateButton("Edit", "d__Popup");
            item.Add(editButton);

            var removeButton = CreateButton("Remove", "d_Toolbar Minus@2x"); // or "CrossIcon"
            item.Add(removeButton);

            return item;
        }

        private void BindItem(VisualElement element, int index) {
            var contextProviderProperty = this.property.GetArrayElementAtIndex(index);

            var contextProvider = contextProviderProperty.objectReferenceValue;

            var nameField = element.Q<Label>("ItemName");
            var enableToggle = element.Q<Toggle>("Enable");
            var editButton = element.Q<Button>("Edit");

            if (contextProvider == null) {
                nameField.text = "<color=red>Not Found</color>";

                editButton.style.display = DisplayStyle.None;
                enableToggle.style.display = DisplayStyle.None;
            }
            else {
                var contextProviderObject = new SerializedObject(contextProviderProperty.objectReferenceValue);
                element.userData = contextProviderObject;

                string name = (contextProviderProperty.objectReferenceValue as ScriptableObject).name;
                if (AssetDatabase.IsMainAsset(contextProviderProperty.objectReferenceValue)) {
                    name += $" <color=#888888>({AssetDatabase.GetAssetPath(contextProviderProperty.objectReferenceValue)})</color>";

                    EventCallback<ClickEvent> clickEvent = e => {
                        if (e.clickCount == 2) {
                            EditorGUIUtility.PingObject(contextProviderProperty.objectReferenceValue);
                        }
                    };

                    nameField.RegisterCallback(clickEvent);
                    nameField.userData = clickEvent;
                }
                nameField.text = name;

                // toggle
                enableToggle.style.display = DisplayStyle.Flex;
                var enabledProp = contextProviderObject.FindProperty(nameof(ContextProvider.enabled));
                enableToggle.BindProperty(enabledProp);

                // edit
                editButton.style.display = DisplayStyle.Flex;
                EventCallback<ClickEvent> editCallback = e => {
                    OnRequestEdit?.Invoke(contextProviderProperty);
                };

                editButton.userData = editCallback;
                editButton.RegisterCallback<ClickEvent>(editCallback);
            }



            var removeButton = element.Q<Button>("Remove");
            EventCallback<ClickEvent> removeCallback = e => {
                OnRemove(index);
            };

            removeButton.userData = removeCallback;
            removeButton.RegisterCallback<ClickEvent>(removeCallback);


            //enableToggle.TrackPropertyValue(enableProp, _ => UpdateToggle(enableToggle, enableProp));
        }

        private void UpdateEnabled(SerializedProperty property, bool value) {
            property.boolValue = value;
            property.serializedObject.ApplyModifiedProperties();
        }

        private void UpdateEnabledToggleFromProperty(Toggle toggle, SerializedProperty property) {
            toggle.SetValueWithoutNotify(property.boolValue);
        }

        private void UnbindItem(VisualElement element, int index) {
            var nameField = element.Q<Label>("ItemName");
            if (nameField.userData is EventCallback<ClickEvent> clickEvent) {
                nameField.UnregisterCallback(clickEvent);
                nameField.userData = null;
            }
            nameField.text = string.Empty;

            var enableToggle = element.Q<Toggle>("Enable");
            if (enableToggle.userData is EventCallback<ChangeEvent<bool>> enableCallback) {
                enableToggle.UnregisterValueChangedCallback(enableCallback);
                enableToggle.userData = null;
            }
            enableToggle.Unbind();

            var enableTracker = enableToggle.Q<VisualElement>("Tracker");
            if (enableTracker != null) {
                enableTracker.RemoveFromHierarchy();
            }

            var editButton = element.Q<Button>("Edit");
            if (editButton.userData is EventCallback<ClickEvent> editCallback) {
                editButton.UnregisterCallback<ClickEvent>(editCallback);
                editButton.userData = null;
            }

            var removeButton = element.Q<Button>("Remove");
            if (removeButton.userData is EventCallback<ClickEvent> removeCallback) {
                removeButton.UnregisterCallback<ClickEvent>(removeCallback);
                removeButton.userData = null;
            }

            element.userData = null;
        }

        private void OnAdd(ClickEvent e) {
            var customPickerWindow = CustomPickerWindow.GetInstance();
            foreach (var type in contextProviderTypes) {
                customPickerWindow.AddItem(
                    ObjectNames.NicifyVariableName(type.Name),
                    () => {
                        var so = property.serializedObject;
                        var target = so.targetObject;

                        Undo.RegisterCompleteObjectUndo(target, "Add Context Provider");

                        var obj = ScriptableObject.CreateInstance(type) as ContextProvider;
                        obj.name = ObjectNames.NicifyVariableName(obj.GetType().Name);

                        Undo.RegisterCreatedObjectUndo(obj, "Create Context Provider");

                        AssetDatabase.AddObjectToAsset(obj, AssetDatabase.GetAssetPath(target));

                        property.arraySize++;
                        var targetProp = property.GetArrayElementAtIndex(property.arraySize - 1);
                        targetProp.objectReferenceValue = obj;

                        so.ApplyModifiedProperties();
                        OnRequestEdit?.Invoke(targetProp);

                        //AssetDatabase.SaveAssets();
                    }
                );
            }

            var assets = GetAllAssetsOfType<ContextProvider>();
            foreach (var asset in assets) {
                if (asset == property.serializedObject.targetObject || !AssetDatabase.IsMainAsset(asset)) {
                    continue;
                }

                var path = AssetDatabase.GetAssetPath(asset);
                customPickerWindow.AddItem(
                    $"{asset.name} <color=#888888>({path})</color>",
                    () => {
                        var so = property.serializedObject;
                        var target = so.targetObject;

                        Undo.RegisterCompleteObjectUndo(target, "Add Context Provider");

                        int index = property.arraySize;
                        property.InsertArrayElementAtIndex(index);
                        var targetProp = property.GetArrayElementAtIndex(index);
                        targetProp.objectReferenceValue = asset;


                        so.ApplyModifiedProperties();
                        OnRequestEdit?.Invoke(targetProp);

                    },
                    icon: EditorGUIUtility.ObjectContent(null, asset.GetType()).image as Texture2D
                );
            }

            Rect position = new Rect();
            position.x = e.position.x;
            position.y = e.position.y;

            position.width = 200;
            position.height = 180;

            customPickerWindow.Show(position, "Select Context Provider");
        }

        private void OnRemove(int index) {
            if (index < 0 || index >= property.arraySize) {
                return;
            }

            var so = property.GetArrayElementAtIndex(index).objectReferenceValue;

            var serializedObject = property.serializedObject;
            Undo.RegisterCompleteObjectUndo(serializedObject.targetObject, "Remove State");

            property.DeleteArrayElementAtIndex(index);

            if (so != null) {
                if (!AssetDatabase.IsMainAsset(so)) {
                    Undo.DestroyObjectImmediate(so);
                }
            }


            serializedObject.ApplyModifiedProperties();
            //AssetDatabase.SaveAssets();

        }

        private List<Type> GetContextProviders() {
            return AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(assembly => assembly.GetTypes())
                .Where(t => !t.IsAbstract && !t.IsInterface && typeof(ContextProvider).IsAssignableFrom(t))
                .ToList();
        }

        public void Reset() {
            view.Unbind();

            this.property = null;
            //this.stateMachine = null;
            //this.runtimeStateMachine = null;

            view.makeItem = null;
            view.bindItem = null;
            view.unbindItem = null;
            view.onAdd = null;
            view.onRemove = null;
        }

        public static List<T> GetAllAssetsOfType<T>() where T : UnityEngine.Object {
            var guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            var results = new List<T>();

            foreach (var guid in guids) {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null)
                    results.Add(asset);
            }

            return results;
        }

        #endregion

        #region runtime debugging
        public void DrawDebuggingView(SerializedProperty property) {
            //this.runtimeStateMachine = runtimeStateMachine;
            this.property = property;

            view.makeHeader = MakeHeader;
            view.makeItem = MakeItem;
            view.bindItem = RuntimeBindItem;
            view.unbindItem = RuntimeUnbindItem;

            EnableAdd(false);
            view.BindProperty(property);
            view.Rebuild();
        }

        private void RuntimeBindItem(VisualElement element, int index) {
            var baseProp = property.GetArrayElementAtIndex(index);
            var serializedObject = new SerializedObject(property.GetArrayElementAtIndex(index).objectReferenceValue);

            var contextProviderProperty = serializedObject.GetIterator();
            contextProviderProperty.Next(true);

            element.userData = contextProviderProperty;

            var nameField = element.Q<Label>("ItemName");
            nameField.text = (serializedObject.targetObject as ScriptableObject).name;

            var enableToggle = element.Q<Toggle>("Enable");
            var enabledProp = serializedObject.FindProperty(nameof(ContextProvider.enabled));

            EventCallback<ChangeEvent<bool>> enableCallback = e => UpdateEnabledRuntime(contextProviderProperty, e.newValue);
            enableToggle.SetValueWithoutNotify(enabledProp.boolValue);
            enableToggle.AddTracker(enabledProp, _ => UpdateEnabledToggleFromProperty(enableToggle, enabledProp));

            enableToggle.RegisterValueChangedCallback(enableCallback);
            enableToggle.userData = enableCallback;

            var editButton = element.Q<Button>("Edit");
            EventCallback<ClickEvent> editCallback = e => {
                OnRequestEdit?.Invoke(baseProp);
            };

            editButton.userData = editCallback;
            editButton.RegisterCallback<ClickEvent>(editCallback);
        }


        private void UpdateEnabledRuntime(SerializedProperty contextProviderProperty, bool enable) {
            if (contextProviderProperty.serializedObject.targetObject is ContextProvider contextProvider) {
                contextProvider.SetEnabled(enable);
            }
        }

        private void RuntimeUnbindItem(VisualElement element, int index) {
            var contextProvidersProperty = property.GetArrayElementAtIndex(index);
            element.userData = null;

            var nameField = element.Q<Label>("ItemName");
            nameField.text = string.Empty;

            var enableToggle = element.Q<Toggle>("Enable");
            if (enableToggle.userData is EventCallback<ChangeEvent<bool>> enableCallback) {
                enableToggle.UnregisterValueChangedCallback(enableCallback);
                enableToggle.userData = null;
            }
            enableToggle.Unbind();
            enableToggle.RemoveTracker();

            var editButton = element.Q<Button>("Edit");
            if (editButton.userData is EventCallback<ClickEvent> editCallback) {
                editButton.UnregisterCallback<ClickEvent>(editCallback);
                editButton.userData = null;
            }

            //var body = item.Q<VisualElement>("Body");
            //body.Clear();
        }

        #endregion

    }
}
