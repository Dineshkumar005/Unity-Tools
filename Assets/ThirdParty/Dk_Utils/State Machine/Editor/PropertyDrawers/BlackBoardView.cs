using Dk_Utils.EditorTools;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.VectorGraphics;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;


namespace Dk_Utils.StateMachine.Editor {

    public static class BlackboardTypeUtility {
        static readonly Type[] UnityBuiltInTypes =
        {
            typeof(Vector2),
            typeof(Vector3),
            typeof(Vector4),
            typeof(Quaternion),
            typeof(Color),
            typeof(Rect),
            typeof(Bounds)
        };

        static readonly Type[] PrimitiveTypes =
        {
            typeof(int),
            typeof(float),
            typeof(double),
            typeof(bool),
            typeof(string),
            typeof(long)
        };

        public static IEnumerable<Type> GetBlackboardTypes() {
            var serializableTypes = TypeCache
                .GetTypesWithAttribute<SerializableAttribute>()
                .Where(IsValidUserType);

            var enumTypes = TypeCache
                .GetTypesDerivedFrom<Enum>()
                .Where(IsValidUserType);

            return PrimitiveTypes
                .Concat(UnityBuiltInTypes)
                .Concat(serializableTypes)
                .Concat(enumTypes)
                .Distinct()
                .OrderBy(t => t.Name);
        }

        static bool IsValidUserType(Type t) {
            return
                !t.IsAbstract &&
                !t.IsGenericTypeDefinition &&
                !t.Assembly.GetName().Name.Contains("Editor");
        }
    }

    [Serializable]
    public class BlackBoardView {
        private List<Type> types = new List<Type>();

        private SerializedProperty blackboardProperty;
        private SerializedProperty variablesProperty;
        private BlackBoard blackBoard;

        [SerializeField]
        private bool isExpanded = true;

        private ListView view;
        private VisualElement root;
        private bool isInitialized = false;

        VisualElement container => view.Q<ScrollView>();

        public Action OnVariablesChange;

        public void Initialize(VisualElement root) {
            this.root = root;
            GetTypes();

            view = new ListView();

            Initialize();
            root.Add(view);
        }

        private void ToggleBlackBoard(Nullable<bool> toggle) {
            bool value = toggle ?? container.style.display.value != DisplayStyle.Flex;
            var foldOut = view.Q<VisualElement>("BlackBoardFoldout");

            if (value) {
                container.style.display = DisplayStyle.Flex;
                foldOut.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("In Foldout on").image as Texture2D);
            }
            else {
                container.style.display = DisplayStyle.None;
                foldOut.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("In Foldout").image as Texture2D);
            }

