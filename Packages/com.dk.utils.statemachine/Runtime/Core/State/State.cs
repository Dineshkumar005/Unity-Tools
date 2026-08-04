using System;
using System.Collections.Generic;
using Unity.Properties;
using UnityEngine;

namespace Dk_Utils.StateMachine {

    [Serializable, GeneratePropertyBag]
    public partial class State {

        #region fields

        [SerializeReference, DontCreateProperty] internal StateDefinition definition;
        [SerializeReference, DontCreateProperty] internal StateMachine StateMachine;

        [SerializeReference, DontCreateProperty] internal StateModifier modifier;
        [SerializeReference, DontCreateProperty] internal StateModifier overrideModifier;
        [SerializeReference, DontCreateProperty] internal List<StateBehavior> behaviors;
        [SerializeReference, DontCreateProperty] protected StateTransition defaultTransition;

        private HashSet<StateBehavior> overrideBehaviors = new();

        [field: SerializeField, DontCreateProperty] public Status Status { get; protected set; } = Status.Inactive;
        [field: SerializeField, DontCreateProperty] public bool enabled { get; protected set; } = true;

        [DontCreateProperty]
        public Action<StateDefinition> OnTiggerInvoked;

        public bool isModifierOverride => overrideModifier != null;
        protected StateModifier currentModifier => overrideModifier ?? modifier;

        public bool interrupted { get; protected set; } = false;
        public bool isInitialized { get; protected set; } = false;


        public event Action onInitialize;
        public event Action onEnter;
        public event Action onExit;
        public event Action onDispose;

        public bool autoExit {
            get {
                foreach (var behavior in behaviors) {
                    if (!behavior.AutoExit()) {
                        return false;
                    }
                }

                return true;
            }
        }


        #endregion

        #region events

        protected void RaiseInitialize() {
            onInitialize?.Invoke();
        }

        protected void RaiseDispose() {
            onDispose?.Invoke();
        }

        protected void RaiseEnter() {
            onEnter?.Invoke();
        }

        protected void RaiseExit() {
            onExit?.Invoke();
        }

        #endregion


        #region Context

        public State(StateDefinition definition) {
            this.definition = definition;
            enabled = definition.Config.enabled;

            modifier = definition.GetStateModifier();
            behaviors = definition.GetStateBehaviors();
            defaultTransition = defaultTransition ??= new InstantTransition { To = this };
        }

        internal virtual void SetRuntimeStateMachine(StateMachine runtimeStateMachine) {
            this.StateMachine = runtimeStateMachine;
        }

        internal void SetStatus(Status status) {
            this.Status = status;
        }

        public void SetEnabled(bool enable) {
            if (enable == enabled) {
                return;
            }

            enabled = enable;

            if (!isInitialized) {
                return;
            }

            if (enable && StateMachine.enabled) {
                OnEnable();
            }
            else {
                OnDisable();
            }
        }

        internal virtual void OnEnable() {
            if (StateMachine.Status == Status.Running) {
                if (definition.Config.InvocationType != StateInvocationType.Regular) {
                    currentModifier.EnableTrigger(StateMachine.StateCallbacks);
                }
            }
        }

        internal virtual void OnDisable() {
            if (Status != Status.Inactive) {
                RequestExit();
            }

            if (definition.Config.InvocationType != StateInvocationType.Regular) {
                currentModifier.DisableTrigger(StateMachine.StateCallbacks);
            }
        }

        public void Reset() {
            Dispose();
            SetEnabled(definition.Config.enabled);
        }

        #endregion

        #region Life Cycle

        public virtual void Initialize() {
            if (isInitialized || !enabled) {
                return;
            }

            definition?.OnInitialize(StateMachine);
            currentModifier?.Initialize(this, StateMachine.BlackBoard);

            foreach (var behavior in behaviors)
                behavior.Initialize(this, StateMachine.BlackBoard, StateMachine.StateCallbacks);

            isInitialized = true;

            RaiseInitialize();
        }

