using Dk_Utils.EditorTools;
using Dk_Utils.Inventory;
using Dk_Utils.Inventory.Items;
using Dk_Utils.UnityTools;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.UIElements;
using UnityEngine;
//using UnityEngine.AddressableAssets;
using UnityEngine.UIElements;
using Dk_Utils.ObjectPooling;


namespace Dk_Utils.Inventory.Editor {

    public class ItemDatabaseEditorWindow : EditorWindow {
        [SerializeField]
        private VisualTreeAsset m_VisualTreeAsset;

        public SerializedObject serializedObject;
        public ItemDatabase itemRegistry;
        private ListView itemListView;

        private string itemPath = "Items";
        private string prefabPath = "Prefabs";
        private string spritePath = "Sprites";

        private readonly Dictionary<string, SerializedProperty> customDrawProperties = new()
        {
                    { "icon", null },
                    { "data", null },
                    { "category", null },
                };

        private readonly Dictionary<string, SerializedProperty> customDrawActions = new()
        {
                    { "dropActions", null },
                    { "useActions", null },
                    { "equipActions", null },
                };

        private readonly Dictionary<string, SerializedProperty> prefabProps = new()
        {
                    { "prefab", null },
                    { "dropPrefab", null },
                    { "equipPrefab", null }
                };

        private static readonly string[] hiddenProperties = { "m_Script", "inUse", "isEquipped" };

        private string currentItemName = string.Empty;

        [OnOpenAsset]
        public static bool OnOpenAsset(int instanceID, int line) {
            if (EditorUtility.EntityIdToObject(instanceID) is ItemDatabase obj) {
                ShowWindow(obj);
                return true;
            }
            return false;
        }

        [MenuItem("Window/UI Toolkit/ItemDatabaseEditor")]
        public static void ShowWindow() {
            var wnd = GetWindow<ItemDatabaseEditorWindow>();
            wnd.titleContent = new GUIContent("ItemDatabaseEditor");
            wnd.Initialize(null);
        }

        public static void ShowWindow(ItemDatabase itemRegistry) {
            var wnd = GetWindow<ItemDatabaseEditorWindow>();
            if (itemRegistry != null) {
                wnd.Initialize(itemRegistry);
                wnd.serializedObject = new SerializedObject(itemRegistry);
                wnd.titleContent = new GUIContent(ObjectNames.NicifyVariableName(itemRegistry.name));
            }
            else {
                wnd.titleContent = new GUIContent("ItemDatabaseEditor");
            }
        }

        public void CreateGUI() {
            var root = rootVisualElement;
            var template = m_VisualTreeAsset.Instantiate();
            template.style.flexGrow = 1;
            root.Add(template);
        }

        private void Initialize(ItemDatabase itemRegistry) {
            var nullPanel = rootVisualElement.Q<VisualElement>("ItemRegistryEmptyPanel");
            var mainPanel = rootVisualElement.Q<VisualElement>("MainPanel");

            if (itemRegistry == null) {
                nullPanel.visible = true;
                mainPanel.visible = false;

                nullPanel.Q<Button>("CreateNewItemRegistry").clicked += () => {
                    string path = EditorUtility.SaveFilePanel("Save Item Registry", "Assets", "NewItemRegistry.asset", "asset");
                    if (!string.IsNullOrEmpty(path)) {
                        path = FileUtil.GetProjectRelativePath(path);
                        itemRegistry = ScriptableObject.CreateInstance<ItemDatabase>();
                        AssetDatabase.CreateAsset(itemRegistry, path);
                        AssetDatabase.SaveAssets();

                        EditorUtility.SetDirty(itemRegistry);
                        Initialize(itemRegistry);
                    }
                };

                nullPanel.Q<Button>("OpenExistingItemRegistry").clicked += () => {
                    string path = EditorUtility.OpenFilePanel("Open Item Registry", "Assets", "asset");
                    if (!string.IsNullOrEmpty(path)) {
                        path = FileUtil.GetProjectRelativePath(path);
                        itemRegistry = AssetDatabase.LoadAssetAtPath<ItemDatabase>(path);
                        if (itemRegistry != null) {
                            Initialize(itemRegistry);
                        }
                        else {
                            Debug.LogError("Failed to load Item Registry at path: " + path);
                        }
                    }
                };
                return;
            }

            nullPanel.visible = false;
            mainPanel.visible = true;

            this.itemRegistry = itemRegistry;
            string registryFolder = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(itemRegistry));

