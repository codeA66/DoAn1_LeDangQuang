using LuHanh.Combat;
using LuHanh.Core.FSM;
using UnityEngine;

namespace LuHanh.Enemies
{
    public sealed class RailCrawlerController : BuriedEnemyBase
    {
        public const float RamStrikeStart = 0.490f;
        public const float RamStrikeEnd = 0.595f;
        public const float RamDuration = 1.035f;

        [SerializeField] ContactDamage touchHitbox;
        [SerializeField, Min(0.1f)] float patrolRadius = 1.75f;
        [SerializeField, Min(0.1f)] float ramRange = 2.65f;
        [SerializeField, Min(0.1f)] float ramSpeed = 14f;
        [SerializeField, Min(0f)] float contactCooldown = 1f;

        ActionState patrol, ram;
        int ramAnimation;
        float ramTime;
        float rearmTime;
        bool ramHitboxOpened;
        bool ramBlocked;

        protected override IState InitialState => patrol;

        protected override void Awake()
        {
            base.Awake();
            ramAnimation = Animator.StringToHash(config.attackState);
            if (touchHitbox) touchHitbox.reaction = config.hitReaction;
        }

        protected override void BuildStates(StateMachine machine)
        {
            patrol = new ActionState(enter: BeginPatrol, tick: RearmTouch, fixedTick: Patrol);
            ram = new ActionState(enter: BeginRam, fixedTick: AdvanceRam, exit: EndRam);
            machine.AddAnyTransition(hurt, () => ShouldStagger);
            machine.AddTransition(hurt, patrol, () => HurtFinished);
            machine.AddTransition(patrol, ram, CanRam);
            machine.AddTransition(ram, patrol, () => ramTime >= RamDuration);
        }

        void BeginPatrol()
        {
            PlayWalk();
            RearmTouch(0f);
        }

        void RearmTouch(float deltaTime)
        {
            if (!touchHitbox) return;
            if (touchHitbox.enabled) { rearmTime = contactCooldown; return; }

            rearmTime -= deltaTime;
            if (rearmTime <= 0f) touchHitbox.enabled = true;
        }

        void Patrol(float deltaTime)
        {
            if (IsGrounded())
            {
                float offset = body.position.x - StartPosition.x;
                if (offset * FacingSign >= patrolRadius || IsBlocked(FacingSign))
                {
                    Face(-FacingSign);
                    if (IsBlocked(FacingSign)) { Stop(); return; }
                }
            }

            SetHorizontalSpeed(FacingSign * config.moveSpeed * SpeedScale);
        }

        bool CanRam()
        {
            if (!PlayerInRange(ramRange) || Mathf.Abs(PlayerDx) < 0.05f || !IsGrounded()) return false;

            float direction = Mathf.Sign(PlayerDx);
            return !IsBlocked(direction) && !Physics2D.Raycast(bodyCollider.bounds.center,
                new Vector2(direction, 0f), Mathf.Abs(PlayerDx), config.groundLayers);
        }

        void BeginRam()
        {
            Stop();
            FacePlayer();
            if (touchHitbox) touchHitbox.enabled = false;
            ramTime = 0f;
            ramHitboxOpened = false;
            ramBlocked = false;
            PlayAttack();
        }

        void AdvanceRam(float deltaTime)
        {
            // Trạng thái Animator "attack" đứng yên. Cùng đồng hồ vật lý chọn pose và mở hitbox.
            if (animator) animator.Play(ramAnimation, 0, ramTime / RamDuration);

            if (ramTime >= RamStrikeStart && ramTime < RamStrikeEnd && !ramBlocked)
            {
                float step = ramSpeed * Mathf.Min(deltaTime, RamStrikeEnd - ramTime);
                ramBlocked = !IsGrounded() || RamPathBlocked(step);
                if (!ramBlocked)
                {
                    if (!ramHitboxOpened)
                    {
                        ramHitboxOpened = true;
                        SetAttackHitbox(true);
                    }

                    SetHorizontalSpeed(FacingSign * step / Time.fixedDeltaTime);
                }
            }

            if (ramTime < RamStrikeStart || ramTime >= RamStrikeEnd || ramBlocked)
            {
                Stop();
                SetAttackHitbox(false);
            }

            ramTime += deltaTime;
        }

        bool RamPathBlocked(float step)
        {
            var bounds = bodyCollider.bounds;
            float front = FacingRight ? bounds.max.x : bounds.min.x;
            var wallOrigin = new Vector2(front, bounds.center.y);
            var edgeOrigin = new Vector2(front + FacingSign * (step + 0.1f), bounds.min.y + 0.05f);
            return Physics2D.Raycast(wallOrigin, new Vector2(FacingSign, 0f), step + config.wallCheckDistance, config.groundLayers)
                || !Physics2D.Raycast(edgeOrigin, Vector2.down, config.edgeCheckDepth, config.groundLayers);
        }

        void EndRam()
        {
            Stop();
            SetAttackHitbox(false);
        }

        protected override void OnHurt(HitInfo hit)
        {
            base.OnHurt(hit);
            if (touchHitbox) touchHitbox.enabled = false;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Machine?.SetState(patrol);
        }

        void OnDisable()
        {
            if (touchHitbox) touchHitbox.enabled = false;
            SetAttackHitbox(false);
            if (body) Stop();
        }

        protected override void OnResetState()
        {
            base.OnResetState();
            rearmTime = 0f;
            RearmTouch(0f);
        }
    }
}
