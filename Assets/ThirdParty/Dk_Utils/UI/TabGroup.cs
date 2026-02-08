using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Dk_Utils.UGUI
{
    public class TabGroup : MonoBehaviour
    {
        [System.Serializable]
        public struct Tab
        {
            public string name;
            public Button button;
            public UnityEvent onClick;
            public RectTransform target;
            public bool isActive;
            public bool isBusy;

            public void SetActive(bool active) {
                isActive = active;
                target.gameObject.SetActive(active);
            }
        }

        public List<Tab> tabs = new List<Tab>();
        public int activeTabIndex = 0;

        private void Awake() {
            foreach (var tab in tabs) {
                if (tab.button != null) {
                    tab.button.onClick.AddListener(() => OnTabButtonClick(tab));
                }
            }
        }

        private void OnTabButtonClick(Tab selectedTab) {
            SetActiveTab(selectedTab);
        }

        public void SetActiveTab(Tab selectedTab) {
            if (selectedTab.isActive) return;

            if (activeTabIndex >= 0 && activeTabIndex < tabs.Count) {
                if (tabs[activeTabIndex].isBusy) {
                    Debug.LogWarning("Cannot switch tabs while the current tab is busy.");
                    return;
                }
                tabs[activeTabIndex].SetActive(false);
            }

            selectedTab.isActive = true;
            selectedTab.target.gameObject.SetActive(true);
            activeTabIndex = tabs.IndexOf(selectedTab);
            selectedTab.onClick?.Invoke();
        }
    }
}