using UnityEngine;

namespace LuHanh.Level
{
    /// <summary>Reveals a walk-through recess while the player is inside it.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ServicePassageCover : MonoBehaviour
    {
        [SerializeField] SpriteRenderer[] panels;
        [SerializeField, Min(0.01f)] float fadeTime = 0.20f;

        Color[] panelColors;
        float opacity = 1f;
        bool playerInside;

        void Awake()
        {
            panelColors = new Color[panels.Length];
            for (int i = 0; i < panels.Length; i++)
                panelColors[i] = panels[i].color;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.isTrigger && other.CompareTag("Player")) playerInside = true;
        }

        void OnTriggerExit2D(Collider2D other)
        {
            if (!other.isTrigger && other.CompareTag("Player")) playerInside = false;
        }

        void Update()
        {
            float next = Mathf.MoveTowards(opacity, playerInside ? 0f : 1f, Time.deltaTime / fadeTime);
            if (next == opacity) return;
            opacity = next;

            for (int i = 0; i < panels.Length; i++)
            {
                var tint = panelColors[i];
                tint.a *= opacity;
                panels[i].color = tint;
            }
        }
    }
}
