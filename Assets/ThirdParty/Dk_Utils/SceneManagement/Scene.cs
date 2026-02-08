using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Dk_Utils.SceneManagement {

    [System.Serializable]
    public class Scene : BaseScene {
        public bool requiresPostLoading = false;
        public bool loadOnStart = true;
    }
}
