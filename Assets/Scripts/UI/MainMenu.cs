using System;
using System.Collections;
using LuHanh.Core;
using LuHanh.Level;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LuHanh.UI
{
    public sealed class MainMenu : MonoBehaviour
    {
        public const string SceneName = "MainMenu";

        [SerializeField] Font font;
        [SerializeField] Texture2D backdrop;
        [SerializeField] LevelList levels;
        [SerializeField] InputActionAsset playerActions;
        [SerializeField] Texture2D divider;
        [SerializeField] Texture2D leftPointerArt;
        [SerializeField] Texture2D rightPointerArt;
        [SerializeField] Texture2D panelCorner;
        [SerializeField] Texture2D saveStrip;

        const int SaveFrames = 8;
        const float SaveFrameTime = 1f / 14f;
        const float FocusTime = 0.16f;
        const float PressTime = 0.10f;
        const float BurstTime = 0.66f;
        const int SparkCount = 46;
        const float ScreenOutTime = 0.20f;
        const float ScreenInTime = 0.30f;
        const float ModalInTime = 0.24f;
        const float ModalOutTime = 0.18f;
        const float IntroTime = 0.86f;
        const float ExitTime = 0.45f;
        const float ScreenSlide = 14f;
        const float ShadeOpacity = 0.38f;
        const float PointerWidth = 42f;
        const float PointerGap = 8f;
        const float HeaderX = 118f;
        const float SettingsX = 455f;
        const float SettingsWidth = 648f;

        // Kieu Hollow Knight (do tu video): don sac trang nga tren den, khong hop sang mau.
        static readonly Color Ink = Hex("#F2EEE4");
        static readonly Color Muted = Hex("#BDB8AE");
        static readonly Color SliderTrack = Hex("#B9A9AC");
        static readonly Color Panel = Hex("#121116");
        static readonly Color Night = Hex("#100D18");
        static readonly Color TitleTint = Hex("#CEC2D2");
        static readonly string[] CategoryNames = Enum.GetNames(typeof(GameOptions.Category));
        static readonly string[] WindowModes = { "Fullscreen", "Borderless", "Windowed" };
        static readonly Vector2Int[] Resolutions = { new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440) };
        static readonly string[] PadPaths =
        {
            "<Gamepad>/buttonSouth", "<Gamepad>/buttonEast", "<Gamepad>/buttonWest", "<Gamepad>/buttonNorth",
            "<Gamepad>/leftShoulder", "<Gamepad>/rightShoulder", "<Gamepad>/leftTrigger", "<Gamepad>/rightTrigger"
        };

        readonly SaveGame.SlotState[] slotStates = new SaveGame.SlotState[SaveGame.SlotCount];
        readonly SaveData[] profiles = new SaveData[SaveGame.SlotCount];
        readonly Button[] slots = new Button[SaveGame.SlotCount];
        readonly Text[] slotTitles = new Text[SaveGame.SlotCount];
        readonly Text[] slotDetails = new Text[SaveGame.SlotCount];
        readonly RawImage[] slotGlows = new RawImage[SaveGame.SlotCount];
        readonly RawImage[] slotRules = new RawImage[SaveGame.SlotCount];
        readonly Button[] categories = new Button[CategoryNames.Length];
        readonly System.Collections.Generic.List<Dropdown> dropdowns = new();
        readonly RawImage[] motes = new RawImage[16];
        RawImage fog, shade;
        RectTransform burstLayer;
        readonly System.Collections.Generic.Queue<RawImage[]> availableBursts = new();
        Texture2D softLight, shadeMask, taperedRule;
        RectTransform layout, current, options, rows, modal, modalBox, backdropLayer;
        CanvasGroup screenGroup, modalGroup;
        GraphicRaycaster raycaster;
        Image blackout;
        EventSystem eventSystem;
        Text profileNotice, optionNotice, launchLabel, categoryTitle, captureLabel;
        Button launch, mainFocus;
        GameOptions.Binding capture;
        GameOptions.Category category = GameOptions.Category.Game;
        int selectedSlot;
        bool loading;
        bool animating;
        bool introPlaying;
        float shadeAmount;
        float shadeTarget;
        float atmosphereTime;
        bool InputLocked => animating || loading;

        void Awake()
        {
            var camera = new GameObject("Menu Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Hex("#100B1A");
            camera.cullingMask = 0;
            var events = new GameObject("Menu Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem = events.GetComponent<EventSystem>();
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            UIBuild.SetupOverlay(gameObject, 0);
            GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            raycaster = gameObject.AddComponent<GraphicRaycaster>();
            backdropLayer = Rect("Backdrop layer", transform, 0, 0, 0, 0);
            Stretch(backdropLayer);
            backdropLayer.offsetMin = new Vector2(-8f, -8f);
            backdropLayer.offsetMax = new Vector2(8f, 8f);
            var art = Rect("Backdrop", backdropLayer, 0, 0, 1920, 1080).gameObject.AddComponent<RawImage>();
            art.texture = backdrop;
            art.color = new Color(0.90f, 0.89f, 0.91f, 1f);
            art.raycastTarget = false;
            var fitter = art.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = (float)backdrop.width / backdrop.height;
            softLight = BuildMask("Soft light", 48, 48, (x, y) =>
            {
                float fade = Mathf.Clamp01(1f - new Vector2(2f * x - 1f, 2f * y - 1f).sqrMagnitude);
                return fade * fade;
            });
            shadeMask = BuildMask("Shade falloff", 96, 56, (x, y) =>
            {
                float side = 1f - Mathf.SmoothStep(0f, 1f, x / 0.78f);
                float bottom = 1f - Mathf.SmoothStep(0f, 1f, y / 0.42f);
                return 1f - (1f - 0.86f * side) * (1f - 0.55f * bottom);
            });
            taperedRule = BuildMask("Tapered rule", 64, 2, (x, _) => 1f - Mathf.SmoothStep(0f, 1f, x));
            fog = Ornament("Drifting mist", transform, softLight, 0, 0, 1460, 930);
            fog.rectTransform.anchorMin = fog.rectTransform.anchorMax = new Vector2(0.70f, 0.69f);
            fog.rectTransform.pivot = Vector2.one * 0.5f;
            for (int i = 0; i < motes.Length; i++)
            {
                bool near = i >= 13;
                float size = near ? 10f + i % 3 * 2f : 3f + i % 3;
                var mote = Ornament(near ? "Near shadow" : "Distant dust", transform, softLight, 0, 0, size, size);
                mote.rectTransform.pivot = Vector2.one * 0.5f;
                mote.rectTransform.anchoredPosition = Vector2.zero;
                motes[i] = mote;
            }
            shade = Ornament("Submenu shade", transform, shadeMask, 0, 0, 1920, 1080);
            Stretch(shade.rectTransform);
            SetShade(0f);
            layout = Rect("Menu Layout", transform, 0, 0, 1920, 1080);
            layout.pivot = layout.anchorMin = layout.anchorMax = new Vector2(0.5f, 0.5f);
            layout.anchoredPosition = Vector2.zero;
            burstLayer = Rect("Button effects", transform, 0, 0, 0, 0);
            burstLayer.pivot = Vector2.one * 0.5f;
            Stretch(burstLayer);
            blackout = Block("Scene blackout", transform, 0, 0, 1920, 1080, Color.white);
            Stretch(blackout.rectTransform);
            SetBlackout(1f);
            ShowMain(intro: true);
        }

        void OnDestroy()
        {
            Destroy(softLight);
            Destroy(shadeMask);
            Destroy(taperedRule);
        }

        static Texture2D BuildMask(string name, int width, int height, Func<float, float, float> alpha)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * alpha(x / (width - 1f), y / (height - 1f))));
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        readonly System.Collections.Generic.Dictionary<GameObject, Text> navLabels = new();
        RawImage pointerLeft, pointerRight, saveIndicator;
        GameObject pointerTarget;
        Button pressedButton;
        Vector2 leftOrigin, rightOrigin, leftPosition, rightPosition;
        float pointerProgress, pointerOpacity;

        void UpdatePointers()
        {
            var selected = eventSystem.currentSelectedGameObject;
            var pointerLayer = modal ? modal : current;
            if (!loading && !modal && !captureLabel && current == options && (!selected || !navLabels.ContainsKey(selected)))
                selected = categories[(int)category].gameObject;
            bool focusVisible = !loading && selected && selected.transform.IsChildOf(pointerLayer);
            float dt = Time.unscaledDeltaTime;
            // Move through the original ivory palette over the same interval as the pointers.
            float colorStep = Vector4.Distance(Ink, Muted) / FocusTime * dt;
            foreach (var pair in navLabels)
            {
                if (!pair.Value || (pressedButton && pressedButton.gameObject == pair.Key)) continue;
                Color goal = focusVisible && pair.Key == selected ? Ink : Muted;
                pair.Value.color = Vector4.MoveTowards(pair.Value.color, goal, colorStep);
            }

            Text label = null;
            bool show = focusVisible && !introPlaying && selected && navLabels.TryGetValue(selected, out label);
            if (show)
            {
                if (pointerLeft && pointerLeft.transform.parent != pointerLayer) ResetPointers();
                if (!pointerLeft) pointerLeft = MakePointer("Pointer left", pointerLayer, leftPointerArt);
                if (!pointerRight) pointerRight = MakePointer("Pointer right", pointerLayer, rightPointerArt);
                Vector2 center = pointerLayer.InverseTransformPoint(LabelCenter(label, out float halfWidth));
                float half = halfWidth + PointerWidth * 0.5f + PointerGap;
                Vector2 leftGoal = center + Vector2.left * half;
                Vector2 rightGoal = center + Vector2.right * half;
                if (pointerTarget != selected)
                {
                    pointerTarget = selected;
                    pointerProgress = 0f;
                    leftOrigin = pointerOpacity > 0f ? leftPosition : leftGoal + Vector2.left * 6f;
                    rightOrigin = pointerOpacity > 0f ? rightPosition : rightGoal + Vector2.right * 6f;
                }
                pointerProgress = Mathf.MoveTowards(pointerProgress, 1f, dt / FocusTime);
                leftPosition = Vector2.Lerp(leftOrigin, leftGoal, EaseOut(pointerProgress));
                rightPosition = Vector2.Lerp(rightOrigin, rightGoal, EaseOut(pointerProgress));
            }
            else pointerTarget = null;

            if (!pointerLeft) return;
            pointerOpacity = Mathf.MoveTowards(pointerOpacity, show ? 1f : 0f, dt / FocusTime);
            float breath = Mathf.Sin(atmosphereTime * 2.1f) * 2.5f * pointerProgress;
            float alpha = EaseOut(pointerOpacity) * (1f - 0.18f * Mathf.Sin(pointerProgress * Mathf.PI));
            SetPointer(pointerLeft, leftPosition + Vector2.left * breath, alpha);
            SetPointer(pointerRight, rightPosition + Vector2.right * breath, alpha);
        }

        RawImage MakePointer(string name, RectTransform parent, Texture2D art)
        {
            var img = Ornament(name, parent, art, 0, 0, PointerWidth, PointerWidth * 0.75f);
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            return img;
        }

        static void SetPointer(RawImage pointer, Vector2 position, float alpha)
        {
            pointer.rectTransform.anchoredPosition = position;
            pointer.color = new Color(1f, 1f, 1f, alpha);
        }

        void LateUpdate()
        {
            AnimateAtmosphere();
            UpdatePointers();
        }

        void AnimateAtmosphere()
        {
            atmosphereTime += Time.unscaledDeltaTime;
            backdropLayer.anchoredPosition = new Vector2(
                5f * Mathf.Sin(atmosphereTime * 0.16f), 3f * Mathf.Sin(atmosphereTime * 0.12f));
            fog.rectTransform.anchoredPosition = new Vector2(24f * Mathf.Sin(atmosphereTime * 0.19f), 12f * Mathf.Sin(atmosphereTime * 0.14f));
            fog.color = new Color(0.76f, 0.68f, 0.78f, 0.07f + 0.023f * Mathf.Sin(atmosphereTime * 0.21f));
            for (int i = 0; i < motes.Length; i++)
            {
                bool near = i >= 13;
                float phase = Mathf.Repeat(i * 0.381f + atmosphereTime / (17f + i % 4 * 4f), 1f);
                float height = 0.22f + 0.57f * Mathf.Repeat(i * 0.272f, 1f) + phase * (near ? 0.075f : 0.042f);
                float x = 0.39f + 0.53f * Mathf.Repeat(i * 0.618f, 1f) - phase * (near ? 0.042f : 0.022f);
                var mote = motes[i];
                mote.rectTransform.anchorMin = mote.rectTransform.anchorMax = new Vector2(x, height);
                Color color = near ? Night : Ink;
                color.a = Mathf.Sin(phase * Mathf.PI) * (near ? 0.32f : 0.20f + i % 3 * 0.06f);
                mote.color = color;
            }
        }

        void Update()
        {
            if (InputLocked) return;
            var keyboard = Keyboard.current;
            bool escape = keyboard?.escapeKey.wasPressedThisFrame == true;
            if (captureLabel)
            {
                if (escape || keyboard?.tabKey.wasPressedThisFrame == true)
                {
                    CancelCapture("Rebinding canceled.");
                    return;
                }
                if (keyboard == null) return;
                foreach (var key in keyboard.allKeys)
                {
                    if (!key.wasPressedThisFrame) continue;
                    if (GameOptions.TryBind(capture, "<Keyboard>/" + key.name, playerActions))
                        CancelCapture("Binding saved.");
                    else optionNotice.text = "That key is already assigned.";
                    break;
                }
                return;
            }
            if (!escape && Gamepad.current?.buttonEast.wasPressedThisFrame != true) return;
            if (dropdowns.Exists(dropdown => dropdown && dropdown.transform.Find("Dropdown List"))) return;
            if (modal) CloseQuit();
            else if (current.name != "Main") Navigate(() => ShowMain(current == options ? 1 : 0));
        }

        void ShowMain(int focus = 0, bool intro = false)
        {
            Show("Main", false);
            var logo = Rect("Title art", current, 0, 0, 1920, 1080);
            Label("Title first line", logo, "Shadow", 132, HeaderX, 254, 750, 122, TitleTint);
            Label("Title second line", logo, "Knight", 132, HeaderX, 371, 750, 122, Ink);
            HeaderRule(logo, 526);
            var start = Nav(current, "Start Game", HeaderX, 578, 400, 68, 42, () => Navigate(ShowProfiles));
            var settings = Nav(current, "Options", HeaderX, 652, 400, 68, 42, () => Navigate(ShowOptions));
            var quit = Nav(current, "Quit Game", HeaderX, 726, 400, 68, 42, ShowQuit);
            Select(focus == 1 ? settings : focus == 2 ? quit : start);
            if (intro) StartCoroutine(PlayIntro(logo, start, settings, quit));
        }

        void ShowProfiles()
        {
            Show("Profiles", true);
            Label("Heading", current, "Select Profile", 83, HeaderX, 208, 860, 104, Ink);
            HeaderRule(current, 337);
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                int slot = i + 1;
                slotStates[i] = SaveGame.ReadSlot(slot, out profiles[i]);
                var cell = BoxButton(current, $"Profile {slot}", HeaderX + (i % 2) * 505, 388 + (i / 2) * 166,
                    455, 146, () => PickSlot(index));
                slots[i] = cell;
                slotGlows[i] = Ornament("Profile glow", cell.transform, softLight, -20, 4, 380, 146);
                slotRules[i] = Ornament("Profile edge", cell.transform, taperedRule, 42, 11, 402, 2);
                var corner = Ornament("Profile flourish", cell.transform, panelCorner, 5, 7, 63, 63);
                corner.color = new Color(Ink.r, Ink.g, Ink.b, 0.70f);
                Label("Slot number", cell.transform, $"{slot}.", 46, 41, 43, 58, 62, Muted);
                slotTitles[i] = Label("Slot title", cell.transform, "", 37, 121, 51, 310, 46, Ink, true);
                slotDetails[i] = Label("Slot detail", cell.transform, "", 24, 121, 105, 310, 31, Muted);
                TrackTextFocus(cell, slotTitles[i]);
                RefreshSlotText(i);
            }
            launch = Action(current, "Launch Profile", "", HeaderX, 782, 225, LaunchProfile);
            launchLabel = launch.GetComponentInChildren<Text>();
            Action(current, "Back", "Back", 360, 782, 140, () => Navigate(() => ShowMain()));
            saveIndicator = Ornament("Save indicator", current, saveStrip, HeaderX, 855, 43, 43);
            saveIndicator.enabled = false;
            profileNotice = Label("Profile notice", current, "", 24, 174, 860, 850, 36, Muted);
            PickSlot(selectedSlot);
            Select(slots[selectedSlot]);
        }

        void RefreshSlotText(int index)
        {
            var profile = profiles[index];
            string scene = profile?.checkpointScene;
            if (string.IsNullOrEmpty(scene)) scene = levels.Get(0).sceneName;
            switch (slotStates[index])
            {
                case SaveGame.SlotState.Ready:
                    slotTitles[index].text = levels.Get(levels.IndexOf(scene))?.title ?? scene;
                    slotDetails[index].text = $"{profile.shards} Shards";
                    break;
                case SaveGame.SlotState.Unreadable:
                    slotTitles[index].text = "Save Unavailable";
                    slotDetails[index].text = "Unable to read save";
                    break;
                default:
                    slotTitles[index].text = "New Game";
                    slotDetails[index].text = "";
                    break;
            }
        }

        void PickSlot(int index)
        {
            selectedSlot = index;
            for (int i = 0; i < slots.Length; i++)
            {
                slotGlows[i].color = new Color(TitleTint.r, TitleTint.g, TitleTint.b, i == index ? 0.10f : 0f);
                slotRules[i].color = new Color(Ink.r, Ink.g, Ink.b, i == index ? 0.64f : 0.28f);
            }
            launch.interactable = slotStates[index] != SaveGame.SlotState.Unreadable;
            launchLabel.text = slotStates[index] == SaveGame.SlotState.Empty ? "New Game" : "Continue";
            profileNotice.text = launch.interactable ? "" : "This save could not be read.";
        }

        void LaunchProfile()
        {
            if (loading || !launch.interactable) return;
            var state = slotStates[selectedSlot];
            string scene = profiles[selectedSlot]?.checkpointScene;
            if (string.IsNullOrEmpty(scene)) scene = levels.Get(0).sceneName;
            if (!Application.CanStreamedLevelBeLoaded(scene) || levels.IndexOf(scene) < 0)
            {
                profileNotice.text = "The saved level is unavailable.";
                return;
            }
            if (state == SaveGame.SlotState.Empty)
            {
                StartCoroutine(CreateProfile(selectedSlot + 1, scene));
                return;
            }
            if (!SaveGame.TryOpenSlot(selectedSlot + 1, state))
            {
                profileNotice.text = "Unable to open this profile.";
                return;
            }
            LoadProfileScene(scene);
        }

        IEnumerator CreateProfile(int slot, string scene)
        {
            loading = true;
            RefreshInput();
            profileNotice.text = "Creating profile…";
            yield return null;

            if (!SaveGame.TryOpenSlot(slot, SaveGame.SlotState.Empty))
            {
                profileNotice.text = "Unable to create this profile.";
                loading = false;
                RefreshInput();
                yield break;
            }

            slotStates[slot - 1] = SaveGame.SlotState.Ready;
            profiles[slot - 1] = SaveGame.Data;
            RefreshSlotText(slot - 1);
            launchLabel.text = "Loading…";
            profileNotice.text = "Profile saved.";
            yield return PlaySaveAnimation();
            LoadProfileScene(scene);
        }

        IEnumerator PlaySaveAnimation()
        {
            saveIndicator.enabled = true;
            for (int frame = 0; frame < SaveFrames; frame++)
            {
                saveIndicator.uvRect = new UnityEngine.Rect((float)frame / SaveFrames, 0, 1f / SaveFrames, 1);
                yield return new WaitForSecondsRealtime(SaveFrameTime);
            }
            saveIndicator.enabled = false;
        }

        void LoadProfileScene(string scene)
        {
            loading = true;
            RefreshInput();
            Cursor.visible = false;
            StartCoroutine(FadeIntoLevel(scene));
        }

        IEnumerator FadeIntoLevel(string scene)
        {
            yield return Animate(ExitTime, t => SetBlackout(Mathf.SmoothStep(0f, 1f, t)));
            yield return null;
            SceneTransition.LoadFromMenu(scene, levels);
        }

        void ShowOptions()
        {
            Show("Options", true);
            options = current;
            Label("Heading", options, "Options", 86, HeaderX, 200, 860, 105, Ink);
            HeaderRule(options, 324);
            for (int i = 0; i < categories.Length; i++)
            {
                var next = (GameOptions.Category)i;
                categories[i] = Nav(options, CategoryNames[i], HeaderX, 383 + i * 70, 310, 66, 27, () => ShowCategory(next), true);
            }
            categoryTitle = Label("Category heading", options, "", 43, SettingsX, 380, SettingsWidth, 66, Ink);
            Action(options, "Reset Defaults", "Reset Defaults", SettingsX, 805, 275, () =>
            {
                CancelCapture();
                GameOptions.Reset(category);
                ShowCategory(category);
                optionNotice.text = "Defaults restored.";
            });
            Action(options, "Back", "Back", HeaderX, 805, 145, () => Navigate(() => ShowMain(1)));
            optionNotice = Label("Options notice", options, "", 24, SettingsX, 877, 880, 38, Muted);
            ShowCategory(category);
            Select(categories[(int)category]);
        }

        void ShowCategory(GameOptions.Category next)
        {
            CancelCapture();
            category = next;
            categoryTitle.text = CategoryNames[(int)category];
            optionNotice.text = "";
            if (rows)
                foreach (var control in rows.GetComponentsInChildren<Button>()) navLabels.Remove(control.gameObject);
            Retire(rows);
            dropdowns.Clear();
            rows = Rect("Settings", options, SettingsX, 468, SettingsWidth, 325);
            switch (category)
            {
                case GameOptions.Category.Game:
                    ToggleRow(0, "Camera Shake", "Shake");
                    ToggleRow(1, "Show HUD", "HUD");
                    break;
                case GameOptions.Category.Audio:
                    SliderRow(0, "Master Volume", "Master", 10);
                    SliderRow(1, "Sound Effects", "Sfx", 8);
                    SliderRow(2, "Music", "Music", 7);
                    break;
                case GameOptions.Category.Video:
                    BuildVideo();
                    break;
                case GameOptions.Category.Controller:
                    for (int i = 0; i < GameOptions.ControllerBindings.Length; i++)
                        ControllerRow(i, GameOptions.ControllerBindings[i]);
                    break;
                case GameOptions.Category.Keyboard:
                    for (int i = 0; i < GameOptions.KeyboardBindings.Length; i++)
                        KeyboardRow(i, GameOptions.KeyboardBindings[i]);
                    break;
            }
        }

        RectTransform Row(int index, string label)
        {
            var row = Rect(label, rows, 0, index * 66, SettingsWidth, 66);
            Label("Label", row, label, 28, 0, 0, 310, 66, Muted);
            return row;
        }

        void ToggleRow(int index, string label, string key)
        {
            var row = Row(index, label);
            bool enabled = GameOptions.Get(key, 1) == 1;
            Text caption = null;
            var toggle = ActionControl(row, label, enabled ? "On" : "Off", 516, 0, 128, () =>
            {
                enabled = !enabled;
                GameOptions.Set(key, enabled ? 1 : 0);
                caption.text = enabled ? "On" : "Off";
            });
            caption = toggle.GetComponentInChildren<Text>();
        }

        void SliderRow(int index, string label, string key, int fallback)
        {
            var row = Row(index, label);
            const float width = 238f;
            var surface = Block(label, row, 338, 10, width, 45, Color.clear);
            surface.raycastTarget = true;
            var slider = surface.gameObject.AddComponent<Slider>();
            var track = Block("Track", slider.transform, 0, 22, width, 1.5f, Fade(SliderTrack, 0.52f));
            var fill = Block("Fill", track.transform, 0, 0, width, 1.5f, Fade(Ink, 0.88f));
            Stretch(fill.rectTransform);
            var area = Rect("Handle area", slider.transform, 0, 0, width, 45);
            var handle = Rect("Handle", area, 0, 0, 0, 45);
            handle.anchorMin = Vector2.zero;
            handle.anchorMax = Vector2.up;
            handle.pivot = Vector2.one * 0.5f;
            handle.sizeDelta = Vector2.zero;
            handle.anchoredPosition = Vector2.zero;
            var jewel = Block("Diamond", handle, 0, 0, 9, 9, Ink);
            jewel.rectTransform.anchorMin = jewel.rectTransform.anchorMax = jewel.rectTransform.pivot = Vector2.one * 0.5f;
            jewel.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle;
            slider.targetGraphic = jewel;
            var colors = slider.colors;
            colors.normalColor = Muted;
            colors.highlightedColor = colors.selectedColor = Color.white;
            slider.colors = colors;
            slider.maxValue = 10;
            slider.wholeNumbers = true;
            slider.value = GameOptions.Get(key, fallback);
            var number = Label("Value", row, slider.value.ToString("0"), 27, 605, 0, 41, 65, Ink);
            number.alignment = TextAnchor.MiddleRight;
            slider.onValueChanged.AddListener(value =>
            {
                GameOptions.Set(key, (int)value);
                number.text = value.ToString("0");
            });
        }

        void BuildVideo()
        {
            int mode = Mathf.Clamp(GameOptions.Get("Mode", 0), 0, WindowModes.Length - 1);
            var size = new Vector2Int(GameOptions.Get("Width", Screen.width), GameOptions.Get("Height", Screen.height));
            var sizes = new System.Collections.Generic.List<Vector2Int>(Resolutions);
            if (!sizes.Contains(size)) sizes.Add(size);
            DropDown(Row(0, "Window Mode"), WindowModes, mode, value =>
            {
                mode = value;
                GameOptions.SetDisplay(mode, size.x, size.y);
            });
            DropDown(Row(1, "Resolution"), sizes.ConvertAll(s => $"{s.x} × {s.y}"), sizes.IndexOf(size), value =>
            {
                size = sizes[value];
                GameOptions.SetDisplay(mode, size.x, size.y);
            });
            ToggleRow(2, "VSync", "VSync");
        }

        void ControllerRow(int index, GameOptions.Binding binding)
        {
            var labels = Array.ConvertAll(PadPaths, GameOptions.DisplayBinding);
            var row = Row(index, binding.Label);
            var dropdown = DropDown(row, labels, Array.IndexOf(PadPaths, GameOptions.BindingPath(binding)), null);
            dropdown.onValueChanged.AddListener(value =>
            {
                if (GameOptions.TryBind(binding, PadPaths[value], playerActions))
                    optionNotice.text = "Binding saved.";
                else
                {
                    dropdown.SetValueWithoutNotify(Array.IndexOf(PadPaths, GameOptions.BindingPath(binding)));
                    optionNotice.text = "That button is already assigned.";
                }
            });
        }

        void KeyboardRow(int index, GameOptions.Binding binding)
        {
            var row = Row(index, binding.Label);
            Text caption = null;
            var button = ActionControl(row, binding.Label, GameOptions.DisplayBinding(GameOptions.BindingPath(binding)), 331, 0, 315, () =>
            {
                CancelCapture();
                capture = binding;
                captureLabel = caption;
                captureLabel.text = "Press a key…";
                optionNotice.text = "Esc cancels rebinding.";
                eventSystem.SetSelectedGameObject(null);
            });
            caption = button.GetComponentInChildren<Text>();
        }

        void CancelCapture(string message = "")
        {
            if (!captureLabel) return;
            captureLabel.text = GameOptions.DisplayBinding(GameOptions.BindingPath(capture));
            Select(captureLabel.GetComponentInParent<Button>());
            captureLabel = null;
            optionNotice.text = message;
        }

        Dropdown DropDown(RectTransform row, System.Collections.Generic.IEnumerable<string> labels, int index, Action<int> change)
        {
            var control = DefaultControls.CreateDropdown(new DefaultControls.Resources());
            control.name = row.name + " selection";
            var rect = (RectTransform)control.transform;
            rect.SetParent(row, false);
            Place(rect, 336, 10, 310, 45);
            control.GetComponent<Image>().color = Color.clear;
            var dropdown = control.GetComponent<Dropdown>();
            dropdown.template.GetComponent<Image>().color = Panel;
            dropdown.template.sizeDelta = new Vector2(0, 245);
            dropdown.itemText.rectTransform.parent.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 43);
            dropdown.template.Find("Viewport/Content/Item/Item Background").GetComponent<Image>().color = Panel;
            var check = dropdown.template.Find("Viewport/Content/Item/Item Checkmark").GetComponent<Image>();
            var checkArt = Ornament("Selected choice", check.transform, leftPointerArt, 5, 1, 22, 16.5f);
            check.enabled = false;
            var itemToggle = check.GetComponentInParent<Toggle>(true);
            itemToggle.graphic = checkArt;
            itemToggle.targetGraphic = dropdown.itemText;
            var itemColors = itemToggle.colors;
            itemColors.normalColor = Muted;
            itemColors.selectedColor = itemColors.highlightedColor = Color.white;
            itemToggle.colors = itemColors;
            var itemLabel = dropdown.itemText.rectTransform;
            itemLabel.offsetMin = new Vector2(35f, itemLabel.offsetMin.y);
            foreach (var label in control.GetComponentsInChildren<Text>(true))
            {
                label.font = font;
                label.fontSize = 28;
                label.color = Ink;
                label.verticalOverflow = VerticalWrapMode.Overflow;
            }
            dropdown.targetGraphic = dropdown.captionText;
            var colors = dropdown.colors;
            colors.normalColor = Muted;
            colors.selectedColor = colors.highlightedColor = Color.white;
            dropdown.colors = colors;
            var arrow = control.transform.Find("Arrow");
            arrow.GetComponent<Image>().enabled = false;
            Label("Arrow indicator", arrow, "▾", 20, 0, 0, 20, 20, Muted);
            dropdown.ClearOptions();
            dropdown.AddOptions(new System.Collections.Generic.List<string>(labels));
            dropdown.SetValueWithoutNotify(Mathf.Max(0, index));
            if (change != null) dropdown.onValueChanged.AddListener(value => change(value));
            dropdowns.Add(dropdown);
            return dropdown;
        }

        void ShowQuit()
        {
            if (modal) return;
            mainFocus = eventSystem.currentSelectedGameObject?.GetComponent<Button>();
            screenGroup.interactable = false;
            screenGroup.blocksRaycasts = false;
            var scrim = Block("Quit overlay", layout, 0, 0, 1920, 1080, Fade(Night, 0.17f));
            Stretch(scrim.rectTransform);
            scrim.raycastTarget = true;
            modal = scrim.rectTransform;
            modalGroup = modal.gameObject.AddComponent<CanvasGroup>();
            modalGroup.alpha = 0f;
            modalBox = Rect("Quit dialog", modal, 0, 0, 1920, 1080);
            var box = modalBox;
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
            box.anchoredPosition = Vector2.zero;
            box.localScale = Vector3.one * 0.96f;
            Label("Heading", box, "Quit Game?", 85, HeaderX, 365, 800, 105, Ink);
            HeaderRule(box, 496);
            var back = Action(box, "Back", "Back", HeaderX, 551, 137, CloseQuit);
            Action(box, "Quit", "Quit", 272, 551, 137, Application.Quit);
            Select(back);
            StartCoroutine(AnimateQuit(true));
        }

        void CloseQuit() => StartCoroutine(AnimateQuit(false));

        IEnumerator AnimateQuit(bool opening)
        {
            SetAnimating(true);
            yield return Animate(opening ? ModalInTime : ModalOutTime, t =>
            {
                float amount = opening ? EaseOut(t) : 1f - Mathf.SmoothStep(0f, 1f, t);
                modalGroup.alpha = amount;
                screenGroup.alpha = 1f - amount;
                modalBox.localScale = Vector3.one * Mathf.Lerp(0.96f, 1f, amount);
            });
            if (!opening)
            {
                foreach (var button in modal.GetComponentsInChildren<Button>()) navLabels.Remove(button.gameObject);
                ResetPointers();
                Retire(modal);
                modal = null;
                screenGroup.interactable = true;
                screenGroup.blocksRaycasts = true;
                Select(mainFocus);
            }
            SetAnimating(false);
        }

        void Navigate(Action show) => StartCoroutine(TransitionTo(show));

        IEnumerator TransitionTo(Action show)
        {
            SetAnimating(true);
            float initialShade = shadeAmount;
            yield return Animate(ScreenOutTime, t =>
            {
                float amount = Mathf.SmoothStep(0f, 1f, t);
                screenGroup.alpha = 1f - amount;
                current.anchoredPosition = Vector2.up * (ScreenSlide * amount);
            });
            show();
            screenGroup.alpha = 0f;
            current.anchoredPosition = Vector2.down * ScreenSlide;
            yield return Animate(ScreenInTime, t =>
            {
                float amount = EaseOut(t);
                screenGroup.alpha = amount;
                current.anchoredPosition = Vector2.down * (ScreenSlide * (1f - amount));
                SetShade(Mathf.Lerp(initialShade, shadeTarget, amount));
            });
            SetAnimating(false);
        }

        IEnumerator PlayIntro(RectTransform logo, params Button[] entries)
        {
            SetAnimating(true);
            introPlaying = true;
            var logoGroup = logo.gameObject.AddComponent<CanvasGroup>();
            logoGroup.alpha = 0f;
            var entryGroups = new CanvasGroup[entries.Length];
            for (int i = 0; i < entries.Length; i++)
            {
                entryGroups[i] = entries[i].gameObject.AddComponent<CanvasGroup>();
                entryGroups[i].alpha = 0f;
            }
            yield return Animate(IntroTime, progress =>
            {
                float time = progress * IntroTime;
                SetBlackout(1f - Mathf.SmoothStep(0f, 1f, time / 0.5f));
                logoGroup.alpha = EaseOut(Mathf.InverseLerp(0.08f, 0.50f, time));
                for (int i = 0; i < entryGroups.Length; i++)
                {
                    float start = 0.38f + i * 0.12f;
                    entryGroups[i].alpha = EaseOut(Mathf.InverseLerp(start, start + 0.22f, time));
                }
            });
            introPlaying = false;
            SetAnimating(false);
        }

        static Vector3 LabelCenter(Text label, out float halfWidth)
        {
            var rect = label.rectTransform;
            halfWidth = Mathf.Min(label.preferredWidth, rect.rect.width) * 0.5f;
            var center = rect.rect.center;
            if (label.alignment != TextAnchor.MiddleCenter) center.x = rect.rect.xMin + halfWidth;
            return rect.TransformPoint(center);
        }

        RawImage[] CreateBurst()
        {
            var images = new RawImage[SparkCount + 1];
            for (int i = 0; i < images.Length; i++)
            {
                var image = Ornament(i == 0 ? "Button flash" : "Button spark", burstLayer, softLight, 0, 0, 0, 0);
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
                images[i] = image;
            }
            return images;
        }

        // Keep the burst above both screens while the outgoing button fades away.
        IEnumerator PlayBurst(Text label)
        {
            Vector2 origin = burstLayer.InverseTransformPoint(LabelCenter(label, out float halfWidth));
            float radius = Mathf.Clamp(halfWidth * 1.44f, 90f, 195f);
            var images = availableBursts.Count > 0 ? availableBursts.Dequeue() : CreateBurst();
            foreach (var image in images) image.enabled = true;
            var flash = images[0];
            flash.rectTransform.anchoredPosition = origin;
            flash.rectTransform.sizeDelta = new Vector2(3f, 1.3f) * radius;
            var rays = new Vector2[SparkCount];
            for (int i = 0; i < SparkCount; i++)
            {
                float angle = i * 2.4f;
                float distance = radius * (0.4f + 1.25f * Mathf.Repeat(i * 0.732f, 1f));
                rays[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.72f) * distance;
                images[i + 1].rectTransform.localRotation = Quaternion.Euler(0, 0,
                    Mathf.Atan2(rays[i].y, rays[i].x) * Mathf.Rad2Deg);
            }
            yield return Animate(BurstTime, t =>
            {
                float remaining = 1f - t;
                float decay = remaining * remaining * remaining;
                flash.color = Fade(Ink, 0.72f * decay * remaining * remaining);
                var tint = Fade(Ink, Mathf.Pow(remaining, 1.65f));
                for (int i = 0; i < SparkCount; i++)
                {
                    var spark = images[i + 1];
                    spark.color = tint;
                    spark.rectTransform.anchoredPosition = origin + rays[i] * (1.08f - decay)
                        + Vector2.down * (37.5f * t * t);
                    spark.rectTransform.sizeDelta = new Vector2(6f + rays[i].magnitude * 0.39f * decay, 3f + i % 5);
                }
            });
            foreach (var image in images) image.enabled = false;
            availableBursts.Enqueue(images);
        }

        IEnumerator Press(Button button, Action click)
        {
            if (InputLocked || !button.IsInteractable()) yield break;
            SetAnimating(true);
            pressedButton = button;
            if (navLabels.TryGetValue(button.gameObject, out var label)) StartCoroutine(PlayBurst(label));
            var labels = button.GetComponentsInChildren<Text>();
            var colors = Array.ConvertAll(labels, label => label.color);
            yield return Animate(PressTime, t =>
            {
                float pulse = Mathf.Sin(t * Mathf.PI);
                button.transform.localScale = Vector3.one * (1f - 0.06f * pulse);
                for (int i = 0; i < labels.Length; i++)
                {
                    Color bright = Color.Lerp(colors[i], Ink, pulse);
                    bright.a *= 1f - 0.12f * pulse;
                    labels[i].color = bright;
                }
            });
            button.transform.localScale = Vector3.one;
            for (int i = 0; i < labels.Length; i++) labels[i].color = colors[i];
            pressedButton = null;
            animating = false;
            click();
            RefreshInput();
        }

        static IEnumerator Animate(float duration, Action<float> apply)
        {
            apply(0f);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                apply(Mathf.Clamp01(elapsed / duration));
            }
        }

        static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

        void SetAnimating(bool value)
        {
            animating = value;
            RefreshInput();
        }

        void RefreshInput()
        {
            raycaster.enabled = !InputLocked;
            eventSystem.sendNavigationEvents = !InputLocked;
        }

        void SetShade(float amount)
        {
            shadeAmount = amount;
            shade.color = Fade(Night, 0.57f + amount * 0.55f);
        }

        static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        void SetBlackout(float alpha)
        {
            blackout.color = new Color(0f, 0f, 0f, alpha);
            blackout.enabled = alpha > 0f;
        }

        void Show(string name, bool dim)
        {
            CancelCapture();
            dropdowns.Clear();
            navLabels.Clear();
            ResetPointers();
            Retire(current);
            rows = null;
            current = Rect(name, layout, 0, 0, 1920, 1080);
            screenGroup = current.gameObject.AddComponent<CanvasGroup>();
            shadeTarget = dim ? ShadeOpacity : 0f;
            Cursor.visible = true;
        }

        void ResetPointers()
        {
            if (pointerLeft) Retire(pointerLeft.rectTransform);
            if (pointerRight) Retire(pointerRight.rectTransform);
            pointerLeft = pointerRight = null;
            pointerTarget = null;
            pointerOpacity = 0f;
        }

        Button Nav(Transform parent, string title, float x, float y, float width, float height, int size, Action click, bool smallCaps = false)
        {
            var button = BoxButton(parent, title, x, y, width, height, click);
            string text = smallCaps ? UIBuild.SmallCaps(title, size + 9) : title;
            var label = Label("Label", button.transform, text, size, 48, 0, width - 70, height, Muted);
            TrackTextFocus(button, label);
            return button;
        }

        void TrackTextFocus(Button button, Text label)
        {
            navLabels[button.gameObject] = label;
            var hover = button.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ =>
            {
                if (!InputLocked && button.IsInteractable()) Select(button);
            });
            hover.triggers.Add(enter);
        }

        void HeaderRule(Transform parent, float y)
        {
            var rule = Ornament("Heading divider", parent, divider, HeaderX + 13f, y, 422, 21);
            rule.color = Fade(Ink, 0.78f);
        }

        static RawImage Ornament(string name, Transform parent, Texture2D texture, float x, float y, float width, float height)
        {
            var image = Rect(name, parent, x, y, width, height).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        Button Action(Transform parent, string name, string title, float x, float y, float width, Action click)
        {
            var button = BoxButton(parent, name, x, y, width, 66, click);
            var label = Label("Label", button.transform, title, 30, 42, 0, width - 42, 66, Muted);
            TrackTextFocus(button, label);
            return button;
        }

        Button ActionControl(Transform parent, string name, string title, float x, float y, float width, Action click)
        {
            var button = BoxButton(parent, name + " control", x, y, width, 66, click);
            var label = Label("Label", button.transform, title, 28, 6, 0, width - 12, 66, Muted);
            label.alignment = TextAnchor.MiddleCenter;
            TrackTextFocus(button, label);
            return button;
        }

        Button BoxButton(Transform parent, string name, float x, float y, float width, float height, Action click)
        {
            var image = Block(name, parent, x, y, width, height, Color.clear);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => StartCoroutine(Press(button, click)));
            return button;
        }

        Text Label(string name, Transform parent, string value, int size, float x, float y, float width, float height, Color color, bool fit = false)
        {
            var label = UIBuild.MakeText(name, parent, font, size, color);
            label.text = value;
            label.alignment = TextAnchor.MiddleLeft;
            if (fit)
            {
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 24;
                label.resizeTextMaxSize = size;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            Place(label.rectTransform, x, y, width, height);
            return label;
        }

        void Select(Selectable control)
        {
            eventSystem.SetSelectedGameObject(control ? control.gameObject : null);
        }

        static Image Block(string name, Transform parent, float x, float y, float width, float height, Color color)
        {
            var image = Rect(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            Place(rect, x, y, width, height);
            return rect;
        }

        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static void Retire(RectTransform rect)
        {
            if (!rect) return;
            rect.gameObject.SetActive(false);
            Destroy(rect.gameObject);
        }

        static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out var color);
            return color;
        }
    }
}
