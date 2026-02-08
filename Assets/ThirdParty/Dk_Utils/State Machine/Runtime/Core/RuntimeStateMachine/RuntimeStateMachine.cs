using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Properties;
using UnityEngine;

namespace Dk_Utils.StateMachine {

#if UNITY_EDITOR
    [Serializable]
#endif

    [GeneratePropertyBag]
    public partial class RuntimeStateMachine : RuntimeState {

        #region fields

        [DontCreateProperty]
        public readonly StateMachine StateMachine;

#if UNITY_EDITOR
        [SerializeReference]
#endif
        [DontCreateProperty]
        internal List<RuntimeState> runtimeStates;

#if UNITY_EDITOR
        [SerializeField]
#endif
        [DontCreateProperty]
        internal List<Service> runtimeServices;

        public StateMachineCallbacks Callbacks { get; private set; }

#if UNITY_EDITOR
        [field: SerializeField, DontCreateProperty]
#endif
        public BlackBoard BlackBoard { get; private set; }

#if UNITY_EDITOR
        [field: SerializeReference, DontCreateProperty]
#endif
        public RuntimeState CurrentState { get; private set; } = null;

#if UNITY_EDITOR
        [field: SerializeField, DontCreateProperty]
#endif
        public TransitionManager TransitionManager { get; private set; }

        internal List<RuntimeState> passiveStates = new List<RuntimeState>();

#if UNITY_EDITOR
        [field: SerializeField, DontCreateProperty]
#endif
        public RuntimeState DefaultState { get; private set; }

        public RuntimeStateMachine ParentStateMachine => GetRuntimeStateMachine();

        #endregion

        #region Initialize StateMachine
        public RuntimeStateMachine(State definition, RuntimeStateMachine runtimeStateMachine) : base(definition, runtimeStateMachine) {
            if(definition is StateMachine machine) {
                this.StateMachine = machine;

                this.BlackBoard = machine.BlackBoard;
                this.BlackBoard.SetShared(runtimeStateMachine?.BlackBoard);
            }

            TransitionManager = new TransitionManager(this);
            runtimeServices = StateMachine.GenerateRuntimeServices(this);
            runtimeStates = StateMachine.GenerateRuntimeStates(this);

            if (DefaultState != null) {
                StateMachine.Config = DefaultState.definition.Config;
            }

            ForEach(runtimeServices,
                (service) => service.SetStateMachine(this)
            );

            ForEach(runtimeStates,
                state => {
                    if(state.GetInvocationType() != StateInvocationType.Trigger) {
                        passiveStates.Add(state);
                    }
                }
            );
        }

        public void Initialize(GameObject gameObject, StateMachineCallbacks callbacks, BlackBoard shared = null) {
            this.Callbacks = callbacks;

            BlackBoard.Initialize();
            if(shared != null) {
                BlackBoard.SetShared(shared);
            }

            BlackBoard.AddVariable(BlackBoard.GAMEOBJECT_VARIABLE_NAME, gameObject);

            BlackboardResolver.Resolve(this);
            Callbacks.OnDestroy += OnDestroy;
        }

        public void OnDestroy() {
            ForEach(runtimeServices, ser => ScriptableObject.Destroy(ser));
        }


        #endregion

        #region Transitions

        internal void SwitchState(StateTransition transition) {
            CurrentState = transition?.To;
            CurrentState?.Enter(transition);
            //Debug.Log(CurrentState?.GetDefinition().name);
        }

