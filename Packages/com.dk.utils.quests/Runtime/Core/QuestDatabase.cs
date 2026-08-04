using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.Quests {

    [CreateAssetMenu(fileName = "Quest Database", menuName = "Quests/Quest Database")]
    public partial class QuestDatabase : ScriptableObject {
        private static QuestDatabase _instance;
        private static QuestDatabase instance {
            get {
                if (_instance == null) {
                    Initialize();
                }
                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize() {
            if (CreateStaticInstance())
                BuildQuestsMap();
        }

        private static bool CreateStaticInstance() {
            if (_instance == null) {
                _instance = Resources.Load<QuestDatabase>("Quests/Quest Database");
                if (_instance == null) {
                    Debug.LogError("QuestDatabase not found. Please ensure the asset 'Quests/Quest Database' exists at Resources folder");
                }
            }
            return _instance != null;
        }


        [SerializeField]
        internal List<QuestSO> quests = new List<QuestSO>();

        private Dictionary<string, QuestInfo> questsMap = new Dictionary<string, QuestInfo>();

        private static void BuildQuestsMap() {
            instance.questsMap = new();
            foreach (var quest in instance.quests) {
                instance.questsMap[quest.info.QuestID] = quest.info;
            }
        }

        public static Quest GetQuest(string id) {
            if (instance.questsMap.TryGetValue(id, out var questInfo)) {
                return new Quest(questInfo.Clone());
            }
            return null;
        }
    }
}
