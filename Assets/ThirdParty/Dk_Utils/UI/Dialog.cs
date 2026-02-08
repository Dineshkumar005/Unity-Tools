using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dk_Utils.UGUI
{

    [RequireComponent(typeof(Canvas))]
    [RequireComponent(typeof(GraphicRaycaster))]
    public class Dialog : UIComponent
    {
        public string dialogName = "Dialog";
        public Page targetPage = null;
        public bool isVisible = false;

        protected object[] dialogData = null;
        protected object dialogResult = null;

        public Action OnDialogOpen;
        public Action<object> OnDialogClose;


        protected override void Awake() {
            base.Awake();

            Canvas canvas = GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = layer;
        }

        public virtual void Initialize(PageManager pageViewController) {
            requestFocus = pageViewController.RequestFocus;
        }

        public virtual void OpenDialog(Page targetPage, params object[] args) {
            this.targetPage = targetPage;

            isVisible = true;
            dialogData = args;
            gameObject.SetActive(true);

            OnDialogOpen?.Invoke();
        }

        public virtual object CloseDialog() {
            isVisible = false;
            targetPage = null;
            gameObject.SetActive(false);

            OnDialogClose?.Invoke(dialogResult);
            return dialogResult;
        }
    }
}