using System.Collections.Generic;
using UnityEngine;

namespace LuHanh.Combat
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CrystalCrusher : MonoBehaviour
    {
        static readonly List<CrystalCrusher> activeCrushers = new();

        [SerializeField] Transform head;
        [SerializeField] SpriteRenderer face;
        [SerializeField] BoxCollider2D hitbox;
        [SerializeField] Color warningColor = new Color(.92f, .4f, .28f);
        [SerializeField, Min(.1f)] float travel = 6f;
        [SerializeField, Min(.05f)] float restTime = 1.1f;
        [SerializeField, Min(.05f)] float warningTime = .42f;
        [SerializeField, Min(.05f)] float strikeTime = .24f;
        [SerializeField, Min(.05f)] float holdTime = .25f;
        [SerializeField, Min(.05f)] float retractTime = .36f;
        [SerializeField, Min(0f)] float phaseDelay;
        [SerializeField, Min(0)] int damage = 1;

        Vector3 raisedPosition;
        Color idleColor;
        double startedAt;

        void Awake()
        {
            raisedPosition = head.localPosition;
            idleColor = face.color;
        }

        void OnEnable()
        {
            activeCrushers.Add(this);
            startedAt = Time.fixedTimeAsDouble + phaseDelay;
            UpdateHead(0f, 0f, false);
        }

        void OnDisable()
        {
            activeCrushers.Remove(this);
            UpdateHead(0f, 0f, false);
        }

        internal static bool CoversLanding(Vector2 feet)
        {
            foreach (var crusher in activeCrushers)
            {
                var box = crusher.hitbox;
                var scale = crusher.transform.lossyScale;
                Vector3 center = crusher.transform.TransformPoint(crusher.raisedPosition
                    + (Vector3)box.offset + Vector3.down * crusher.travel);
                float bottom = center.y - box.size.y * Mathf.Abs(scale.y) * .5f;
                float reach = box.size.x * Mathf.Abs(scale.x) * .5f + .35f;
                if (Mathf.Abs(feet.y - bottom) < .45f && Mathf.Abs(feet.x - center.x) <= reach)
                    return true;
            }

            return false;
        }

        void FixedUpdate()
        {
            float cycle = restTime + warningTime + strikeTime + holdTime + retractTime;
            double elapsed = Time.fixedTimeAsDouble - startedAt;
            float time = elapsed > 0d ? (float)(elapsed % cycle) : 0f;
            if (time < restTime)
            {
                UpdateHead(0f, 0f, false);
                return;
            }

            time -= restTime;
            if (time < warningTime)
            {
                UpdateHead(0f, Mathf.Lerp(.32f, 1f, time / warningTime), false);
                return;
            }

            time -= warningTime;
            if (time < strikeTime)
            {
                float progress = time / strikeTime;
                UpdateHead(progress * progress, 1f, true);
                return;
            }

            time -= strikeTime;
            if (time < holdTime)
            {
                UpdateHead(1f, 1f, true);
                return;
            }

            float retract = Mathf.Clamp01((time - holdTime) / retractTime);
            UpdateHead(1f - retract, 1f - retract, false);
        }

        void UpdateHead(float stroke, float warning, bool strikes)
        {
            head.localPosition = raisedPosition + Vector3.down * (travel * stroke);
            face.color = Color.Lerp(idleColor, warningColor, warning);
            if (hitbox.enabled != strikes) hitbox.enabled = strikes;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (hitbox.enabled && !other.isTrigger)
                other.GetComponentInParent<IHazardReceiver>()?.TakeHazardHit(damage);
        }
    }
}
