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
        [SerializeField] Texture2D logoFrame;
        [SerializeField] Texture2D divider;
        [SerializeField] Texture2D leftPointerArt;
        [SerializeField] Texture2D rightPointerArt;
        [SerializeField] Texture2D panelCorner;
        [SerializeField] Texture2D saveStrip;

        const int SaveFrames = 8;
        const float SaveFrameTime = 1f / 14f;
        const float FocusTime = 0.16f;
        const float PressTime = 0.10f;
        const float ScreenOutTime = 0.20f;
        const float ScreenInTime = 0.30f;
        const float ModalInTime = 0.24f;
        const float ModalOutTime = 0.18f;
        const float IntroTime = 0.86f;
        const float ExitTime = 0.45f;
        const float ScreenSlide = 14f;
        const float ShadeOpacity = 0.65f;

        // Kieu Hollow Knight (do tu video): don sac trang nga tren den, khong hop sang mau.
        static readonly Color Ink = Hex("#F2EEE4");
        static readonly Color Muted = Hex("#BDB8AE");
        static readonly Color Mint = Hex("#91F2DF");
        static readonly Color Edge = Hex("#5A5650");
        static readonly Color Panel = Hex("#121116");
        static readonly Color Selected = Hex("#2A2824");
        static readonly Color Clear = Color.clear;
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
        readonly Button[] categories = new Button[CategoryNames.Length];
        readonly System.Collections.Generic.List<Dropdown> dropdowns = new();
        readonly Image[] motes = new Image[10];
        RectTransform layout, current, options, rows, modal, modalBox, backdropLayer;
        CanvasGroup screenGroup, modalGroup;
        GraphicRaycaster raycaster;
        Image shade, blackout;
        EventSystem eventSystem;
        Text profileNotice, optionNotice, launchLabel, categoryTitle, captureLabel;
        Button launch, mainFocus;
        GameOptions.Binding capture;
        GameOptions.Category category = GameOptions.Category.Audio;
        int selectedSlot;
        bool loading;
        bool animating;
        bool introPlaying;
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
            art.raycastTarget = false;
            var fitter = art.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = (float)backdrop.width / backdrop.height;
            for (int i = 0; i < motes.Length; i++)
            {
                float size = 2f + i % 3;
                var mote = Block("Dust mote", transform, 0, 0, size, size, Color.white);
                mote.rectTransform.anchoredPosition = Vector2.zero;
                motes[i] = mote;
            }
            shade = Block("Submenu shade", transform, 0, 0, 1920, 1080, Color.white);
            Stretch(shade.rectTransform);
            SetShade(0f);
            layout = Rect("Menu Layout", transform, 0, 0, 1920, 1080);
            layout.pivot = layout.anchorMin = layout.anchorMax = new Vector2(0.5f, 0.5f);
            layout.anchoredPosition = Vector2.zero;
            blackout = Block("Scene blackout", transform, 0, 0, 1920, 1080, Color.white);
            Stretch(blackout.rectTransform);
            SetBlackout(1f);
            ShowMain(intro: true);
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
            bool focusVisible = !loading && !modal;
            float dt = Time.unscaledDeltaTime;
            // Move through the original ivory palette over the same interval as the pointers.
            float colorStep = Vector4.Distance(Ink, Muted) / FocusTime * dt;
            foreach (var pair in navLabels)
            {
                if (pressedButton && pressedButton.gameObject == pair.Key) continue;
                Color goal = focusVisible && pair.Key == selected ? Ink : Muted;
                pair.Value.color = Vector4.MoveTowards(pair.Value.color, goal, colorStep);
            }

            Text label = null;
            bool show = focusVisible && !introPlaying && selected && navLabels.TryGetValue(selected, out label);
            if (show)
            {
                if (!pointerLeft) pointerLeft = MakePointer("Pointer left", leftPointerArt);
                if (!pointerRight) pointerRight = MakePointer("Pointer right", rightPointerArt);
                var item = (RectTransform)selected.transform;
                Vector2 center = current.InverseTransformPoint(item.TransformPoint(item.rect.center));
                float half = label.preferredWidth * 0.5f + 28f + 13f;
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

        RawImage MakePointer(string name, Texture2D art)
        {
            var img = Ornament(name, current, art, 0, 0, 56, 42);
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
                5f * Mathf.Sin(atmosphereTime * 0.32f), 3f * Mathf.Sin(atmosphereTime * 0.24f));
            for (int i = 0; i < motes.Length; i++)
            {
                float height = Mathf.Repeat(i * 0.381f + atmosphereTime * (0.022f + i % 3 * 0.004f), 1f);
                float x = 0.12f + 0.75f * Mathf.Repeat(i * 0.618f, 1f) + 0.018f * Mathf.Sin(i + atmosphereTime * 0.46f);
                var mote = motes[i];
                mote.rectTransform.anchorMin = mote.rectTransform.anchorMax = new Vector2(x, height);
                float alpha = Mathf.Sin(height * Mathf.PI) * (0.07f + i % 3 * 0.03f);
                mote.color = new Color(Ink.r, Ink.g, Ink.b, alpha);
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
            Ornament("Logo frame", logo, logoFrame, 360, 104, 1200, 420);
            var title = Label("Title", logo, "Shadow Knight", 128, 260, 205, 1400, 170, Ink);
            title.alignment = TextAnchor.MiddleCenter;
            var start = Nav(current, "Start Game", 660, 590, 600, 64, 42, () => Navigate(ShowProfiles));
            var settings = Nav(current, "Options", 660, 660, 600, 64, 42, () => Navigate(ShowOptions));
            var quit = Nav(current, "Quit Game", 660, 730, 600, 64, 42, ShowQuit);
            Select(focus == 1 ? settings : focus == 2 ? quit : start);
            if (intro) StartCoroutine(PlayIntro(logo, start, settings, quit));
        }

        void ShowProfiles()
        {
            Show("Profiles", true);
            Label("Heading", current, "Select Profile", 88, 95, 134, 860, 105, Ink);
            Ornament("Profiles divider", current, divider, 95, 222, 700, 35);
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                int slot = i + 1;
                slotStates[i] = SaveGame.ReadSlot(slot, out profiles[i]);
                var cell = BoxButton(current, $"Profile {slot}", 95 + (i % 2) * 431, 266 + (i / 2) * 181,
                    413, 164, () => PickSlot(index), Panel);
                slots[i] = cell;
                Label("Slot number", cell.transform, $"Profile {slot}", 24, 23, 20, 362, 34, Muted);
                slotTitles[i] = Label("Slot title", cell.transform, "", 35, 23, 58, 365, 49, Ink, true);
                slotDetails[i] = Label("Slot detail", cell.transform, "", 25, 23, 112, 362, 31, Muted);
                RefreshSlotText(i);
            }
            launch = Action(current, "Launch Profile", "", 95, 640, 180, LaunchProfile, Selected);
            launchLabel = launch.GetComponentInChildren<Text>();
            Action(current, "Back", "Back", 293, 640, 116, () => Navigate(() => ShowMain()));
            saveIndicator = Ornament("Save indicator", current, saveStrip, 95, 715, 48, 48);
            saveIndicator.enabled = false;
            profileNotice = Label("Profile notice", current, "", 24, 154, 721, 850, 36, Muted);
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
                    slotDetails[index].text = "Empty slot";
                    break;
            }
        }

        void PickSlot(int index)
        {
            selectedSlot = index;
            for (int i = 0; i < slots.Length; i++) SetButtonBackground(slots[i], i == index ? Selected : Panel);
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
            Label("Heading", options, "Options", 88, 95, 134, 860, 105, Ink);
            Ornament("Options divider", options, divider, 95, 222, 700, 35);
            CornerFrame(options, 63, 251, 1250, 653, 84);
            for (int i = 0; i < categories.Length; i++)
            {
                var next = (GameOptions.Category)i;
                categories[i] = Nav(options, CategoryNames[i], 95, 264 + i * 70, 255, 65, 36, () => ShowCategory(next));
            }
            Block("Separator", options, 384, 260, 2, 540, Edge);
            categoryTitle = Label("Category heading", options, "", 48, 419, 257, 840, 66, Ink);
            Action(options, "Reset Defaults", "Reset Defaults", 419, 755, 232, () =>
            {
                CancelCapture();
                GameOptions.Reset(category);
                ShowCategory(category);
                optionNotice.text = "Defaults restored.";
            });
            Action(options, "Back", "Back", 669, 755, 115, () => Navigate(() => ShowMain(1)));
            optionNotice = Label("Options notice", options, "", 24, 419, 831, 880, 38, Muted);
            ShowCategory(category);
            Select(categories[(int)category]);
        }

        void ShowCategory(GameOptions.Category next)
        {
            CancelCapture();
            category = next;
            categoryTitle.text = CategoryNames[(int)category];
            optionNotice.text = "";
            for (int i = 0; i < categories.Length; i++)
                SetButtonBackground(categories[i], i == (int)category ? Selected : Clear);
            Retire(rows);
            dropdowns.Clear();
            rows = Rect("Settings", options, 419, 334, 843, 400);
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
            var row = Rect(label, rows, 0, index * 65, 843, 65);
            Block("Divider", row, 0, 0, 843, 1, Edge);
            Label("Label", row, label, 29, 0, 2, 387, 63, Ink);
            return row;
        }

        void ToggleRow(int index, string label, string key)
        {
            var row = Row(index, label);
            bool enabled = GameOptions.Get(key, 1) == 1;
            Text caption = null;
            var toggle = ActionControl(row, label, enabled ? "On" : "Off", 707, 10, 136, () =>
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
            var slider = Rect(label, row, 457, 10, 338, 45).gameObject.AddComponent<Slider>();
            var track = Block("Track", slider.transform, 0, 18, 338, 9, Edge);
            var fill = Block("Fill", track.transform, 0, 0, 338, 9, Mint);
            Stretch(fill.rectTransform);
            var area = Rect("Handle area", slider.transform, 10, 12, 318, 21);
            var handle = Block("Handle", area, 0, 0, 20, 21, Color.white);
            handle.color = Mint;
            handle.rectTransform.anchorMin = Vector2.zero;
            handle.rectTransform.anchorMax = Vector2.up;
            handle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            handle.rectTransform.sizeDelta = new Vector2(20, 0);
            handle.rectTransform.anchoredPosition = Vector2.zero;
            track.raycastTarget = true;
            handle.raycastTarget = true;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.maxValue = 10;
            slider.wholeNumbers = true;
            slider.value = GameOptions.Get(key, fallback);
            var number = Label("Value", row, slider.value.ToString("0"), 27, 807, 2, 36, 63, Mint);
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
            var button = ActionControl(row, binding.Label, GameOptions.DisplayBinding(GameOptions.BindingPath(binding)), 457, 10, 386, () =>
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
            Place(rect, 457, 10, 386, 45);
            control.GetComponent<Image>().color = Panel;
            var dropdown = control.GetComponent<Dropdown>();
            dropdown.template.GetComponent<Image>().color = Panel;
            dropdown.template.sizeDelta = new Vector2(0, 245);
            dropdown.itemText.rectTransform.parent.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 43);
            dropdown.template.Find("Viewport/Content/Item/Item Background").GetComponent<Image>().color = Panel;
            dropdown.template.Find("Viewport/Content/Item/Item Checkmark").GetComponent<Image>().color = Mint;
            foreach (var label in control.GetComponentsInChildren<Text>(true))
            {
                label.font = font;
                label.fontSize = 28;
                label.color = Ink;
                label.verticalOverflow = VerticalWrapMode.Overflow;
            }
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
            var mainGroup = current.GetComponent<CanvasGroup>();
            mainGroup.interactable = false;
            mainGroup.blocksRaycasts = false;
            var scrim = Block("Quit overlay", transform, 0, 0, 1920, 1080, new Color(0.045f, 0.03f, 0.08f, 0.8f));
            scrim.raycastTarget = true;
            modal = scrim.rectTransform;
            Stretch(modal);
            modalGroup = modal.gameObject.AddComponent<CanvasGroup>();
            modalGroup.alpha = 0f;
            modalBox = Block("Quit dialog", modal, 0, 0, 633, 318, Panel).rectTransform;
            var box = modalBox;
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
            box.anchoredPosition = Vector2.zero;
            box.localScale = Vector3.one * 0.96f;
            CornerFrame(box, 9, 9, 615, 300, 70);
            Label("Heading", box, "Quit Game?", 51, 40, 35, 545, 71, Ink);
            Label("Description", box, "Return to the desktop.", 32, 40, 111, 550, 49, Muted);
            Action(box, "Quit", "Quit", 40, 205, 130, Application.Quit, Selected);
            Select(Action(box, "Back", "Back", 187, 205, 130, CloseQuit));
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
                modalBox.localScale = Vector3.one * Mathf.Lerp(0.96f, 1f, amount);
            });
            if (!opening)
            {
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
            float initialShade = shade.color.a;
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

        IEnumerator Press(Button button, Action click)
        {
            if (InputLocked || !button.IsInteractable()) yield break;
            SetAnimating(true);
            pressedButton = button;
            var labels = button.GetComponentsInChildren<Text>();
            var colors = Array.ConvertAll(labels, label => label.color);
            yield return Animate(PressTime, t =>
            {
                float pulse = Mathf.Sin(t * Mathf.PI);
                button.transform.localScale = Vector3.one * (1f - 0.025f * pulse);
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

        void SetShade(float alpha) => shade.color = new Color(0.056f, 0.043f, 0.087f, alpha);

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
            Retire(current);
            pointerLeft = pointerRight = null;
            pointerTarget = null;
            pointerOpacity = 0f;
            rows = null;
            current = Rect(name, layout, 0, 0, 1920, 1080);
            screenGroup = current.gameObject.AddComponent<CanvasGroup>();
            shadeTarget = dim ? ShadeOpacity : 0f;
            Cursor.visible = true;
        }

        Button Nav(Transform parent, string title, float x, float y, float width, float height, int size, Action click)
        {
            var button = BoxButton(parent, title, x, y, width, height, click, Clear);
            // Muc menu kieu Hollow Knight: khong nen hop, chu can giua; muc dang chon co mui hoa van hai ben.
            var colors = button.colors;
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = Clear;
            button.colors = colors;
            var label = Label("Label", button.transform, title, size, 0, 0, width, height, Muted);
            label.alignment = TextAnchor.MiddleCenter;
            navLabels[button.gameObject] = label;
            var hover = button.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ =>
            {
                if (!InputLocked && button.IsInteractable()) Select(button);
            });
            hover.triggers.Add(enter);
            return button;
        }

        void CornerFrame(Transform parent, float x, float y, float width, float height, float size)
        {
            float right = x + width - size;
            float bottom = y + height - size;
            Corner(parent, x, y, size, 0);
            Corner(parent, x, bottom, size, 90);
            Corner(parent, right, bottom, size, 180);
            Corner(parent, right, y, size, 270);
        }

        void Corner(Transform parent, float x, float y, float size, float angle)
        {
            var rect = Ornament("Panel corner", parent, panelCorner, x, y, size, size).rectTransform;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition += new Vector2(size * 0.5f, -size * 0.5f);
            rect.localRotation = Quaternion.Euler(0, 0, angle);
        }

        static RawImage Ornament(string name, Transform parent, Texture2D texture, float x, float y, float width, float height)
        {
            var image = Rect(name, parent, x, y, width, height).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        Button Action(Transform parent, string name, string title, float x, float y, float width, Action click, Color? color = null)
        {
            var button = BoxButton(parent, name, x, y, width, 66, click, color ?? Panel);
            Label("Label", button.transform, title, 30, 18, 0, width - 18, 66, Ink);
            return button;
        }

        Button ActionControl(Transform parent, string name, string title, float x, float y, float width, Action click)
        {
            var button = BoxButton(parent, name + " control", x, y, width, 45, click, Panel);
            Label("Label", button.transform, title, 27, 13, 0, width - 13, 45, Ink);
            return button;
        }

        Button BoxButton(Transform parent, string name, float x, float y, float width, float height, Action click, Color color)
        {
            var image = Block(name, parent, x, y, width, height, color);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            SetButtonBackground(button, color);
            button.onClick.AddListener(() => StartCoroutine(Press(button, click)));
            return button;
        }

        static void SetButtonBackground(Button button, Color color)
        {
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Hex("#24221F");
            colors.selectedColor = Hex("#2E2B27");
            colors.pressedColor = Hex("#3A3631");
            colors.disabledColor = Hex("#1C1B1F");
            button.colors = colors;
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
            image.color = Color.white;
            image.canvasRenderer.SetColor(color);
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
