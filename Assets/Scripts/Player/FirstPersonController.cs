using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;
using Gorge.Core;

namespace Gorge.Player
{
    // Минимальный FPS-контроллер на Input System (без .inputactions —
    // Claude заменит опрос устройств на свой ассет при желании).
    // Сеть: ввод только у владельца рига (IsOwner); без NetworkObject
    // работает как раньше (соло/оффлайн).
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 5f;
        [SerializeField] float lookSensitivity = 0.1f;
        [SerializeField] Transform camHolder = null;

        CharacterController _cc = null;
        NetworkObject _netObj = null;
        float _pitch;
        bool _locked;

        bool InputAllowed => _netObj == null || !_netObj.IsSpawned || _netObj.IsOwner;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _netObj = GetComponentInParent<NetworkObject>();
        }

        void Update()
        {
            if (!InputAllowed) return;
            // Открыт оверлей: не крутимся и не идём, но тяжесть действует —
            // мир не стоит.
            bool blocked = UiGate.InputBlocked;
            if (!_locked && !blocked) { Cursor.lockState = CursorLockMode.Locked; _locked = true; }
            var mouse = Mouse.current;
            if (mouse != null && !blocked)
            {
                Vector2 d = mouse.delta.ReadValue() * (lookSensitivity * LookTuning.Sensitivity);
                transform.Rotate(0f, d.x, 0f);
                _pitch = Mathf.Clamp(_pitch - d.y, -80f, 80f);
                if (camHolder != null)
                    camHolder.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            var kb = Keyboard.current;
            if (kb == null) return;
            Vector2 move = Vector2.zero;
            if (!blocked)
            {
                if (kb.wKey.isPressed) move.y += 1;
                if (kb.sKey.isPressed) move.y -= 1;
                if (kb.dKey.isPressed) move.x += 1;
                if (kb.aKey.isPressed) move.x -= 1;
            }

            Vector3 dir = transform.right * move.x + transform.forward * move.y;
            dir = Vector3.ClampMagnitude(dir, 1f) * moveSpeed;
            dir.y = -9.81f;
            _cc.Move(dir * Time.deltaTime);
        }
    }
}
