using Dk_Utils.Events;

namespace Dk_Utils.UGUI.Navigation {
    public class RequestDispatcher {
        private PageManager pageManager;
        private EventPublishParameters dispatchParameters;

        public RequestDispatcher(PageManager pageManager) {
            this.pageManager = pageManager;
            GenerateDispatchParameters();
        }

        private void GenerateDispatchParameters() {
            dispatchParameters = new EventPublishParameters() {
                Sender = this,
                EventType = typeof(UINavigationRequest),
                Tags = new(),
                ResponseCallback = OnUINavigationResponse
            };
        }

        private void OnUINavigationResponse(object arg1, object arg2) {
            var target = arg1 as UIComponent;
            var response = arg2 as UINavigationResponse;

            if (response.Command == null) {
                return;
            }

            var context = new NavigationContext {
                manager = pageManager,
                source = response.Request.Source,
                target = target
            };

            response.Request.Source = response.Command.Execute(context, response.Request);
            if (response.Request.Next != null) {
                DispatchRequest(response.Request.Next);
            }
        }

        private void Dispatch(UINavigationRequest navigationRequest) {
            dispatchParameters.Tags.Clear();

            dispatchParameters.Tags.Add(navigationRequest.TargetType);
            dispatchParameters.Tags.Add(navigationRequest.TargetName);

            dispatchParameters.EventData = navigationRequest;
            EventRegistry.global.Publish(dispatchParameters);
        }

        public UIComponent DispatchRequest(UINavigationRequest navigationRequest) {
            Dispatch(navigationRequest);

            if (navigationRequest == null || !navigationRequest.isCompleted) {
                return null;
            }

            var current = navigationRequest;

            while (current.Next != null && current.Next.isCompleted) {
                current = current.Next;
            }

            return current.Source;
        }
    }
}
