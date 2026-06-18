using Dk_Utils.Extensions;
using Dk_Utils.Tools;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Interactions {

    public class InteractionManager : MonoBehaviour {
        public LayerMask mask;
        public Timer updateInterval = new Timer(0.1f);

        private Dictionary<Collider, Interactable> interactables = new();
        private Collider _collider;

        private bool isInitialized = false;
        private bool isEnabled = false;

        public Interactable target { get; protected set; }
        public Interactable nearby { get; protected set; }

        public bool isInteracting {
            get => target != null && target.inUse;
        }

        private List<Collider> _keyBuffer = new();

        private void Awake() {
            _collider = GetComponentInChildren<Collider>();
        }

        private void Start() {
            isInitialized = true;

            //LocalInputManager inputManager = GetComponent<LocalInputManager>();
            //input.bufferedInput = inputManager.GetInput<bool>(input.actionName);

            EnableInteractions();
        }

        private void OnEnable() {
            EnableInteractions();
        }

        public bool HasInteractable() {
            foreach(var interactable in interactables.Values) {
                if (interactable.CanInteract(gameObject)) {
                    return true;
                }
            }

            return false;
        }


        public bool Interact() {
            return Interact(nearby);
        }

        public bool Interact(GameObject target) {
            if (target.TryGetComponent(out Interactable interactable)) {
                return Interact(interactable);
            }

            return false;
        }

        private bool Interact(Interactable interactable) {
            if (interactable == null) {
                return false;
            }

            if (isInteracting) {
                EndInteraction();
                return false;
            }

            interactable.Interact(
                new InteractionEventArgs {
                    Interactor = gameObject,
                    Target = interactable.gameObject
                }
            );

            if (!interactable.info.isPassive) {
                return true;
            }

            target = interactable;
            return true;
        }

        public void EndInteraction() {
            if (!isInteracting) {
                return;
            }

            target.StopInteraction();
            target = null;
        }


        public void EnableInteractions() {
            if (!isInitialized || isEnabled) {
                return;
            }

            isEnabled = true;
        }


        public void DisableInteractions() {
            if (!isEnabled) {
                return;
            }

            isEnabled = false;
        }


        private void Update() {
            if (updateInterval.Update(Time.deltaTime)) {
                nearby = GetClosestInteractable(true);
            }
        }

        public Interactable GetClosestInteractable(bool includeActive = false, bool onlyInteractable = true) {
            float minDistance = float.MaxValue;
            Collider closest = null;

            _keyBuffer.BufferKeys(interactables);


            foreach (var collider in _keyBuffer) {
                if (!includeActive && interactables[collider] == target) {
                    continue;
                }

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
            if (nearby == null || eventArgs == null) {
                return;
            }

            if(eventArgs.Target == null) {
                eventArgs.Target = nearby.gameObject;
            }

            nearby.Interact(eventArgs);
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