            itemPath = System.IO.Path.Combine(registryFolder, "Items");
            prefabPath = System.IO.Path.Combine(registryFolder, "Prefabs");
            spritePath = System.IO.Path.Combine(registryFolder, "Sprites");

            EnsureDirectoryExists(itemPath);
            EnsureDirectoryExists(prefabPath);
            EnsureDirectoryExists(spritePath);

            Undo.RecordObject(itemRegistry, $"Original {itemRegistry.GetInstanceID()}");

            if (itemRegistry != null) {
                InitializeItemList();
                InitializeItemPanel();
                InitializeAddNewItem();
                InitializeCategory();
            }
        }

        private static void EnsureDirectoryExists(string path) {
            if (!System.IO.Directory.Exists(path)) {
                System.IO.Directory.CreateDirectory(path);
                AssetDatabase.Refresh();
            }
        }

        public void InitializeCategory() {
            var categoryTab = rootVisualElement.Q<Tab>("CategoryTab");
            var categoryListView = categoryTab.Q<ListView>("Category");
            var categoryCount = categoryTab.Q<Label>("CategoryCount");
            var addCategoryButton = categoryTab.Q<Button>("AddCategoryButton");

            categoryListView.itemsSource = itemRegistry.itemCategories;
            VisualTreeAsset listItem = categoryListView.itemTemplate;

            addCategoryButton.clicked += () => {
                var category = new ItemCategory();
                itemRegistry.itemCategories.Add(category);
                categoryListView.Rebuild();
                var content = categoryListView.GetRootElementForIndex(itemRegistry.itemCategories.Count - 1).Q<VisualElement>("Content");
                var textField = content.Q<TextField>();
                categoryCount.text = itemRegistry.itemCategories.Count.ToString();
                textField.Focus();
            };

            categoryTab.selected += (t) => {
                categoryCount.text = itemRegistry.itemCategories.Count.ToString();
            };

            categoryListView.makeNoneElement = () => {
                var noneElement = new Label("No categories available. Click 'Add Category' to create one.");
                noneElement.AddToClassList("none-category-label");
                return noneElement;
            };

            categoryListView.makeItem = () => {
                VisualElement visualElement = listItem.Instantiate();
                VisualElement content = visualElement.Q<VisualElement>("Content");
                Button removeButton = visualElement.Q<Button>("RemoveButton");

                TextField textField = new TextField();
                textField.AddToClassList("category-list-item");

                removeButton.clicked += () => {
                    if (textField.userData is ItemCategory cat) {
                        itemRegistry.itemCategories.Remove(cat);
                        categoryListView.Rebuild();
                        categoryCount.text = itemRegistry.itemCategories.Count.ToString();
                    }
                };

                visualElement.RegisterCallback<ClickEvent>(
                    (e) => {
                        if (e.button == 0 && e.clickCount == 2) {
                            e.target = textField;
                            categoryCount.text = itemRegistry.itemCategories.Count.ToString();
                            visualElement.MarkDirtyRepaint();
                            textField.Focus();
                        }
                    });

                textField.RegisterValueChangedCallback(ev => {
                    if (textField.userData is ItemCategory cat)
                        cat.categoryName = ev.newValue;
                });

                textField.RegisterCallback<NavigationSubmitEvent>(
                    (e) => {
                        textField.Blur();
                        visualElement.MarkDirtyRepaint();
                    });

                textField.RegisterCallback<BlurEvent>(
                    (e) => {
                        visualElement.MarkDirtyRepaint();
                    });

                content.Add(textField);
                return visualElement;
            };

            categoryListView.bindItem = (e, i) => {
                var textField = e.Q<TextField>();
                var itemCategory = itemRegistry.itemCategories[i];
                textField.value = itemCategory.categoryName;
                textField.userData = itemCategory;
            };
        }

