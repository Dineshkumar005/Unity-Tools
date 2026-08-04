using System;
using System.Collections.Generic;

namespace Dk_Utils.UGUI.Navigation {
    public class RequestParser {

        public static bool TryParseRequests(string requestsString, out UINavigationRequest request) {
            var requests = requestsString.Split(";");
            if (TryParseRequest(requestsString, out request)) {
                var current = request;

                for (int i = 1; i < requests.Length; i++) {
                    if (TryParseRequest(requests[i], out var next)) {
                        current.Next = next;
                        current = next;
                    }
                    else {
                        request = null;
                        return false;
                    }
                }

                return true;
            }

            return false;
        }


        private static bool TryParseRequest(string requestString, out UINavigationRequest request) {
            try {
                if (string.IsNullOrEmpty(requestString)) {
                    request = null;
                    return false;
                }

                var parts = requestString.Split(':');
                var hasArgs = HasArguments(parts);
                request = new();

                request.Command = parts[0];
                if (parts.Length == 1) {
                    return true;
                }

                request.TargetType = parts[1];

                int commandEnd = hasArgs
                    ? parts.Length - 2
                    : parts.Length - 1;

                request.TargetName = commandEnd >= 1
                    ? parts[commandEnd]
                    : null;

                if (commandEnd > 2)
                    request.CommandString = string.Join(":", parts, 2, commandEnd);

                request.keywords = new HashSet<string>();
                for (int i = 2; i < commandEnd; i++) {
                    request.keywords.Add(parts[i]);
                }

                if (hasArgs)
                    request.Args = GetArgs(parts[^1]);

                return true;
            }
            catch (Exception e) {
                request = null;
                return false;
            }
        }

        private static object[] GetArgs(string argString) {
            argString = argString.Substring(1, argString.Length - 2);
            return argString.Split(':');
        }

        private static bool HasArguments(string[] parts) {
            var last = parts[parts.Length - 1];
            return last.StartsWith("[") && last.EndsWith("]");
        }
    }
}
