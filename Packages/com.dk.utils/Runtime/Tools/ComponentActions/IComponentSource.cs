

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Tools.ComponentActions {
    public interface IComponentSource {

        void GetComponents(GameObject rootSource, Type componentType, HashSet<Component> components);

    }
}
