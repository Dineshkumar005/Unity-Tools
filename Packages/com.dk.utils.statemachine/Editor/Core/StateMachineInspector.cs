using Dk_Utils.Editor;
using Dk_Utils.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.StateMachine.Editor {
    [System.Serializable]
    public class StateMachineInspector {
        private VisualElement root;
        [NonSerialized] public SerializedProperty targetProperty;
        public string propertyPath;

        private VisualElement header => root.Q<VisualElement>("InspectorHeader");
        private VisualElement body => root.Q<VisualElement>("InspectorBody");

        private List<(FieldInfo, IBlackBoardVariableRef)> referenceFields = new();

        public Action<IBlackBoardVariableRef> OnAddRequest;
        public Func<IBlackBoardVariableRef, bool> OnCheckAvailable;


        public void Initialize(VisualElement root) {
            this.root = root;

            InitializeVariables();
            InitializeBehaviors();
            InitializeModifier();
            ClearInspector();
        }

        private void InitializeVariables() {
            var variablesContainer = root.Q<VisualElement>("Variables");
            var listView = variablesContainer.Q<ListView>("VariablesList");

            listView.makeItem = CreateVariableElement;
            listView.bindItem = BindVariable;
            listView.unbindItem = UnbindVariable;
            listView.showFoldoutHeader = false;
            variablesContainer.style.display = DisplayStyle.None;
        }


        private void InitializeBehaviors() {
            var behaviorContainer = root.Q<VisualElement>("Behavior");
            var listView = behaviorContainer.Q<ListView>("BehaviorList");

            listView.makeItem = () => {
                var e = new VisualElement();
                e.Add(new Label() { name = "Label" });
                return e;
            };

            listView.bindItem = (e, i) => {
                var prop = targetProperty.serializedObject.FindProperty(listView.bindingPath).GetArrayElementAtIndex(i);
                Label label = e.Q<Label>("Label");

                Action<SerializedProperty> callback = (p) => {
                    label.text = prop.boxedValue?.GetType().Name ?? "Null";
                };

                e.AddTracker(prop, callback);
                callback(prop);
            };

            listView.unbindItem = (e, i) => {
                e.RemoveTracker();
            };

            listView.showFoldoutHeader = false;
            behaviorContainer.style.display = DisplayStyle.None;
        }

        private void InitializeModifier() {
            var modifierContainer = root.Q<VisualElement>("Modifier");
            modifierContainer.style.display = DisplayStyle.None;

            modifierContainer.Add(new VisualElement() { name = "ModifierLabelTracker" });
            modifierContainer.Add(new VisualElement() { name = "OverrideModifierLabelTracker" });
        }

        public void DrawInspector(SerializedProperty prop) {
            var obj = prop.boxedValue;
            targetProperty = prop;
            propertyPath = targetProperty.propertyPath;
            ClearInspector();

            if (obj is ContextProvider) {
                DrawContextProviderInspector();
            }
            else if (obj is StateDefinition) {
                DrawStateDefinitionInspector();
            }
            else if (obj is State) {
                DrawStateInspector();
            }
            else if (obj is Service) {
                DrawServiceInspector();
            }
        }

        public void ClearInspector() {
            StopTracking();
            ClearContextProviderInspector();
            ClearServiceInspector();
            ClearStateDefinitionInspector();
            ClearStateInspector();
            HideHeader();
            HideVariables();
            HideBehaviors();
            HideModifier();
            ClearAll();
        }


        private void DrawStateDefinitionInspector() {
            ShowHeader((targetProperty.objectReferenceValue as ScriptableObject).name);

            var serializedObject = new SerializedObject(targetProperty.objectReferenceValue);
            DrawAllProperties(serializedObject, body);

            ShowVariables();

            TrackProperty();
        }

        public void TrackProperty() {
            root.AddTracker(targetProperty.serializedObject, OnPropertyChange);
            header.AddTracker(targetProperty, OnPropertyChange);
        }

        public void StopTracking() {
            header.RemoveTracker();
            root.RemoveTracker();
        }

        public void OnPropertyChange(SerializedProperty property) {
            propertyPath = property.propertyPath;
        }

        public void OnPropertyChange(SerializedObject obj) {
            if (obj.FindProperty(propertyPath) == null) {
                ClearInspector();
                return;
            }
        }

        private void ClearStateDefinitionInspector() {

        }

        private void DrawStateInspector() {
            var def = targetProperty.FindPropertyRelative(nameof(State.definition)).boxedValue as ScriptableObject;

            ShowHeader((def as ScriptableObject).name);

            if (targetProperty.boxedValue is Dk_Utils.StateMachine.StateMachine stateMachine) {
                AddSMDebugOption(stateMachine);
            }

            var serializedObject = new SerializedObject(def);
            DrawAllProperties(serializedObject, body);
            ShowModifiers();
            ShowBehaviors();
        }

        public void ClearStateInspector() {

        }

        private void DrawServiceInspector() {
            ShowHeader((targetProperty.objectReferenceValue as ScriptableObject).name);

            var serializedObject = new SerializedObject(targetProperty.objectReferenceValue);
            DrawAllProperties(serializedObject, body);

            ShowVariables();
        }
        private void ClearServiceInspector() {

        }

        private void DrawContextProviderInspector() {
            ShowHeader((targetProperty.objectReferenceValue as ScriptableObject).name);

            var serializedObject = new SerializedObject(targetProperty.objectReferenceValue);
            DrawAllProperties(serializedObject, body);

            ShowVariables();
        }

        private void ClearContextProviderInspector() {

        }

        private void ShowHeader(string title) {
            header.style.display = DisplayStyle.Flex;
            Label label = header.Q<Label>("Title");
            label.text = title;
        }

        private void HideHeader() {
            header.style.display = DisplayStyle.None;
        }

        private void ShowModifiers() {
            var modifierContainer = root.Q<VisualElement>("Modifier");
            modifierContainer.style.display = DisplayStyle.Flex;

            var modifierLabel = modifierContainer.Q<Label>("ModifierLabel");
            var overriderModifierLabel = modifierContainer.Q<Label>("OverrideModifierLabel");

            var modifierLabelTracker = modifierContainer.Q<VisualElement>("ModifierLabelTracker");
            var overriderModifierLabelTracker = modifierContainer.Q<VisualElement>("OverrideModifierLabelTracker");

            Action<SerializedProperty> OnModifierChange = prop => {
                if (prop.boxedValue != null) {
                    modifierLabel.text = $"{prop.boxedValue.GetType().Name} (Default)";
                }
                else {
                    modifierLabel.text = "null (Default)";
                }
            };

            Action<SerializedProperty> OnOverrideModifierChange = prop => {
                if (prop.boxedValue != null) {
                    overriderModifierLabel.text = $"{prop.boxedValue.GetType().Name} (Override)";
                }
                else {
                    overriderModifierLabel.text = $"null (Override)";
                }
            };

            var modifierProp = targetProperty.FindPropertyRelative(nameof(State.modifier));
            var overrideModifierProp = targetProperty.FindPropertyRelative(nameof(State.overrideModifier));

            modifierLabelTracker.AddTracker(modifierProp, OnModifierChange);
            overriderModifierLabelTracker.AddTracker(overrideModifierProp, OnOverrideModifierChange);

            OnModifierChange(modifierProp);
            OnOverrideModifierChange(overrideModifierProp);
        }

        private void HideModifier() {
            var modifierContainer = root.Q<VisualElement>("Modifier");
            modifierContainer.style.display = DisplayStyle.None;

            var modifierLabelTracker = modifierContainer.Q<VisualElement>("ModifierLabelTracker");
            var overriderModifierLabelTracker = modifierContainer.Q<VisualElement>("OverrideModifierLabelTracker");

            modifierLabelTracker.RemoveTracker();
            overriderModifierLabelTracker.RemoveTracker();
        }

        private void ShowBehaviors() {
            //if(targetProperty.boxedValue is RuntimeStateMachine) {
            //    return;
            //}

            var behaviorContainer = root.Q<VisualElement>("Behavior");
            behaviorContainer.style.display = DisplayStyle.Flex;

            var behaviorsProp = targetProperty.FindPropertyRelative(nameof(State.behaviors));

            var listView = behaviorContainer.Q<ListView>("BehaviorList");
            listView.BindProperty(behaviorsProp);
            listView.Rebuild();
        }

        private void ShowVariables() {
            var variablesContainer = root.Q<VisualElement>("Variables");
            variablesContainer.style.display = DisplayStyle.Flex;
            var listView = variablesContainer.Q<ListView>("VariablesList");

            referenceFields = GetBlackboardVariables(targetProperty.boxedValue);
            listView.itemsSource = referenceFields;
            listView.Rebuild();
        }

        private void HideBehaviors() {
            var behaviorContainer = root.Q<VisualElement>("Behavior");
            behaviorContainer.style.display = DisplayStyle.None;

            referenceFields.Clear();

            var listView = behaviorContainer.Q<ListView>("BehaviorList");
            listView.Unbind();
        }

        private void HideVariables() {
            var variablesContainer = root.Q<VisualElement>("Variables");
            variablesContainer.style.display = DisplayStyle.None;
        }

        private void ClearAll() {
            body.Clear();
        }

        private void AddSMDebugOption(Dk_Utils.StateMachine.StateMachine stateMachine) {
            var button = new Button();
            button.text = "Open Debugger";

            button.RegisterCallback<ClickEvent>(e => {
                StateMachineEditorWindow.Open(stateMachine);
            });

            body.Add(button);
        }



        private void DrawAllProperties(SerializedObject serializedObject, VisualElement root) {
            serializedObject.Update();

            var iterator = serializedObject.GetIterator();
            bool enterChildren = true;

            while (iterator.NextVisible(enterChildren)) {
                enterChildren = false;

                var propField = new PropertyField();
                propField.BindProperty(iterator);
                propField.AddToClassList("default-property-label");

                if (iterator.name == "m_Script") {
                    propField.SetEnabled(false);
                }

                root.Add(propField);
            }

            root.Bind(serializedObject);
        }

        private VisualElement CreateVariableElement() {
            var element = new VisualElement();
            element.style.flexDirection = FlexDirection.Row;
            element.style.justifyContent = Justify.Center;
            element.style.SetMargin(0, 2, 0, 2);
            element.style.SetPadding(0, 2, 0, 2);

            Label label = new Label();
            label.style.flexGrow = 1;
            label.style.flexShrink = 1;
            label.enableRichText = true;
            element.Add(label);

            TextField nameField = new TextField();
            nameField.name = "NameField";
            nameField.style.flexGrow = 1;
            nameField.style.flexShrink = 1;
            nameField.style.display = DisplayStyle.None;
            element.Add(nameField);

            Button editButton = Dk_Utils.Editor.VisualElementExtensions.CreateButton("EditButton", "editicon.sml");
            editButton.tooltip = "Edit Name";
            element.Add(editButton);

            editButton.RegisterCallback<ClickEvent>(
                e => {
                    nameField.style.display = DisplayStyle.Flex;
                    label.style.display = DisplayStyle.None;
                    nameField.Focus();
                    nameField.SelectAll();
                });

            Button addButton = Dk_Utils.Editor.VisualElementExtensions.CreateButton("AddButton", "d_Toolbar Plus@2x");
            addButton.tooltip = "Add to Blackboard";
            element.Add(addButton);


            return element;
        }

        private void BindVariable(VisualElement element, int index) {
            var field = referenceFields[index].Item1;
            var variable = referenceFields[index].Item2;

            var label = element.Q<Label>();
            label.text = $"{variable.RequestedName} : <color=#888888>({field.Name}:{field.DeclaringType.Name})</color>";
            label.tooltip = label.text;

            var nameField = element.Q<TextField>("NameField");
            nameField.value = variable.RequestedName;
            var oldName = variable.RequestedName;

            var addBtn = element.Q<Button>("AddButton");

            EventCallback<ClickEvent> onAdd = (e) => {
                OnAddRequest.Invoke(variable);
                addBtn.SetEnabled(!OnCheckAvailable.Invoke(variable));
            };

            addBtn.RegisterCallback(onAdd);
            addBtn.userData = onAdd;

            addBtn.SetEnabled(!OnCheckAvailable.Invoke(variable));

            EventCallback<FocusEvent> editStart = e => oldName = variable.RequestedName;
            EventCallback<FocusOutEvent> editEnd = e => {
                if (string.IsNullOrEmpty(nameField.value)) {
                    nameField.value = oldName;
                }
                else {
                    variable.RequestedName = nameField.value;
                    label.text = $"{variable.RequestedName} : <color=#888888>({field.Name}:{field.DeclaringType.Name})</color>";
                    label.tooltip = label.text;

                    addBtn.SetEnabled(!OnCheckAvailable.Invoke(variable));
                    Undo.RegisterCompleteObjectUndo(targetProperty.serializedObject.targetObject, "Rename Blackboard Variable Reference");
                }

                nameField.style.display = DisplayStyle.None;
                label.style.display = DisplayStyle.Flex;
            };

            label.userData = editStart;
            nameField.userData = editEnd;

            nameField.RegisterCallback(editStart);
            nameField.RegisterCallback(editEnd);


        }

        private void UnbindVariable(VisualElement element, int index) {
            var nameField = element.Q<TextField>("NameField");
            var label = element.Q<Label>();

            if (label.userData is EventCallback<FocusEvent> editStart) {
                nameField.UnregisterCallback(editStart);
            }
            ;
            if (nameField.userData is EventCallback<FocusOutEvent> editEnd) {
                nameField.UnregisterCallback(editEnd);
            }
            ;



            var addBtn = element.Q<Button>("AddButton");
            if (addBtn.userData is EventCallback<ClickEvent> onAdd) {
                addBtn.UnregisterCallback(onAdd);
                addBtn.userData = null;
            }
        }



        public List<(FieldInfo, IBlackBoardVariableRef)> GetBlackboardVariables(object obj) {
            if (obj == null)
                return new();


            var referenceFields = obj.GetType()
                .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(field => typeof(IBlackBoardVariableRef)
                .IsAssignableFrom(field.FieldType));


            List<(FieldInfo, IBlackBoardVariableRef)> res = new();

            foreach (var field in referenceFields) {
                if (field.GetValue(obj) is not IBlackBoardVariableRef variable || variable == null) {
                    variable = Activator.CreateInstance(field.FieldType, field.Name) as IBlackBoardVariableRef;
                    field.SetValue(obj, variable);
                }

                res.Add((field, variable));
            }

            if (obj is StateDefinition state) {
                res.AddRange(GetBlackboardVariables(state.GetStateModifier()));

                foreach (var behavior in state.GetStateBehaviors()) {
                    res.AddRange(GetBlackboardVariables(behavior));
                }
            }

            return res;
        }

        public void OnVariablesChange() {
            var variablesContainer = root.Q<VisualElement>("Variables");
            var listView = variablesContainer.Q<ListView>("VariablesList");

            if (targetProperty == null) {
                return;
            }

            referenceFields = GetBlackboardVariables(targetProperty.boxedValue);
            listView.itemsSource = referenceFields;
            listView.Rebuild();
        }
    }
}
