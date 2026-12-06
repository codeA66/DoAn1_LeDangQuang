using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using LuHanh.Player;

[InitializeOnLoad]
internal static class TravelerIdleReview
{
    private const string MenuPath = "Tools/Preview Player/Idle tay không";
    private const string ImagePath = "Assets/Editor/TravelerIdleReview/IdleReviewSheet.png";
    private const string SessionKey = "LuHanh.TravelerIdleReview";
    private static Texture2D texture;
    private static Sprite preview;
    private static SpriteRenderer target;
    private static Sprite original;

    static TravelerIdleReview()
    {
        RenderPipelineManager.beginCameraRendering += Show;
        RenderPipelineManager.endCameraRendering += Restore;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        bool enabled = !SessionState.GetBool(SessionKey, false);
        SessionState.SetBool(SessionKey, enabled);
        if (enabled && !EditorApplication.isPlayingOrWillChangePlaymode)
            EditorApplication.isPlaying = true;
    }

    [MenuItem(MenuPath, true)]
    private static bool ValidateToggle()
    {
        Menu.SetChecked(MenuPath, SessionState.GetBool(SessionKey, false));
        return true;
    }

    private static void Show(ScriptableRenderContext context, Camera camera)
    {
        if (!Application.isPlaying || camera.cameraType != CameraType.Game ||
            camera != Camera.main || !SessionState.GetBool(SessionKey, false) || target)
            return;

        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        SpriteRenderer visual = player ? player.transform.Find("Visual")?.GetComponent<SpriteRenderer>() : null;
        if (!visual || !visual.sprite || !LoadPreview())
            return;

        target = visual;
        original = visual.sprite;
        visual.sprite = preview;
    }

    private static bool LoadPreview()
    {
        if (preview)
            return true;

        texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.HideAndDontSave;
        if (!texture.LoadImage(File.ReadAllBytes(ImagePath), true))
        {
            Object.Destroy(texture);
            texture = null;
            return false;
        }

        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        // PNG idle alpha bounds: x 39..365, y 50..708 from the top.
        // Anchor at the midpoint between boots. Match the current 144 px / 80.38835 PPU idle.
        Rect rect = new Rect(34, texture.height - 713, 337, 668);
        Vector2 pivot = new Vector2((224f - 34f) / 337f, (713f - 708f) / 668f);
        float ppu = 659f * 80.38835f / 144f;
        preview = Sprite.Create(texture, rect, pivot, ppu, 0, SpriteMeshType.FullRect);
        preview.hideFlags = HideFlags.HideAndDontSave;
        return true;
    }

    private static void Restore(ScriptableRenderContext context, Camera camera)
    {
        if (camera == Camera.main)
            RestoreSprite();
    }

    private static void RestoreSprite()
    {
        if (target)
            target.sprite = original;
        target = null;
        original = null;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingPlayMode)
            return;

        RestoreSprite();
        SessionState.SetBool(SessionKey, false);
        if (preview)
            Object.DestroyImmediate(preview);
        if (texture)
            Object.DestroyImmediate(texture);
        preview = null;
        texture = null;
    }
}