            isExpanded = value;
            if(!isInitialized && isExpanded) {
                BindBlackBoard(blackboardProperty);
            }
        }

        private void Initialize() {
            view.AddToClassList("clear-list");

            view.RegisterCallbackOnce<GeometryChangedEvent>(e => {
                var foldOut = view.Q<VisualElement>("BlackBoardFoldout");
                foldOut.RegisterCallback<ClickEvent>(_ => ToggleBlackBoard(null));

                var headerLabel = view.Q<Label>("HeaderLabel");
                headerLabel.RegisterCallback<ClickEvent>(_ => ToggleBlackBoard(null));

                ToggleBlackBoard(isExpanded);
            });

            view.makeHeader = CreateBlackBoardHeader;
            view.makeItem = CreateElement;
            view.bindItem = BindElement;
            view.unbindItem = UnBindElement;
            view.makeNoneElement = MakeNoneElement;

            view.showAddRemoveFooter = false;
            view.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
            view.reorderable = true;
            view.onAdd += FocusNameField;
        }

        public void BindBlackBoard(SerializedProperty property) {
            blackboardProperty = property;
            variablesProperty = property.FindPropertyRelative(nameof(BlackBoard.variables));

            view.BindProperty(variablesProperty);

            blackBoard = property.boxedValue as BlackBoard;
            view.Rebuild();
            isInitialized = isExpanded;

            root.AddTracker(variablesProperty, TrackProperty);
        }

        public void UnbindBlackBoard() {
            if(view != null) {
                view.Unbind();
                view.onAdd -= FocusNameField;
            }

            blackBoard = null;
            root.RemoveTracker();
        }

        private void TrackProperty(SerializedProperty property) {
            Validate();
            OnVariablesChange?.Invoke();
        }

        public void GetTypes() {
            types.Clear();

            types.AddRange(BlackboardTypeUtility.GetBlackboardTypes());


            //types.AddRange(TypeCache.GetTypesWithAttribute<SerializableAttribute>());
            //for (int i = types.Count -1; i >= 0; i--) {
            //    if (!types[i].IsClass || types[i].IsAbstract) {
            //        types.RemoveAt(i);
            //    }
            //}

            //types.AddRange(
            //    AppDomain.CurrentDomain.GetAssemblies()
            //    .SelectMany(assembly => assembly.GetTypes())
            //    .Where(t => IsUnitySerializable(t))
            //    );
        }

        bool IsUnitySerializable(Type type) {
            if(type.IsAbstract || type.IsInterface) {
                return false;
            }

            return
                type.IsPrimitive ||
                type == typeof(string) ||
                type.IsEnum ||
                type.IsDefined(typeof(SerializableAttribute), false);
        }

        private VisualElement MakeNoneElement() {
            var emptyLabel = new Label("Blackboard is Empty");
            emptyLabel.style.SetPadding(3, 3, 3, 5);
            return emptyLabel;
        }

        private VisualElement CreateBlackBoardHeader() {
            VisualElement header = new();
            header.AddToClassList("clear-list-header");
            header.name = "Header";

            VisualElement toggleImage = new();
            toggleImage.name = "BlackBoardFoldout";
            toggleImage.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("In Foldout on").image as Texture2D);
            toggleImage.style.width = 15;
            toggleImage.style.height = 15;
            header.Add(toggleImage);

            Label label = new Label();
            label.name = "HeaderLabel";
            label.text = "BlackBoard";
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

        private void OnAdd(ClickEvent click) {
            CustomPickerWindow window = CustomPickerWindow.GetInstance();
            foreach (var type in types) {
                string typeName = $"{type.Name} ({type.FullName})";

                if (type == typeof(float)) {
                    typeName += " float";
                }
                else if (type == typeof(int)) {
                    typeName += " int";
                }

                window.AddItem(typeName, () => {
                    var propertyType = typeof(BlackBoardVariable<>);
                    var valueType = propertyType.MakeGenericType(type);

                    variablesProperty.arraySize++;
                    var targetProp = variablesProperty.GetArrayElementAtIndex(variablesProperty.arraySize - 1);

                    if (!valueType.IsValueType) {
                        var newValue = Activator.CreateInstance(valueType);
                        targetProp.boxedValue = newValue;
                    }

                    blackboardProperty.serializedObject.ApplyModifiedProperties();
                    view.Rebuild();

                    root.RemoveTracker();

                    view.RegisterCallbackOnce<GeometryChangedEvent>(_ => {
                        var element = container.ElementAt(variablesProperty.arraySize - 1);
                        var nameLabel = element.Q<Label>("NameLabel");
                        var nameField = element.Q<TextField>("NameField");

                        nameLabel.style.display = DisplayStyle.None;
                        nameField.style.display = DisplayStyle.Flex;
                        view.ScrollToItem(variablesProperty.arraySize - 1);
                        nameField.Focus();

                        if (!string.IsNullOrEmpty(nameField.text)) {
                            nameField.SelectAll();
                        }

                        nameField.RegisterCallbackOnce<FocusOutEvent>(e => {
                            if (!string.IsNullOrEmpty(nameField.value)){
                                Undo.RecordObject(targetProp.serializedObject.targetObject, "Added Variable");
                                OnVariablesChange?.Invoke();
                                return;
                            }

                            nameField.schedule.Execute(() => {
                                var so = variablesProperty.serializedObject;
                                var index = variablesProperty.arraySize - 1;

                                if (index >= 0) {
                                    variablesProperty.DeleteArrayElementAtIndex(index);
                                    so.ApplyModifiedProperties();
                                }

                                root.AddTracker(variablesProperty, TrackProperty);
                            });
                        });
                    });

                });
            }

            Rect position = new Rect();
            position.x = click.position.x;
            position.y = click.position.y;

            position.width = 200;
            position.height = 180;

            window.Show(position, $"Select Variable Type");
        }

        protected bool CheckVariableType(Type targetType, IVariable variable) {
            return targetType.IsAssignableFrom(variable.VariableType);
        }


        public bool CheckBlackboardVariable(IBlackBoardVariableReference reference) {
            var variables = (blackboardProperty.boxedValue as BlackBoard).variables;
            foreach(var variable in variables) {
                if(variable.Name == reference.RequestedName && CheckVariableType(reference.ReferencedType, variable)) {
                    return true;
                }
            }

            return false;
        }

        public void AddBlackboardVariable(IBlackBoardVariableReference reference) {
            if (CheckBlackboardVariable(reference)) {
                return;
            }

            var propertyType = typeof(BlackBoardVariable<>);
            var valueType = propertyType.MakeGenericType(reference.ReferencedType);

            variablesProperty.arraySize++;
            var targetProp = variablesProperty.GetArrayElementAtIndex(variablesProperty.arraySize - 1);

            if (!valueType.IsValueType) {
                var newValue = Activator.CreateInstance(valueType, reference.RequestedName, default);
                targetProp.boxedValue = newValue;
            }

            variablesProperty.serializedObject.ApplyModifiedProperties();
        }

        private void FocusNameField(BaseListView listView) {
            var e = view.contentContainer.ElementAt(listView.childCount - 1);

            var nameLabel = e.Q<Label>("NameLabe");
            var nameField = e.Q<TextField>("NameField");

            nameLabel.style.display = DisplayStyle.None;
            nameField.style.display = DisplayStyle.Flex;
            nameField.Focus();

            if (!string.IsNullOrEmpty(nameField.text)) {
                nameField.SelectAll();
            }
        }

        private VisualElement CreateElement() {
            VisualElement element = new VisualElement();
            element.AddToClassList("clear-list-element");
            element.style.marginTop = 3;

            element.style.borderBottomWidth = 1;
            element.style.borderBottomColor = new StyleColor(new Color(0.2f, 0.2f, 0.2f));

            VisualElement header = new VisualElement();
            header.name = "ItemHeader";
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.Center;
            element.Add(header);

            VisualElement dragHandle = new VisualElement();  // handle
            dragHandle.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent("d_MoveTool").image as Texture2D);
            dragHandle.style.width = 12;
            dragHandle.style.height = 12;
            dragHandle.style.marginTop = 3;
            dragHandle.style.marginLeft = 3;
            dragHandle.style.flexShrink = 0;
            header.Add(dragHandle);

            Button viewBtn = CreateButton("ViewButton", "d_scenevis_hidden");
            header.Add(viewBtn);

            Label nameLabel = new Label();
            nameLabel.name = "NameLabel";
            nameLabel.style.flexGrow = 1;
            nameLabel.style.flexShrink = 1;
            nameLabel.style.unityTextAlign = TextAnchor.MiddleLeft;

            header.Add(nameLabel);

            TextField nameField = new TextField();
            nameField.name = "NameField";
            nameField.isDelayed = true;
            nameField.style.flexGrow = 1;
            nameField.style.display = DisplayStyle.None;

            header.Add(nameField);

            nameLabel.RegisterCallback<ClickEvent>(
                (e) => {
                    if (e.clickCount == 2) {
                        nameLabel.style.display = DisplayStyle.None;
                        nameField.style.display = DisplayStyle.Flex;
                        nameField.Focus();

                        if (!string.IsNullOrEmpty(nameField.text)) {
                            nameField.SelectAll();
                        }
                    }
                });

            nameField.RegisterCallback<FocusOutEvent>(
                (e) => {
                    if (string.IsNullOrEmpty(nameField.value)) {
                        nameField.value = nameLabel.text;
                    }
                    else {
                        nameLabel.text = nameField.text;
                    }

                    nameField.style.display = DisplayStyle.None;
                    nameLabel.style.display = DisplayStyle.Flex;

                    Validate();
                    OnVariablesChange?.Invoke();
                });

            Button removeBtn = CreateButton("RemoveButton", "d_Toolbar Minus@2x");
            removeBtn.RegisterCallback<ClickEvent>(
                (e) => {
                    if (element.userData is SerializedProperty property) {
                        property.DeleteCommand();
                        variablesProperty.serializedObject.ApplyModifiedProperties();
                        Undo.RecordObject(property.serializedObject.targetObject, "Removed Variable");
                        OnVariablesChange?.Invoke();
                    }
                });

            header.Add(removeBtn);

            VisualElement body = new VisualElement();
            body.name = "Body";
            element.Add(body);

            VisualElement typeGroup = new VisualElement();
            typeGroup.style.flexGrow = 1;
            typeGroup.style.flexDirection = FlexDirection.Row;

            Label label = new Label();
            label.text = "Type";
            label.style.minWidth = Length.Percent(25);
            label.style.flexGrow = 0;
            label.style.flexShrink = 0;
            label.style.marginLeft = 2;
            typeGroup.Add(label);

            Label typeLabel = new Label();
            typeLabel.name = "TypeLabel";
            typeLabel.style.flexGrow = 1;
            typeLabel.style.marginLeft = 2;
            typeGroup.Add(typeLabel);

            body.Add(typeGroup);


            PropertyField propertyField = new PropertyField();
            propertyField.name = "Value";
            propertyField.style.flexGrow = 1;
            propertyField.style.flexShrink = 1;
            propertyField.style.marginBottom = 1;
            propertyField.AddToClassList("default-property-label");
            body.Add(propertyField);

            PropertyField accessField = new PropertyField();
            accessField.name = "AccessField";
            accessField.style.flexGrow = 1;
            accessField.style.marginBottom = 5;
            accessField.AddToClassList("default-property-label");
            body.Add(accessField);

            viewBtn.RegisterCallback<ClickEvent>(_ => ToggleElementView(element));
            ToggleElementView(element, false);


            propertyField.RegisterCallback<GeometryChangedEvent>(_ => SetUpPropertyField(propertyField));

            return element;
        }

        private void SetUpPropertyField(PropertyField field) {
            var propertyFoldout = field.Q<Foldout>();

            field.schedule.Execute(() => {
                if (propertyFoldout == null) {
                    propertyFoldout = field.Q<Foldout>();
                }
                if (propertyFoldout != null) {
                    propertyFoldout.value = true;

                    var toggle = field.Q<Toggle>();
                    if (toggle != null) {
                        toggle.style.display = DisplayStyle.None; ;
                        var container = field.Q<VisualElement>("unity-content");
                        container.style.marginLeft = 0;
                    }

                }

            }).StartingIn(0);
        }

        private void ToggleElementView(VisualElement element, bool? enable = null) {

            Button viewButton = element.Q<Button>("ViewButton");
            VisualElement body = element.Q<VisualElement>("Body");

            bool isVisible = enable ?? body.style.display == DisplayStyle.None;
            if (element.userData is SerializedProperty property) {
                if (enable == null) {
                    isVisible = !property.isExpanded;
                }
                property.isExpanded = isVisible;
            }

            VisualElement bg = viewButton.Q<VisualElement>("BG");

            string bg_name = isVisible ? "d_scenevis_visible" : "d_scenevis_hidden";
            bg.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent(bg_name).image as Texture2D);
            body.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void BindElement(VisualElement element, int index) {
            var property = variablesProperty.GetArrayElementAtIndex(index);
            element.userData = property;
            ToggleElementView(element, property.isExpanded);

            var valueProp = property.FindPropertyRelative(nameof(BlackBoardVariable<int>.value));
            var valueField = element.Q<PropertyField>("Value");
            valueField.BindProperty(valueProp);

            var accessProp = property.FindPropertyRelative(nameof(BlackBoardVariable<int>.access));
            var accessField = element.Q<PropertyField>("AccessField");
            accessField.BindProperty(accessProp);

            var nameProp = property.FindPropertyRelative(nameof(BlackBoardVariable<int>.name));
            var nameLabel = element.Q<Label>("NameLabel");
            var nameField = element.Q<TextField>("NameField");
            nameField.BindProperty(nameProp);

            nameLabel.text = nameProp.stringValue;

            var typeLabel = element.Q<Label>("TypeLabel");
            typeLabel.text = valueProp.boxedValue?.GetType().Name;

            typeLabel.tooltip = valueProp.boxedValue?.GetType().AssemblyQualifiedName;

            Validate();
        }

        private void UnBindElement(VisualElement element, int i) {
            element.userData = null;

            var valueField = element.Q<PropertyField>("Value");
            valueField.Unbind();

            var accessField = element.Q<PropertyField>("AccessField");
            accessField.Unbind();

            var nameLabel = element.Q<Label>("NameLabel");
            var nameField = element.Q<TextField>("NameField");
            nameField.Unbind();
            nameField.value = string.Empty;
            nameLabel.text = string.Empty;

            var typeLabel = element.Q<Label>("TypeLabel");
            typeLabel.text = string.Empty;
            typeLabel.tooltip = string.Empty;
        }

        private Button CreateButton(string name, string bg_name = null) {
            Button button = new Button();
            button.name = name;

            button.style.width = 18;
            button.style.height = 18;

            button.style.paddingRight = 1;
            button.style.paddingLeft = 1;

            if (bg_name != null) {
                VisualElement label = new VisualElement();
                label.name = "BG";
                label.style.backgroundImage = Background.FromTexture2D(EditorGUIUtility.IconContent(bg_name).image as Texture2D);
                label.style.width = 15;
                label.style.height = 15;
                button.Add(label);
            }

            return button;
        }

        private void Validate() {
            for(int i = 0; i < variablesProperty.arraySize; i++) {
                if(i >= container.childCount) {
                    break;
                }

                var element = container.ElementAt(i).Q<VisualElement>("ItemHeader");
                var target = variablesProperty.GetArrayElementAtIndex(i).boxedValue as IVariable;

                element.RemoveFromClassList("error-bg");
                element.RemoveFromClassList("warning-bg");

                for(int j = 0; j < variablesProperty.arraySize; j++) {
                    var variable = variablesProperty.GetArrayElementAtIndex(j).boxedValue as IVariable;
                    if(target == variable) {
                        continue;
                    }

                    if(target.Name == variable.Name) {
                        if(target.VariableType == variable.VariableType) {
                            element.AddToClassList("error-bg");
                            break;
                        }
                        else {
                            element.AddToClassList("warning-bg");
                        }
                    }
                }
            }
        }
    }
}