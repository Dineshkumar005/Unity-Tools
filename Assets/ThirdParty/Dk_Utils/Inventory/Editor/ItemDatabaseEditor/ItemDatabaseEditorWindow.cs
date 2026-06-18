using Codice.Utils;
using Dk_Utils.EditorTools;
using Dk_Utils.Extensions;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Inventory.Editor {
    public class ItemDatabaseEditorWindow : EditorWindow {

        private const string styleSheetPath = "Assets/ThirdParty/Dk_Utils/Inventory/Editor/ItemDatabaseEditor/UI/ItemDatabaseEditor.uss";

        [SerializeField]
        internal ItemDatabase itemDatabase;
        private SerializedObject serializedObject;
        private bool isGuiReady = false;
        private bool inBind = false;

        private List<IItemDatabaseEditorPanel> panels = new List<IItemDatabaseEditorPanel>();
        private IItemDatabaseEditorPanel current;
        private EmptyItemDatabasePanel emptyItemDatabase;
        private VisualElement menuBar;

        [OnOpenAsset]
        public static bool OnOpenAsset(int instanceID, int line) {
            if (EditorUtility.EntityIdToObject(instanceID) is ItemDatabase obj) {
                ShowWindow(obj);
                return true;
            }
            return false;
        }

        [MenuItem("Window/UI Toolkit/Item Database Editor")]
        public static void ShowWindow() {
            ShowWindow(null);
        }

        public static void ShowWindow(ItemDatabase itemDatabase) {
            var wnd = GetWindow<ItemDatabaseEditorWindow>();
            wnd.titleContent = new GUIContent(
                text: itemDatabase ? itemDatabase.name : "Item Database Editor"
            );
            wnd.Show();
            wnd.Initialize(itemDatabase);
        }

        private void OnEnable() {
            isGuiReady = false;
            if(itemDatabase != null) {
                Initialize(itemDatabase);
            }

            EditorApplication.projectChanged += Refresh;
            Undo.undoRedoPerformed += Refresh;
        }

        private void OnDisable() {
            isGuiReady = false;
        }

        private void CreateGUI() {
            AddStyleSheet();

            AddMenu();
            AddPanelContainer();
            AddEmptyPanel();

            AddPanel(new ItemPanel());
            AddPanel(new CategoryGroupsPanel());

            isGuiReady = true;
            UpdateGUI();
        }

        private void AddStyleSheet() {
            var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(styleSheetPath);
            rootVisualElement.styleSheets.Add(styleSheet);
        }

        private void Initialize(ItemDatabase target) {
            if (itemDatabase != null) {
                Clear();
            }

            itemDatabase = target;
            titleContent = new GUIContent(
                text: itemDatabase ? itemDatabase.name : "Item Database Editor"
            );

            if (target != null) {
                if(itemDatabase == target && serializedObject != null) {
                    return;
                }

                serializedObject = new SerializedObject(itemDatabase);
                UpdatePaths();
            }

            UpdateGUI();
        }



        private void Clear() {
            itemDatabase = null;
            serializedObject?.Dispose();
            serializedObject = null;

            UnbindPanels();
        }


        private void UpdateGUI() {
            if (!isGuiReady) {
                return;
            }

            ForceRefresh(true);
        }

        private void UpdatePaths() {
            if (itemDatabase == null) {
                return;
            }

            string assetPath = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(itemDatabase));

            var itemPath = System.IO.Path.Combine(assetPath, "Items");
            var prefabPath = System.IO.Path.Combine(assetPath, "Prefabs");
            var spritePath = System.IO.Path.Combine(assetPath, "Sprites");

            EnsureDirectoryExists(itemPath);
            EnsureDirectoryExists(prefabPath);
            EnsureDirectoryExists(spritePath);
        }


        private static void EnsureDirectoryExists(string path) {
            if (!System.IO.Directory.Exists(path)) {
                System.IO.Directory.CreateDirectory(path);
                AssetDatabase.Refresh();
            }
        }

        private void Refresh() {
            ForceRefresh();
        }

        private void ForceRefresh(bool forceRefresh = false) {
            if (itemDatabase != null) {

                if (forceRefresh && inBind) {
                    UnbindPanels();
                    HidePanels();
                    ToggleEmptyPanel(true);
                }

                if (forceRefresh || !inBind) {
                    ToggleEmptyPanel(false);
                    BindPanels();
                    ShowPanels();
                }

                ItemAssetUtility.SyncAssets(itemDatabase);
                current?.Refresh();
            }
            else if (forceRefresh || inBind) {
                UnbindPanels();
                HidePanels();
                ToggleEmptyPanel(true);
            }
        }

        #region UI

        private void AddMenu() {
            menuBar = new VisualElement();
            menuBar.name = "ItemDatabaseEditorMenuBar";
            menuBar.style.flexDirection = FlexDirection.Row;

            menuBar.style.SetMargin(8, 8, 3, 8);
            menuBar.style.SetPadding(5, 5, 5, 5);
            menuBar.AddToClassList("dark-bg");


            rootVisualElement.Add(menuBar);
        }

        private void AddPanelContainer() {
            var panelContainer = new VisualElement();
            panelContainer.name = "PanelContainer";

            panelContainer.style.flexGrow = 1;
            panelContainer.style.flexShrink = 1;

            rootVisualElement.Add(panelContainer);
        }

        private void AddEmptyPanel() {
            var panelContainer = rootVisualElement.Q<VisualElement>("PanelContainer");
            emptyItemDatabase = new EmptyItemDatabasePanel();
            emptyItemDatabase.Hide();
            emptyItemDatabase.style.SetMargin(6, 6, 6, 6);
            emptyItemDatabase.AddToClassList("dark-bg");

            emptyItemDatabase.OnOpen += Initialize;
            panelContainer.Add(emptyItemDatabase);
        }

        private void AddPanel(IItemDatabaseEditorPanel panel) {
            panels.Add(panel);

            var menuBar = rootVisualElement.Q<VisualElement>("ItemDatabaseEditorMenuBar");
            var panelContainer = rootVisualElement.Q<VisualElement>("PanelContainer");
            
            var menuItem = new Button();
            menuItem.text = panel.panelName;
            menuBar.Add(menuItem);

            panelContainer.Add(panel);
            panel.Hide();

            menuItem.RegisterCallback<ClickEvent>(
                e => {
                    current?.Hide();
                    current = panel;
                    current?.Show();
                    current?.Refresh();
                }
            );
        }


        private void ToggleEmptyPanel(bool show) {
            if (show) {
                emptyItemDatabase.Show();
            }
            else {
                emptyItemDatabase?.Hide();
            }
        }


        private void ShowPanels() {
            menuBar.Show();

            for (var i = 0; i < panels.Count; i++) {
                if (panels[i] != null) {
                    current?.Hide();
                    current = panels[i];
                    current?.Show();
                    current?.Refresh();
                    return;
                }
            }
        }

        private void HidePanels() {
            menuBar?.Hide();
            current?.Hide();
        }

        private void BindPanels() {
            if(itemDatabase == null) {
                return;
            }

            inBind = true;

            foreach (var panel in panels) {
                panel.Bind(itemDatabase);
            }
        }


        private void UnbindPanels() {
            inBind = false;

            foreach (var panel in panels) {
                panel.Bind(itemDatabase);
            }
        }

        #endregion
    }
}
