using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class UIManager : MonoBehaviour
{
    public static UIManager instance { get; private set; }

    [SerializeField] Canvas titleCanvas, startCanvas, lobbyCanvas, skinCanvas;
    StartScreen startScreen;
    LobbyScreen lobbyScreen;
    SkinSelectionScreen skinScreen;
    TMP_FontAsset font;
    OperatorPortrait portraits;
    Texture2D nebula, launchTexture;
    Action<string, int, bool> beginRound;
    bool ownsFont;

    internal static readonly Color Ink = new Color32(4, 10, 17, 255);
    internal static readonly Color Panel = new Color32(12, 23, 35, 255);
    internal static readonly Color Steel = new Color32(25, 43, 59, 255);
    internal static readonly Color TextColor = new Color32(232, 247, 252, 255);
    internal static readonly Color Muted = new Color32(151, 174, 190, 255);
    internal static readonly Color Cyan = new Color32(0, 255, 255, 255);
    internal static readonly Color Green = new Color32(0, 255, 102, 255);
    internal static readonly Color Alert = new Color32(255, 127, 129, 255);
    internal static readonly Color32[] Palette =
    {
        new Color32(87, 226, 246, 255), new Color32(251, 92, 111, 255), new Color32(250, 212, 83, 255),
        new Color32(102, 143, 245, 255), new Color32(244, 128, 191, 255), new Color32(137, 229, 107, 255),
        new Color32(255, 163, 84, 255), new Color32(191, 148, 247, 255), new Color32(229, 239, 247, 255)
    };
    internal static readonly string[] PaletteNames = { "Cian", "Coral", "Oro", "Azul", "Rosa", "Lima", "Ámbar", "Violeta", "Perla" };
    internal static readonly string[] BotNames = { "NOVA", "CIPHER", "PIXEL", "BYTE", "ECHO" };
    internal static readonly Rect MapPreview = new Rect(533, 188, 685, 408);

    internal string PlayerName { get; private set; }
    internal int ColorIndex { get; private set; }
    internal bool ColorConfirmed { get; private set; }
    internal bool ShowsMap => startCanvas != null && startCanvas.gameObject.activeSelf;
    internal bool IsColorAvailable(int index) => !lobbyScreen.HasAdditionalColor(Palette[index]);

    internal int BotColor(int botIndex)
    {
        for (int i = 0; i < Palette.Length; i++)
        {
            if (i == ColorIndex || !IsColorAvailable(i)) continue;
            if (botIndex-- == 0) return i;
        }
        throw new InvalidOperationException("Faltan colores para el equipo local.");
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this);
            return;
        }
        instance = this;
    }

    internal void Initialize(Action<string, int, bool> onBeginRound)
    {
        beginRound = onBeginRound;
        Font pixel = Resources.Load<Font>("Breach/PixelifySans");
        if (pixel != null)
        {
            font = TMP_FontAsset.CreateFontAsset(pixel);
            ownsFont = font != null;
        }
        if (font == null) font = TMP_Settings.defaultFontAsset;

        portraits = new OperatorPortrait();
        ColorIndex = Mathf.Clamp(PlayerPrefs.GetInt(SkinSelectionScreen.ColorPreference, 0), 0, Palette.Length - 1);
        ColorConfirmed = PlayerPrefs.HasKey(SkinSelectionScreen.ColorPreference);
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject input = new GameObject("Entrada de prepartida");
            input.transform.SetParent(transform, false);
            input.AddComponent<EventSystem>();
            input.AddComponent<InputSystemUIInputModule>();
        }

        TextAsset skyArt = Resources.Load<TextAsset>("Breach/Nebulosa");
        if (skyArt != null)
        {
            nebula = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (!nebula.LoadImage(skyArt.bytes, true))
            {
                Destroy(nebula);
                nebula = null;
            }
        }
        titleCanvas = CreateCanvas("Portada");
        BuildTitleScreen();
        startCanvas = CreateCanvas("Inicio");
        lobbyCanvas = CreateCanvas("Lobby");
        skinCanvas = CreateCanvas("Selección de traje");
        startScreen = startCanvas.gameObject.AddComponent<StartScreen>();
        lobbyScreen = lobbyCanvas.gameObject.AddComponent<LobbyScreen>();
        skinScreen = skinCanvas.gameObject.AddComponent<SkinSelectionScreen>();
        startScreen.Build(this);
        lobbyScreen.Build(this);
        skinScreen.Build(this);
        ShowTitleScreen();
    }

    internal void ShowTitleScreen() => Show(titleCanvas);

    public void ShowStartScreen()
    {
        PlayerName = null;
        Show(startCanvas);
    }

    public void ShowLobbyScreen()
    {
        if (string.IsNullOrEmpty(PlayerName)) { ShowStartScreen(); return; }
        lobbyScreen.RefreshLocalCrew();
        Show(lobbyCanvas);
    }

    public void ShowSkinSelectionScreen()
    {
        if (string.IsNullOrEmpty(PlayerName)) { ShowStartScreen(); return; }
        skinScreen.ShowCurrentColor(ColorIndex);
        Show(skinCanvas);
    }

    void Show(Canvas screen)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        titleCanvas.gameObject.SetActive(screen == titleCanvas);
        startCanvas.gameObject.SetActive(screen == startCanvas);
        lobbyCanvas.gameObject.SetActive(screen == lobbyCanvas);
        skinCanvas.gameObject.SetActive(screen == skinCanvas);
    }

    internal void SetOperator(string alias)
    {
        PlayerName = alias;
        lobbyScreen.ClearAdditionalPlayers();
    }

    internal void ConfirmColor(int index)
    {
        ColorIndex = Mathf.Clamp(index, 0, Palette.Length - 1);
        ColorConfirmed = true;
    }

    internal void BeginRound(bool blackHat)
    {
        if (!ColorConfirmed || string.IsNullOrEmpty(PlayerName)) return;
        Show(null);
        beginRound(PlayerName, ColorIndex, blackHat);
    }

    Canvas CreateCanvas(string objectName)
    {
        var root = new GameObject(objectName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return canvas;
    }

    internal RectTransform Region(Transform parent, string objectName, Rect rect)
    {
        var region = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
        region.SetParent(parent, false);
        region.anchorMin = region.anchorMax = new Vector2(.5f, .5f);
        region.pivot = new Vector2(0, 1);
        var parentRect = ((RectTransform)parent).rect;
        float width = parent.GetComponent<Canvas>() != null ? 1280 : parentRect.width;
        float height = parent.GetComponent<Canvas>() != null ? 720 : parentRect.height;
        region.sizeDelta = rect.size;
        region.anchoredPosition = new Vector2(rect.x - width / 2, height / 2 - rect.y);
        return region;
    }

    internal Image Surface(Transform parent, Rect rect, Color color, string objectName = "Panel")
    {
        var image = Region(parent, objectName, rect).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    internal TextMeshProUGUI Text(Transform parent, Rect rect, string content, float size, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        return Text(Region(parent, content, rect), content, size, color, alignment);
    }

    TextMeshProUGUI Text(RectTransform target, string content, float size, Color color, TextAlignmentOptions alignment)
    {
        var label = target.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = content;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.richText = false;
        label.raycastTarget = false;
        label.overflowMode = TextOverflowModes.Truncate;
        return label;
    }

    internal Button ActionButton(Transform parent, Rect rect, string caption, Color color, Action action)
    {
        Image surface = Surface(parent, rect, color, caption);
        surface.raycastTarget = true;
        var button = surface.gameObject.AddComponent<Button>();
        button.targetGraphic = surface;
        ColorBlock states = button.colors;
        states.highlightedColor = new Color(.85f, .96f, 1f);
        states.pressedColor = new Color(.67f, .79f, .88f);
        states.disabledColor = new Color(.38f, .43f, .49f, .70f);
        button.colors = states;
        Text(surface.transform, new Rect(8, 0, rect.width - 16, rect.height), caption, 21,
            color == Cyan || color == Green ? Ink : TextColor, TextAlignmentOptions.Center);
        button.onClick.AddListener(() => action());
        return button;
    }

    internal TMP_InputField Input(Transform parent, Rect rect, string placeholder, bool secret)
    {
        Image surface = Surface(parent, rect, Ink, placeholder);
        surface.raycastTarget = true;
        var input = surface.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = surface;
        var viewport = Region(surface.transform, "Área visible", new Rect(13, 5, rect.width - 26, rect.height - 10));
        viewport.gameObject.AddComponent<RectMask2D>();
        Rect textRect = new Rect(0, 0, viewport.rect.width, viewport.rect.height);
        input.textViewport = viewport;
        input.textComponent = Text(viewport, textRect, "", 22, TextColor);
        input.placeholder = Text(viewport, textRect, placeholder, 20, Muted);
        input.contentType = secret ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = secret ? 64 : 20;
        input.asteriskChar = '*';
        return input;
    }

    internal Image Avatar(Transform parent, Rect rect, Color color)
    {
        RectTransform root = Region(parent, "Retrato del operador", rect);
        Image body = Surface(root, new Rect(0, 0, rect.width, rect.height), Color.white);
        SetAvatar(body, color);
        body.preserveAspect = true;
        return body;
    }

    internal Sprite Portrait(Color color)
    {
        Color32 match = color;
        for (int i = 0; i < Palette.Length; i++)
            if (Palette[i].Equals(match)) return portraits.Sprites[i];
        return portraits.Sprites[0];
    }

    internal void SetAvatar(Image avatar, Color color)
    {
        avatar.sprite = Portrait(color);
        avatar.color = PaletteContains(color) ? Color.white : color;
    }

    static bool PaletteContains(Color color)
    {
        Color32 match = color;
        foreach (Color32 entry in Palette)
            if (entry.Equals(match)) return true;
        return false;
    }

    internal void SpaceBackdrop(Transform parent, float dim)
    {
        var layer = new GameObject("Nebulosa", typeof(RectTransform), typeof(RawImage));
        var rect = (RectTransform)layer.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var raw = layer.GetComponent<RawImage>();
        raw.texture = nebula;
        raw.color = nebula == null ? Ink : new Color(dim, dim, dim, 1);
        raw.raycastTarget = false;
        if (nebula != null)
        {
            float screenRatio = (float)Screen.width / Mathf.Max(1, Screen.height);
            float artRatio = (float)nebula.width / nebula.height;
            float w = Mathf.Min(1, screenRatio / artRatio);
            float h = Mathf.Min(1, artRatio / screenRatio);
            raw.uvRect = new Rect((1 - w) / 2, (1 - h) / 2, w, h);
        }
    }

    void BuildTitleScreen()
    {
        Transform root = titleCanvas.transform;
        SpaceBackdrop(root, .92f);
        var line = new Color32(113, 245, 255, 255);
        Text(root, new Rect(200, 115, 880, 153), "BREACH", 100, new Color32(209, 255, 255, 255), TextAlignmentOptions.Center);
        Text(root, new Rect(150, 249, 980, 99), "PROTOCOLO CERO", 58, line, TextAlignmentOptions.Center);
        Surface(root, new Rect(470, 367, 340, 2), new Color(.40f, .94f, 1f, .48f));

        RectTransform gateway = Region(root, "Botón de portada", new Rect(410, 422, 460, 122));
        launchTexture = LaunchFrame.Create();
        var frame = gateway.gameObject.AddComponent<RawImage>();
        frame.texture = launchTexture;
        var button = gateway.gameObject.AddComponent<Button>();
        button.targetGraphic = frame;
        button.onClick.AddListener(ShowStartScreen);
        Text(gateway, new Rect(45, 0, 370, 122), "JUGAR   >", 52, TextColor, TextAlignmentOptions.Center);
    }

    internal void Header(Transform parent, string title, string subtitle)
    {
        SpaceBackdrop(parent, .30f);
        Surface(parent, new Rect(62, 60, 42, 4), Cyan);
        Text(parent, new Rect(61, 75, 1155, 71), title, 53, TextColor);
        Text(parent, new Rect(63, 147, 1152, 36), subtitle, 22, Muted);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        portraits?.Dispose();
        if (nebula != null) Destroy(nebula);
        if (launchTexture != null) Destroy(launchTexture);
        if (!ownsFont || font == null) return;
        foreach (Texture2D atlas in font.atlasTextures)
            if (atlas != null) Destroy(atlas);
        Destroy(font.material);
        Destroy(font);
    }
}
