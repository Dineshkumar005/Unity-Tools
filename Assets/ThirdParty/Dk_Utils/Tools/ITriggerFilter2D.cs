using UnityEngine;

namespace Dk_Utils.UnityTools
{
    public interface ITriggerFilter2D
    {
        bool IsValid(GameObject gameObject, Collider2D other);
    }
}