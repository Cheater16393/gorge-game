using UnityEngine;
using UnityEngine.InputSystem;

namespace Gorge.Player
{
    // Минимальный FPS-контроллер на Input System (без .inputactions —
    // Claude заменит опрос устройств на свой ассет при желании).
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 5f;
        [SerializeField] float lookSensitivity = 0.1f;
        [SerializeField] Transform camHolder = null!;

        CharacterController _cc = null!;
        float _pitch;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            Cursor.lockState = CursorLockMode.Locked;
        }

        void Update()
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 d = mouse.delta.ReadValue() * lookSensitivity;
                transform.Rotate(0f, d.x, 0f);
                _pitch = Mathf.Clamp(_pitch - d.y, -80f, 80f);
                if (camHolder != null)
                    camHolder.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            var kb = Keyboard.current;
            if (kb == null) return;
            Vector2 move = Vector2.zero;
            if (kb.wKey.isPressed) move.y += 1;
            if (kb.sKey.isPressed) move.y -= 1;
            if (kb.dKey.isPressed) move.x += 1;
            if (kb.aKey.isPressed) move.x -= 1;

            Vector3 dir = transform.right * move.x + transform.forward * move.y;
            dir = Vector3.ClampMagnitude(dir, 1f) * moveSpeed;
            dir.y = -9.81f;
            _cc.Move(dir * Time.deltaTime);
        }
    }
}
