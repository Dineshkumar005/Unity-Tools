using Dk_Utils.Extensions;
using System;
using UnityEngine;

namespace Dk_Utils.UGUI {

    public class Dialog : UIContainer {
        public UIComponent source = null;

        protected object[] dialogData = null;
        protected object dialogResult = null;

        public Action<Dialog> OnDialogOpen;
        public Action<object> OnDialogClose;


        protected override void OnInitialize() {
            Canvas canvas = GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = layer;
        }

        public virtual void Initialize(PageManager pageManager) {
            //requestFocus = pageManager.RequestFocus;
            //requestAction = pageManager.HandleNavigationRequest;

            AddOverrideCommands();
        }

        private void AddOverrideCommands() {
            RegisterCommand(new Navigation.NavigationCommand(
                (context, request) => {
                    bool force = request.HasKeyWords("Force");
                    if (OpenDialog(context.source, force,request.Args)) {
                        return this;
                    }

                    return null;
                },
                "Open"
            ), true);
        }

        protected override string GetComponentType() {
            return "Dialog";
        }

        public override bool Open(params object[] args) {
            if(args.Length <= 0 || args[0] is not UIComponent source) {
                return false;
            }

            bool force = args.Length > 1 && args[1].Equals("Force");
            return OpenDialog(source, force,args.SubArray(force ? 2 : 1));
        }

        public virtual bool OpenDialog(UIComponent source, bool force = false, params object[] args) {
            if (InUse()) {
                if (isFocused && !force) {
                    return false;
                }

                Close();
            }

            if (base.Open(args)) {             
                dialogData = args;
                this.source = source;

                source.onClosed += OnSourceClose;
                return true;
            }

            return false;
        }

        protected override void OnClose() {
            if (source) {
                source.onClosed -= OnSourceClose;
                source = null;
            }
        }

        private void OnSourceClose(UIComponent component) {
            Close(true);
        }

        public virtual object CloseDialog() {
            Close();
            OnDialogClose?.Invoke(dialogResult);
            source = null;
            dialogData = null;
            return dialogResult;
        }

        public bool InUse() {
            return isVisible || source != null;
        }
    }
}