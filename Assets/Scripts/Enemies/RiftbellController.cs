using LuHanh.Core.FSM;
using UnityEngine;

namespace LuHanh.Enemies
{
    public sealed class RiftbellController : BuriedEnemyBase
    {
        public const float WarningStart = .12f;
        public const float BrightWarning = .27f;
        public const float PulseStart = .62f;
        public const float PulsePeak = .70f;
        public const float PulseEnd = .84f;
        public const float PulseRetreat = .96f;
        public const float CloseShell = 1.14f;
        public const float CastDuration = 1.28f;

        [SerializeField] AnimationClip castClip;
        [SerializeField] SpriteRenderer pulseVisual;
        [SerializeField] BoxCollider2D pulseCollider;
        [SerializeField] Sprite[] pulseFrames;
        [SerializeField, Min(0.1f)] float castRange = 4.1f;
        [SerializeField, Min(0f)] float floorBelowMount = 1.9f;
        [SerializeField, Min(0f)] float restAfterCast = 1.0f;

        ActionState idle, cast;
        int castAnimation, shownPulseFrame = -1;
        float castTime, restTime;
        bool markLocked, hitboxOpened;

        protected override IState InitialState => idle;

        protected override void Awake()
        {
            base.Awake();
            castAnimation = Animator.StringToHash(config.attackState);
            ClearPulse();
        }

        protected override void BuildStates(StateMachine machine)
        {
            idle = new ActionState(enter: PlayIdle, fixedTick: dt => restTime -= dt);
            cast = new ActionState(enter: StartCast, fixedTick: AdvanceCast, exit: EndCast);
            machine.AddAnyTransition(hurt, () => ShouldStagger);
            machine.AddTransition(hurt, idle, () => HurtFinished);
            machine.AddTransition(idle, cast, () => restTime <= 0f && pulseCollider && pulseVisual
                && pulseFrames is { Length: 6 } && TryFindFloor(out _));
            machine.AddTransition(cast, idle, () => castTime >= CastDuration);
        }

        bool TryFindFloor(out Vector2 point)
        {
            point = default;
            if (!Player || !Player.gameObject.activeInHierarchy) return false;
            Vector2 feet = Player.position;
            float distance = (feet.x - StartPosition.x) * FacingSign;
            if (distance < .55f || distance > castRange) return false;

            var floor = FindFloorAt(feet);
            if (!floor.collider || Mathf.Abs(StartPosition.y - floor.point.y - floorBelowMount) > .2f) return false;
            // Cả dấu báo phải nằm trên cùng mặt sàn, kể cả khi người chơi đứng sát một mép.
            if (!SupportsPulse(floor, -.54f) || !SupportsPulse(floor, .54f)) return false;
            if (Physics2D.Linecast(bodyCollider.bounds.center, feet + Vector2.up * .45f, config.groundLayers)) return false;

            point = floor.point;
            return true;
        }

        RaycastHit2D FindFloorAt(Vector2 feet) => Physics2D.Raycast(
            feet + Vector2.up * .055f, Vector2.down, .23f, config.groundLayers);

        bool SupportsPulse(RaycastHit2D floor, float offset)
        {
            var edge = FindFloorAt(floor.point + new Vector2(offset, .04f));
            return edge.collider == floor.collider && Mathf.Abs(edge.point.y - floor.point.y) <= .08f;
        }

        void StartCast()
        {
            castTime = 0f;
            markLocked = false;
            hitboxOpened = false;
            PlayAttack();
        }

        void AdvanceCast(float deltaTime)
        {
            // Đồng bộ pose, dấu báo và hitbox theo cùng mốc thời gian vật lý.
            float sampledTime = castTime + .0001f;
            if (animator && castClip) animator.Play(castAnimation, 0, sampledTime / castClip.length);
            castTime += deltaTime;
            if (sampledTime < WarningStart) return;

            if (!markLocked)
            {
                if (!TryFindFloor(out var point)) { castTime = CastDuration; return; }
                pulseCollider.transform.position = new Vector3(point.x, point.y, transform.position.z);
                markLocked = true;
            }

            if (sampledTime < BrightWarning) ShowPulse(0);
            else if (sampledTime < PulseStart) ShowPulse(1);
            else if (sampledTime < PulsePeak) ShowPulse(2, .28f);
            else if (sampledTime < PulseEnd) ShowPulse(3, 1.14f);
            else if (sampledTime < PulseRetreat) ShowPulse(4);
            else if (sampledTime < CloseShell) ShowPulse(5);
            else ClearPulse();
        }

        void ShowPulse(int frame, float hitHeight = 0f)
        {
            if (frame == shownPulseFrame) return;
            shownPulseFrame = frame;
            pulseVisual.enabled = true;
            pulseVisual.sprite = pulseFrames[frame];
            bool active = hitHeight > 0f;
            pulseCollider.enabled = active;
            if (active)
            {
                pulseCollider.size = new Vector2(.72f, hitHeight);
                pulseCollider.offset = new Vector2(0f, hitHeight * .5f);
                if (!hitboxOpened)
                {
                    hitboxOpened = true;
                    SetAttackHitbox(true);
                }
            }
            else SetAttackHitbox(false);
        }

        void ClearPulse()
        {
            shownPulseFrame = -1;
            SetAttackHitbox(false);
            if (pulseCollider) pulseCollider.enabled = false;
            if (pulseVisual) pulseVisual.enabled = false;
        }

        void EndCast()
        {
            ClearPulse();
            restTime = restAfterCast;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (!body.simulated && Machine.Current == cast) Machine.SetState(idle);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Machine?.SetState(idle);
        }

        void OnDisable() => ClearPulse();

        protected override void OnResetState()
        {
            base.OnResetState();
            ClearPulse();
            restTime = 0f;
        }
    }
}
