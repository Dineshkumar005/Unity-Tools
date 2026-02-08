using UnityEngine;

namespace Dk_Utils.UnityTools
{
    public interface ITriggerFilter
    {
        bool IsValid(GameObject gameObject, Collider other);
    }
}