        public void InitializeItemPanel() {
            var itemPanel = rootVisualElement.Q<VisualElement>("ItemPanel");
            var itemTab = rootVisualElement.Q<Tab>("ItemTab");
            var itemInfoPanel = itemTab.Q<VisualElement>("ItemInfoPanel");
            var itemActionBar = itemTab.Q<VisualElement>("ItemActionBar");
            var nameField = itemTab.Q<TextField>("ItemNameField");
            var nameWarningLabel = itemTab.Q<Label>("NameFieldWarningSign");
            var deleteButton = itemTab.Q<Button>("DeleteButton");
            var itemDataField = itemTab.Q<PropertyField>("ItemData");
            var spriteField = itemTab.Q<SpriteField>("SpriteField");
            var actionsDropDown = itemTab.Q<DropdownField>("ActionsDropDown");
            var actionField = itemTab.Q<PropertyField>("ActionField");
            var category = itemTab.Q<SelectionField>("CategoryField");
            var prefabsContainer = itemTab.Q<ListView>("PrefabsContainer");

            HideElement(itemPanel);

            deleteButton.clicked += () => {
                if (EditorUtility.DisplayDialog("Delete Item", "Are you sure you want to delete this item?", "Yes", "No")) {
                    var selectedItem = itemListView.selectedItem as ItemDatabase.RegistryItem;
                    itemRegistry.items.Remove(selectedItem);
                    AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(selectedItem.item));
                    itemListView.Rebuild();
                    itemInfoPanel.Clear();
                    itemListView.ClearSelection();
                    HideElement(itemPanel);

                    EditorUtility.SetDirty(itemRegistry);
                }
            };

            category.label = "Category";
            category.dataSource = itemRegistry.itemCategories;
            category.makeItem = () => new Label();
            category.bindItem = (e, i) => {
                var label = e as Label;
                var itemCategory = itemRegistry.itemCategories[i];
                label.text = itemCategory.categoryName;
                label.userData = itemCategory;
            };
            category.getLabel = (obj) => {
                if (obj is ItemCategory cat) {
                    return cat?.categoryName;
                }
                return null;
            };
            category.filter = (query) => {
                if (string.IsNullOrEmpty(query)) {
                    return itemRegistry.itemCategories;
                }
                return itemRegistry.itemCategories
                    .Where(x => x.categoryName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();
            };

            HideElement(nameWarningLabel);

            nameField.RegisterValueChangedCallback(e => {
                var oldName = e.previousValue;
                var newName = e.newValue;
                var item = (itemListView.selectedItem as ItemDatabase.RegistryItem)?.item;

                if (!string.Equals(oldName, newName, StringComparison.Ordinal)) {
                    bool duplicate = itemRegistry.items.Any(i => i.item != item && i.item.name == newName);
                    if (duplicate) {
                        ShowElement(nameWarningLabel);
                    }
                    else {
                        HideElement(nameWarningLabel);
                    }

                    EditorUtility.SetDirty(item);
                }
            });

            Action saveItemName = () => {
                var item = (itemListView.selectedItem as ItemDatabase.RegistryItem)?.item;
                if (item != null) {
                    bool duplicate = itemRegistry.items.Any(i => i.item != item && i.item.name == nameField.value.Trim());
                    string name = duplicate ? currentItemName : nameField.value.Trim();
                    if (duplicate) {
                        nameField.value = name;
                    }

                    EditorUtility.SetDirty(item);
                    string assetPath = AssetDatabase.GetAssetPath(item);
                    AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(item), name);

                    itemListView.RefreshItems();
                    EditorUtility.SetDirty(item);
                }
            };

