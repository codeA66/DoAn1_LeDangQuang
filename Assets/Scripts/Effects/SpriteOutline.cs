using UnityEngine;

namespace LuHanh.Effects
{
    // Viền theo đúng khung, hướng và trạng thái nhấp nháy sau Animator.
    internal struct OutlineState
    {
        Sprite sprite;
        bool visible, flipX, flipY, initialized;

        public bool Capture(SpriteRenderer source)
        {
            var nextSprite = source.sprite;
            bool nextVisible = source.enabled;
            bool nextX = source.flipX;
            bool nextY = source.flipY;
            if (initialized && ReferenceEquals(sprite, nextSprite) && visible == nextVisible &&
                flipX == nextX && flipY == nextY) return false;

            sprite = nextSprite;
            visible = nextVisible;
            flipX = nextX;
            flipY = nextY;
            initialized = true;
            return true;
        }

        public void Apply(SpriteRenderer target)
        {
            target.enabled = visible;
            target.sprite = sprite;
            target.flipX = flipX;
            target.flipY = flipY;
        }
    }

    /// <summary>
    /// Đồng bộ viền quái khi sprite, hướng lật hoặc trạng thái hiển thị thay đổi.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteOutline : MonoBehaviour
    {
        [Tooltip("SpriteRenderer cua than quai (Visual).")]
        [SerializeField] SpriteRenderer source;

        SpriteRenderer outline;
        OutlineState state;

        void OnEnable() => state = default;

        void Awake()
        {
            outline = GetComponent<SpriteRenderer>();
            if (!source && transform.parent) source = transform.parent.GetComponent<SpriteRenderer>();
        }

        void LateUpdate()
        {
            if (source && state.Capture(source)) state.Apply(outline);
        }
    }
}
