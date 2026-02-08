using System;
using UnityEngine;

namespace Dk_Utils.Interactions {
    public class InteractCallbackContext {
        public bool isSuccess;
        public bool isDone;

        public Action completed;
    }
}