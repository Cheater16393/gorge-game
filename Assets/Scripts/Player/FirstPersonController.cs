using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;
using Gorge.Core;

namespace Gorge.Player
{
    // Minimal FPS controller on the Input System (no .inputactions —
    // Claude may replace device polling with his own asset if he wants).
    // Net: input only on the rig owner (IsOwner); without a NetworkObject
    // works as before (solo/offline).
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 5f;
        [SerializeField] float lookSensitivity = 0.1f;
        [SerializeField] Transform camHolder = null;

        [Header("Creature hit: camera (pitch and shift return on their own)")]
        [SerializeField] float hitPunchPitch = 7f;   // degrees up
        [SerializeField] float hitPunchRoll = 6f;    // degrees sideways
        [SerializeField] float hitShift = 0.14f;     // metres of shake
        [SerializeField] float hitTime = 0.4f;       // seconds

        CharacterController _cc = null;
        NetworkObject _netObj = null;
        float _pitch;
        bool _locked;
        // Knockback on creature hit: view punch + a short camera shake.
        // Control is not taken away — only the feeling of being slammed.
        float _shakeT;
        float _rollSide;
        bool _shaking;
        Vector3 _shakeOffset;
        Vector3 _camBase;

        bool InputAllowed => _netObj == null || !_netObj.IsSpawned || _netObj.IsOwner;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _netObj = GetComponentInParent<NetworkObject>();
            if (camHolder != null) _camBase = camHolder.localPosition;
            // Self-hooking to health — no need to touch the prefab.
            var hb = GetComponentInParent<Gorge.Combat.HealthBehaviour>();
            if (hb != null) hb.Damaged += OnDamaged;
        }

        void OnDamaged(float amount)
        {
            if (!InputAllowed) return;
            // The knocked view (down and sideways) stays — the player corrects it.
            // The strong tilt and shake below are temporary: the aim does not drift,
            // even when hit by a crowd.
            _pitch = Mathf.Clamp(_pitch + Random.Range(2f, 4.5f), -80f, 80f);
            transform.Rotate(0f, Random.Range(-3.5f, 3.5f), 0f);
            _rollSide = Random.value < 0.5f ? -1f : 1f;
            _shakeT = hitTime;
            _shaking = true;
        }

        void Update()
        {
            if (!InputAllowed) return;
            // Overlay open: no turning or walking, but gravity still applies —
            // the world does not freeze.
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

            // Before the keyboard check: a hit shakes the camera even without one.
            ApplyHitShake();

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

        // The hit decays linearly, the camera returns to base. While time
        // stands still (pause, death screen), the hit frame freezes instead of jittering.
        void ApplyHitShake()
        {
            if (camHolder == null || !_shaking) return;
            float dt = Time.deltaTime;
            _shakeT = Mathf.Max(_shakeT - dt, 0f);
            float k = hitTime > 0f ? _shakeT / hitTime : 0f;
            if (dt > 0f) _shakeOffset = Random.insideUnitSphere * (hitShift * k);
            camHolder.localPosition = _camBase + _shakeOffset;
            camHolder.localRotation = Quaternion.Euler(
                _pitch - hitPunchPitch * k, 0f, _rollSide * hitPunchRoll * k);
            if (_shakeT > 0f) return;
            camHolder.localPosition = _camBase;
            _shaking = false;
        }
    }
}
