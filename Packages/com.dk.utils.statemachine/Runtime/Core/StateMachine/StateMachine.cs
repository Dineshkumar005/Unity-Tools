using System;
using System.Collections.Generic;
using Unity.Properties;
using UnityEngine;

namespace Dk_Utils.StateMachine {

#if UNITY_EDITOR
    [Serializable]
#endif

    [GeneratePropertyBag]
    public partial class StateMachine : State {

        #region fields

        [SerializeField, DontCreateProperty] internal List<ContextProvider> contextProviders;
        [SerializeReference, DontCreateProperty] internal List<State> states;
        [SerializeField, DontCreateProperty] internal List<Service> services;


        [DontCreateProperty]
        internal List<State> passiveStates = new List<State>();


        internal StateMachineCallbacks baseCallbacks = new();
        public StateMachineCallbacks StateCallbacks { get; private set; } = new();
        public StateMachineCallbacks ServiceCallbacks { get; private set; } = new();


        [field: SerializeField, DontCreateProperty] public BlackBoard BlackBoard { get; private set; }
        [field: SerializeReference, DontCreateProperty] public State CurrentState { get; private set; } = null;
        [field: SerializeField, DontCreateProperty] public TransitionManager TransitionManager { get; private set; }
        [field: SerializeReference, DontCreateProperty] public State DefaultState { get; private set; }


        public StateMachine ParentStateMachine => GetRuntimeStateMachine();


        private readonly InstantTransition instantTransition = new InstantTransition();

        #endregion

        #region Initialize StateMachine
        public StateMachine(StateDefinition sourceDefinition) : base(sourceDefinition) {
            if (sourceDefinition is StateMachineDefinition stateMachineDefinition) {
                this.definition = stateMachineDefinition;
                this.BlackBoard = stateMachineDefinition.BlackBoard;

                TransitionManager = new TransitionManager(this);
                contextProviders = stateMachineDefinition.GenerateRuntimeContextProvider(this);
                services = stateMachineDefinition.GenerateRuntimeServices(this);
                states = stateMachineDefinition.GenerateRuntimeStates(this);

                if (DefaultState != null) {
                    stateMachineDefinition.Config = DefaultState.definition.Config;
                }
            }

            PrioritizeStates();
        }

        public void Initialize(GameObject gameObject, StateMachineCallbacks callbacks, BlackBoard shared = null) {
            baseCallbacks.ReceiveFrom(callbacks);

            BlackBoard.Initialize();
            if (shared != null) {
                BlackBoard.SetShared(shared);
            }

            BlackBoard.AddVariable(BlackBoard.GAMEOBJECT_VARIABLE_NAME, gameObject);
            baseCallbacks.OnDestroy += OnDestroy;
        }

        public void OnDestroy() {
            ForEach(services, ser => ScriptableObject.Destroy(ser));
            ForEach(contextProviders, ctx => ScriptableObject.DestroyImmediate(ctx, true));
        }

        internal override void SetRuntimeStateMachine(StateMachine runtimeStateMachine) {
            base.SetRuntimeStateMachine(runtimeStateMachine);
            BlackBoard.SetShared(runtimeStateMachine?.BlackBoard);
        }


        #endregion

        #region Transitions

        internal void SwitchState(StateTransition transition) {
            CurrentState = transition?.To;
            CurrentState?.Enter(transition);
        }

        public virtual State GetNextState(bool checkParentStateMachine = true) {
            if (Status == Status.Exit) {
                return null;
            }


            foreach (var state in passiveStates) {
                if (CurrentState == state) {
                    continue;
                }

                var defaultTransition = state.GetDefaultTransition(CurrentState);
                if (state.CanEnter(defaultTransition) && TransitionManager.CanTransitionTo(defaultTransition, checkParentStateMachine)) {
                    return state;
                }
            }

            return null;
        }


        #endregion

        #region utils

        protected void ForEach<T>(List<T> list, Action<T> action) {
            if (list == null || action == null)
                return;

            for (int i = 0; i < list.Count; i++) {
                action(list[i]);
            }
        }

        public static void Start(StateMachine runtimeStateMachine) {
            runtimeStateMachine.Initialize();
            var transition = runtimeStateMachine.GetDefaultTransition(null);

            runtimeStateMachine.PrepareToEnter(transition);
            runtimeStateMachine.Enter(transition);
        }

        public static void End(StateMachine stateMachine) {
            var transition = stateMachine.instantTransition;
            transition.From = stateMachine;

            if (stateMachine.isInitialized) {
                stateMachine.PrepareToExit(transition);
                stateMachine.Exit(transition);
                stateMachine.Dispose();
            }
        }

        private void PrioritizeStates() {
            passiveStates.Sort((a, b) => b.GetPriority().CompareTo(a.GetPriority()));
        }

