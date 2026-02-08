using System;
using UnityEngine;

namespace Dk_Utils.SaveSystem {
    public class ObjectID : MonoBehaviour {
        [SerializeField] private string uniqueID;
        public string UniqueID => uniqueID;
    }
}