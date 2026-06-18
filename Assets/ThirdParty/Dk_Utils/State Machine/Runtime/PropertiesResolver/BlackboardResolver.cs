using System;
using System.Collections.Generic;
using Unity.Properties;
using UnityEngine;

namespace Dk_Utils.StateMachine {
    public class BlackboardResolver : PropertyVisitor {

        public BlackBoard blackBoard;

        public BlackboardResolver(BlackBoard blackBoard) {
            this.blackBoard = blackBoard;
        }

        protected override void VisitProperty<TContainer, TValue>(Property<TContainer, TValue> property, ref TContainer container, ref TValue value) {
            if (!(container is State ||
                  container is Service ||
                  container is ContextProvider ||
                  container is StateModifier ||
                  container is StateBehavior)) {
                return;
            }

            if (value is IBlackBoardVariableReference reference && reference.AutoResolve) {
                reference.ResolveVariable(blackBoard);
            }
        }

        public static void Resolve(StateMachine runtimeStateMachine, BlackBoard blackBoard = null) {
            BlackboardResolver resolver = blackBoard?.resolver ?? runtimeStateMachine.BlackBoard.resolver;
            if (resolver == null) {
                return;
            }

            PropertyContainer.Accept(resolver, ref runtimeStateMachine);

            foreach (var contextProvider in runtimeStateMachine.contextProviders) {
                Resolve(contextProvider, resolver.blackBoard);
            }

            foreach (var runtimeState in runtimeStateMachine.states) {
                if (runtimeState is StateMachine) {
                    continue;
                }

                Resolve(runtimeState, resolver.blackBoard);
            }

            foreach (var service in runtimeStateMachine.services) {
                Resolve(service, resolver.blackBoard);
            }
        }

        public static void Resolve(StateBehavior stateBehavior, BlackBoard blackBoard) {

            BlackboardResolver resolver = blackBoard?.resolver;
            if (resolver == null) {
                return;
            }

            PropertyContainer.Accept(resolver, ref stateBehavior);
        }

        public static void Resolve(StateModifier stateModifier, BlackBoard blackBoard) {
            BlackboardResolver resolver = blackBoard?.resolver;
            if (resolver == null) {
                return;
            }

            PropertyContainer.Accept(resolver, ref stateModifier);
        }

        public static void Resolve(ContextProvider contextProvider, BlackBoard blackBoard) {
            BlackboardResolver resolver = blackBoard?.resolver;
            if (resolver == null) {
                return;
            }

            PropertyContainer.Accept(resolver, ref contextProvider);
        }

        public static void Resolve(State runtimeState, BlackBoard blackBoard = null) {
            BlackboardResolver resolver = blackBoard?.resolver ?? runtimeState.StateMachine.BlackBoard.resolver;
            if (resolver == null) {
                return;
            }

            if (runtimeState is StateMachine runtimeStateMachine) {
                Resolve(runtimeStateMachine, blackBoard);
                return;
            }

            PropertyContainer.Accept(resolver, ref runtimeState);

            var definition = runtimeState.definition;
            PropertyContainer.Accept(resolver, definition);

            var modifier = runtimeState.GetModifier();
            if (modifier != null) {
                PropertyContainer.Accept(resolver, ref modifier);
            }

            var overrideModifier = runtimeState.GetOverriderModifier();
            if (overrideModifier != null) {
                PropertyContainer.Accept(resolver, ref overrideModifier);
            }

            foreach (var behavior in runtimeState.GetBehaviors()) {
                var b = behavior;
                PropertyContainer.Accept(resolver, ref b);
            }
        }

        public static void Resolve(Service service, BlackBoard blackBoard) {
            var resolver = blackBoard.resolver ?? service.BlackBoard.resolver;
            if (resolver == null) {
                return;
            }


            PropertyContainer.Accept(resolver, ref service);
        }
    }
}