        public virtual RuntimeState GetNextState() {
            if(Status == Status.Exit) {
                return null;
            }

            passiveStates.OrderByDescending(t => t.GetPriority());


            foreach (var state in passiveStates) {
                if (CurrentState == state) {
                    continue;
                }

                var defaultTransition = state.GetDefaultTransition(CurrentState);
                if (state.CanEnter(defaultTransition) && TransitionManager.CanTransitionTo(defaultTransition)) {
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

        public RuntimeState GetState<T>() where T : State {
            foreach(var runtimeState in runtimeStates) {
                if(runtimeState.definition is T) {
                    return runtimeState;
                }
            }
            return null;
        }

        public static void Start(RuntimeStateMachine runtimeStateMachine) {
            runtimeStateMachine.Initialize();
            var transition = runtimeStateMachine.GetDefaultTransition(null);

            runtimeStateMachine.PrepareToEnter(transition);
            runtimeStateMachine.Enter(transition);
        }

        public static void End(RuntimeStateMachine runtimeStateMachine) {
            var transition = new InstantTransition() { From = runtimeStateMachine };

            runtimeStateMachine.PrepareToExit(transition);
            runtimeStateMachine.Exit(transition);
            runtimeStateMachine.Dispose();
        }

        #endregion

        #region State Implementations
        public override void Initialize() {
            if (isInitialized) {
                return;
            }

            BlackBoard.Initialize();

            modifier.Initialize(this, BlackBoard);

            foreach (var behavior in behaviors)
                behavior.Initialize(this, BlackBoard, Callbacks);

            ForEach(runtimeServices, (s) => { if (s.Enabled) s.OnInitializeInternal(); });
            ForEach(runtimeStates, (s) => { if (s.enabled) s.Initialize(); });

            CurrentState = null;

            isInitialized = true;
        }

        public override void InjectBehavior(StateBehavior behavior) {
            behaviors.Add(behavior);
            behavior.Initialize(this, BlackBoard, Callbacks);

            if (Status == Status.Running) {
                // may need to be updated
                behavior.RegisterCallbacks(ParentStateMachine.Callbacks);
            }
        }

        public override void Dispose() {
            if (!isInitialized) {
                return;
            }

            base.Dispose();

            ForEach(runtimeServices, (s) => s.OnEndInternal());
            ForEach(runtimeStates, (s) => s.Dispose());

            isInitialized = false;
        }


        internal override void RequestTransition(StateTransition enterTransition = null) {
            if(ParentStateMachine == null) {
                return;
            }

            base.RequestTransition(enterTransition);
        }

        internal override void RequestExit() {
            if (ParentStateMachine == null) {
                return;
            }

            base.RequestExit();
        }

        #endregion

        #region State Call Forwarding


        internal override void Enter(StateTransition transition) {
            SetStatus(Status.Running);

            if (ParentStateMachine != null) {
                Callbacks.ReceiveFrom(ParentStateMachine.Callbacks);
            }

            ForEachBehavior((b) => {
                b.OnEnter(transition);
                b.RegisterCallbacks(Callbacks);
            });
        }

        internal override void Exit(StateTransition transition) {
            SetStatus(Status.Inactive);

            ForEachBehavior((b) => {
                b.OnExit(transition);
                b.UnregisterCallbacks(Callbacks);
            });

            if (ParentStateMachine != null) {
                Callbacks.ClearAll();
            }
        }

        #endregion

        #region Services
        public HashSet<Service> GetServices(HashSet<Service> services) {
            foreach (Service service in runtimeServices) {
                if (service != null) {
                    services.Add(service);
                }
            }

            foreach (RuntimeState state in runtimeStates) {
                if (state is RuntimeStateMachine stateMachine) {
                    stateMachine.GetServices(services);
                }
            }

            return services;
        }

        public T GetService<T>() where T : Service {
            return runtimeServices.First(x => x is T) as T;
        }

        public void RunServices() {
            foreach (Service service in runtimeServices) {
                service.OnInitializeInternal();
            }
        }

        public void StopServices() {
            foreach (Service service in runtimeServices) {
                service.OnEndInternal();
            }
        }
        #endregion

        #region States

        public void AddState(State state) {
            var runtimeState = state.GenerateRuntimeState(this);

            if(state.Config.InvocationType != StateInvocationType.Trigger) {
                passiveStates.Add(runtimeState);
                runtimeStates.Add(runtimeState);
            }

            if(Status != Status.Inactive) {
                runtimeState.Initialize();
            }
        }
        public void RemoveState(State state) {
            foreach (var runtimeState in runtimeStates) {
                if (runtimeState.GetDefinition() == state) {
                    runtimeStates.Remove(runtimeState);
                    passiveStates.Remove(runtimeState);

                    runtimeState.Dispose();
                    break;
                }
            }
        }

        #endregion
    }

}