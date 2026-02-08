using Unity.Behavior;

namespace Dk_Utils.AI {

    [BlackboardEnum]
    public enum AgentNavigationState {
        NavMesh,
        NavLink,
        OffNavMesh,
        Disabled // if physically simulated
    }
}