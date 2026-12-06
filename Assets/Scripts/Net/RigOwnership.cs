using UnityEngine;
using Unity.Netcode;
using Gorge.Combat;
using Gorge.Core;
using Gorge.Player;

namespace Gorge.Net
{
    // Attached to the player prefab root. On spawn:
    // - the owner teleports himself to his side's SideMarker
    //   (transform is owner-authoritative — the server cannot place him;
    //   CharacterController is suppressed for the teleport, else it undoes it);
    // - non-owner has camera/audio/input muted (his rig is someone else's puppet).
    // Sides: host clientId = 0 -> side A, client = 1 -> side B.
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
