using System;
using System.Collections;
using System.Collections.Generic;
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
        [SerializeField] AudioClip moveClip, confirmClip, backClip;

        const int SaveFrames = 8;
        const float SaveFrameTime = 1f / 14f;
        const float FocusTime = 0.16f;
        const float PressTime = 0.10f;
        const float BurstTime = 0.66f;
        const int SparkCount = 46;
        const float GlowTime = 0.18f;
        const float ConfirmTime = 0.32f;
        const float Impact = 0.42f;
        const float ScreenFadeTime = 0.35f;
        const float ScreenOutTime = ScreenFadeTime * 0.6f;
        const float PageTime = 0.48f;
        const float IntroTime = 1.6f;
        const float ExitTime = 0.45f;
        const float ScreenSlide = 18f;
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
        readonly RawImage[] bottomRules = new RawImage[SaveGame.SlotCount];
        readonly Button[] home = new Button[3];
        readonly Vector2[] homeRest = new Vector2[3];
        readonly Dictionary<GameObject, RawImage> underlines = new();
        AudioSource menuAudio;
        GameObject lastFocus;
        PageMotion page, dialog;
        bool canReverse, reverseRequested;
        readonly Button[] categories = new Button[CategoryNames.Length];
        readonly List<Dropdown> dropdowns = new();
        readonly RawImage[] motes = new RawImage[16];
        RawImage fog, shade;
        RectTransform burstLayer;
        readonly Queue<RawImage[]> availableBursts = new();
        Texture2D softLight, shadeMask, taperedRule, inkRing;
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
            if (moveClip || confirmClip || backClip)
            {
                menuAudio = camera.gameObject.AddComponent<AudioSource>();
                menuAudio.playOnAwake = false;
            }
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
            taperedRule = BuildMask("Feathered stroke", 128, 2, (x, _) => Mathf.Clamp01(Mathf.Sin(Mathf.PI * x)));
            inkRing = BuildMask("Broken ink ring", 256, 256, (x, y) =>
            {
                float dx = x - 0.5f, dy = y - 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Repeat(Mathf.Atan2(dy, dx) + 0.8f, Mathf.PI * 2f);
                float outer = Mathf.Clamp01(1.3f - Mathf.Abs(r - 0.48f) * 210f);
                float inner = Mathf.Clamp01(1.6f - Mathf.Abs(r - 0.454f) * 180f);
                return Mathf.Max(outer * Step(0f, 0.24f, a) * (1f - Step(5.63f, 5.87f, a)),
                    inner * Step(1.8f, 2.1f, a) * (1f - Step(4f, 4.3f, a)) * 0.85f);
            });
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
            Destroy(inkRing);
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

        readonly Dictionary<GameObject, Text> navLabels = new();
        RawImage pointerLeft, pointerRight, saveIndicator;
        GameObject pointerTarget;
        Button pressedButton;
        Vector2 leftOrigin, rightOrigin, leftPosition, rightPosition;
        float pointerProgress, pointerOpacity;

        void UpdatePointers()
        {
            var selected = eventSystem.currentSelectedGameObject;
            if (lastFocus != selected && selected && !captureLabel) PlaySound(moveClip, 0.06f);
            lastFocus = selected;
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

            foreach (var pair in underlines)
            {
                var line = pair.Value;
                float target = focusVisible && pair.Key == selected && !introPlaying ? 1f : 0f;
                if (line.color.a == target) continue;
                float glow = Mathf.MoveTowards(line.color.a, target, dt / GlowTime);
                var text = navLabels[pair.Key];
                float width = Mathf.Min(text.preferredWidth, text.rectTransform.rect.width);
                line.rectTransform.sizeDelta = new Vector2(width * EaseOut(glow), 1.6f);
                line.rectTransform.anchoredPosition = new Vector2(width * 0.5f, -text.fontSize * 0.62f);
                line.color = Fade(Ink, glow);
            }
            Text label = null;
            bool show = focusVisible && !introPlaying && (!animating || pressedButton) && selected && navLabels.TryGetValue(selected, out label);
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

        void PlaySound(AudioClip clip, float variation = 0f)
        {
            if (InputLocked || !clip || !menuAudio) return;
            // GameOptions already applies Master to the listener.
            menuAudio.pitch = variation > 0 ? UnityEngine.Random.Range(1f - variation, 1f + variation) : 1f;
            menuAudio.PlayOneShot(clip, GameOptions.SfxVolume);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            bool back = keyboard?.escapeKey.wasPressedThisFrame == true || Gamepad.current?.buttonEast.wasPressedThisFrame == true;
            if (InputLocked)
            {
                if (canReverse && back) reverseRequested = true;
                return;
            }
            if (captureLabel)
            {
                if (back || keyboard?.tabKey.wasPressedThisFrame == true)
                {
                    PlaySound(backClip);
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
            if (!back || (!modal && current.name == "Main")) return;
            PlaySound(backClip);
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
            home[0] = start;
            home[1] = settings;
            home[2] = quit;
            page.Track(logo, 0.04f, 0.75f, ScreenSlide * 0.5f);
            for (int i = 0; i < home.Length; i++)
            {
                homeRest[i] = ((RectTransform)home[i].transform).anchoredPosition;
                page.Track(home[i].transform, 0.16f + i * 0.095f, 0.71f + i * 0.095f);
            }
            Select(home[focus]);
            if (intro) StartCoroutine(PlayIntro());
        }

        void ShowProfiles()
        {
            Show("Profiles", true);
            page.Heading(Label("Heading", current, "Select Profile", 83, HeaderX, 208, 860, 104, Ink));
            HeaderRule(current, 337);
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                int slot = i + 1;
                slotStates[i] = SaveGame.ReadSlot(slot, out profiles[i]);
                var cell = BoxButton(current, $"Profile {slot}", HeaderX + (i % 2) * 505, 388 + (i / 2) * 166,
                    455, 146, () => PickSlot(index));
                slots[i] = cell;
                page.Row(cell.transform, i, slots.Length);
                slotGlows[i] = Ornament("Profile glow", cell.transform, taperedRule, 0, 4, 455, 138);
                slotRules[i] = Ornament("Profile top", cell.transform, taperedRule, 0, 3, 455, 1.5f);
                bottomRules[i] = Ornament("Profile bottom", cell.transform, taperedRule, 0, 141, 455, 1.5f);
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
            page.Track(launch.transform, 0.40f, 0.93f);
            page.Back(Action(current, "Back", "Back", 360, 782, 140, () => Navigate(() => ShowMain())));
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
                slotGlows[i].color = Fade(Ink, i == index ? 0.1f : 0f);
                slotRules[i].color = bottomRules[i].color = Fade(Ink, i == index ? 0.60f : 0f);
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
            page.Heading(Label("Heading", options, "Options", 86, HeaderX, 200, 860, 105, Ink));
            HeaderRule(options, 324);
            for (int i = 0; i < categories.Length; i++)
            {
                var next = (GameOptions.Category)i;
                categories[i] = Nav(options, CategoryNames[i], HeaderX, 383 + i * 70, 310, 66, 27, () => ShowCategory(next), true);
                page.Row(categories[i].transform, i, categories.Length);
            }
            categoryTitle = Label("Category heading", options, "", 43, SettingsX, 380, SettingsWidth, 66, Ink);
            page.Track(categoryTitle.transform, 0.16f, 0.63f);
            var reset = Action(options, "Reset Defaults", "Reset Defaults", SettingsX, 805, 275, () =>
            {
                CancelCapture();
                GameOptions.Reset(category);
                ShowCategory(category);
                optionNotice.text = "Defaults restored.";
            });
            page.Track(reset.transform, 0.4f, 0.93f);
            page.Back(Action(options, "Back", "Back", HeaderX, 805, 145, () => Navigate(() => ShowMain(1))));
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
            {
                page.ForgetRows(rows);
                foreach (var control in rows.GetComponentsInChildren<Button>()) navLabels.Remove(control.gameObject);
            }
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
            for (int i = 0; i < rows.childCount; i++) page.Row(rows.GetChild(i), i, rows.childCount);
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
                PlaySound(confirmClip, 0.04f);
                number.text = value.ToString("0");
            });
        }

        void BuildVideo()
        {
            int mode = Mathf.Clamp(GameOptions.Get("Mode", 0), 0, WindowModes.Length - 1);
            var size = new Vector2Int(GameOptions.Get("Width", Screen.width), GameOptions.Get("Height", Screen.height));
            var sizes = new List<Vector2Int>(Resolutions);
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

        Dropdown DropDown(RectTransform row, IEnumerable<string> labels, int index, Action<int> change)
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
            dropdown.AddOptions(new List<string>(labels));
            dropdown.SetValueWithoutNotify(Mathf.Max(0, index));
            if (change != null) dropdown.onValueChanged.AddListener(value => change(value));
            dropdown.onValueChanged.AddListener(_ => PlaySound(confirmClip, 0.04f));
            dropdowns.Add(dropdown);
            return dropdown;
        }

        static float Step(float start, float end, float t) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, t));

        // Derive every pose from one progress value, so reversing never resets individual rows.
        sealed class PageMotion
        {
            readonly List<(CanvasGroup group, Vector2 rest, float start, float end, float travel)> parts = new();
            public RawImage divider;

            public void Track(Transform item, float start, float end, float travel = ScreenSlide)
            {
                var group = item.gameObject.AddComponent<CanvasGroup>();
                parts.Add((group, ((RectTransform)item).anchoredPosition, start, end, travel));
            }

            public void Heading(Text text) => Track(text.transform, 0.04f, 0.58f, ScreenSlide * 0.5f);
            public void Back(Button button) => Track(button.transform, 0.46f, 1f);
            public void Row(Transform item, int index, int count)
            {
                float delay = 0.23f + 0.3f * index / Mathf.Max(1, count - 1);
                Track(item, delay, delay + 0.47f);
            }

            public void ForgetRows(Transform parent) => parts.RemoveAll(p => p.group.transform.parent == parent);

            public void Draw(float progress)
            {
                foreach (var part in parts)
                {
                    float amount = Step(part.start, part.end, progress);
                    part.group.alpha = amount;
                    ((RectTransform)part.group.transform).anchoredPosition = part.rest + Vector2.down * (part.travel * (1f - amount));
                }
                float reveal = Step(0.12f, 0.81f, progress);
                divider.rectTransform.sizeDelta = new Vector2(422f * reveal, 21f);
                divider.uvRect = new UnityEngine.Rect((1f - reveal) * 0.5f, 0, reveal, 1);
            }
        }

        void ShowQuit()
        {
            if (modal) return;
            mainFocus = home[2];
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
            dialog = new PageMotion();
            dialog.Heading(Label("Heading", box, "Quit Game?", 85, HeaderX, 365, 800, 105, Ink));
            HeaderRule(box, 496);
            var back = Action(box, "Back", "Back", HeaderX, 551, 137, CloseQuit);
            dialog.Back(back);
            var quit = Action(box, "Quit", "Quit", 272, 551, 137, () => StartCoroutine(FadeAndQuit()));
            dialog.Track(quit.transform, 0.23f, 0.70f);
            Select(back);
            StartCoroutine(AnimateQuit(true));
        }

        IEnumerator FadeAndQuit()
        {
            loading = true;
            RefreshInput();
            yield return Animate(ScreenFadeTime, t => SetBlackout(Mathf.SmoothStep(0f, 1f, t)));
            yield return null;
            Application.Quit();
        }

        void CloseQuit() => StartCoroutine(AnimateQuit(false));

        IEnumerator AnimateQuit(bool opening)
        {
            SetAnimating(true);
            float retreat = opening ? 1f : 0f;
            void Draw(float t)
            {
                float amount = Step(0.03f, 0.91f, t);
                modalGroup.alpha = amount;
                screenGroup.alpha = 1f - amount;
                modalBox.localScale = Vector3.one * Mathf.Lerp(0.956f, 1f, amount);
                dialog.Draw(t);
                if (retreat > 0f)
                {
                    retreat = Mathf.MoveTowards(retreat, 0f, Time.unscaledDeltaTime / ScreenOutTime);
                    Retreat(mainFocus, retreat);
                }
            }
            if (opening) yield return Reveal(ScreenFadeTime, Draw);
            else yield return Animate(ScreenOutTime, t => Draw(1f - t));
            if (!opening || reverseRequested)
            {
                foreach (var button in modal.GetComponentsInChildren<Button>())
                {
                    navLabels.Remove(button.gameObject);
                    underlines.Remove(button.gameObject);
                }
                ResetPointers();
                Retire(modal);
                modal = null;
                dialog = null;
                screenGroup.interactable = true;
                screenGroup.blocksRaycasts = true;
                Retreat(mainFocus, 0f);
                Select(mainFocus);
            }
            SetAnimating(false);
        }

        void Navigate(Action show) => StartCoroutine(TransitionTo(show));

        IEnumerator TransitionTo(Action show)
        {
            SetAnimating(true);
            bool fromHome = current.name == "Main";
            float initialShade = shadeAmount;
            yield return Animate(ScreenOutTime, t =>
            {
                if (fromHome)
                {
                    float amount = Mathf.SmoothStep(0f, 1f, t);
                    screenGroup.alpha = 1f - amount;
                    current.anchoredPosition = Vector2.up * (ScreenSlide * amount);
                }
                else
                {
                    page.Draw(1f - t);
                    screenGroup.alpha = 1f - Step(0f, 1f, t);
                }
            });
            show();
            void Draw(float t)
            {
                page.Draw(t);
                screenGroup.alpha = Step(0f, 0.65f, t);
                SetShade(Mathf.Lerp(initialShade, shadeTarget, Step(0f, 0.72f, t)));
            }
            if (fromHome)
            {
                int returnFocus = current == options ? 1 : 0;
                yield return Reveal(PageTime, Draw);
                if (reverseRequested)
                {
                    ShowMain(returnFocus);
                    yield return Animate(PageTime, Draw);
                }
            }
            else yield return Animate(PageTime, Draw);
            SetAnimating(false);
        }

        IEnumerator Reveal(float duration, Action<float> draw)
        {
            canReverse = true;
            reverseRequested = false;
            float progress = 0f;
            draw(0f);
            while (progress < 1f)
            {
                yield return null;
                if (reverseRequested) break;
                progress = Mathf.Min(1f, progress + Time.unscaledDeltaTime / duration);
                draw(progress);
            }
            canReverse = false;
            if (reverseRequested)
                yield return Animate(ScreenOutTime * progress, t => draw(progress * (1f - t)));
        }

        IEnumerator PlayIntro()
        {
            SetAnimating(true);
            introPlaying = true;
            yield return Animate(IntroTime, progress =>
            {
                SetBlackout(1f - Mathf.SmoothStep(0f, 1f, progress));
                page.Draw(progress);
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
            var images = new RawImage[SparkCount + 4];
            for (int i = 0; i < images.Length; i++)
            {
                var image = Ornament(i == 0 ? "Button flash" : "Button spark", burstLayer, softLight, 0, 0, 0, 0);
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
                images[i] = image;
            }
            images[SparkCount + 1].name = "Ink ring";
            images[SparkCount + 1].texture = inkRing;
            images[SparkCount + 2].name = "Glint";
            images[SparkCount + 3].name = "Sweep";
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
            var ring = images[SparkCount + 1];
            var glint = images[SparkCount + 2];
            var sweep = images[SparkCount + 3];
            ring.rectTransform.anchoredPosition = origin;
            bool hasLine = underlines.ContainsKey(label.transform.parent.gameObject);
            float size = label.fontSize;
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
                float release = Mathf.Clamp01(t * BurstTime / (ConfirmTime * (1.7f - Impact)));
                float fade = (1f - release) * (1f - release);
                ring.rectTransform.sizeDelta = Vector2.one * (size * 2f * (0.18f + 2.45f * (1f - fade)));
                ring.rectTransform.localRotation = Quaternion.Euler(0f, 0f, release * 32f);
                ring.color = Fade(Ink, 0.68f * fade);
                float travel = Step(0.04f, 0.74f, release);
                var point = origin + new Vector2(Mathf.Lerp(-halfWidth, halfWidth, travel), -size * 0.62f);
                glint.rectTransform.anchoredPosition = sweep.rectTransform.anchoredPosition = point;
                glint.rectTransform.sizeDelta = new Vector2(5f, 26f);
                sweep.rectTransform.sizeDelta = new Vector2(62f, 5f);
                glint.color = sweep.color = Fade(Ink, hasLine ? Mathf.Sin(Mathf.PI * travel) : 0f);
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

        void Retreat(Button selected, float phase)
        {
            int index = Array.IndexOf(home, selected);
            for (int i = 0; i < home.Length; i++)
            {
                int distance = i - index;
                if (distance == 0) continue;
                float lag = (Mathf.Abs(distance) - 1) * 0.12f;
                float amount = Step(lag, lag + 0.74f, phase);
                var rect = (RectTransform)home[i].transform;
                rect.localScale = Vector3.one * (1f - amount * 0.09f);
                rect.anchoredPosition = homeRest[i] + Vector2.down * (Mathf.Sign(distance) * 6.3f * amount);
                home[i].GetComponent<CanvasGroup>().alpha = 1f - amount * 0.85f;
            }
        }

        IEnumerator Press(Button button, Action click)
        {
            if (InputLocked || !button.IsInteractable()) yield break;
            if (button.name == "Back" || button.name == "Quit") PlaySound(backClip);
            else PlaySound(confirmClip, 0.04f);
            SetAnimating(true);
            pressedButton = button;
            bool homePress = Array.IndexOf(home, button) >= 0;
            navLabels.TryGetValue(button.gameObject, out var label);
            bool burst = false;
            var labels = button.GetComponentsInChildren<Text>();
            var colors = Array.ConvertAll(labels, text => text.color);
            yield return Animate(homePress ? ConfirmTime : PressTime, t =>
            {
                if (homePress) Retreat(button, t);
                if (!burst && label && (!homePress || t >= Impact))
                {
                    burst = true;
                    StartCoroutine(PlayBurst(label));
                }
                float pulse = Mathf.Sin(t * Mathf.PI);
                float squeeze = Step(0f, Impact, t) * (1f - Step(Impact, 0.71f, t));
                float rebound = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(Impact, 1f, t));
                float scale = homePress ? 1f - 0.085f * squeeze + 0.06f * rebound : 1f - 0.06f * pulse;
                button.transform.localScale = Vector3.one * scale;
                for (int i = 0; i < labels.Length; i++)
                {
                    Color bright = Color.Lerp(colors[i], Ink, pulse);
                    if (!homePress) bright.a *= 1f - 0.12f * pulse;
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
            page = new PageMotion();
            navLabels.Clear();
            underlines.Clear();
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
            if (!smallCaps) AddUnderline(button, label);
            return button;
        }

        void AddUnderline(Button button, Text label)
        {
            var line = Ornament("Focus stroke", label.transform, taperedRule, 0, 0, 0, 0);
            line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            line.rectTransform.pivot = Vector2.one * 0.5f;
            line.color = Fade(Ink, 0f);
            underlines.Add(button.gameObject, line);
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
            rule.rectTransform.pivot = new Vector2(0.5f, 1f);
            rule.rectTransform.anchoredPosition += Vector2.right * 211f;
            (dialog ?? page).divider = rule;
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
            AddUnderline(button, label);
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
            image.rectTransform.pivot = Vector2.one * 0.5f;
            image.rectTransform.anchoredPosition += new Vector2(width, -height) * 0.5f;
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