        internal override void PrepareToExit(StateTransition transition) {
            if (Status == Status.Exit) {
                if (CurrentState != null) {
                    if (TransitionManager.CurrentTransition == null || TransitionManager.CurrentTransition.To != null) {
                        instantTransition.From = CurrentState;
                        TransitionManager.StartTransition(instantTransition);
                    }
                }

                return;
            }

            SetStatus(Status.Exit);
            foreach (var behavior in behaviors) {
                behavior.PrepareToExit(transition);
            }
        }

        #endregion

        #region State Implementations
        public override void Initialize() {
            if (isInitialized) {
                return;
            }

            BlackBoard.Initialize();
            BlackboardResolver.Resolve(this);

            definition?.OnInitialize(StateMachine);
            currentModifier?.Initialize(this, BlackBoard);

            isInitialized = true;

            ForEach(contextProviders, c => c.InitializeInternal());
            ForEach(services, s => s.InitializeInternal());
            ForEach(states, s => s.Initialize());

            CurrentState = null;

            foreach (var behavior in behaviors)
                behavior.Initialize(this, BlackBoard, baseCallbacks);

            RaiseInitialize();
        }

        public override void InjectBehavior(StateBehavior behavior) {
            behaviors.Add(behavior);
            behavior.Initialize(this, BlackBoard, StateCallbacks);

            if (Status == Status.Running) {
                // may need to be updated
                behavior.RegisterCallbacks(ParentStateMachine.ServiceCallbacks);
            }
        }

        public override void Dispose() {
            if (!isInitialized) {
                return;
            }

            if (CurrentState != null) {
                instantTransition.To = null;
                instantTransition.From = CurrentState;
                CurrentState.PrepareToExit(instantTransition);
                CurrentState.Exit(instantTransition);

                CurrentState = null;
            }

            base.Dispose();

            ForEach(services, (s) => s.DisposeInternal());
            ForEach(states, (s) => s.Dispose());
            ForEach(contextProviders, (c) => c.DisposeInternal());

            isInitialized = false;
            RaiseDispose();
        }


        internal override void RequestTransition(StateTransition enterTransition = null) {
            if (ParentStateMachine == null) {
                return;
            }

            base.RequestTransition(enterTransition);
        }

        internal override bool RequestExit() {
            if (ParentStateMachine == null) {
                return false;
            }

            return base.RequestExit();
        }

        #endregion

        #region State Call Forwarding

        internal void ReceiveCallBacks() {
            baseCallbacks.Update += UpdateContext;
            StateCallbacks.ReceiveFrom(baseCallbacks);
            ServiceCallbacks.ReceiveFrom(baseCallbacks);
        }

        internal void UpdateContext() {
            foreach (var contextProvider in contextProviders) {
                contextProvider.UpdateContext();
            }
        }

        internal void ClearCallBacks() {
            baseCallbacks.Update -= UpdateContext;
            StateCallbacks.ClearAll();
            StateCallbacks.ClearAll();
        }


        internal override void Enter(StateTransition transition) {
            SetStatus(Status.Running);

            if (ParentStateMachine != null) {
                baseCallbacks.ReceiveFrom(ParentStateMachine.StateCallbacks);
            }

            ReceiveCallBacks();

            UpdateContext();
            foreach (var behavior in behaviors) {
                behavior.OnEnter(transition);
                behavior.RegisterCallbacks(baseCallbacks);
            }

            StartServices();

            RaiseEnter();
        }

        internal override void Exit(StateTransition transition) {
            SetStatus(Status.Inactive);

            StopServices();
            foreach (var behavior in behaviors) {
                behavior.OnExit(transition);
                behavior.UnregisterCallbacks(baseCallbacks);
            }

            SwitchState(null);
            ClearCallBacks();
            RaiseExit();
        }

        #endregion

        #region Context Providers

        public HashSet<ContextProvider> GetContextProviders(HashSet<ContextProvider> contextProviders, bool includeSubStateMachines = false) {
            foreach (ContextProvider contextProvider in this.contextProviders) {
                if (contextProvider != null) {
                    contextProviders.Add(contextProvider);
                }
            }

            if (!includeSubStateMachines) {
                return contextProviders;
            }

            foreach (State state in states) {
                if (state is StateMachine stateMachine) {
                    stateMachine.GetContextProviders(contextProviders);
                }
            }

            return contextProviders;
        }

        public T GetContextProvider<T>() where T : ContextProvider {
            for (int i = 0; i < contextProviders.Count; i++) {
                if (contextProviders[i] is T) {
                    return contextProviders[i] as T;
                }
            }
            return null;
        }


        public bool AddContextProvider(ContextProvider contextProvider) {
            if (contextProviders.Contains(contextProvider)) {
                return false;
            }

            BlackboardResolver.Resolve(contextProvider, BlackBoard);
            contextProvider.SetBlackBoard(BlackBoard);

            if (isInitialized) {
                contextProvider.InitializeInternal();
                contextProvider.UpdateContext();
            }

            contextProviders.Add(contextProvider);
            return true;
        }

