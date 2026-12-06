using UnityEngine;

namespace LuHanh.Combat
{
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public sealed class CrystalFlipPlatform : MonoBehaviour
    {
        [SerializeField] Sprite[] frames;
        [SerializeField] Collider2D spikes;
        [SerializeField, Min(0f)] float safeTime = 0.6f;
        [SerializeField, Min(0.01f)] float turnTime = 0.2f;
        [SerializeField, Min(0f)] float spikeTime = 1.5f;

        BoxCollider2D platform;
        SpriteRenderer visual;
        Color restingColor;
        float elapsed;
        bool turning;

        void Awake()
        {
            platform = GetComponent<BoxCollider2D>();
            visual = GetComponent<SpriteRenderer>();
            restingColor = visual.color;
            spikes.enabled = false;
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            if (turning || !collision.collider.CompareTag("Player")) return;

            float surface = platform.bounds.max.y;
            if (collision.collider.bounds.center.y <= surface) return;
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).point.y < surface - 0.08f) continue;
                elapsed = 0f;
                turning = true;
                break;
            }
        }

        void FixedUpdate()
        {
            if (!turning) return;
            elapsed += Time.fixedDeltaTime;
            if (elapsed < safeTime)
            {
                float warning = Mathf.InverseLerp(safeTime * 0.45f, safeTime, elapsed);
                visual.color = Color.Lerp(restingColor, new Color(1f, 0.46f, 0.40f), warning);
                return;
            }

            visual.color = restingColor;
            float time = elapsed - safeTime;
            int last = frames.Length - 1;
            if (time < turnTime)
            {
                float progress = time / turnTime;
                platform.enabled = progress < 0.5f;
                visual.sprite = frames[Mathf.Clamp(Mathf.CeilToInt(progress * last), 1, last - 1)];
            }
            else if (time < turnTime + spikeTime)
            {
                platform.enabled = false;
                spikes.enabled = true;
                visual.sprite = frames[last];
            }
            else
            {
                spikes.enabled = false;
                float progress = (time - turnTime - spikeTime) / turnTime;
                if (progress < 1f)
                {
                    visual.sprite = frames[Mathf.Clamp(Mathf.CeilToInt((1f - progress) * last), 1, last - 1)];
                    return;
                }

                visual.sprite = frames[0];
                platform.enabled = true;
                turning = false;
            }
        }
    }
}
