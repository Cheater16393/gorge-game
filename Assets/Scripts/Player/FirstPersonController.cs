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

        [Header("Удар твари: камера (наклон и сдвиг сами возвращаются)")]
        [SerializeField] float hitPunchPitch = 7f;   // градусы вверх
        [SerializeField] float hitPunchRoll = 6f;    // градусы набок
        [SerializeField] float hitShift = 0.14f;     // метры тряски
        [SerializeField] float hitTime = 0.4f;       // секунды

        CharacterController _cc = null;
        NetworkObject _netObj = null;
        float _pitch;
        bool _locked;
        // Отброс при ударе твари: рывок взгляда + короткая тряска камеры.
        // Контроль не отнимается — только ощущение навала.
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
            // Самоподключение к здоровью — префаб трогать не нужно.
            var hb = GetComponentInParent<Gorge.Combat.HealthBehaviour>();
            if (hb != null) hb.Damaged += OnDamaged;
        }

        void OnDamaged(float amount)
        {
            if (!InputAllowed) return;
            // Сбитый взгляд (вниз и вбок) остаётся — его поправляет игрок.
            // Сильный наклон и тряска ниже временные: прицел не уплывает,
            // даже когда бьют толпой.
            _pitch = Mathf.Clamp(_pitch + Random.Range(2f, 4.5f), -80f, 80f);
            transform.Rotate(0f, Random.Range(-3.5f, 3.5f), 0f);
            _rollSide = Random.value < 0.5f ? -1f : 1f;
            _shakeT = hitTime;
            _shaking = true;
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

            // До проверки клавиатуры: удар трясёт камеру, даже если её нет.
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

        // Удар затухает линейно, камера возвращается на базу. Пока время
        // стоит (пауза, экран гибели), кадр удара замирает, а не дрожит.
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
