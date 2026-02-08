using System;
using Unity.Properties;
using UnityEngine;

namespace Dk_Utils.StateMachine {
    public class BlackboardResolver : PropertyVisitor {

        public BlackBoard blackBoard;
        public BlackboardResolver(BlackBoard blackBoard) {
            this.blackBoard = blackBoard;
        }


        protected override void VisitProperty<TContainer, TValue>(Property<TContainer, TValue> property, ref TContainer container, ref TValue value) {
            base.VisitProperty(property, ref container, ref value);
            if(value is IBlackBoardVariableReference reference && reference.AutoResolve) {
                reference.ResolveVariable(blackBoard);
            }
        }

        public static void Resolve(RuntimeStateMachine runtimeStateMachine, BlackBoard blackBoard = null) {
            BlackboardResolver resolver = blackBoard?.resolver ?? runtimeStateMachine.BlackBoard.resolver;

            PropertyContainer.Accept(resolver, ref runtimeStateMachine);


            // resolve states
            foreach (var runtimeState in runtimeStateMachine.runtimeStates) {
                Resolve(runtimeState, resolver.blackBoard);
            }

            //resolver services
            foreach (var service in runtimeStateMachine.runtimeServices) {
                Resolve(service, resolver.blackBoard);
            }
        }

        public static void Resolve(StateBehavior stateBehavior, BlackBoard blackBoard) {
            BlackboardResolver resolver = blackBoard?.resolver;


            PropertyContainer.Accept(resolver, ref stateBehavior);
        }

        public static void Resolve(StateModifier stateModifier, BlackBoard blackBoard) {
            BlackboardResolver resolver = blackBoard?.resolver;

            PropertyContainer.Accept(resolver, ref stateModifier);
        }


        public static void Resolve(RuntimeState runtimeState, BlackBoard blackBoard = null) {
            BlackboardResolver resolver = blackBoard.resolver ?? runtimeState.runtimeStateMachine.BlackBoard.resolver;


            if (runtimeState is RuntimeStateMachine runtimeStateMachine) {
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

        private static void Resolve(Service runtimeService, BlackBoard blackBoard) {
            var resolver = blackBoard.resolver ?? runtimeService.BlackBoard.resolver;

            PropertyContainer.Accept(resolver, ref runtimeService);
        }
    }
}