using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Properties;
using UnityEngine;
using static Dk_Utils.StateMachine.StateMachineCallbacks;

namespace Dk_Utils.StateMachine {

#if UNITY_EDITOR
    [Serializable]
#endif
    [GeneratePropertyBag]
    public partial class RuntimeState {

        #region fields

#if UNITY_EDITOR
        [SerializeReference, DontCreateProperty]
#endif
        internal State definition;

#if UNITY_EDITOR
        [SerializeReference]
#endif
        [DontCreateProperty]
        internal RuntimeStateMachine runtimeStateMachine;


        public Action<State> OnTiggerInvoked;

#if UNITY_EDITOR
        [SerializeReference]
#endif
        [DontCreateProperty]
        internal StateModifier modifier;

#if UNITY_EDITOR
        [SerializeReference]
#endif
        [DontCreateProperty]
        internal StateModifier overrideModifier;

        public bool isModifierOverride => overrideModifier != null;

        protected StateModifier currentModifier => overrideModifier ?? modifier;


#if UNITY_EDITOR
        [SerializeReference]
#endif
        [DontCreateProperty]
        internal List<StateBehavior> behaviors;


#if UNITY_EDITOR
        [SerializeReference, DontCreateProperty]
#endif
        protected StateTransition defaultTransition;


#if UNITY_EDITOR
        [field:SerializeField, DontCreateProperty]
#endif

        public Status Status { get; protected set; } = Status.Inactive;

#if UNITY_EDITOR
        [field: SerializeField, DontCreateProperty]
#endif
        public bool enabled { get; protected set; } = true;

        public bool autoExit {
            get {
                return behaviors.All(b => b.AutoExit());
            }
        }

        public bool isInitialized { get; protected set; } = false;
        public bool interrupted { get; protected set; } = false;

        #endregion

        public RuntimeState(State definition, RuntimeStateMachine stateMachine) {
            this.definition = definition;
            runtimeStateMachine = stateMachine;
            enabled = definition.Config.enabled;

            modifier = definition.GetStateModifier();
            behaviors = definition.GetStateBehaviors();
            defaultTransition = defaultTransition ??= new InstantTransition { To = this };
        }


        #region Context
        internal void SetStatus(Status status) {
            this.Status = status;
        }


        public void SetEnabled(bool enable) {
            if(enable == enabled) {
                return;
            }

            enabled = enable;

            if (enable && runtimeStateMachine.enabled) {
                Initialize();
            }
            else {
                Dispose();
            }

        }

        public void Reset() {
            overrideModifier?.DisposeInternal();
            modifier?.DisposeInternal();
            overrideModifier = null;

            for (int i = behaviors.Count - 1; i >= 0; i--) {
                behaviors[i]?.Dispose();
                behaviors.RemoveAt(i);
            }

            modifier = definition.GetStateModifier();
            behaviors = definition.GetStateBehaviors();

            SetEnabled(definition.Config.enabled);
        }

        #endregion


        #region Life Cycle

        public virtual void Initialize() {
            if (isInitialized) {
                return;
            }

            definition?.OnInitialize(runtimeStateMachine);
            currentModifier?.Initialize(this, runtimeStateMachine.BlackBoard);

            foreach (var behavior in behaviors)
                behavior.Initialize(this, runtimeStateMachine.BlackBoard, runtimeStateMachine.Callbacks);

            isInitialized = false;
        }

        public virtual void Dispose() {
            if (!isInitialized) {
                return;
            }

            if(runtimeStateMachine?.CurrentState == this) {
                RequestExit();
            }

            foreach (var behavior in behaviors)
                behavior.Dispose();

            currentModifier?.DisposeInternal();
            SetStatus(Status.Inactive);

            definition?.OnDispose(runtimeStateMachine);
            isInitialized = false;
        }

        public virtual void Interrupt(StateTransition transition = null) {
            interrupted = true;
            Exit(transition);
        }

        #endregion

        #region getters
        public StateModifier GetModifier() {
            return modifier;
        }

        public StateModifier GetOverriderModifier() {
            return overrideModifier;
        }

        public List<StateBehavior> GetBehaviors() {
            return new List<StateBehavior>(behaviors);
        }

        public State GetDefinition() {
            return definition;
        }

        public StateTransition GetDefaultTransition(RuntimeState from = null) {
            defaultTransition = defaultTransition ?? new InstantTransition { To = this };
            defaultTransition.From = from;

            return defaultTransition;
        }

        public int GetPriority() {
            return definition.Config.priority;
        }

        public bool IsActive() {
            return definition.Config.isActive;
        }

        public StateInvocationType GetInvocationType() {
            return definition.Config.InvocationType;
        }

        public bool CanLoop() {
            return definition.Config.loop;
        }

        public RuntimeStateMachine GetRuntimeStateMachine() {
            return runtimeStateMachine;
        }

        #endregion


        #region Modifiers

        public virtual bool CanEnter(StateTransition transition = null) {
            if (!enabled || currentModifier == null) {
                return false;
            }
            return currentModifier.CanEnterInternal(transition);
        }

