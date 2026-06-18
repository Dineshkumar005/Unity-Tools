using UnityEngine;
using Dk_Utils.Events;
using System.Collections.Generic;
using UnityEngine.Events;
using System;
using Dk_Utils.Attributes;
using Unity.Properties;

namespace Dk_Utils.Quests
{
    [CreateAssetMenu(fileName = "NewQuestSO", menuName = "Quests/Quest SO", order = 1)]
    [Serializable]
    public class QuestSO : ScriptableObject 
    {
        [SerializeField]
        public QuestInfo info = new();


        private void OnEnable() {
            info.QuestName = name;
        }

        private void OnValidate() {
            info.QuestName = name;
        }
    }
}