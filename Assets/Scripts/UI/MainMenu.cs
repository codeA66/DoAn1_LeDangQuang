using System;
using LuHanh.Core;
using LuHanh.Level;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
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
        readonly Button[] categories = new Button[CategoryNames.Length];
        readonly System.Collections.Generic.List<Dropdown> dropdowns = new();
        RectTransform layout, current, options, rows, modal;
        Image shade;
        EventSystem eventSystem;
        Text profileNotice, optionNotice, launchLabel, categoryTitle, captureLabel;
        Button launch, mainFocus;
        GameOptions.Binding capture;
        GameOptions.Category category = GameOptions.Category.Audio;
        int selectedSlot;
        bool loading;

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
            gameObject.AddComponent<GraphicRaycaster>();
            var art = Rect("Backdrop", transform, 0, 0, 1920, 1080).gameObject.AddComponent<RawImage>();
            art.texture = backdrop;
            art.raycastTarget = false;
            var fitter = art.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = (float)backdrop.width / backdrop.height;
            shade = Block("Submenu shade", transform, 0, 0, 1920, 1080, new Color(0.056f, 0.043f, 0.087f, 0.65f));
            Stretch(shade.rectTransform);
            layout = Rect("Menu Layout", transform, 0, 0, 1920, 1080);
            layout.pivot = layout.anchorMin = layout.anchorMax = new Vector2(0.5f, 0.5f);
            layout.anchoredPosition = Vector2.zero;
            ShowMain();
        }

        readonly System.Collections.Generic.Dictionary<GameObject, Text> navLabels = new();
        Image pointerLeft, pointerRight;

        // Duong ke manh + hinh thoi giua (tam cho hoa van ve tay).
        void Ornament(Transform parent, float y, float width)
        {
            Block("Rule", parent, (1920f - width) * 0.5f, y, width, 2, new Color(Ink.r, Ink.g, Ink.b, 0.7f));
            var gem = Block("Gem", parent, 952, y - 7, 16, 16, Ink);
            gem.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        // Mui hoa van hai ben muc dang chon (cho orn_pointer_left/right trong PROMPT_VE_UI.md).
        void UpdatePointers()
        {
            var selected = eventSystem ? eventSystem.currentSelectedGameObject : null;
            bool show = selected && navLabels.TryGetValue(selected, out var label) && label;
            if (!pointerLeft) pointerLeft = MakePointer("Pointer left");
            if (!pointerRight) pointerRight = MakePointer("Pointer right");
            pointerLeft.enabled = pointerRight.enabled = show;
            foreach (var pair in navLabels)
                if (pair.Value) pair.Value.color = pair.Key == selected ? Ink : Muted;
            if (!show) return;
            label = navLabels[selected];
            float half = label.preferredWidth * 0.5f + 34f;
            var anchor = (RectTransform)selected.transform;
            pointerLeft.rectTransform.position = anchor.TransformPoint(anchor.rect.center + new Vector2(-half, 0f));
            pointerRight.rectTransform.position = anchor.TransformPoint(anchor.rect.center + new Vector2(half, 0f));
        }

        Image MakePointer(string name)
        {
            var img = Block(name, transform, 0, 0, 14, 14, Ink);
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            img.raycastTarget = false;
            return img;
        }

        void LateUpdate() => UpdatePointers();

        void Update()
        {
            if (loading) return;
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
            else if (current.name != "Main") ShowMain();
        }

        void ShowMain(int focus = 0)
        {
            Show("Main", false);
            // Kieu Hollow Knight: logo can giua o phan tren, duong ke + hinh thoi tren/duoi (cho hoa van
            // menu_logo_frame trong PROMPT_VE_UI.md), cac muc can giua tu ~56% chieu cao, cach nhau ~70 px.
            var title = Label("Title", current, "Shadow Knight", 128, 260, 205, 1400, 170, Ink);
            title.alignment = TextAnchor.MiddleCenter;
            Ornament(current, 185, 760);
            Ornament(current, 395, 520);
            var start = Nav(current, "Start Game", 660, 590, 600, 64, 42, ShowProfiles);
            var settings = Nav(current, "Options", 660, 660, 600, 64, 42, ShowOptions);
            var quit = Nav(current, "Quit Game", 660, 730, 600, 64, 42, ShowQuit);
            Select(focus == 1 ? settings : focus == 2 ? quit : start);
        }

        void ShowProfiles()
        {
            Show("Profiles", true);
            Label("Heading", current, "Select Profile", 88, 95, 134, 860, 105, Ink);
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                int slot = i + 1;
                slotStates[i] = SaveGame.ReadSlot(slot, out profiles[i]);
                var state = slotStates[i];
                var profile = profiles[i];
                var cell = BoxButton(current, $"Profile {slot}", 95 + (i % 2) * 431, 266 + (i / 2) * 181,
                    413, 164, () => PickSlot(index), Panel);
                slots[i] = cell;
                string scene = profile?.checkpointScene;
                if (string.IsNullOrEmpty(scene)) scene = levels.Get(0).sceneName;
                string title = state switch
                {
                    SaveGame.SlotState.Ready => levels.Get(levels.IndexOf(scene))?.title ?? scene,
                    SaveGame.SlotState.Unreadable => "Save Unavailable",
                    _ => "New Game"
                };
                string detail = state switch
                {
                    SaveGame.SlotState.Ready => $"{profile.shards} Shards",
                    SaveGame.SlotState.Unreadable => "Unable to read save",
                    _ => "Empty slot"
                };
                Label("Slot number", cell.transform, $"Profile {slot}", 24, 23, 20, 362, 34, Muted);
                Label("Slot title", cell.transform, title, 35, 23, 58, 365, 49, Ink, true);
                Label("Slot detail", cell.transform, detail, 25, 23, 112, 362, 31, Muted);
            }
            launch = Action(current, "Launch Profile", "", 95, 640, 180, LaunchProfile, Selected);
            launchLabel = launch.GetComponentInChildren<Text>();
            Action(current, "Back", "Back", 293, 640, 116, () => ShowMain());
            profileNotice = Label("Profile notice", current, "", 24, 95, 724, 900, 36, Muted);
            PickSlot(selectedSlot);
            Select(slots[selectedSlot]);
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
            if (!SaveGame.TryOpenSlot(selectedSlot + 1, state))
            {
                profileNotice.text = "Unable to open this profile.";
                return;
            }
            loading = true;
            Cursor.visible = false;
            SceneManager.LoadSceneAsync(scene);
        }

        void ShowOptions()
        {
            Show("Options", true);
            options = current;
            Label("Heading", options, "Options", 88, 95, 134, 860, 105, Ink);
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
            Action(options, "Back", "Back", 669, 755, 115, () => ShowMain(1));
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
            var toggle = ActionControl(row, label, enabled ? "On" : "Off", 707, 10, 136, () => { });
            var caption = toggle.GetComponentInChildren<Text>();
            toggle.onClick.AddListener(() =>
            {
                enabled = !enabled;
                GameOptions.Set(key, enabled ? 1 : 0);
                caption.text = enabled ? "On" : "Off";
            });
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
            var box = Block("Quit dialog", modal, 0, 0, 633, 318, Panel).rectTransform;
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
            box.anchoredPosition = Vector2.zero;
            Label("Heading", box, "Quit Game?", 51, 40, 35, 545, 71, Ink);
            Label("Description", box, "Return to the desktop.", 32, 40, 111, 550, 49, Muted);
            Action(box, "Quit", "Quit", 40, 205, 130, Application.Quit, Selected);
            Select(Action(box, "Back", "Back", 187, 205, 130, CloseQuit));
        }

        void CloseQuit()
        {
            Retire(modal);
            modal = null;
            var group = current.GetComponent<CanvasGroup>();
            group.interactable = true;
            group.blocksRaycasts = true;
            Select(mainFocus);
        }

        void Show(string name, bool dim)
        {
            CancelCapture();
            dropdowns.Clear();
            navLabels.Clear();
            Retire(current);
            rows = null;
            current = Rect(name, layout, 0, 0, 1920, 1080);
            current.gameObject.AddComponent<CanvasGroup>();
            shade.enabled = dim;
            Cursor.visible = true;
        }

        Button Nav(Transform parent, string title, float x, float y, float width, float height, int size, Action click)
        {
            var button = BoxButton(parent, title, x, y, width, height, click, Clear);
            // Muc menu kieu Hollow Knight: khong nen hop, chu can giua; muc dang chon co mui hoa van hai ben.
            var colors = button.colors;
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = Clear;
            button.colors = colors;
            var label = Label("Label", button.transform, title, size, 0, 0, width, height, Ink);
            label.alignment = TextAnchor.MiddleCenter;
            navLabels[button.gameObject] = label;
            return button;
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

        static Button BoxButton(Transform parent, string name, float x, float y, float width, float height, Action click, Color color)
        {
            var image = Block(name, parent, x, y, width, height, color);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            SetButtonBackground(button, color);
            button.onClick.AddListener(() => click());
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