            nameField.RegisterCallback<NavigationSubmitEvent>(e => {
                saveItemName();
            });

            nameField.RegisterCallback<BlurEvent>(e => {
                saveItemName();
            });


            prefabsContainer.makeItem = () => prefabsContainer.itemTemplate.Instantiate();
            prefabsContainer.bindItem = (e, i) => {
                var prefabField = e.Q<ObjectField>("PrefabField");
                var sourceField = e.Q<ObjectField>("SourceField");
                var templateField = e.Q<ObjectField>("TemplateField");
                var setupBtn = e.Q<Button>("SetupButton");
                var saveBtn = e.Q<Button>("SaveButton");
                var setupContainer = e.Q<VisualElement>("SetupContainer");
                var label = e.Q<Label>("Label");
                var message = e.Q<Label>("Message");

                var item = (itemListView.selectedItem as ItemDatabase.RegistryItem)?.item;

                var property = prefabProps[prefabsContainer.itemsSource[i].ToString()];
                label.text = property.displayName;
                prefabField.BindProperty(property);

                if (!setupContainer.ClassListContains("display-none")) {
                    setupContainer.AddToClassList("display-none");
                }

                prefabField.RegisterCallback<MouseDownEvent>(e =>
                {
                    if (e.clickCount == 2 && prefabField.value != null) {
                        AssetDatabase.OpenAsset(prefabField.value);
                        e.StopPropagation(); // Prevents unwanted extra behavior
                    }
                });

                setupBtn.clicked += () => setupContainer.ToggleInClassList("display-none");
                saveBtn.clicked += () => {
                    string messageText = string.Empty;
                    GameObject finalPrefab;

                    bool isSetupSuccess = ItemPrefabUtility.SetupPrefab(
                            sourceField.value as GameObject,
                            templateField.value as GameObject,
                            $"{item.name}_{property.name}.prefab",
                            this.prefabPath,
                            out messageText,
                            out finalPrefab
                        );

                    if (isSetupSuccess) {
                        if (!setupContainer.ClassListContains("display-none")) {
                            setupContainer.AddToClassList("display-none");
                        }

                        if (property.name == "dropPrefab" && finalPrefab.GetComponent<ItemHolder>() == null) {
                            finalPrefab.AddComponent<ItemHolder>();
                        }

                        prefabField.value = finalPrefab;
                    }
                    message.text = messageText;
                };
            };
            prefabsContainer.Rebuild();


            itemListView.selectionChanged += _ => {
                actionsDropDown.choices.Clear();
                var item = (itemListView.selectedItem as ItemDatabase.RegistryItem)?.item;

                if (item == null) {
                    HideElement(itemPanel);
                    DrawItemInfo();
                    return;
                }

                ShowElement(itemPanel);

                currentItemName = item.name;
                nameField.value = item.name;

                DrawItemInfo();
                var iconProperty = customDrawProperties["icon"];
                spriteField.Unbind();
                spriteField.Bind(iconProperty);
                spriteField.MarkDirtyRepaint();

                var categoryProperty = customDrawProperties["category"];
                category.UnBind();
                category.BindProperty(categoryProperty);
                category.MarkDirtyRepaint();

                itemDataField.Unbind();
                var itemDataProperty = customDrawProperties["data"];
                itemDataField.BindProperty(itemDataProperty);
                itemDataField.MarkDirtyRepaint();

                prefabsContainer.itemsSource = prefabProps.Keys.Where(x => prefabProps[x] != null).ToList();

                foreach (var action in customDrawActions) {
                    if (action.Value != null)
                        actionsDropDown.choices.Add(action.Value.displayName);
                }

                if (actionsDropDown.choices.Count > 0) {
                    actionsDropDown.SetValueWithoutNotify(null);
                    actionsDropDown.value = actionsDropDown.choices[0];
                }
                else {
                    actionsDropDown.value = null;
                }
            };

