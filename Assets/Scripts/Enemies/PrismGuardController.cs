using LuHanh.Combat;
using LuHanh.Core.FSM;
using UnityEngine;

namespace LuHanh.Enemies
{
    public sealed class PrismGuardController : BuriedEnemyBase
    {
        public const float ShieldLoweredAt = 0.12f;
        public const float SweepStart = 0.50f;
        public const float SweepEnd = 0.62f;
        public const float SweepDuration = 1.22f;
        const float BlockRecoilDuration = 0.09f;
        static readonly int OpenPoseHash = Animator.StringToHash("open");

        [SerializeField, Min(0.1f)] float sweepRange = 2f;
        [SerializeField, Min(0f)] float turnDelay = 0.24f;
        [SerializeField] Collider2D shieldCollider;
        [SerializeField] AnimationClip sweepClip;

        ActionState guard, sweep;
        int sweepAnimation;
        Vector3 visualRest;
        float sweepTime, turnTime, blockRecoil;
        bool strikeOpened, shieldUpDuringSweep;

        protected override IState InitialState => guard;

        public bool ShieldRaised => Machine != null &&
            (Machine.Current == guard || (Machine.Current == sweep && shieldUpDuringSweep));

        protected override void Awake()
        {
            base.Awake();
            sweepAnimation = Animator.StringToHash(config.attackState);
            if (sprite) visualRest = sprite.transform.localPosition;
        }

        protected override void BuildStates(StateMachine machine)
        {
            guard = new ActionState(enter: BeginGuard, fixedTick: Guard, exit: () => SetShieldCollider(false));
            sweep = new ActionState(enter: BeginSweep, fixedTick: AdvanceSweep, exit: EndSweep);
            machine.AddAnyTransition(hurt, () => ShouldStagger);
            machine.AddTransition(hurt, guard, () => HurtFinished);
            machine.AddTransition(guard, sweep, CanSweep);
            machine.AddTransition(sweep, guard, () => sweepTime >= SweepDuration);
        }

        public override void TakeHit(HitInfo hit)
        {
            // Chỉ chắn đòn ngang đi vào mặt khiên. Đòn từ lưng hoặc chém thẳng đứng trúng thân.
            bool fromFront = hit.direction.x * FacingSign < -0.35f
                && Mathf.Abs(hit.direction.x) >= Mathf.Abs(hit.direction.y);
            if (ShieldRaised && fromFront)
            {
                blockRecoil = BlockRecoilDuration;
                return;
            }
            base.TakeHit(hit);
        }

        // Cú quét đã vung thì kết thúc nhịp hở thân, kể cả khi trúng đòn trong nhịp đó.
        protected override bool CanStagger() => Machine.Current == guard || sweepTime < SweepStart;
        protected override void PlayHurtAnim() => PlayAnimHash(OpenPoseHash);

        void BeginGuard()
        {
            turnTime = 0f;
            SetShieldCollider(true);
            PlayIdle();
        }

        void Guard(float deltaTime)
        {
            Stop();
            if (!PlayerInRange(sweepRange * 1.5f) || PlayerDx * FacingSign >= -0.15f)
            {
                turnTime = 0f;
                return;
            }

            turnTime += deltaTime;
            if (turnTime >= turnDelay) FacePlayer();
        }

        bool CanSweep()
        {
            if (!PlayerInRange(sweepRange) || PlayerDx * FacingSign <= 0f || !IsGrounded()) return false;

            Vector2 feet = Player.position;
            // Người chơi phải có chân trên gờ trước khi quái bắt đầu báo đòn.
            return Physics2D.Raycast(feet + Vector2.up * 0.06f, Vector2.down, 0.18f, config.groundLayers)
                && !Physics2D.Linecast(bodyCollider.bounds.center, feet + Vector2.up * 0.65f, config.groundLayers);
        }

        void BeginSweep()
        {
            Stop();
            sweepTime = 0f;
            strikeOpened = false;
            shieldUpDuringSweep = true;
            SetShieldCollider(true);
            PlayAttack();
        }

        void AdvanceSweep(float deltaTime)
        {
            Stop();
            // Pose và sát thương cùng dùng đồng hồ vật lý, như Low Ram và Dive Cut.
            float sampledTime = sweepTime + 0.0001f;
            if (animator && sweepClip) animator.Play(sweepAnimation, 0, sampledTime / sweepClip.length);
            shieldUpDuringSweep = sampledTime < ShieldLoweredAt;
            SetShieldCollider(shieldUpDuringSweep);
            if (sampledTime >= SweepStart && sampledTime < SweepEnd)
            {
                if (!strikeOpened)
                {
                    strikeOpened = true;
                    SetAttackHitbox(true);
                }
            }
            else SetAttackHitbox(false);

            sweepTime += deltaTime;
        }

        void EndSweep()
        {
            SetAttackHitbox(false);
            SetShieldCollider(false);
        }

        void SetShieldCollider(bool raised)
        {
            if (shieldCollider && shieldCollider.enabled != raised) shieldCollider.enabled = raised;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (!sprite || blockRecoil <= 0f) return;
            blockRecoil = Mathf.Max(0f, blockRecoil - Time.deltaTime);
            sprite.transform.localPosition = visualRest - Vector3.right * (0.08f * blockRecoil / BlockRecoilDuration);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Machine?.SetState(guard);
            SetShieldCollider(ShieldRaised);
        }

        void OnDisable()
        {
            SetAttackHitbox(false);
            SetShieldCollider(false);
            blockRecoil = 0f;
            if (sprite) sprite.transform.localPosition = visualRest;
        }

        protected override void OnResetState()
        {
            base.OnResetState();
            SetShieldCollider(true);
            turnTime = blockRecoil = 0f;
            if (sprite) sprite.transform.localPosition = visualRest;
        }
    }
}
