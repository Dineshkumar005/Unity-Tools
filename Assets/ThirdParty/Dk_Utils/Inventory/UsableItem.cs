using UnityEngine;
using System.Collections.Generic;
using Dk_Utils.UnityTools;


namespace Dk_Utils.Inventory
{
    public class UsableItem : Item
    {
        public bool inUse = false;
        public bool singleUse = false;
        public List<ComponentAction> useActions = new List<ComponentAction>();

        public virtual bool CanUse(GameObject user)
        {
            return !inUse;
        }

        public virtual void Use(GameObject user)
        {
            inUse = true;

            if (user != null && useActions.Count > 0) {
                foreach (var action in useActions) {
                    action.Execute(user);
                }
            }
        }
    }
}