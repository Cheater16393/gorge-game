using Unity.Netcode.Components;

namespace Gorge.Net
{
    // Transform with owner write authority: the rig position is written
    // by the owning client and replicated to host and other clients.
    // For creatures use the plain NetworkTransform (host authority).
    public class ClientNetworkTransform : NetworkTransform
    {
        protected override bool OnIsServerAuthoritative() => false;
    }
}
