using System.Collections.Generic;
using UnityEngine;
//using System.Linq;

namespace Dk_Utils.UGUI {
    [CreateAssetMenu(fileName = "New Page Group", menuName = "Dk_Utils/uGUI/Page Group", order = 1)]
    public class PageGroupConfig : ScriptableObject {
        public string groupName = "Page Group";
        public List<Page> pages = new List<Page>();
        public List<Dialog> dialogs;

        //public bool isModal = false; // If true, this page will block interaction with other pages/pages
        public string defaultPageName = "DefaultPage";
        internal bool trackNavigation = true;
    }
}