using Newtonsoft.Json;
using System.Collections.Generic;
using UnityEngine;

namespace Dk_Utils.SaveSystem {

    [System.Serializable]
    public class GameObjectData {

        public string ObjectId;

        [JsonProperty]
        private Dictionary<int, DataContainer.BaseData> componentData = new();
        private Dictionary<string, GameObjectData> childrenData = new();

        public void Save(ObjectID objectID, bool includeChildren = true) {
            componentData.Clear();
            childrenData.Clear();
       
            this.ObjectId = objectID.UniqueID;
            var gameObject = objectID.gameObject;

            foreach(var comp in gameObject.GetComponents<ISaveable>()) {

                int index = gameObject.GetComponentIndex(comp as Component);
                var data = comp.CaptureState();
                var info = DataContainer.CreateInfo(data.GetType());
                info.SetValue(ObjectId, data);

                componentData[index] = info;
            }

            if (includeChildren) {
                foreach (Transform child in gameObject.transform) {
                    if (!child.TryGetComponent(out ObjectID childID))
                        continue;

                    var childData = new GameObjectData();
                    childData.Save(childID, true);

                    childrenData[childID.UniqueID] = childData;
                }
            }
        }

        public void Load(ObjectID objectID, bool includeChildren = true) {
            var gameObject = objectID.gameObject;

            foreach(var dataKV in componentData) {
                if (gameObject.GetComponentAtIndex(dataKV.Key) is not ISaveable comp) {
                    continue;
                }

                comp.RestoreState(dataKV.Value.GetRawValue());
            }

            if (includeChildren) {
                foreach (Transform child in gameObject.transform) {
                    if (!child.TryGetComponent(out ObjectID childID))
                        continue;

                    if (childrenData.TryGetValue(childID.UniqueID, out var childData)) {
                        childData.Load(childID, true);
                    }
                }
            }
        }


        public static GameObjectData Save(ObjectID objectID) {
            var data = new GameObjectData();
            data.Save(objectID);
            return data;
        }
    }
}
