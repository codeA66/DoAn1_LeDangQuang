using LuHanh.Core.FSM;
using UnityEngine;

namespace LuHanh.Enemies
{
    public sealed class ShardwingController : BuriedEnemyBase
    {
        public const float StrikeStart = 0.490f;
        public const float StrikeEnd = 0.605f;
        public const float BrakeEnd = 0.775f;
        public const float DiveDuration = 1.035f;

        [SerializeField, Min(0.1f)] float hoverRadius = 1.25f;
        [SerializeField, Min(0.1f)] float diveRange = 4.25f;
        [SerializeField, Min(0.1f)] float diveSpeed = 26f;
        [SerializeField, Min(0f)] float diveCooldown = 1.2f;

        readonly RaycastHit2D[] groundHits = new RaycastHit2D[1];
        ActionState hover, dive;
        ContactFilter2D groundFilter;
        Collider2D strikeCollider;
        Vector2 diveDirection;
        float hoverTime, diveTime, cooldown;
        int diveAnimation;
        bool strikeOpened, diveStopped;

        protected override IState InitialState => hover;

        protected override void Awake()
        {
            base.Awake();
            body.gravityScale = 0f;
            groundFilter = new ContactFilter2D { useTriggers = false };
            groundFilter.SetLayerMask(config.groundLayers);
            strikeCollider = attackHitbox ? attackHitbox.GetComponent<Collider2D>() : bodyCollider;
            diveAnimation = Animator.StringToHash(config.attackState);
        }

        protected override void BuildStates(StateMachine machine)
        {
            hover = new ActionState(enter: PlayWalk, fixedTick: Hover);
            dive = new ActionState(enter: StartDive, fixedTick: AdvanceDive, exit: StopDive);
            machine.AddAnyTransition(hurt, () => ShouldStagger);
            machine.AddTransition(hurt, hover, () => HurtFinished);
            machine.AddTransition(hover, dive, CanDive);
            machine.AddTransition(dive, hover, () => diveTime >= DiveDuration);
        }

        void Hover(float deltaTime)
        {
            hoverTime += deltaTime;
            cooldown -= deltaTime;
            float wave = hoverTime * Mathf.PI * 0.5f;
            var target = (Vector2)StartPosition + new Vector2(-Mathf.Sin(wave) * hoverRadius, Mathf.Sin(wave * 2f) * 0.12f);
            var velocity = Vector2.ClampMagnitude((target - body.position) * 2f, config.moveSpeed * SpeedScale);
            SetVelocity(SafeVelocity(velocity, bodyCollider));
            if (Mathf.Abs(velocity.x) > 0.2f) Face(velocity.x);
        }

        Vector2 AimOffset => ((Vector2)Player.position + Vector2.up * 0.85f) - body.position;

        bool CanDive()
        {
            if (cooldown > 0f || !Player || !Player.gameObject.activeInHierarchy) return false;

            // Sau cú bổ, bay trở lại cao độ tuần tra trước khi có thể bổ lần nữa.
            var offset = AimOffset;
            return body.position.y >= StartPosition.y - 0.5f
                && offset.y <= -0.45f && Mathf.Abs(offset.x) >= 0.55f
                && offset.sqrMagnitude <= diveRange * diveRange
                && !Physics2D.Linecast(body.position, body.position + offset, config.groundLayers);
        }

        void StartDive()
        {
            diveDirection = AimOffset.normalized;
            Face(diveDirection.x);
            SetVelocity(Vector2.zero);
            diveTime = 0f;
            strikeOpened = false;
            diveStopped = false;
            PlayAttack();
        }

        void AdvanceDive(float deltaTime)
        {
            // Clip ở tốc độ 0 để pose báo đòn và hitbox cùng dùng mốc thời gian vật lý.
            if (animator) animator.Play(diveAnimation, 0, diveTime / DiveDuration);

            if (diveTime >= StrikeStart && diveTime < StrikeEnd && !diveStopped)
            {
                float duration = Mathf.Min(deltaTime, StrikeEnd - diveTime);
                var velocity = diveDirection * (diveSpeed * duration / Time.fixedDeltaTime);
                var safe = SafeVelocity(velocity, strikeCollider);
                diveStopped = safe != velocity;
                SetVelocity(safe);
                if (diveStopped) SetAttackHitbox(false);
                else if (!strikeOpened)
                {
                    strikeOpened = true;
                    SetAttackHitbox(true);
                }
            }
            else
            {
                SetAttackHitbox(false);
                var recovery = Vector2.zero;
                if (diveTime >= BrakeEnd) recovery = Vector2.up * (config.moveSpeed * SpeedScale * 0.7f);
                else if (diveTime >= StrikeEnd && !diveStopped)
                {
                    float remaining = 1f - Mathf.InverseLerp(StrikeEnd, BrakeEnd, diveTime);
                    recovery = new Vector2(diveDirection.x, diveDirection.y * 0.4f)
                        * (0.23f * diveSpeed * remaining * SpeedScale);
                }
                SetVelocity(SafeVelocity(recovery, bodyCollider));
            }

            diveTime += deltaTime;
        }

        Vector2 SafeVelocity(Vector2 velocity, Collider2D shape)
        {
            float speed = velocity.magnitude;
            if (speed < 0.001f) return Vector2.zero;

            float step = speed * Time.fixedDeltaTime;
            if (shape.Cast(velocity / speed, groundFilter, groundHits, step + 0.05f) == 0) return velocity;

            float safeStep = Mathf.Clamp(groundHits[0].distance - 0.05f, 0f, step);
            return velocity * (safeStep / step);
        }

        void StopDive()
        {
            SetAttackHitbox(false);
            SetVelocity(Vector2.zero);
            cooldown = diveCooldown;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Machine?.SetState(hover);
        }

        void OnDisable()
        {
            SetAttackHitbox(false);
            if (body) SetVelocity(Vector2.zero);
        }

        protected override void OnResetState()
        {
            base.OnResetState();
            hoverTime = 0f;
            cooldown = 0f;
        }
    }
}
