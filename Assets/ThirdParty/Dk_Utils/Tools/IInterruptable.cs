using UnityEngine;

namespace Dk_Utils.Tools
{
    public interface IInterruptable
    {
        void Interrupt();
        void Interrupt(int priority);
        void Interrupt(GameObject gameObject);
    }
}