using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using System;

namespace Dk_Utils.Inputs
{
    public class InputManager : MonoBehaviour
    {
        public InputSourceManager inputSource;
        public string defaultActionMap = "Player";

        [SerializeField] private bool dontDestroyOnLoad = true;

        private void Awake() {
            if(dontDestroyOnLoad)
                DontDestroyOnLoad(gameObject);
            Initialize();
        }

        protected virtual void Initialize() {
            inputSource.Initialize();
            inputSource.RegisterService();
            inputSource.Enable(defaultActionMap);
        }

        private void OnDisable() {
            inputSource.UnregisterService();
            inputSource.Disable();
        }
    }
}