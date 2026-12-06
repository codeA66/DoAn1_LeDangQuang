using LuHanh.Combat;
using LuHanh.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LuHanh.Level
{
    /// <summary>
    /// Can gat duong tat kieu Hollow Knight: chem (J) vao thi bat sang, mo cac Gate duoc gan.
    /// Dat o phia ben kia duong tat nen chi mo duoc tu mot phia.
    /// Neu gan <see cref="requiredEncounter"/> thi phai don xong phong do moi chem duoc (can tat den, chem khong an).
    /// Da mo thi giu mo khi nguoi choi chet. Gan saveId de giu trang thai sau khi tai lai man.
    /// Collider trigger o layer bi chem (Enemy) de PlayerAttack tim thay qua IDamageable.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ShortcutLever : MonoBehaviour, IDamageable
    {
        [SerializeField] Gate[] gates;
        [Tooltip("ID duy nhat de luu duong tat. De trong neu tai lai man thi dong cua.")]
        [SerializeField] string saveId;
        [Tooltip("Chan don chem xuyen qua dia hinh va cua dang dong.")]
        [SerializeField] bool requireClearStrikePath;
        [Tooltip("Phong khoa phai don xong moi chem duoc can. De trong = luc nao cung chem duoc.")]
        [SerializeField] RoomEncounter requiredEncounter;
        [Tooltip("Tay gat (con), xoay tu goc nay sang goc kia khi bat.")]
        [SerializeField] Transform handle;
        [SerializeField] float offAngle = 35f;
        [SerializeField] float onAngle = -35f;
        [SerializeField] float flipTime = 0.12f;
        [Tooltip("Den bao: xanh ngoc khi chem duoc, tat khi chua duoc / da dung.")]
        [SerializeField] Light2D readyLight;
        [SerializeField] float hitStop = 0.08f;
        [SerializeField] float shake = 0.25f;

        bool used;
        float flipTimer = -1f;
        Collider2D strikeTarget;

        bool Ready => !used && (!requiredEncounter || requiredEncounter.IsCleared);

        void Awake()
        {
            strikeTarget = GetComponent<Collider2D>();
            strikeTarget.isTrigger = true;
            if (handle) handle.localRotation = Quaternion.Euler(0f, 0f, offAngle);
        }

        void Start()
        {
            if (string.IsNullOrEmpty(saveId) || SaveGame.Data.openedShortcuts?.Contains(saveId) != true) return;

            used = true;
            if (handle) handle.localRotation = Quaternion.Euler(0f, 0f, onAngle);
            foreach (var gate in gates) if (gate) gate.OpenInstant();
        }

        public void TakeHit(HitInfo hit)
        {
            if (!Ready) return;
            if (requireClearStrikePath && hit.source)
            {
                var from = (Vector2)hit.source.transform.position + Vector2.up * .9f;
                if (Physics2D.Linecast(from, strikeTarget.bounds.center, LayerMask.GetMask("Ground")).collider) return;
            }

            used = true;
            flipTimer = 0f;
            Sfx.Play(SfxId.Lever);
            if (hitStop > 0f) HitStop.Request(hitStop);
            CameraShake.Kick(shake, 0.3f);
            foreach (var g in gates) if (g) g.Open();
            if (!string.IsNullOrEmpty(saveId))
            {
                (SaveGame.Data.openedShortcuts ??= new()).Add(saveId);
                SaveGame.Save();
            }
        }

        void Update()
        {
            if (readyLight) readyLight.enabled = Ready;
            if (flipTimer < 0f || !handle) return;
            flipTimer += Time.deltaTime;
            float k = Mathf.Clamp01(flipTimer / flipTime);
            handle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(offAngle, onAngle, 1f - (1f - k) * (1f - k)));
            if (k >= 1f) flipTimer = -1f;
        }
    }
}
