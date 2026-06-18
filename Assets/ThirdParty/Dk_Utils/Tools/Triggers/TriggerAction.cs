using UnityEngine;
using System.Collections.Generic;
using Dk_Utils.Attributes;
using Dk_Utils.Tools.ComponentActions;
using Dk_Utils.Tools.GameObjectQueries;

namespace Dk_Utils.Tools
{
    [System.Serializable]
    public class TriggerAction : ComponentAction
    {
        public bool useColliderAsSource = false;
        public bool once = false;
        public bool delayCall = false;

        [Header("Trigger Conditions")]
        public bool onEnter = true;
        public bool onExit = true;
        public bool onStay = true;

        private GameObject source;

        public void Initialize(GameObject source) {
            this.source = source;
            base.Initialize();
        }


        public bool IsValid(GameObject other) {
            foreach (var filter in filters) {
                if (!filter.IsValid(other)) {
                    return false;
                }
            }
            return true;
        }

        public override bool Execute(GameObject gameObject) {
            if (useColliderAsSource) {
                return base.Execute(gameObject);
            }
            else {
                return base.Execute(source);
            }
        }


        protected override void ValidateSources() {
            removeBuffer.Clear();

            foreach (var component in componentsBuffer) {
                foreach (var filter in filters) {
                    if (!filter.IsValid(component.gameObject, source)) {
                        removeBuffer.Add(component);
                        break;
                    }
                }
            }

            foreach (var component in removeBuffer) {
                componentsBuffer.Remove(component);
            }
        }
    }
}