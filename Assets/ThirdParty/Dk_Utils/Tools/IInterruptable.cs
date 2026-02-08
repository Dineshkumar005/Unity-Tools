using UnityEngine;

namespace Dk_Utils.UnityTools
{
    public interface IInterruptable
    {
        void Interrupt();
        void Interrupt(int priority);
        void Interrupt(GameObject gameObject);
    }
}