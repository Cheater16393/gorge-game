using Unity.Netcode.Components;

namespace Gorge.Net
{
    // Transform с правом записи у владельца: позиция рига пишется
    // клиентом-владельцем и реплицируется на хост и других клиентов.
    // Для тварей используй обычный NetworkTransform (авторитет у хоста).
    public class ClientNetworkTransform : NetworkTransform
    {
        protected override bool OnIsServerAuthoritative() => false;
    }
}
