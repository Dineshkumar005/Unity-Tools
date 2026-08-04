namespace Dk_Utils.UGUI.Navigation {
    public class UINavigationResponse {
        public UINavigationRequest Request;
        public NavigationCommand Command;

        public UINavigationResponse(UINavigationRequest request, NavigationCommand command) {
            this.Request = request;
            this.Command = command;
        }
    }
}
