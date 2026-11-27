using UnityEngine;
using Unity.Netcode;
using Gorge.Core;
using Gorge.Combat;
using Gorge.Player;

namespace Gorge.Net
{
    // Вешается на корень player-префаба. При спавне:
    // - не-владельцу глушит камеру/звук/ввод (его риг — чужая марионетка);
    // - на хосте ставит риг на SideMarker своей стороны
    //   (clientId хоста = 0 → сторона A, клиента = 1 → сторона B).
    public class RigOwnership : NetworkBehaviour
    {
        [SerializeField] GameObject cameraObject = null;
        [SerializeField] AudioListener audioListener = null;

        public int Side => (int)OwnerClientId;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                foreach (var sp in FindObjectsByType<SideMarker>(FindObjectsSortMode.None))
                    if (sp.Side == Side && sp.Role == SideRole.Spawn)
                    {
                        transform.SetPositionAndRotation(sp.transform.position, sp.transform.rotation);
                        break;
                    }
            }

            if (IsOwner) return;
            if (cameraObject != null) cameraObject.SetActive(false);
            if (audioListener != null) audioListener.enabled = false;
            var fpc = GetComponent<FirstPersonController>();
            if (fpc != null) fpc.enabled = false;
            var shooter = GetComponentInChildren<WeaponShooter>();
            if (shooter != null) shooter.enabled = false;
            var interactor = GetComponentInChildren<PlayerInteractor>();
            if (interactor != null) interactor.enabled = false;
        }
    }
}
