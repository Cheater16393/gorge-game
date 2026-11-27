using UnityEngine;
using UnityEngine.InputSystem;
using Gorge.Combat;
using Gorge.Core;
using Gorge.Traps;

namespace Gorge.Player
{
    // E — подобрать припасы; Q — поставить мину.
    // Правила установки — чистый TrapPlacer (тесты покрывают);
    // здесь только raycast земли и расстояние до поста.
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] Camera cam = null;
        [SerializeField] WeaponShooter weapon = null;
        [SerializeField] Trap trapPrefab = null;
        [SerializeField] Transform post = null;
        [SerializeField] float interactRange = 3f;
        [SerializeField] float placeRange = 5f;
        [SerializeField] float minPostDist = 5f;
        [SerializeField] LayerMask groundMask = ~0;
        [SerializeField] int minesPerDay = 2;
        [SerializeField] GameLoopRunner runner = null;

        int _mines;

        void Awake()
        {
            if (cam == null) cam = Camera.main;
            if (runner == null) runner = FindAnyObjectByType<GameLoopRunner>();
            _mines = minesPerDay;
        }

        void Start()
        {
            runner.Events.PhaseChanged += p =>
            {
                if (p == GamePhase.Prep) _mines = minesPerDay;
            };
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.eKey.wasPressedThisFrame) TryPickup();
            if (kb.qKey.wasPressedThisFrame) TryPlaceTrap();
        }

        public int MinesLeft => _mines;

        void TryPickup()
        {
            if (cam == null) return;
            int want = weapon.Weapon.FreeSpace;
            if (want <= 0) return; // магазин полон — ящик не трогаем
            if (Physics.Raycast(cam.transform.position, cam.transform.forward,
                    out RaycastHit hit, interactRange) &&
                hit.collider.TryGetComponent<SupplyPickup>(out var supply))
            {
                weapon.Weapon.Reload(supply.TakeAmmo(want));
                if (supply.AmmoLeft == 0) Destroy(supply.gameObject);
            }
        }

        void TryPlaceTrap()
        {
            if (cam == null || trapPrefab == null || post == null || _mines <= 0) return;
            if (!Physics.Raycast(cam.transform.position, cam.transform.forward,
                    out RaycastHit hit, placeRange)) return;

            bool hasGround = Physics.Raycast(hit.point + Vector3.up, Vector3.down,
                3f, groundMask);
            float distToPost = Vector3.Distance(hit.point, post.position);

            if (TrapPlacer.TryPlace(distToPost, hasGround, minPostDist))
            {
                Instantiate(trapPrefab, hit.point, Quaternion.identity);
                _mines--;
            }
        }
    }
}
