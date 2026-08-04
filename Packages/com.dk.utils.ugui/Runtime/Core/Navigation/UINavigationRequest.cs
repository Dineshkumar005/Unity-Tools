using System;
using System.Collections.Generic;

namespace Dk_Utils.UGUI.Navigation {
    public class UINavigationRequest {
        public UIComponent Source;
        public string Command;
        public string TargetName;
        public string TargetType;
        public string CommandString;
        public object[] Args = Array.Empty<object>();
        public HashSet<string> keywords;
        public UINavigationRequest Next;

        internal bool isCompleted;

        public bool HasKeyWords(params string[] keywords) {
            foreach (string target in keywords) {
                if (!this.keywords.Contains(target)) {
                    return false;
                }
            }

            return true;
        }
    }
}
