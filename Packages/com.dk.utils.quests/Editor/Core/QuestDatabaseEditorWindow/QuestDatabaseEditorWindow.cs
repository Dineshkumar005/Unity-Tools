using Dk_Utils.Extensions;
using Dk_Utils.Quests;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor.Quests {

    internal class QuestDatabaseEditorWindow : EditorWindow {

        private const string styleSheetPath = "Packages/com.dk.utils.quests/Editor/Core/QuestDatabaseEditorWindow/UI/QuestDatabaseEditorWindow.uss";

        [SerializeField]
        internal QuestDatabase questsDatabase;
        private SerializedObject serializedObject;
        private bool isGuiReady = false;
        private bool inBind = false;

        private QuestsPanel current;
        private VisualElement emptyQuestDatabase;

        [OnOpenAsset]
        public static bool OnOpenAsset(EntityId entityId, int line) {
            if (EditorUtility.EntityIdToObject(entityId) is QuestDatabase obj) {
                ShowWindow(obj);
                return true;
            }
            return false;
        }

        [MenuItem("Window/UI Toolkit/Quest Database Editor")]
        public static void ShowWindow() {
            ShowWindow(null);
        }

        public static void ShowWindow(QuestDatabase questDatabase) {
            var wnd = GetWindow<QuestDatabaseEditorWindow>();
            wnd.titleContent = new GUIContent(
                text: questDatabase ? questDatabase.name : "Item Database Editor"
            );
            wnd.Show();
            wnd.Initialize(questDatabase);
        }


        private void OnEnable() {
            isGuiReady = false;
            if (questsDatabase != null) {
                Initialize(questsDatabase);
            }

            EditorApplication.projectChanged += Refresh;
            Undo.undoRedoPerformed += Refresh;
        }

        private void OnDisable() {
            isGuiReady = false;
        }

        private void CreateGUI() {
            AddStyleSheet();

            AddPanelContainer();
            AddEmptyPanel();

            AddPanel(current = new QuestsPanel());

            isGuiReady = true;
            UpdateGUI();
        }

        private void AddStyleSheet() {
            var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(styleSheetPath);
            rootVisualElement.styleSheets.Add(styleSheet);
        }

        private void Initialize(QuestDatabase target) {
            if (questsDatabase != null) {
                Clear();
            }

            questsDatabase = target;
            titleContent = new GUIContent(
                text: questsDatabase ? questsDatabase.name : "Item Database Editor"
            );

            if (target != null) {
                if (questsDatabase == target && serializedObject != null) {
                    return;
                }

                serializedObject = new SerializedObject(questsDatabase);
                UpdatePaths();
            }

            UpdateGUI();
        }

        private void Clear() {
            questsDatabase = null;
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
            if (questsDatabase == null) {
                return;
            }

            string assetPath = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(questsDatabase));
            var questsPath = System.IO.Path.Combine(assetPath, "Quests");

            EnsureDirectoryExists(questsPath);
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
            if (questsDatabase != null) {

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

                QuestEditorUtility.SyncAssets(questsDatabase);
                current?.Refresh();
            }
            else if (forceRefresh || inBind) {
                UnbindPanels();
                HidePanels();
                ToggleEmptyPanel(true);
            }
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
            emptyQuestDatabase = new VisualElement();
            emptyQuestDatabase.Hide();
            emptyQuestDatabase.style.SetMargin(6, 6, 6, 6);
            emptyQuestDatabase.AddToClassList("dark-bg");

            emptyQuestDatabase.style.alignItems = Align.Center;
            emptyQuestDatabase.style.justifyContent = Justify.Center;

            var openBtn = new Button();
            openBtn.text = "Open Quests Database";
            emptyQuestDatabase.Add(openBtn);

            openBtn.RegisterCallback<ClickEvent>((e) => {

                var window = CustomPickerWindow.GetInstance();
                var assets = AssetUtility.GetAllAssetPathsOfType<QuestDatabase>();

                foreach (var assetPath in assets) {
                    window.AddItem(
                        name: $"{System.IO.Path.GetFileName(assetPath)} <color=#888888>({assetPath}</color>)",
                        () => {
                            Initialize(AssetDatabase.LoadAssetAtPath<QuestDatabase>(assetPath));
                        },
                        icon: AssetDatabase.GetCachedIcon(assetPath) as Texture2D
                    );
                }

                window.Show(openBtn.worldBound, "Select Item Database");
            });

            panelContainer.Add(emptyQuestDatabase);
        }

        private void AddPanel(QuestsPanel panel) {
            var panelContainer = rootVisualElement.Q<VisualElement>("PanelContainer");

            panelContainer.Add(panel);
            panel.Hide();
        }

        private void ToggleEmptyPanel(bool show) {
            if (show) {
                emptyQuestDatabase.Show();
            }
            else {
                emptyQuestDatabase?.Hide();
            }
        }

        private void ShowPanels() {
            current?.Show();
            current?.Refresh();
        }

        private void HidePanels() {
            current?.Hide();
        }


        private void BindPanels() {
            if (questsDatabase == null) {
                return;
            }

            inBind = true;
            current?.Bind(questsDatabase);
        }

        private void UnbindPanels() {
            inBind = false;
            current?.Unbind(questsDatabase);
        }
    }
}
