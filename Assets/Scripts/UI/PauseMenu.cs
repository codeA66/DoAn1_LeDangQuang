using LuHanh.Core;
using LuHanh.Level;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LuHanh.UI
{
    /// <summary>
    /// Menu tam dung kieu Hollow Knight (do tu video): Esc / Start trong luc choi -> man hinh toi mo, "Paused"
    /// voi duong ke + hinh thoi, hai muc can giua "Continue" / "Quit to Menu", muc dang chon sang va co mui
    /// hoa van hai ben. Tu tao khi vao man choi (khong can dat vao scene). Khong mo khi dang hoi thoai,
    /// mo bang nang cap hoac chuyen man. Thoat ve menu chinh: man hinh ghe gan nhat da luu tu truoc.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        const string MenuScene = "MainMenu";
        static readonly Color Ink = new(0.95f, 0.93f, 0.89f);     // #F2EEE4
        static readonly Color Muted = new(0.55f, 0.53f, 0.5f);

        static PauseMenu instance;

        public static bool IsPaused => instance && instance.paused;

        CanvasGroup group;
        Text[] items;
        RectTransform pointerLeft, pointerRight;
        int selected;
        bool paused;
        bool wasBlocked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (instance) return;
            var go = new GameObject("PauseMenu");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PauseMenu>();
        }

        void Awake() => Build();

        void OnDestroy()
        {
            if (paused) Resume();
            if (instance == this) instance = null;
        }

        static bool InGameplay()
        {
            string scene = SceneManager.GetActiveScene().name;
            return scene != MenuScene && scene != "LevelComplete" && GameObject.FindWithTag("Player");
        }

        void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool toggle = kb?.escapeKey.wasPressedThisFrame == true || pad?.startButton.wasPressedThisFrame == true;

            if (!paused)
            {
                // Esc vua dong khung thoai / bang nang cap o khung truoc thi khong mo tam dung ngay.
                var shop = FindAnyObjectByType<UpgradeShopUI>();
                bool blocked = ChoiceDialog.IsOpen || (shop && shop.IsOpen) || SceneTransition.IsBusy;
                bool skip = blocked || wasBlocked;
                wasBlocked = blocked;
                if (!toggle || skip || !InGameplay()) return;
                Pause();
                return;
            }

            if (toggle || pad?.buttonEast.wasPressedThisFrame == true) { Resume(); return; }
            bool up = kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) || pad?.dpad.up.wasPressedThisFrame == true;
            bool down = kb != null && (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) || pad?.dpad.down.wasPressedThisFrame == true;
            if (up) Select(selected - 1);
            if (down) Select(selected + 1);
            bool confirm = kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame)
                           || pad?.buttonSouth.wasPressedThisFrame == true;
            if (confirm) Choose();
        }

        void Pause()
        {
            paused = true;
            HitStop.Hold();
            SetPlayerInput(false);
            Select(0);
            group.alpha = 1f;
            group.blocksRaycasts = true;
        }

        void Resume()
        {
            paused = false;
            HitStop.Unhold();
            SetPlayerInput(true);
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }

        void Choose()
        {
            if (selected == 0) { Resume(); return; }
            Resume();
            SceneManager.LoadScene(MenuScene);
        }

        static void SetPlayerInput(bool on)
        {
            var player = GameObject.FindWithTag("Player");
            var input = player ? player.GetComponent<PlayerInput>() : null;
            if (!input) return;
            if (on) input.ActivateInput();
            else input.DeactivateInput();
        }

        void Select(int index)
        {
            selected = (index + items.Length) % items.Length;
            for (int i = 0; i < items.Length; i++) items[i].color = i == selected ? Ink : Muted;
            var label = items[selected];
            float half = label.preferredWidth * 0.5f + 34f;
            float y = label.rectTransform.anchoredPosition.y;
            pointerLeft.anchoredPosition = new Vector2(-half, y);
            pointerRight.anchoredPosition = new Vector2(half, y);
        }

        // ---- Dung giao dien ----

        void Build()
        {
            var canvasGo = new GameObject("PauseCanvas", typeof(CanvasGroup));
            canvasGo.transform.SetParent(transform, false);
            UIBuild.SetupOverlay(canvasGo, 90);
            group = canvasGo.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            var root = canvasGo.transform;

            var dim = MakeImg(root, "Dim", new Color(0f, 0f, 0f, 0.72f), Vector2.zero, Vector2.zero);
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;

            var font = FindFont();
            var title = Label(root, font, UIBuild.SmallCaps("Paused", 84), 66, Ink, new Vector2(0f, 190f));
            title.supportRichText = true;
            Ornament(root, 130f, 520f);
            Ornament(root, 250f, 360f);

            items = new[]
            {
                Label(root, font, "Continue", 42, Ink, new Vector2(0f, 20f)),
                Label(root, font, "Quit to Menu", 42, Muted, new Vector2(0f, -55f)),
            };
            pointerLeft = Gem(root, Vector2.zero, 14f);
            pointerRight = Gem(root, Vector2.zero, 14f);
            var hint = Label(root, font, "Esc  -  Continue", 26, Muted, new Vector2(0f, -330f));
            hint.fontStyle = FontStyle.Normal;
        }

        static Font FindFont()
        {
            foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
                if (f && f.name.ToLowerInvariant().Contains("beholden")) return f;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static Text Label(Transform parent, Font font, string value, int size, Color color, Vector2 pos)
        {
            var t = UIBuild.MakeText("Text", parent, font, size, color);
            t.text = value;
            t.alignment = TextAnchor.MiddleCenter;
            t.rectTransform.sizeDelta = new Vector2(1200f, size * 1.6f);
            t.rectTransform.anchoredPosition = pos;
            return t;
        }

        // Duong ke manh + hinh thoi giua (cho hoa van orn_divider trong PROMPT_VE_UI.md).
        static void Ornament(Transform parent, float y, float width)
        {
            MakeImg(parent, "Rule", new Color(Ink.r, Ink.g, Ink.b, 0.7f), new Vector2(width, 2f), new Vector2(0f, y));
            Gem(parent, new Vector2(0f, y), 14f);
        }

        static RectTransform Gem(Transform parent, Vector2 pos, float size)
        {
            var img = MakeImg(parent, "Gem", Ink, new Vector2(size, size), pos);
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            return img.rectTransform;
        }

        static Image MakeImg(Transform parent, string name, Color color, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = size;
            img.rectTransform.anchoredPosition = pos;
            return img;
        }
    }
}