            actionsDropDown.RegisterValueChangedCallback(x => {
                actionField.Unbind();
                if (x.newValue != null) {
                    var selectedAction = customDrawActions.FirstOrDefault(y => y.Value != null && y.Value.displayName == x.newValue).Value;
                    if (selectedAction != null) {
                        actionField.BindProperty(selectedAction);
                    }
                }
                actionField.MarkDirtyRepaint();
            });
        }


        public void InitializeItemList() {
            var itemGuids = AssetDatabase.FindAssets("t:Item", new[] { itemPath });
            var allAssets = itemGuids
                .Select(guid => AssetDatabase.LoadAssetAtPath<Item>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(i => i != null).Select(item => new ItemDatabase.RegistryItem {
                    item = item
                })
                .ToList();

            itemRegistry.items = allAssets;

            var itemTab = rootVisualElement.Q<Tab>("ItemTab");
            itemListView = itemTab.Q<ListView>("ItemList");
            itemListView.makeItem = () => new Label();
            itemListView.bindItem = (e, i) => {
                var label = e as Label;
                var item = itemRegistry.items[i];
                label.text = item.item.name; //+ (EditorUtility.IsDirty(item) ? " *" : "");
                label.userData = item.item;
            };

            itemListView.itemsSource = itemRegistry.items;
            itemListView.Rebuild();

            var searchField = itemTab.Q<ToolbarSearchField>("ItemSearchField");
            searchField.placeholderText = "Search";
            searchField.RegisterValueChangedCallback(e => {
                var query = e.newValue?.Trim();
                if (string.IsNullOrEmpty(query)) {
                    itemListView.itemsSource = itemRegistry.items;
                }
                else {
                    itemListView.itemsSource = itemRegistry.items
                        .Where(x => x.item.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                        .ToList();
                }
                itemListView.Rebuild();
                itemListView.MarkDirtyRepaint();
            });

            EditorUtility.SetDirty(itemRegistry);
        }

        public void InitializeAddNewItem() {
            var itemTab = rootVisualElement.Q<Tab>("ItemTab");
            var addNewItemButton = itemTab.Q<Button>("AddNewItem");
            addNewItemButton.clicked += () => {
                var customPickerWindow = CustomPickerWindow.GetInstance();
                var itemTypes = AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(x => x.GetTypes())
                    .Where(t => !t.IsAbstract && typeof(Item).IsAssignableFrom(t))
                    .ToArray();
                foreach (var type in itemTypes) {
                    customPickerWindow.AddItem(
                        ObjectNames.NicifyVariableName(type.Name),
                        () => {
                            addNewItemButton.Blur();
                            CreateNewItem(type);
                        });
                }

                var buttonRect = addNewItemButton.worldBound;
                var popupPosition = new Rect(new Vector2(buttonRect.x, buttonRect.yMax), new Vector2(125, 200));
                customPickerWindow.Show(popupPosition, "Select Item Type");
            };
        }

        public void CreateNewItem(Type itemType) {
            string itemName = GetUniqueItemName(ObjectNames.NicifyVariableName(itemType.Name));
            string itemAssetPath = AssetDatabase.GenerateUniqueAssetPath(System.IO.Path.Combine(itemPath, itemName + ".asset"));

            var item = ScriptableObject.CreateInstance(itemType) as Item;
            AssetDatabase.CreateAsset(item, itemAssetPath);
            item.name = itemName;

            ItemDatabase.RegistryItem registryItem = new ItemDatabase.RegistryItem {
                item = item
            };

            itemRegistry.items.Add(registryItem);
            itemListView.Rebuild();
            itemListView.SetSelection(itemRegistry.items.Count - 1);
        }

        public void DrawItemInfo(bool isNewItem = false) {
            var itemTab = rootVisualElement.Q<Tab>("ItemTab");
            var itemInfoPanel = itemTab.Q<VisualElement>("ItemInfoPanel");
            itemInfoPanel.Clear();

            foreach (var action in customDrawActions.Keys.ToList()) {
                customDrawActions[action] = null;
            }

            foreach (var prop in customDrawProperties.Keys.ToList()) {
                customDrawProperties[prop] = null;
            }

            foreach (var prop in prefabProps.Keys.ToList()) {
                prefabProps[prop] = null;
            }

            var item = (itemListView.selectedItem as ItemDatabase.RegistryItem)?.item;
            if (item == null)
                return;

            if (item.data == null) {
                item.data = item.GenerateData();
                EditorUtility.SetDirty(item);
            }

            var serializedItem = new SerializedObject(item);

            if (isNewItem) {
                var itemActionBar = itemTab.Q<VisualElement>("ItemActionBar");
                var nameField = itemActionBar.Q<TextField>("ItemNameField");
                nameField.Focus();
            }

            serializedObject.UpdateIfRequiredOrScript();

            var iterator = serializedItem.GetIterator();
            bool enterChildren = true;

            while (iterator.NextVisible(enterChildren)) {
                enterChildren = false;
                if (hiddenProperties.Contains(iterator.name))
                    continue;

                if (customDrawProperties.ContainsKey(iterator.name)) {
                    customDrawProperties[iterator.name] = iterator.Copy();
                    continue;
                }

                if (customDrawActions.ContainsKey(iterator.name)) {
                    customDrawActions[iterator.name] = iterator.Copy();
                    continue;
                }

                if (prefabProps.ContainsKey(iterator.name)) {
                    prefabProps[iterator.name] = iterator.Copy();
                    continue;
                }

                itemInfoPanel.Add(new PropertyField(iterator.Copy()) { label = ObjectNames.NicifyVariableName(iterator.displayName) });
            }

            itemInfoPanel.Bind(serializedItem);
        }

        protected void OnGUI() {
            var e = Event.current;
            if (e.type == EventType.KeyDown &&
                ((e.control && e.keyCode == KeyCode.S) || (e.command && e.keyCode == KeyCode.S))) {
                SaveItemRegistry();
                e.Use();
            }
        }

        private void SaveItemRegistry() {
            AssetDatabase.SaveAssetIfDirty(itemRegistry);
            foreach (var item in itemRegistry.items) {
                AssetDatabase.SaveAssetIfDirty(item.item);
            }
            itemListView?.RefreshItems();
        }

        private void OnDestroy() {
            if (itemRegistry != null) {
                SaveItemRegistry();
                SaveChanges();

                /*
                bool isDirty = EditorUtility.IsDirty(itemRegistry) || itemRegistry.items.Any(EditorUtility.IsDirty);

                if (isDirty) {
                    if (EditorUtility.DisplayDialog("Save Changes", "Do you want to save changes to the item registry?", "Yes", "No")) {
                        AssetDatabase.SaveAssetIfDirty(itemRegistry);
                        foreach (var x in itemRegistry.items)
                            AssetDatabase.SaveAssetIfDirty(x);
                    }
                    else {
                        Undo.PerformUndo();
                        AssetDatabase.Refresh();
                        itemRegistry = AssetDatabase.LoadAssetAtPath<ItemRegistry>(AssetDatabase.GetAssetPath(itemRegistry));
                    }
                }

                EditorUtility.ClearDirty(itemRegistry);
                foreach (var x in itemRegistry.items)
                    EditorUtility.ClearDirty(x);
                */
            }
        }

        public VisualElement GetCurrentlyFocusedElement() {
            return rootVisualElement?.panel?.focusController?.focusedElement as VisualElement;
        }

        private void HideElement(VisualElement element) {
            if (element != null) {
                element.style.display = DisplayStyle.None;
            }
        }

        private void ShowElement(VisualElement element) {
            if (element != null) {
                element.style.display = DisplayStyle.Flex;
            }
        }

        private string GetUniqueItemName(string baseName) {
            int count = 1;
            string uniqueName = baseName;
            while (itemRegistry.items.Any(i => i.item.name == uniqueName)) {
                uniqueName = $"{baseName} {count}";
                count++;
            }
            return uniqueName;
        }
    }
}