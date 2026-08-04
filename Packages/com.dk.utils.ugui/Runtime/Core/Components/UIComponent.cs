using Dk_Utils.Events;
using Dk_Utils.UGUI.Navigation;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.UGUI {

    [RequireComponent(typeof(CanvasGroup))]
    public class UIComponent : MonoBehaviour {
        public enum NavigationLayer {
            None,
            UpperOnly,
        }

        public string ComponentName;
        public int layer = 0; // Layer for sorting panels, can be used for z-ordering in UI
        public bool trackNavigation;

        //internal Func<UIComponent, bool, bool> requestFocus;
        internal CanvasGroup canvasGroup;

        [SerializeField] private bool isFocusable = true;
        public NavigationLayer focusNavigation;
        public bool openWithParent;


        private List<UIComponent> children = new List<UIComponent>();
        private UIComponent trackingParent;

        private UIComponent parent;
        private string ComponentType;
        private bool focused;

        private Dictionary<string, NavigationCommand> commands = new Dictionary<string, NavigationCommand>();
        private List<UINavigationRequest> requestStack = new List<UINavigationRequest>();

        protected UINavigationRequest ActiveRequest => requestStack.Count > 0 ? requestStack[requestStack.Count - 1] : null;
        private string path => $"{parent?.path}{ComponentType}:{ComponentName};";
        public IReadOnlyList<UIComponent> Children {
            get { return children.AsReadOnly(); }
        }
        public bool isFocused {
            get {
                if (focused) {
                    return true;
                }

                foreach (var child in children) {
                    if (child.isFocused) {
                        return true;
                    }
                }

                return false;
            }
        }
        protected bool isInitialized { get; set; }
        public bool isVisible { get; private set; }


        public event Action<UIComponent> onOpened;
        public event Action<UIComponent> onClosed;

        private EventPublishParameters navigationRequester;
        private EventListenerParameters navigationRequestReceiver;

        internal virtual void Awake() {
            canvasGroup = GetComponent<CanvasGroup>();

            Initialize();
        }

        private void Initialize() {
            ComponentType = GetComponentType();

            RefreshParent();
            InitializeCommands();
            InitializeUINavigationRequest();

            isInitialized = true;
            OnInitialize();
        }

        protected virtual void OnInitialize() { }


        #region Navigation Requests

        protected virtual string GetComponentType() {
            return "Component";
        }
        protected virtual void OnTransformParentChanged() {
            RefreshParent();
        }

        private void RefreshParent() {
            if (parent) {
                parent.children.Remove(this);
            }

            parent = transform.parent?.GetComponentInParent<UIComponent>(true);
            if (parent)
                parent.children.Add(this);
        }

        private void InitializeUINavigationRequest() {
            navigationRequester = new EventPublishParameters() {
                EventType = typeof(UIComponent),
                Tags = new() { "UINavigationRequest" },
                Sender = this
            };

            navigationRequestReceiver = new EventListenerParameters() {
                EventType = typeof(UINavigationRequest),
                TagFilter = (tags) => {
                    return tags.Contains(ComponentType) && tags.Contains(ComponentName);
                },
                Callback = OnUINavigationRequest,
            };

            EventRegistry.global.AddListener(navigationRequestReceiver);
        }

        private void OnUINavigationRequest(EventListenerCallbackContext context) {
            var request = context.EventData as UINavigationRequest;
            if (request == null) {
                return;
            }

            var command = commands[request.Command];
            var response = new UINavigationResponse(request, command);
            context.Respond(this, response);
        }

        private void InitializeCommands() {
            RegisterCommand(new NavigationCommand(
                (context, request) => {
                    return this;
                },
                "Get"
            ), true);

            RegisterCommand(new NavigationCommand(
                (context, request) => {
                    if (Open(request.Args)) {
                        return this;
                    }

                    return null;
                },
                "Open"
            ), true);

            RegisterCommand(new NavigationCommand(
                (context, request) => {
                    if (request.HasKeyWords("Force")) {
                        Close(true);
                        return null;
                    }

                    if (context.manager.focusedLayer >= layer || focused) {
                        return null;
                    }

                    Close(request.HasKeyWords("Force"));
                    return null;
                },
                "Close"
            ), true);

            RegisterCommand(new NavigationCommand(
                (context, request) => {
                    if (context.manager.RequestFocus(this, true)) {
                        focused = true;
                        return this;
                    }
                    return null;
                },
                "Focus"
            ), true);

            RegisterCommand(new NavigationCommand(
                (context, request) => {
                    if (!focused || context.manager.RequestFocus(this, false)) {
                        focused = false;
                        return this;
                    }
                    return null;
                },
                "Blur"
            ), true);
        }

        protected bool RegisterCommand(NavigationCommand navigationCommand, bool overrideCommands = false) {
            if (!overrideCommands) {
                foreach (var command in navigationCommand.Commands) {
                    if (commands.ContainsKey(command)) {
                        return false;
                    }
                }
            }

            foreach (var command in navigationCommand.Commands) {
                commands[command] = navigationCommand;
            }

            return true;
        }

        public virtual void SendNavigationRequest(string command) {
            navigationRequester.EventData = command;
            EventRegistry.global.Publish(navigationRequester);
        }

        internal void AddRequestToStack(UINavigationRequest navigationRequest) {
            requestStack.Add(navigationRequest);
        }

        internal void RemoveRequestFromStack(UINavigationRequest navigationRequest) {
            int index = requestStack.IndexOf(navigationRequest);
            if (index != -1) {
                while (requestStack.Count > index) {
                    requestStack.RemoveAt(index++);
                }
            }
        }


        #endregion

        #region Component

        //public void RequestFocus() {
        //    if (isFocusable && requestFocus != null && requestFocus.Invoke(this, true)) {
        //        canvasGroup.ignoreParentGroups = true;
        //        focused = true;
        //    }
        //}

        //public void ReleaseFocus() {
        //    if (isFocusable && requestFocus != null && requestFocus.Invoke(this, false)) {
        //        canvasGroup.ignoreParentGroups = false;
        //        focused = true;
        //    }
        //}

        protected virtual bool CanOpen(params object[] args) {
            return true;
        }

        public virtual bool Open(params object[] args) {
            if (!isInitialized || !CanOpen(args)) {
                return focused;
            }

            gameObject.SetActive(true);
            isVisible = true;
            onOpened?.Invoke(this);
            return true;
        }

        private void OnDisable() {
            if (!gameObject.scene.isLoaded) {
                return;
            }

            if (isInitialized) {
                OnClose();
                isVisible = false;
                onClosed?.Invoke(this);
            }
        }

        protected virtual void OnClose() { }

        public bool Close(bool force = false) {
            if (!gameObject.activeSelf && !isVisible) {
                return true;
            }

            if (isVisible && isFocused) {
                if (!force) {
                    return false;
                }
                focused = false;
            }

            gameObject.SetActive(false);
            if (focused) {
                //ReleaseFocus();
            }

            CloseChildren(force);
            return true;
        }

        protected void OpenChildren(params object[] args) {
            foreach (var child in Children) {
                if (child.openWithParent) {
                    child.Open(args);
                }
            }
        }

        private void CloseChildren(bool force) {
            foreach (var child in Children) {
                child.Close(force);
            }
        }

        public virtual void SetParent(UIComponent parent) {

        }

        public virtual UIComponent GetActiveTopLevelComponent(bool onlyTrackable = true) {
            if (!isVisible) {
                return null;
            }

            var top = this;

            foreach (var child in children) {
                if (child.trackNavigation || !onlyTrackable) {
                    var component = child.GetActiveTopLevelComponent();
                    if (component && top.layer <= component.layer) {
                        top = child;
                    }
                }
            }

            return top;
        }

        #endregion

        private void OnDestroy() {
            EventRegistry.global.RemoveListener(navigationRequestReceiver);
        }
    }
}