        public bool RemoveContextProvider<T>() where T : ContextProvider {
            for (int i = 0; i < contextProviders.Count; i++) {
                if (contextProviders[i] is T) {
                    contextProviders[i].SetBlackBoard(null);
                    contextProviders.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        public bool RemoveContextProvider(ContextProvider contextProvider) {
            for (int i = 0; i < contextProviders.Count; i++) {
                if (contextProviders[i] == contextProvider) {
                    contextProviders[i].SetBlackBoard(null);
                    contextProviders.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region Services
        public HashSet<Service> GetServices(HashSet<Service> services) {
            foreach (Service service in this.services) {
                if (service != null) {
                    services.Add(service);
                }
            }

            foreach (State state in states) {
                if (state is StateMachine stateMachine) {
                    stateMachine.GetServices(services);
                }
            }

            return services;
        }

        public bool AddService(Service service) {
            if (services.Contains(service)) {
                return false;
            }

            BlackboardResolver.Resolve(service, BlackBoard);
            service.SetStateMachine(this);
            services.Add(service);
            if (isInitialized) {
                service.InitializeInternal();
            }
            return true;
        }

        public bool RemoveService(Service service) {
            for (int i = 0; i < services.Count; i++) {
                if (services[i] == service) {
                    services[i].EndInternal();
                    services[i].SetStateMachine(null);
                    services.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        public bool RemoveService<T>() where T : Service {
            for (int i = 0; i < services.Count; i++) {
                if (services[i] is T) {
                    services[i].EndInternal();
                    services[i].SetStateMachine(null);
                    services.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        public T GetService<T>() where T : Service {
            for (int i = 0; i < services.Count; i++) {
                if (services[i] is T) {
                    return services[i] as T;
                }
            }
            return null;
        }

        internal void StartServices() {
            foreach (Service service in services) {
                service.StartInternal();
            }
        }

        internal void StopServices() {
            foreach (Service service in services) {
                service.EndInternal();
            }
        }
        #endregion

        #region States

        public void AddState(StateDefinition definition) {
            var state = definition.GenerateState();

            state.SetRuntimeStateMachine(this);

            if (state is not Dk_Utils.StateMachine.StateMachine) {
                BlackboardResolver.Resolve(state, BlackBoard);
            }

            if (isInitialized) {
                state.Initialize();
            }


            states.Add(state);
            if (definition.Config.InvocationType != StateInvocationType.Trigger) {
                passiveStates.Add(state);
            }

            PrioritizeStates();
        }

        public void RemoveState(StateDefinition definition) {
            foreach (var runtimeState in states) {
                if (runtimeState.GetDefinition() == definition) {
                    states.Remove(runtimeState);
                    passiveStates.Remove(runtimeState);

                    runtimeState.Dispose();
                    break;
                }
            }

            PrioritizeStates();
        }

        public bool AddState(State state) {
            if (states.Contains(state)) {
                return false;
            }

            state.SetRuntimeStateMachine(this);

            if (state is not Dk_Utils.StateMachine.StateMachine) {
                BlackboardResolver.Resolve(state, BlackBoard);
            }

            if (isInitialized) {
            }
            state.Initialize();

            var invocationType = state.definition.Config.InvocationType;
            if (invocationType != StateInvocationType.Trigger) {
                passiveStates.Add(state);
            }
            states.Add(state);

            PrioritizeStates();
            return true;
        }

        public State GetState<T>() where T : StateDefinition {
            foreach (var runtimeState in states) {
                if (runtimeState.definition is T) {
                    return runtimeState;
                }
            }
            return null;
        }

        public State GetState(StateDefinition definition) {
            foreach (var runtimeState in states) {
                if (runtimeState.definition == definition) {
                    return runtimeState;
                }
            }
            return null;
        }

        public bool RemoveState<T>() where T : StateDefinition {
            for (int i = 0; i < states.Count; i++) {
                if (states[i].definition is T) {
                    var runtimeState = states[i];

                    runtimeState.Dispose();
                    runtimeState.SetRuntimeStateMachine(null);

                    if (runtimeState.definition.Config.InvocationType != StateInvocationType.Trigger) {
                        passiveStates.Remove(runtimeState);
                    }

                    states.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        public bool RemoveState(State runtimeState) {
            for (int i = 0; i < states.Count; i++) {
                if (states[i] == runtimeState) {

                    runtimeState.Dispose();
                    runtimeState.SetRuntimeStateMachine(null);

                    if (runtimeState.definition.Config.InvocationType != StateInvocationType.Trigger) {
                        passiveStates.Remove(runtimeState);
                    }

                    states.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        #endregion

    }
}