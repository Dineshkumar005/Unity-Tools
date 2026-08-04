using Dk_Utils.Events;

namespace Dk_Utils.UGUI.Navigation {
    public class UINavigationHandler {
        private PageManager pageManager;
        private RequestDispatcher dispatcher;

        private EventListenerParameters navigationRequestReceiverParameters;

        public UINavigationHandler(PageManager pageManager) {
            this.pageManager = pageManager;
            dispatcher = new RequestDispatcher(pageManager);

            ListenToUINavigationRequest();
        }

        public void ListenToUINavigationRequest() {
            navigationRequestReceiverParameters = new EventListenerParameters() {
                EventType = typeof(UIComponent),
                TagFilter = (tags) => tags.Contains("UINavigationRequest"),
                Callback = OnNavigationRequest,
            };

            EventRegistry.global.AddListener(navigationRequestReceiverParameters);
        }

        private void OnNavigationRequest(EventListenerCallbackContext context) {
            var component = HandleNavigationRequest(context.Sender as UIComponent, context.EventData as string);
            context.Respond(this, component);

        }

        public UIComponent HandleNavigationRequest(UIComponent source, string command) {
            if (command.Equals("Close")) {
                Close();
                return null;
            }

            if (command.StartsWith("NavigateTo;")) {
                return NavigateTo(source, command);
            }

            if (RequestParser.TryParseRequests(command, out var navigationRequest)) {
                navigationRequest.Source = source;

                return dispatcher.DispatchRequest(navigationRequest);
            }
            return null;
        }

        public bool Close() {
            var top = pageManager.currentPageGroup.GetActiveTopLevelComponent();
            if (pageManager.IsDefaultPageGroup(pageManager.currentPageGroup)) {
                if (pageManager.currentPageGroup == top || pageManager.currentPageGroup.IsDefaultPage(top as Page)) {
                    return false;
                }
            }

            return top.Close();
        }

        public UIComponent NavigateTo(UIComponent source, string command) {
            var request = GenerateNavigationRequestToComponent(command);
            if (request != null) {
                request.Source = source;
                return dispatcher.DispatchRequest(request);
            }

            return null;
        }

        private UINavigationRequest GenerateNavigationRequestToComponent(string command) {
            command = string.Join("Open:", command.Replace("NavigateTo;", "Open:").Split(""));
            if (RequestParser.TryParseRequests(command, out var request)) {
                return request;
            }

            return null;
        }
    }
}