        public virtual bool CanExit(StateTransition transition = null) {
            if (!enabled || currentModifier == null) {
                return true;
            }
            return currentModifier.CanExitInternal(transition);
        }

        public virtual void OverrideModifier(StateModifier modifier) {
            if (modifier == null) return;

            overrideModifier = modifier;
            overrideModifier.Initialize(this, runtimeStateMachine.BlackBoard);

                if(enabled && runtimeStateMachine.enabled) {
                    BlackboardResolver.Resolve(overrideModifier, runtimeStateMachine.BlackBoard);
                }

            this.modifier?.DisposeInternal();
        }

        public virtual void RemoveOverrideModifier() {
            overrideModifier?.DisposeInternal();
            overrideModifier = null;

            if (enabled && runtimeStateMachine.enabled) {
                modifier?.Initialize(this, runtimeStateMachine.BlackBoard);
            }
        }


        #endregion

        #region Transitions

        internal virtual void RequestTransition(StateTransition enterTransition = null) {
            if(enterTransition == null) {
                enterTransition = defaultTransition;
            }
            enterTransition.From = runtimeStateMachine?.CurrentState;
            runtimeStateMachine?.TransitionManager.RequestTransition(enterTransition);
        } 

        internal virtual void RequestExit() {
            if(Status == Status.Exit) {
                return;
            }

            runtimeStateMachine.TransitionManager.RequestExit(this);
        } 

        #endregion

        #region Behaviors
        public virtual void InjectBehavior(StateBehavior behavior) {
            if (behavior == null) return;

            behaviors.Add(behavior);
            BlackboardResolver.Resolve(behavior, runtimeStateMachine.BlackBoard);

            if(enabled && runtimeStateMachine.enabled) {
                behavior.Initialize(this, runtimeStateMachine.BlackBoard, runtimeStateMachine.Callbacks);
            }

            if(Status == Status.Running) {
                behavior.RegisterCallbacks(runtimeStateMachine.Callbacks);
            }
        }

        public virtual void RemoveBehavior(StateBehavior behavior) {
            behaviors.Remove(behavior);
            behavior.Dispose();
        }

        public virtual void RemoveBehavior<T>() where T : StateBehavior {
            for (int i = 0; i < behaviors.Count; i++) {
                var behavior = behaviors[i];
                if(behavior is T) {
                    behaviors.RemoveAt(i);
                    behavior.Dispose();
                    return;
                }
            }
        }

        public virtual void ClearBehaviors() {
            ForEachBehavior((b) => b.Dispose());
            behaviors.Clear();
        }

        public void ForEachBehavior(Action<StateBehavior> action) {
            foreach (var b in behaviors) action(b);
        }

        #endregion

        #region Call Forwarding
        internal virtual void PrepareToEnter(StateTransition transition) {
            SetStatus(Status.Enter);
            ForEachBehavior((b) => b.PrepareToEnter(transition));
        }

        internal virtual void Enter(StateTransition transition) {
            SetStatus(Status.Running);
            ForEachBehavior((b) => {
                b.OnEnter(transition);
                b.RegisterCallbacks(runtimeStateMachine.Callbacks);
            });
        }

        internal virtual void PrepareToExit(StateTransition transition) {
            SetStatus(Status.Exit);
            ForEachBehavior((b) => b.PrepareToExit(transition));
        }

        internal virtual void Exit(StateTransition transition) {
            SetStatus(Status.Inactive);
            ForEachBehavior((b) => {
                b.OnExit(transition);
                b.UnregisterCallbacks(runtimeStateMachine.Callbacks);
            });

            interrupted = false;
        }

        #endregion


        #region Gizmos

        #if UNITY_EDITOR
        public virtual void OnDrawGizmos() {
            if (!isInitialized) {
                return;
            }

            definition?.OnDrawGizmos();
            modifier?.OnDrawGizmos();
            overrideModifier?.OnDrawGizmos();

            foreach (var behavior in behaviors) {
                behavior.OnDrawGizmos();
            }

            if(this is RuntimeStateMachine sm) {
                foreach(var service in sm.runtimeServices) {
                    service?.OnDrawGizmos();
                }

                foreach(var state in sm.passiveStates) {
                    state?.OnDrawGizmos();
                }
            }
        }


        public void OnDrawGizmosSelected() {
            if (!isInitialized) {
                return;
            }

            definition?.OnDrawGizmosSelected();
            modifier?.OnDrawGizmosSelected();
            overrideModifier?.OnDrawGizmosSelected();

            foreach (var behavior in behaviors) {
                behavior.OnDrawGizmosSelected();
            }

            if (this is RuntimeStateMachine sm) {
                foreach (var service in sm.runtimeServices) {
                    service?.OnDrawGizmosSelected();
                }

                foreach (var state in sm.passiveStates) {
                    state?.OnDrawGizmosSelected();
                }
            }
        }

        #endif
        #endregion
    }
}