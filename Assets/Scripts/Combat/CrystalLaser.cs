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
        enum Phase { Unset, Rest, Warning, Active }
        Phase currentPhase;

        void OnEnable()
        {
            hitbox = GetComponent<BoxCollider2D>();
            beam = GetComponent<SpriteRenderer>();
            startTime = Time.fixedTimeAsDouble;
            currentPhase = Phase.Unset;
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
            Phase next = time < restTime ? Phase.Rest :
                time < restTime + warningTime ? Phase.Warning : Phase.Active;
            if (next == currentPhase) return;
            currentPhase = next;
            bool active = next == Phase.Active;
            emitter.sprite = active ? fire : next == Phase.Warning ? charge : idle;
            beam.enabled = next != Phase.Rest;
            if (next != Phase.Rest) beam.sprite = active ? activeBeam : warningBeam;
            hitbox.enabled = active;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!hitbox.enabled || other.isTrigger) return;
            other.GetComponentInParent<IHazardReceiver>()?.TakeHazardHit(damage);
        }
    }
}
