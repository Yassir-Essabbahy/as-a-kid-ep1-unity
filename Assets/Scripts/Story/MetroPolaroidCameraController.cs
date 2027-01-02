using AsAKid.Conversation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One live lens on the player camera. The reveal and its interaction colliders share its lifetime.</summary>
[DisallowMultipleComponent]
public sealed class MetroPolaroidCameraController : MonoBehaviour
{
    public static MetroPolaroidCameraController Instance { get; private set; }
    public static bool IsViewfinderOpen => Instance != null && Instance.open;
    public const int CameraOnlyLayer = 7;
    public const int CameraHiddenPropLayer = 8;
    public static int LastClosedFrame { get; private set; } = -100;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        LastClosedFrame = -100;
    }

    public bool IsEquipped { get; private set; }
    public float Zoom { get; private set; } = 1f;
    public bool Locked { get; set; }

    FirstPersonController player;
    Camera lens;
    Transform handheld;
    GameObject reveal, hud, guides, touch, zoomButtons;
    RectTransform aperture, marker;
    readonly RectTransform[] mattes = new RectTransform[4];
    TMP_Text magnification;
    Vector2Int screen;
    bool open, raising, previousOverride;
    int originalMask;
    float originalFov, lift;

    public void EquipCamera(FirstPersonController controller, GameObject model, GameObject contents)
    {
        if (IsEquipped) return;
        Instance = this;
        player = controller;
        lens = player.playerCamera;
        reveal = contents;
        reveal.SetActive(false);
        previousOverride = player.externalZoomOverride;
        originalFov = player.fov;
        originalMask = lens.cullingMask;
        player.externalZoomOverride = true;
        lens.fieldOfView = originalFov;

        handheld = Instantiate(model, lens.transform, false).transform;
        handheld.name = "Handheld camera";
        handheld.localScale = Vector3.one * 1.25f;
        foreach (var r in handheld.GetComponentsInChildren<Renderer>(true))
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        handheld.gameObject.SetActive(true);
        IsEquipped = true;
        BuildFinder();
        PoseCamera();
    }

    public void UnequipCamera()
    {
        if (!IsEquipped) return;
        SetViewfinderOpen(false);
        if (player) player.externalZoomOverride = previousOverride;
        IsEquipped = false;
        if (hud) Destroy(hud);
        if (handheld) Destroy(handheld.gameObject);
        if (Instance == this) Instance = null;
    }

    void OnDisable() => UnequipCamera();

    bool CanUse => !Locked && !ConversationUI.IsAnyActive &&
        (!WaitingPlatformLoopController.Instance || !WaitingPlatformLoopController.Instance.BlocksInteraction) &&
        Time.frameCount > ConversationUI.LastClosedFrame + 2 && Time.timeScale > 0f &&
        (NpcDialogueManager.Instance == null || !NpcDialogueManager.Instance.IsDialogueRunning);

    void Update()
    {
        if (!IsEquipped) return;
        bool input = CanUse;
        if (touch && touch.activeSelf != input) touch.SetActive(input);
        if (!input) return;
        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.F) ||
            Input.GetKeyDown(KeyCode.C) || (open && Input.GetKeyDown(KeyCode.Escape)))
            Toggle();

        if (!open) return;
        float scroll = Input.mouseScrollDelta.y;
        if (scroll != 0f) AdjustZoom(Mathf.Sign(scroll) * .2f);
    }

    void LateUpdate()
    {
        if (!IsEquipped) return;
        if (open)
        {
            float target = Mathf.Atan(Mathf.Tan(originalFov * Mathf.Deg2Rad * .5f) / Zoom) * Mathf.Rad2Deg * 2f;
            lens.fieldOfView = Mathf.Lerp(lens.fieldOfView, target, 1f - Mathf.Exp(-16f * Time.deltaTime));
            // Keep the glass and live train visible without drawing guides across the dialogue.
            bool showMarks = !ConversationUI.IsAnyActive;
            if (aperture.gameObject.activeSelf != showMarks) aperture.gameObject.SetActive(showMarks);
            if (screen.x != Screen.width || screen.y != Screen.height) FitAperture();
            return;
        }
        if (!CanUse) raising = false;
        lift = Mathf.MoveTowards(lift, raising ? 1f : 0f, Time.deltaTime * 5.5f);
        PoseCamera();
        if (raising && lift >= 1f) SetViewfinderOpen(true);
    }

    void PoseCamera()
    {
        float t = Mathf.SmoothStep(0f, 1f, lift);
        float sway = Mathf.Sin(Time.time * (player.IsWalking ? 7f : 1.7f)) * (player.IsWalking ? .004f : .001f);
        handheld.localPosition = Vector3.Lerp(new Vector3(.165f, -.118f + sway, .294f), new Vector3(.026f, -.037f, .192f), t);
        handheld.localRotation = Quaternion.Slerp(Quaternion.Euler(14f, -13f, -6f), Quaternion.identity, t);
    }

    void Toggle()
    {
        if (!CanUse) return;
        if (open || raising) SetViewfinderOpen(false);
        else raising = true;
    }

    public void SetViewfinderOpen(bool value)
    {
        if (!IsEquipped) return;
        raising = false;
        if (open && !value) LastClosedFrame = Time.frameCount;
        open = value;
        if (reveal) reveal.SetActive(open);
        if (handheld) handheld.gameObject.SetActive(!open);
        if (guides) guides.SetActive(open);
        if (zoomButtons) zoomButtons.SetActive(open);
        if (!lens) return;
        lens.cullingMask = open
            ? (originalMask | (1 << CameraOnlyLayer)) & ~(1 << CameraHiddenPropLayer)
            : originalMask;
        if (!open) lens.fieldOfView = originalFov;
        if (open) FitAperture();
        NpcInteractionText.Instance?.ClearPrompt();
        WaitingPlatformLoopController.Instance?.RefreshObjective();
    }

    public void AdjustZoom(float delta)
    {
        if (!open || !CanUse) return;
        Zoom = Mathf.Clamp(Mathf.Round((Zoom + delta) * 10f) / 10f, 1f, 3f);
        UpdateScale();
    }

    void UpdateScale()
    {
        marker.anchoredPosition = new Vector2((Zoom - 2f) * 96f, 1f);
        magnification.SetText("{0:1}x", Zoom);
    }

    // Keep the player's central ray and the centre of the glass coincident on any display.
    void FitAperture()
    {
        screen = new Vector2Int(Screen.width, Screen.height);
        float aspect = screen.x / (float)Mathf.Max(1, screen.y);
        float x = .5f - .46f * Mathf.Min(1f, 4f / (3f * aspect));
        float y = .5f - .46f * Mathf.Min(1f, .75f * aspect);
        SetRect(aperture, x, y, 1 - x, 1 - y);
        SetRect(mattes[0], 0, 0, x, 1);
        SetRect(mattes[1], 1 - x, 0, 1, 1);
        SetRect(mattes[2], x, 0, 1 - x, y);
        SetRect(mattes[3], x, 1 - y, 1 - x, 1);
    }

    void BuildFinder()
    {
        hud = new GameObject("Camera eyepiece", typeof(Canvas), typeof(CanvasScaler));
        hud.transform.SetParent(transform, false);
        var canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -5;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = .75f;
        guides = Rect("Glass", hud.transform).gameObject;
        aperture = Rect("4 x 3", guides.transform);
        for (int i = 0; i < mattes.Length; ++i)
            mattes[i] = Line(guides.transform, "Matte", Color.black, 0, 0, 1, 1);

        Color white = new Color(1f, .98f, .86f, .88f);
        Color faint = new Color(1f, .98f, .86f, .19f);
        Color amber = new Color(1f, .68f, .18f);
        for (int i = 1; i <= 2; ++i)
        {
            float t = i / 3f;
            Line(aperture, "Third", faint, t, 0, t, 1, 1, 0);
            Line(aperture, "Third", faint, 0, t, 1, t, 0, 1);
        }
        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
        {
            float u = .5f + x * .056f, v = .5f + y * .057f;
            Line(aperture, "Focus", white, u, v, u, v, 19, 2).anchoredPosition = new Vector2(-x * 8.5f, 0f);
            Line(aperture, "Focus", white, u, v, u, v, 2, 15).anchoredPosition = new Vector2(0f, -y * 6.5f);
        }
        // The game's centre reticle remains tappable inside the eyepiece.
        var ruler = Line(aperture, "Zoom", white, .5f, .08f, .5f, .08f, 192, 1);
        for (int i = 0; i <= 10; ++i)
        {
            float t = i * .1f;
            Line(ruler, "Stop", white, t, .5f, t, .5f, 2, i % 5 == 0 ? 12 : 6);
        }
        marker = Line(ruler, "Index", amber, .5f, .5f, .5f, .5f, 5, 18);
        magnification = Label(ruler, "", 21f);
        magnification.rectTransform.sizeDelta = new Vector2(0, 30);
        magnification.rectTransform.anchoredPosition = new Vector2(0, -25);
        UpdateScale();
        guides.SetActive(false);

        if (!Story.MobileUIAdapter.IsMobile) return;
        touch = Rect("Lens controls", hud.transform).gameObject;
        var controls = touch.AddComponent<Canvas>();
        controls.overrideSorting = true;
        controls.sortingOrder = 15;
        touch.AddComponent<GraphicRaycaster>();
        touch.AddComponent<Story.SafeAreaHandler>();
        ButtonAt(touch.transform, .72f, "CAM", Toggle);
        zoomButtons = Rect("Zoom controls", touch.transform).gameObject;
        ButtonAt(zoomButtons.transform, .60f, "+", () => AdjustZoom(.2f));
        ButtonAt(zoomButtons.transform, .48f, "-", () => AdjustZoom(-.2f));
        zoomButtons.SetActive(false);
    }

    static RectTransform Rect(string title, Transform parent)
    {
        var rt = new GameObject(title, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        SetRect(rt, 0, 0, 1, 1);
        return rt;
    }

    static void SetRect(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static RectTransform Line(Transform parent, string name, Color color,
        float x0, float y0, float x1, float y1, float width = 0, float height = 0)
    {
        var rt = Rect(name, parent);
        SetRect(rt, x0, y0, x1, y1);
        rt.sizeDelta = new Vector2(width, height);
        var image = rt.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        image.color = color;
        return rt;
    }

    static TMP_Text Label(Transform parent, string value, float size)
    {
        var label = Rect("Mark", parent).gameObject.AddComponent<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.fontSize = size;
        label.text = value;
        return label;
    }

    static TMP_Text ButtonAt(Transform parent, float height, string text, UnityEngine.Events.UnityAction press)
    {
        var rt = Line(parent, "Control", new Color(.1f, .12f, .11f, .78f), .935f, height, .935f, height, 90, 77);
        var image = rt.GetComponent<Image>();
        image.raycastTarget = true;
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(press);
        return Label(rt, text, text.Length > 1 ? 24f : 36f);
    }
}
