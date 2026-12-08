using System;
using LuHanh.Player;
using LuHanh.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LuHanh.Core
{
    public static class GameOptions
    {
        public enum Category { Game, Audio, Video, Controller, Keyboard }

        public readonly struct Binding
        {
            public readonly string Label, Action, DefaultPath;
            public Binding(string label, string action, string defaultPath)
            {
                Label = label;
                Action = action;
                DefaultPath = defaultPath;
            }
        }

        public static readonly Binding[] KeyboardBindings =
        {
            new("Move Left", "Move", "<Keyboard>/a"),
            new("Move Right", "Move", "<Keyboard>/d"),
            new("Jump", "Jump", "<Keyboard>/space"),
            new("Attack", "Attack", "<Keyboard>/j"),
            new("Dash", "Dash", "<Keyboard>/leftShift"),
            new("Interact", "Interact", "<Keyboard>/e")
        };

        public static readonly Binding[] ControllerBindings =
        {
            new("Jump", "Jump", "<Gamepad>/buttonSouth"),
            new("Attack", "Attack", "<Gamepad>/buttonWest"),
            new("Dash", "Dash", "<Gamepad>/rightShoulder"),
            new("Interact", "Interact", "<Gamepad>/buttonNorth")
        };

        const string Prefix = "LuHanh.Options.";
        public static bool CameraShake => Get("Shake", 1) == 1;
        public static bool ShowHud => Get("HUD", 1) == 1;
        public static float SfxVolume => Get("Sfx", 8) / 10f;
        public static float MusicVolume => Get("Music", 7) / 10f;

        public static int Get(string key, int fallback) => PlayerPrefs.GetInt(Prefix + key, fallback);

        public static void Set(string key, int value)
        {
            PlayerPrefs.SetInt(Prefix + key, value);
            PlayerPrefs.Save();
            if (key == "Master") ApplyAudio();
            if (key == "VSync") ApplyVSync();
        }

        public static string BindingPath(Binding binding) =>
            PlayerPrefs.GetString(Prefix + binding.DefaultPath, binding.DefaultPath);

        public static bool TryBind(Binding binding, string path, InputActionAsset template)
        {
            var map = template.FindActionMap("Player", true);
            var bindings = binding.DefaultPath.StartsWith("<Keyboard>/", StringComparison.Ordinal)
                ? KeyboardBindings : ControllerBindings;
            foreach (var candidate in bindings)
            {
                if (candidate.DefaultPath != binding.DefaultPath &&
                    string.Equals(BindingPath(candidate), path, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            foreach (var existing in map.bindings)
            {
                if (!string.Equals(existing.path, path, StringComparison.OrdinalIgnoreCase)) continue;
                if (Array.Exists(bindings, candidate => candidate.DefaultPath == existing.path)) continue;
                return false;
            }
            PlayerPrefs.SetString(Prefix + binding.DefaultPath, path);
            PlayerPrefs.Save();
            return true;
        }

        public static void Reset(Category category)
        {
            switch (category)
            {
                case Category.Game:
                    Clear("Shake", "HUD");
                    break;
                case Category.Audio:
                    Clear("Master", "Sfx", "Music");
                    ApplyAudio();
                    break;
                case Category.Video:
                    Clear("Mode", "Width", "Height", "VSync");
                    ApplyVSync();
                    SetDisplay(0, Display.main.systemWidth, Display.main.systemHeight);
                    break;
                case Category.Controller:
                    foreach (var binding in ControllerBindings) Clear(binding.DefaultPath);
                    break;
                case Category.Keyboard:
                    foreach (var binding in KeyboardBindings) Clear(binding.DefaultPath);
                    break;
            }
            PlayerPrefs.Save();
        }

        static void Clear(params string[] keys)
        {
            foreach (string key in keys) PlayerPrefs.DeleteKey(Prefix + key);
        }

        public static void SetDisplay(int mode, int width, int height)
        {
            PlayerPrefs.SetInt(Prefix + "Mode", mode);
            PlayerPrefs.SetInt(Prefix + "Width", width);
            PlayerPrefs.SetInt(Prefix + "Height", height);
            PlayerPrefs.Save();
            ApplyDisplay();
        }

        static void ApplyDisplay()
        {
            int width = Get("Width", 0);
            int height = Get("Height", 0);
            if (width <= 0 || height <= 0) return;
#if !UNITY_EDITOR
            var mode = Get("Mode", 0) switch
            {
                2 => FullScreenMode.Windowed,
                1 => FullScreenMode.FullScreenWindow,
                _ => Application.platform == RuntimePlatform.WindowsPlayer
                    ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow
            };
            Screen.SetResolution(width, height, mode);
#endif
        }

        static void ApplyAudio() => AudioListener.volume = Mathf.Clamp01(Get("Master", 10) / 10f);
        static void ApplyVSync() => QualitySettings.vSyncCount = Get("VSync", 1) == 1 ? 1 : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            ApplyAudio();
            ApplyVSync();
            ApplyDisplay();
            SceneManager.sceneLoaded -= ApplyScene;
            SceneManager.sceneLoaded += ApplyScene;
        }

        static void ApplyScene(Scene scene, LoadSceneMode mode)
        {
            var player = GameObject.FindWithTag("Player");
            if (!player || player.scene != scene) return;
            var input = player.GetComponent<PlayerInput>();
            var map = input ? input.actions.FindActionMap("Player") : null;
            if (map != null)
            {
                ApplyBindings(map, KeyboardBindings);
                ApplyBindings(map, ControllerBindings);
            }
            if (ShowHud) return;
            var healthUi = UnityEngine.Object.FindAnyObjectByType<HealthUI>();
            var canvas = healthUi ? healthUi.GetComponentInParent<Canvas>() : null;
            if (canvas && canvas.gameObject.scene == scene) canvas.enabled = false;
            var currency = UnityEngine.Object.FindAnyObjectByType<ShardPool>();
            if (currency && currency.gameObject.scene == scene) currency.HideHud();
        }

        static void ApplyBindings(InputActionMap map, Binding[] bindings)
        {
            foreach (var binding in bindings)
            {
                string path = BindingPath(binding);
                var action = map.FindAction(binding.Action);
                if (action == null) continue;
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    if (action.bindings[i].path != binding.DefaultPath) continue;
                    if (path != binding.DefaultPath) action.ApplyBindingOverride(i, path);
                    else if (action.bindings[i].overridePath != null) action.RemoveBindingOverride(i);
                    break;
                }
            }
        }

        public static string DisplayBinding(string path)
        {
            return path switch
            {
                "<Gamepad>/buttonSouth" => "A",
                "<Gamepad>/buttonWest" => "X",
                "<Gamepad>/buttonNorth" => "Y",
                "<Gamepad>/buttonEast" => "B",
                "<Gamepad>/rightShoulder" => "RB",
                "<Gamepad>/leftShoulder" => "LB",
                "<Gamepad>/leftTrigger" => "LT",
                "<Gamepad>/rightTrigger" => "RT",
                "<Gamepad>/leftStickPress" => "LS",
                "<Gamepad>/rightStickPress" => "RS",
                _ => InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice)
            };
        }

        public static string InteractPrompt(PlayerInput input)
        {
            var binding = input && input.currentControlScheme == "Gamepad"
                ? ControllerBindings[3] : KeyboardBindings[5];
            return DisplayBinding(BindingPath(binding));
        }
    }
}
