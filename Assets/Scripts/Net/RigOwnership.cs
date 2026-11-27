using UnityEngine;
using Unity.Netcode;
using Gorge.Combat;
using Gorge.Core;
using Gorge.Player;

namespace Gorge.Net
{
    // Вешается на корень player-префаба. При спавне:
    // - владелец телепортирует себя на SideMarker своей стороны
    //   (transform owner-authoritative — сервер ставить не может;
    //   CharacterController на телепорт глушим, иначе отменит);
    // - не-владельцу глушит камеру/звук/ввод (его риг — чужая марионетка).
    // Стороны: clientId хоста = 0 → сторона A, клиента = 1 → сторона B.
    public class RigOwnership : NetworkBehaviour
    {
        [SerializeField] GameObject cameraObject = null;
        [SerializeField] AudioListener audioListener = null;

        public int Side => (int)OwnerClientId;

        public override void OnNetworkSpawn()
        {
            if (IsOwner) TeleportToSide();
            else DisableForReplica();
        }

        void TeleportToSide()
        {
            foreach (var sp in FindObjectsByType<SideMarker>(FindObjectsSortMode.None))
                if (sp.Side == Side && sp.Role == SideRole.Spawn)
                {
                    var cc = GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = false;
                    transform.SetPositionAndRotation(sp.transform.position, sp.transform.rotation);
                    if (cc != null) cc.enabled = true;
                    return;
                }
        }

        void DisableForReplica()
        {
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
