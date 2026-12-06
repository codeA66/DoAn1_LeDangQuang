using UnityEngine;

namespace LuHanh.Combat
{
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public sealed class CrystalLaser : MonoBehaviour
    {
        [SerializeField] SpriteRenderer emitter;
        [SerializeField] Sprite idle;
        [SerializeField] Sprite charge;
        [SerializeField] Sprite fire;
        [SerializeField] Sprite warningBeam;
        [SerializeField] Sprite activeBeam;
        [SerializeField, Min(0.01f)] float warningTime = 0.55f;
        [SerializeField, Min(0.01f)] float activeTime = 0.45f;
        [SerializeField, Min(0.01f)] float restTime = 1.2f;
        [SerializeField, Min(0f)] float phaseDelay;
        [SerializeField, Min(0)] int damage = 1;

        BoxCollider2D hitbox;
        SpriteRenderer beam;
        double startTime;

        void OnEnable()
        {
            hitbox = GetComponent<BoxCollider2D>();
            beam = GetComponent<SpriteRenderer>();
            startTime = Time.fixedTimeAsDouble;
            RenderPhase(0f);
        }

        void FixedUpdate()
        {
            double elapsed = Time.fixedTimeAsDouble - startTime - phaseDelay;
            float cycle = restTime + warningTime + activeTime;
            RenderPhase(elapsed > 0d ? (float)(elapsed % cycle) : 0f);
        }

        void RenderPhase(float time)
        {
            bool warning = time >= restTime && time < restTime + warningTime;
            bool active = time >= restTime + warningTime;
            emitter.sprite = active ? fire : warning ? charge : idle;
            beam.enabled = warning || active;
            if (beam.enabled) beam.sprite = active ? activeBeam : warningBeam;
            hitbox.enabled = active;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!hitbox.enabled || other.isTrigger) return;
            other.GetComponentInParent<IHazardReceiver>()?.TakeHazardHit(damage);
        }
    }
}
