using LuHanh.Player;
using LuHanh.UI;
using UnityEngine;
using UnityEngine.UI;

namespace LuHanh.Level
{
    /// <summary>
    /// Vat pham mo khoa ky nang (bam tuong / ban cau): lo lung nhap nho, nguoi choi cham vao thi mo khoa,
    /// luu game va hien loi huong dan vai giay. Da mo khoa tu truoc thi tu an.
    /// Can Collider2D trigger tren cung object.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class SkillPickup : MonoBehaviour
    {
        [SerializeField] Skill skill;
        [SerializeField] SpriteRenderer visual;
        [Tooltip("Lat frame cho hinh vat pham (de trong = giu sprite dang co).")]
        [SerializeField] Sprite[] frames;
        [SerializeField] float fps = 10f;
        [SerializeField] float bobHeight = 0.15f;
        [SerializeField] string title = "Mantis Claw";
        [SerializeField] string hint = "Press toward a wall in the air to cling, Space to wall jump";
        [SerializeField] float promptTime = 4f;
        [SerializeField] Font font;

        CanvasGroup prompt;
        Vector3 basePos;
        float promptTimer, frameTimer;
        int frame;
        bool taken;

        void Start()
        {
            basePos = visual ? visual.transform.localPosition : Vector3.zero;
            BuildPrompt();
            if (PlayerSkills.Has(skill)) Hide();
        }

        void Update()
        {
            if (promptTimer > 0f)
            {
                promptTimer -= Time.unscaledDeltaTime;
                if (prompt) prompt.alpha = Mathf.Clamp01(Mathf.Min(promptTimer, promptTime - promptTimer) * 2f);
            }
            if (taken || !visual) return;
            visual.transform.localPosition = basePos + Vector3.up * Mathf.Sin(Time.time * 2f) * bobHeight;
            if (frames == null || frames.Length == 0) return;
            frameTimer += Time.deltaTime;
            if (frameTimer < 1f / fps) return;
            frameTimer -= 1f / fps;
            frame = (frame + 1) % frames.Length;
            visual.sprite = frames[frame];
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (taken || !other.CompareTag("Player")) return;
            PlayerSkills.Unlock(skill);
            LuHanh.Core.Sfx.Play(LuHanh.Core.SfxId.SkillPickup);
            Hide();
            promptTimer = promptTime;
        }

        void Hide()
        {
            taken = true;
            if (visual) visual.enabled = false;
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            foreach (var l in GetComponentsInChildren<UnityEngine.Rendering.Universal.Light2D>()) l.enabled = false;
        }

        void BuildPrompt()
        {
            var go = new GameObject("SkillPrompt", typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            UIBuild.SetupOverlay(go, 50);
            prompt = go.GetComponent<CanvasGroup>();
            prompt.alpha = 0f;
            prompt.blocksRaycasts = false;
            // Kieu Hollow Knight khi nhat ky nang: dai den mo giua man hinh, ten lon trang nga co duong ke,
            // huong dan nho mau xam ben duoi.
            var band = new GameObject("Band", typeof(RectTransform), typeof(Image));
            band.transform.SetParent(go.transform, false);
            var bandImg = band.GetComponent<Image>();
            bandImg.color = new Color(0f, 0f, 0f, 0.6f);
            bandImg.raycastTarget = false;
            var brt = bandImg.rectTransform;
            brt.anchorMin = new Vector2(0f, 0.5f); brt.anchorMax = new Vector2(1f, 0.5f);
            brt.sizeDelta = new Vector2(0f, 300f);
            brt.anchoredPosition = new Vector2(0f, 40f);

            var ivory = new Color(0.95f, 0.93f, 0.89f);
            var titleText = MakeLine(go.transform, UIBuild.SmallCaps(title, 76), 60, ivory, 95f);
            titleText.supportRichText = true;
            MakeRule(go.transform, ivory, 30f, 640f);
            MakeRule(go.transform, ivory, 165f, 420f);
            MakeLine(go.transform, hint, 32, new Color(0.74f, 0.72f, 0.68f), -25f);
        }

        Text MakeLine(Transform parent, string value, int size, Color color, float y)
        {
            var t = UIBuild.MakeText("Text", parent, font, size, color);
            t.text = value;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, y);
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.8f);
            sh.effectDistance = new Vector2(2f, -3f);
            return t;
        }

        // Duong ke manh (cho hoa van orn_divider trong PROMPT_VE_UI.md).
        static void MakeRule(Transform parent, Color color, float y, float width)
        {
            var go = new GameObject("Rule", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = new Color(color.r, color.g, color.b, 0.75f);
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, 2f);
            rt.anchoredPosition = new Vector2(0f, y);
        }
    }
}
