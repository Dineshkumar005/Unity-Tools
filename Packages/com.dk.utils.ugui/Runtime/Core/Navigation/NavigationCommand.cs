using System;
using System.Collections.Generic;

namespace Dk_Utils.UGUI.Navigation {
    public class NavigationCommand {
        public IReadOnlyList<string> Commands { get; }
        private Func<NavigationContext, UINavigationRequest, UIComponent> Action;

        public NavigationCommand(Func<NavigationContext, UINavigationRequest, UIComponent> action, params string[] commands) {
            Action = action;
            Commands = commands;
        }

        public UIComponent Execute(NavigationContext context, UINavigationRequest navigationRequest) {
            context.target.AddRequestToStack(navigationRequest);

            navigationRequest.isCompleted = true;
            var component = Action(context, navigationRequest);

            context.target.RemoveRequestFromStack(navigationRequest);
            return component;
        }
    }
}
