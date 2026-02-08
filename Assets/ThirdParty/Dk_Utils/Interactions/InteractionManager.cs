using Dk_Utils.Inputs;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dk_Utils.Interactions {

    [RequireComponent(typeof(LocalInputManager))]
    public class InteractionManager : MonoBehaviour {
        public LayerMask mask;
        public InputReceiverBase<bool> input = new InputReceiverBase<bool>();

        private Dictionary<Collider, Interactable> interactables = new();
        private Collider _collider;

        private bool isInitialized = false;
        private bool isEnabled = false;

        private void Awake() {
            _collider = GetComponentInChildren<Collider>();
        }

        private void Start() {
            isInitialized = true;

            LocalInputManager inputManager = GetComponent<LocalInputManager>();
            input.bufferedInput = inputManager.GetInput<bool>(input.actionName);

            EnableInteractions();
        }

        private void OnEnable() {
            EnableInteractions();
        }

        public void Interact(bool interact) {
            if (!interact) {
                return;
            }

            var target = GetClosestInteractable();
            if(target == null) {
                return;
            }

            target.Interact(
                new InteractionEventArgs {
                    Interactor = gameObject,
                    Target = target.gameObject
                }
            );
        }

        public void EnableInteractions() {
            if (!isInitialized || isEnabled) {
                return;
            }

            input.StartListening();
            input.onValueChanged += Interact;
            isEnabled = true;
        }


        public void DisableInteractions() {
            if (!isEnabled) {
                return;
            }

            input.StopListening();
            input.onValueChanged -= Interact;
            isEnabled = false;
        }



        private Interactable GetClosestInteractable(bool onlyInteractable = true) {
            float minDistance = float.MaxValue;
            Collider closest = null;

            var keys = interactables.Keys.ToList();

            foreach (var collider in keys) {
                if (!collider.gameObject.activeInHierarchy) {
                    interactables.Remove(collider);
                    continue;
                }

                if (onlyInteractable && !interactables[collider].CanInteract(gameObject)) {
                    continue;
                }

                float distance = Vector3.Distance(collider.ClosestPoint(_collider.bounds.center), _collider.bounds.center);
                if(distance < minDistance) {
                    minDistance = distance;
                    closest = collider;
                }
            }

            if (closest != null) {
                return interactables[closest];
            }

            return null;
        }

        public void Interact(InteractionEventArgs eventArgs) {
            var interactable  = GetClosestInteractable();
            if (interactable == null || eventArgs == null) {
                return;
            }

            if(eventArgs.Target == null) {
                eventArgs.Target = interactable.gameObject;
            }

            interactable.Interact(eventArgs);
            return;
        }



        
        private void OnTriggerEnter(Collider other) {
            AddInteractable(other);
        }

        private void OnTriggerStay(Collider other) {
            AddInteractable(other);
        }

        private void AddInteractable(Collider other) {
            if ((mask.value & (1 << other.gameObject.layer)) != 0) {
                if (!interactables.ContainsKey(other) && other.TryGetComponent(out Interactable interactable)){
                    interactables[other] = interactable;
                }
            }
        }

        private void OnTriggerExit(Collider other) {
            if (interactables.TryGetValue(other, out var interactable)) {
                if (interactable != null && interactable.inUse) {
                    interactable.StopInteraction();
                }

                interactables.Remove(other);
            }
        }
    }
}