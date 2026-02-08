using UnityEngine;

namespace Dk_Utils.Interactions
{
    public abstract class Interactable : MonoBehaviour
    {
        public Transform target;
        public bool inUse;

        public virtual bool CanInteract(GameObject source) {
            return !inUse;
        }

        public abstract void Interact(InteractionEventArgs eventArgs);

        public virtual void StopInteraction() {
            if (inUse) {
                inUse = false;
                target = null;
            }
        }
    }
}