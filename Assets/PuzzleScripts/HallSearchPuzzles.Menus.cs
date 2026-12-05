using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class HallSearchPuzzles
{
    [SerializeField] private Texture2D titleArt;
    [SerializeField] private Font titleFont;

    private enum Menu { Title, Playing, Paused }

    private static readonly Color Ink = new Color32(21, 16, 22, 255);
    private static readonly Color Panel = new Color32(41, 30, 35, 255);
    private static readonly Color Brass = new Color32(161, 111, 63, 255);
    private static readonly Color Parchment = new Color32(247, 225, 178, 255);
    private static readonly Color Dust = new Color32(198, 166, 135, 255);

    private Menu menu = Menu.Title;
    private bool holdingGameplay;
    private bool resetControl;
    private bool pauseSettings;
    private bool previousAudioPause;
    private float previousTimeScale;
    private float heldAt;
    private GUISkin theme;
    private GUIStyle quietTag;
    private GUIStyle raisedTag;
    private GUIStyle smallPrint;
    private GUIStyle heading;
    private GUIStyle creditBody;
    private GUIStyle mainButton;
    private readonly List<Texture2D> themeTextures = new List<Texture2D>();

    private void HoldGameplay()
    {
        if (holdingGameplay)
            return;

        holdingGameplay = true;
        heldAt = Time.unscaledTime;
        previousAudioPause = AudioListener.pause;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    private void ReleaseGameplay()
    {
        if (!holdingGameplay)
            return;

        if (messageUntil > heldAt)
            messageUntil += Time.unscaledTime - heldAt;
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
        holdingGameplay = false;
    }

    private void BeginGame()
    {
        pauseSettings = false;
        HouseAudio.Play(HouseAudio.Cue.Click);
        menu = Menu.Playing;
        ReleaseGameplay();
        houseAudio?.MixRecord(view == View.Parlor, view == View.House, parlorOpen);
    }

    private void TogglePause()
    {
        if (menu == Menu.Title || view == View.Outside)
            return;

        if (menu == Menu.Paused)
        {
            BeginGame();
            return;
        }

        dragged = Item.None;
        draggingClose = false;
        resetControl = true;
        HouseAudio.Play(HouseAudio.Cue.Click);
        menu = Menu.Paused;
        HoldGameplay();
    }


    private void ReturnToTitle()
    {
        HouseAudio.Play(HouseAudio.Cue.Click);
        ReleaseGameplay();
        SceneManager.LoadScene(gameObject.scene.name);
    }

    private bool DrawMenu()
    {
        if (resetControl)
        {
            GUIUtility.hotControl = 0;
            resetControl = false;
        }
        if (menu == Menu.Playing && view != View.Outside)
            return false;

        Matrix4x4 previous = GUI.matrix;
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 580f);
        scale = Mathf.Clamp(scale, .36f, 1.45f);
        var area = new Rect(0, 0, Screen.width / scale, Screen.height / scale);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f)) * previous;
        try
        {
            if (menu == Menu.Title) DrawTitle(area);
            else if (menu == Menu.Paused) DrawPause(area);
            else DrawCredits(area);
        }
        finally
        {
            GUI.matrix = previous;
        }
        return true;
    }

    private void DrawTitle(Rect area)
    {
        Fill(area, Ink);
        float left = area.width * .084f;
        float split = area.width * .51f;
        float top = area.height * .135f;
        var art = new Rect(split, 26, area.width - split - 26, area.height - 52);
        if (titleArt)
        {
            GUI.DrawTexture(art, titleArt, ScaleMode.ScaleAndCrop);
            DrawOutline(art);
        }

        float width = split - left - 18;
        float y = Mathf.Max(top, (area.height - 346f) * .5f);
        Fill(new Rect(left, y, 48, 2), Brass);
        heading.fontSize = 86;
        var title = new GUIContent("BEFORE YOU");
        float titleWidth = heading.CalcSize(title).x;
        heading.fontSize = Mathf.Min(86, Mathf.FloorToInt(86 * width / titleWidth));
        GUI.Label(new Rect(left, y + 19, width, 115), title, heading);
        GUI.Label(new Rect(left + 2, y + 145, width - 8, 56),
            "A house that remembers everyone who enters.", creditBody);
        if (GUI.Button(new Rect(left, y + 233, Mathf.Min(width, 245), 49), "START GAME", mainButton))
            BeginGame();
        GUI.Label(new Rect(left, area.height - 53, width, 26), "WASD  •  CLICK  •  DRAG ITEMS", smallPrint);
    }

    private void DrawPause(Rect area)
    {
        Fill(area, new Color(.05f, .035f, .06f, .78f));

        var panel = new Rect((area.width - 372) * .5f, (area.height - 307) * .5f, 372, 307);
        DrawPlate(panel);
        heading.fontSize = 47;
        if (pauseSettings)
        {
            GUI.Label(new Rect(panel.x + 27, panel.y + 16, 305, 67), "SETTINGS", heading);
            DrawSettingSliders(panel, 94f);
            if (GUI.Button(new Rect(panel.x + 27, panel.y + 242, 318, 38), "Back"))
                pauseSettings = false;
            return;
        }
        GUI.Label(new Rect(panel.x + 27, panel.y + 16, 305, 67), "PAUSED", heading);
        if (GUI.Button(new Rect(panel.x + 27, panel.y + 96, 318, 44), "RESUME   [ESC]", mainButton))
            BeginGame();

        float buttonY = panel.y + 151;
        if (GUI.Button(new Rect(panel.x + 27, buttonY, 318, 38), "Settings"))
            pauseSettings = true;
        buttonY += 47;

        if (GUI.Button(new Rect(panel.x + 27, buttonY, 318, 38), "Return to title"))
            ReturnToTitle();
        GUI.Label(new Rect(panel.x + 27, panel.yMax - 36, 318, 22),
            "WASD MOVE  •  CLICK  •  DRAG ITEMS", smallPrint);
    }

    private void DrawCredits(Rect area)
    {
        Fill(area, Ink);
        float split = area.width * .53f;
        var photograph = new Rect(split, 26, area.width - split - 26, area.height - 52);
        if (outsideArt)
        {
            GUI.DrawTexture(photograph, outsideArt, ScaleMode.ScaleAndCrop);
            DrawOutline(photograph);
        }
        float x = area.width * .078f;
        float width = split - x - 25;
        float y = Mathf.Max(38, (area.height - 480f) * .5f);
        GUI.Label(new Rect(x, y, width, 22), "BEFORE YOU", smallPrint);
        heading.fontSize = 59;
        GUI.Label(new Rect(x, y + 20, width, 86), "THE END", heading);
        GUI.Label(new Rect(x, y + 111, width, 79), message, creditBody);
        Fill(new Rect(x, y + 201, Mathf.Min(276, width), 1), Brass);
        GUI.Label(new Rect(x, y + 218, width, 24), "CREDITS", smallPrint);
        GUI.Label(new Rect(x, y + 249, width, 32), "Game design  /  Kate Scarboro", creditBody);
        GUI.Label(new Rect(x, y + 289, width, 58),
            "Photography  /  Nenad Stojković (CC BY 2.0)\nShane Rounce (CC0)", creditBody);
        GUI.Label(new Rect(x, y + 354, width, 25), "Made with Unity", smallPrint);
        if (GUI.Button(new Rect(x, y + 401, Mathf.Min(230, width), 43), "RETURN TO TITLE", mainButton))
            ReturnToTitle();
    }

    private static void DrawPlate(Rect rect)
    {
        Fill(new Rect(rect.x + 7, rect.y + 10, rect.width, rect.height), new Color(0f, 0f, 0f, .57f));
        Fill(rect, Panel);
        DrawOutline(rect);
        Fill(new Rect(rect.x + 7, rect.y + 7, 9, 2), Brass);
        Fill(new Rect(rect.xMax - 16, rect.yMax - 9, 9, 2), Brass);
    }

    private static void DrawOutline(Rect rect)
    {
        Fill(new Rect(rect.x, rect.y, rect.width, 1), Brass);
        Fill(new Rect(rect.x, rect.yMax - 1, rect.width, 1), Brass);
        Fill(new Rect(rect.x, rect.y, 1, rect.height), Brass);
        Fill(new Rect(rect.xMax - 1, rect.y, 1, rect.height), Brass);
    }

    private void EnsureTheme()
    {
        if (theme)
            return;

        theme = Instantiate(GUI.skin);
        theme.hideFlags = HideFlags.HideAndDontSave;
        var baseTexture = MakeFrame(new Color32(41, 30, 35, 244), new Color32(104, 74, 55, 255));
        var hover = MakeFrame(new Color32(82, 56, 49, 255), Brass);
        var selected = MakeFrame(new Color32(101, 68, 49, 255), Parchment);
        var accent = MakeFrame(new Color32(119, 65, 45, 255), Brass);
        var bar = MakeSliderTrack();
        var handle = MakeFrame(new Color32(161, 111, 63, 255), Parchment);

        ApplyStyle(theme.box, baseTexture, baseTexture, baseTexture, Parchment);
        ApplyStyle(theme.button, baseTexture, hover, selected, Parchment);
        theme.button.fontSize = 14;
        ApplyStyle(theme.horizontalSlider, bar, bar, bar, Parchment);
        theme.horizontalSlider.fixedHeight = 20;
        ApplyStyle(theme.horizontalSliderThumb, handle, selected, accent, Parchment);
        theme.horizontalSliderThumb.fixedWidth = 15;
        theme.horizontalSliderThumb.fixedHeight = 20;
        theme.label.normal.textColor = Parchment;
        theme.label.fontSize = 14;
        quietTag = new GUIStyle(theme.box) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
        raisedTag = new GUIStyle(quietTag);
        ApplyStyle(raisedTag, hover, hover, hover, Parchment);
        smallPrint = new GUIStyle(theme.label) { fontSize = 12, fontStyle = FontStyle.Bold };
        smallPrint.normal.textColor = Dust;
        heading = new GUIStyle(theme.label) { fontSize = 60, fontStyle = FontStyle.Bold };
        if (titleFont)
            heading.font = titleFont;
        creditBody = new GUIStyle(theme.label) { fontSize = 17, wordWrap = true };
        mainButton = new GUIStyle(theme.button) { fontSize = 17, fontStyle = FontStyle.Bold };
        ApplyStyle(mainButton, accent, hover, selected, Parchment);
        BuildQuestStyles();
    }

    private static void ApplyStyle(GUIStyle style, Texture2D normal, Texture2D hover,
        Texture2D active, Color color)
    {
        style.border = new RectOffset(4, 4, 4, 4);
        SetState(style.normal, normal, color);
        SetState(style.hover, hover, color);
        SetState(style.active, active, color);
        SetState(style.focused, hover, color);
        SetState(style.onNormal, normal, color);
        SetState(style.onHover, hover, color);
        SetState(style.onActive, active, color);
        SetState(style.onFocused, hover, color);
    }

    private static void SetState(GUIStyleState state, Texture2D texture, Color color)
    {
        state.background = texture;

    #if UNITY_EDITOR
        state.scaledBackgrounds = new Texture2D[0];
    #endif

        state.textColor = color;
    }

    private Texture2D MakeFrame(Color fill, Color edge)
    {
        const int size = 9;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Point
        };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            texture.SetPixel(x, y, x == 0 || y == 0 || x == size - 1 || y == size - 1 ? edge : fill);
        texture.Apply();
        themeTextures.Add(texture);
        return texture;
    }

    private void DisposeTheme()
    {
        if (theme) Destroy(theme);
        foreach (var texture in themeTextures)
            Destroy(texture);
    }

    private Texture2D MakeSliderTrack()
    {
        var texture = new Texture2D(9, 20, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Point
        };
        texture.SetPixels(new Color[9 * 20]);
        for (int x = 0; x < 9; x++)
        {
            texture.SetPixel(x, 9, Brass);
            texture.SetPixel(x, 10, Brass);
        }
        texture.Apply();
        themeTextures.Add(texture);
        return texture;
    }
}