        public virtual void Dispose() {
            if (!isInitialized) {
                return;
            }

            overrideModifier?.DisposeInternal();
            modifier?.DisposeInternal();
            overrideModifier = null;

            DisposeBehaviors();
            SetStatus(Status.Inactive);

            definition?.OnDispose(StateMachine);
            isInitialized = false;

            RaiseDispose();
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

        public StateDefinition GetDefinition() {
            return definition;
        }

        public StateTransition GetDefaultTransition(State from = null) {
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

        public StateMachine GetRuntimeStateMachine() {
            return StateMachine;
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
            overrideModifier.Initialize(this, StateMachine.BlackBoard);

            if (enabled && StateMachine.enabled) {
                BlackboardResolver.Resolve(overrideModifier, StateMachine.BlackBoard);
            }

            this.modifier?.DisposeInternal();
        }

        public virtual void RemoveOverrideModifier() {
            overrideModifier?.DisposeInternal();
            overrideModifier = null;

            if (enabled && StateMachine.enabled) {
                modifier?.Initialize(this, StateMachine.BlackBoard);
            }
        }


        #endregion

        #region Transitions

        internal virtual void RequestTransition(StateTransition enterTransition = null) {
            if (enterTransition == null) {
                enterTransition = defaultTransition;
            }
            enterTransition.From = StateMachine?.CurrentState;
            StateMachine?.TransitionManager.RequestTransition(enterTransition);
        }

        internal virtual bool RequestExit() {
            if (Status == Status.Exit) {
                return true;
            }

            return StateMachine.TransitionManager.RequestExit(this);
        }

        #endregion

        #region Behaviors
        public virtual void InjectBehavior(StateBehavior behavior) {
            if (behavior == null) return;

            behaviors.Add(behavior);
            overrideBehaviors.Add(behavior);
            BlackboardResolver.Resolve(behavior, StateMachine.BlackBoard);

            if (enabled && StateMachine.enabled) {
                behavior.Initialize(this, StateMachine.BlackBoard, StateMachine.StateCallbacks);
            }

            if (Status == Status.Running) {
                behavior.RegisterCallbacks(StateMachine.StateCallbacks);
            }
        }

        public virtual void RemoveBehavior(StateBehavior behavior) {
            if (overrideBehaviors.Remove(behavior)) {
                behaviors.Remove(behavior);
                behavior.Dispose();
            }
        }

        public virtual void RemoveBehavior<T>() where T : StateBehavior {
            for (int i = 0; i < behaviors.Count; i++) {
                var behavior = behaviors[i];
                if (behavior is T && overrideBehaviors.Remove(behavior)) {
                    behaviors.RemoveAt(i);
                    behavior.Dispose();
                    return;
                }
            }
        }

        public virtual void ClearBehaviors() {
            foreach (var behavior in overrideBehaviors) {
                behaviors.Remove(behavior);
                behavior.Dispose();
            }

            overrideBehaviors.Clear();

        }


        private void DisposeBehaviors() {
            ClearBehaviors();

            foreach (var behavior in behaviors) {
                behavior.Dispose();
            }
        }

        #endregion

        #region Call Forwarding
        internal virtual void PrepareToEnter(StateTransition transition) {
            SetStatus(Status.Enter);

            foreach (var behavior in behaviors) {
                behavior.PrepareToEnter(transition);
            }
        }

        internal virtual void Enter(StateTransition transition) {
            SetStatus(Status.Running);

            foreach (var behavior in behaviors) {
                behavior.OnEnter(transition);
                behavior.RegisterCallbacks(StateMachine.StateCallbacks);
            }

            RaiseEnter();
        }

        internal virtual void PrepareToExit(StateTransition transition) {
            if (Status == Status.Exit) {
                return;
            }

            SetStatus(Status.Exit);
            foreach (var behavior in behaviors) {
                behavior.PrepareToExit(transition);
            }
        }

        internal virtual void Exit(StateTransition transition) {
            SetStatus(Status.Inactive);

            foreach (var behavior in behaviors) {
                behavior.OnExit(transition);
                behavior.UnregisterCallbacks(StateMachine.StateCallbacks);
            }

            interrupted = false;

            RaiseExit();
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

            if (this is StateMachine sm) {
                foreach (var service in sm.services) {
                    service?.OnDrawGizmos();
                }

                foreach (var state in sm.passiveStates) {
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

            if (this is StateMachine sm) {
                foreach (var cp in sm.contextProviders) {
                    cp?.OnDrawGizmosSelected();
                }

                foreach (var service in sm.services) {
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