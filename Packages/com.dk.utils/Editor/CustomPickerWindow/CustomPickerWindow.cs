using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dk_Utils.Editor {
    [System.Serializable]
    public class CustomPickerWindow : EditorWindow {
        private const string uxmlPath = "Packages/com.dk.utils.core/Editor/CustomPickerWindow/CustomPickerWindow.uxml";

        [Serializable]
        public class MenuItem {
            public Texture2D Icon;
            public string Name;
            public Action OnClick;
            public object userData;
            public Action<object> OnClickWithObj;
            public string Path;
        }

        private List<MenuItem> menuItems = new List<MenuItem>();
        public Vector2 size = new Vector2(200, 300);

        private ToolbarSearchField searchField;
        private ListView listView;
        private Label countLabel;
        public object dataSource;

        public Func<VisualElement> makeItem;
        public Action<VisualElement, int> bindItem;
        public Action<VisualElement, int> unbindItem;
        public Func<string, IList> filter;

        public Action<object> onSelection;

        public VisualElement parentElement = null;
        public EditorWindow parentWindow = null;
        public bool useCustomizedListView = false;
        public new string title;

        private string CurrentPath = string.Empty;

        private readonly List<int> filteredItems = new List<int>();
        private Task task;
        private bool isActive;
        private bool isCompleted;

        public void CreateGUI() {
            var root = rootVisualElement;
            var visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(uxmlPath);
            visualTreeAsset.CloneTree(rootVisualElement);
        }


        public void InitializeList() {

            searchField = rootVisualElement.Q<ToolbarSearchField>("SearchField");
            listView = rootVisualElement.Q<ListView>("Options");
            countLabel = rootVisualElement.Q<Label>("Count");

            if (!useCustomizedListView) {
                dataSource = menuItems;

                listView.makeItem = MakeItem;
                listView.bindItem = BindItem;
                listView.unbindItem = UnbindItem;

                listView.itemsSource = filteredItems;

                searchField.RegisterValueChangedCallback(evt => {
                    Search(evt.newValue);
                });

                //NavigateTo(string.Empty);
                Search(string.Empty);
            }
            else {
                listView.selectionChanged += (selectedItems) => {
                    var selectedItem = listView.selectedItem;
                    onSelection?.Invoke(selectedItem);
                    CloseWindow();
                };

                searchField.RegisterValueChangedCallback(evt => {
                    if (filter != null) {
                        IList filteredItems = filter(evt.newValue);
                        listView.itemsSource = filteredItems;
                        countLabel.text = filteredItems.Count.ToString();
                    }
                    else {
                        countLabel.text = "0";
                    }
                    listView.makeItem = makeItem;
                    listView.bindItem = bindItem;
                    listView.unbindItem = unbindItem;
                });


                listView.dataSource = dataSource;
                listView.itemsSource = dataSource as IList;

                //NavigateTo(string.Empty);
                Search(string.Empty);
            }

            searchField.Focus();
        }

        private VisualElement MakeItem() {
            var item = new VisualElement();

            var icon = new Image() {
                name = "Icon",
                style = {
                    marginRight = 4
                }
            };

            var label = new Label() {
                name = "Text"
            };

            var expandImage = new Label {
                name = "ExpandIcon",
                text = ">"
            };

            label.enableRichText = true;


            item.Add(icon);
            item.Add(label);
            item.Add(expandImage);

            item.AddToClassList("custom-picker-window-item");
            icon.AddToClassList("custom-picker-window-item-icon");
            expandImage.AddToClassList("custom-picker-window-item-more-icon");
            label.AddToClassList("custom-picker-window-item-text");

            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            item.style.justifyContent = Justify.Center;

            //item.style.justifyContent = Justify.Center;
            return item;
        }

        private void BindItem(VisualElement element, int index) {
            var label = element.Q<Label>("Text");
            var icon = element.Q<Image>("Icon");
            var expandIcon = element.Q<Label>("ExpandIcon");

            //if (listView.itemsSource[index] is Path path) {
            //    icon.style.display = DisplayStyle.None;
            //    label.text = path.Current;
            //    element.RegisterCallbackOnce<ClickEvent>((e) => NavigateTo(path.FullPath));
            //}
            //else

            var menuItem = menuItems[GetActualIndex(index)];
            icon.style.display = DisplayStyle.None;
            icon.style.display = menuItem.Icon == null ? DisplayStyle.None : DisplayStyle.Flex;
            icon.style.backgroundImage = menuItem.Icon;

            label.text = menuItem.Name;
            label.userData = menuItem.userData;

            EventCallback<ClickEvent> callback = e => {
                menuItem.OnClick?.Invoke();
                menuItem.OnClickWithObj?.Invoke(menuItem.userData);
                onSelection?.Invoke(menuItem.userData);
                CloseWindow();
                parentWindow?.Focus();
                parentElement?.Focus();
                EndTask(true);
            };

            element.RegisterCallbackOnce<ClickEvent>(callback);
            element.userData = callback;
            expandIcon.style.display = DisplayStyle.None;
        }

        private void UnbindItem(VisualElement element, int index) {
            var label = element.Q<Label>("Text");
            var icon = element.Q<Image>("Icon");
            var expandIcon = element.Q<Label>("ExpandIcon");

            icon.style.display = DisplayStyle.None;
            icon.style.backgroundImage = null;
            label.text = string.Empty;
            label.userData = null;

            if (element.userData is EventCallback<ClickEvent> callback) {
                element.UnregisterCallback(callback);
            }
            element.userData = null;
        }

        private Regex BuildSearchRegex(string search) {
            // split into words
            var parts = search
                .ToLowerInvariant()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            // cam l  -> c.*a.*m.*l
            string pattern = string.Join(".*", parts.Select(Regex.Escape));

            return new Regex(pattern, RegexOptions.IgnoreCase);
        }


        private int GetActualIndex(int listIndex) {
            if (filteredItems != null && filteredItems.Count > listIndex && listIndex >= 0)
                return filteredItems[listIndex];

            return listIndex;
        }

        private void Search(string query) {
            filteredItems.Clear();

            var regex = BuildSearchRegex(query);

            for (int i = 0; i < menuItems.Count; i++) {
                var menuItem = menuItems[i];

                if (string.IsNullOrEmpty(query)) {
                    filteredItems.Add(i);
                    continue;
                }

                if (menuItem.Name.Contains(query, StringComparison.OrdinalIgnoreCase)) { // regex.IsMatch(menuItem.Name)
                    filteredItems.Add(i);
                }
            }

            Build();
        }


        //private void NavigateTo(string path) {
        //    current.Clear();

        //    foreach(var menuItem in menuItems) {
        //        if (menuItem.Path.MatchesPath(path)) {
        //            AddToCurrent(menuItem);
        //        }
        //        else if (menuItem.Path.TryGetNextPart(path, out string subPath)) {
        //            AddToCurrent(new Path(path + subPath));
        //        }
        //    }

        //    CurrentPath = path;
        //    Build();
        //}

        private void Build() {
            countLabel.text = filteredItems.Count.ToString();
            listView.Rebuild();
        }


        //private void Sort() {
        //    current.Sort((a, b) => {
        //        bool aIsString = a is Path;
        //        bool bIsString = b is Path;

        //        if (aIsString != bIsString)
        //            return aIsString ? -1 : 1;

        //        if (aIsString) 
        //            return EditorUtility.NaturalCompare(((Path)a).FullPath, ((Path)b).FullPath);

        //        var itemA = (MenuItem)a;
        //        var itemB = (MenuItem)b;
        //        return EditorUtility.NaturalCompare(itemA.Name, itemB.Name);
        //    });
        //}

        public void AddItem(string name, Action onClick, string path = null, Texture2D icon = null) {
            menuItems.Add(new MenuItem() { Name = name, OnClick = onClick, Path = path, Icon = icon });
        }

        public void AddItem(string name, object userData, Action<object> onClick, string path = null, Texture2D icon = null) {
            menuItems.Add(new MenuItem() { Name = name, OnClickWithObj = onClick, userData = userData, Path = path, Icon = icon });
        }


        public void Show(Rect worldBound, string title = null, EditorWindow parentWindow = null, VisualElement parentElement = null) {
            titleContent = new GUIContent(title);
            this.parentWindow = parentWindow ?? this.parentWindow;
            this.parentElement = parentElement ?? this.parentElement;
            this.title = title;

            ShowUtility();
            //Vector2 screenPos = GUIUtility.GUIToScreenPoint(worldBound.position);
            //screenPos.x += 
            Rect anchor = GetScreenRect(worldBound);
            Vector2 size = new Vector2(350, 250);
            Vector2 offset = new Vector2(0, 20);

            CustomPickerWindow.SetWindowAlignedToElement(this, anchor, size, offset);

            InitializeList();
            Focus();
            EditorWindow.windowFocusChanged += OnClose;
        }

        public void ShowAsDropDown(VisualElement element, Vector2? size = null, string title = null) {
            this.position = position;
            this.titleContent = new GUIContent(title);

            var dropDownSIze = size ?? new Vector2(EditorGUIUtility.labelWidth, EditorGUIUtility.singleLineHeight * 8);
            //ShowAsDropDown(GetScreenRect(element), dropDownSIze);
            InitializeList();

            EditorWindow.windowFocusChanged += OnClose;
        }

        private void OnBecameVisible() {
            if(task == null) {
                isActive = true;
                task = SelectTask();
            }
        }
        
        public async Task GetTaskAsync() {
            await task;
        }

        private void EndTask(bool optionSelected) {
            isActive = false;
            isCompleted = optionSelected;
            task = null;
        }

        private async Task SelectTask() {
            while (this.isActive) {
                await Task.Yield();
            }

            if (!isCompleted) {
                throw new Exception("No Options Selected");
            }
        }

        private void CloseWindow() {
            EditorWindow.windowFocusChanged -= OnClose;
            EndTask(false);
            Close();
        }

        private void OnClose() {
            if (focusedWindow != this) {
                Close();
                EditorWindow.windowFocusChanged -= OnClose;
            }
        }

        private void OnDestroy() {
            EndTask(false);
            EditorWindow.windowFocusChanged -= OnClose;
        }

        private void OnDisable() {
            EndTask(false);
            EditorWindow.windowFocusChanged -= OnClose;
        }


        private Texture2D MakeTex(int width, int height, Color col) {
            Color[] pix = new Color[width * height];
            for (int i = 0; i < pix.Length; i++) {
                pix[i] = col;
            }
            Texture2D result = new Texture2D(width, height);
            result.SetPixels(pix);
            result.filterMode = FilterMode.Point;
            result.Apply();
            return result;
        }

        public static CustomPickerWindow GetInstance() {
            return EditorWindow.CreateInstance<CustomPickerWindow>();
        }


        public static void SetWindowAlignedToElement(
            EditorWindow window,
            Rect anchorScreenRect,
            Vector2 size,
            Vector2 panelOffset,
            float screenMargin = 20f) {
            Rect screen = EditorGUIUtility.GetMainWindowPosition();

            // Always align left edge
            float x = anchorScreenRect.xMin - panelOffset.x;
            float y = anchorScreenRect.yMin + panelOffset.y;

            // If window goes off-screen on the left, clamp to screen
            if (x < screen.xMin + screenMargin)
                x = screen.xMin + screenMargin;

            // Clamp vertically
            y = Mathf.Clamp(y, screen.yMin + screenMargin, screen.yMax - size.y - screenMargin);

            window.position = new Rect(x, y, size.x, size.y);
        }

        public static Rect GetScreenRect(Rect world) {
            Vector2 screenPos = GUIUtility.GUIToScreenPoint(world.position);
            return new Rect(screenPos, world.size);
        }
    }
}