using System.Collections;
using System.Collections.Generic;
using AsAKid.Conversation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the equipped Loop 3 retro Polaroid camera, handheld bottom-right viewmodel,
/// 4:3 Unholy-Pepperoni-style viewfinder HUD, zoom, shutter blink, and camera-only layer visibility.
/// </summary>
[DisallowMultipleComponent]
public class MetroPolaroidCameraController : MonoBehaviour
{
    public static MetroPolaroidCameraController Instance { get; private set; }
    public static bool IsViewfinderOpen => Instance != null && Instance._viewfinderOpen;

    public static int CameraOnlyLayer
    {
        get
        {
            int idx = LayerMask.NameToLayer("CameraOnly");
            return idx >= 0 ? idx : 7;
        }
    }

    public static int CameraHiddenPropLayer
    {
        get
        {
            int idx = LayerMask.NameToLayer("CameraHiddenProp");
            return idx >= 0 ? idx : 8;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private const float MinZoom = 1.0f;
    private const float MaxZoom = 3.0f;
    private const float ZoomStep = 0.2f;
    private const int ViewfinderCanvasSortOrder = 18;
    private const int MobileButtonsSortOrder = 22;
    private const int ShutterCanvasSortOrder = 940;

    private bool _equipped = false;
    private bool _viewfinderOpen = false;
    private bool _exitLocked = false;
    private int _shotCount = 1;
    private float _recElapsed = 0f;
    private float _zoomLevel = 1.0f;
    private float _baseFov = 60f;
    private int _baseCullingMask = -1;
    private bool _hasSavedCameraState = false;
    private AudioClip _shutterClickClip;
    private AudioSource _sfxSource;

    private Camera _playerCam;
    private FirstPersonController _fpc;
    private GameObject _handheldRoot;
    private readonly Vector3 _handheldBaseLocalPos = new Vector3(0.30f, -0.19f, 0.42f);
    private float _bobTimer = 0f;

    private readonly List<GameObject> _cameraOnlyRoots = new List<GameObject>();
    private readonly List<Light> _cameraOnlyLights = new List<Light>();
    private readonly Dictionary<GameObject, int> _propOriginalLayers = new Dictionary<GameObject, int>();
    private bool _propsHidden = false;

    // Viewfinder HUD elements
    private GameObject _hudRoot;
    private GameObject _viewfinderPanel;
    private RectTransform _leftMatte;
    private RectTransform _rightMatte;
    private RectTransform _topMatte;
    private RectTransform _bottomMatte;
    private RectTransform _apertureRt;
    private TMP_Text _recText;
    private Image _recDotImage;
    private TMP_Text _shotCounterText;
    private TMP_Text _zoomReadoutText;
    private RectTransform _zoomYellowMarker;
    private float _zoomScaleHalfWidth = 100f;
    private TMP_Text _controlsHintText;
    private TMP_Text _idleEquipHintText;
    private readonly List<Image> _afCornerImages = new List<Image>(9);

    // Mobile control overlay & shutter blink overlay
    private GameObject _mobileButtonsRoot;
    private TMP_Text _mobileToggleLabel;
    private GameObject _mobileZoomControlsRoot;
    private GameObject _shutterRoot;
    private Image _shutterOverlay;
    private Coroutine _shutterCoroutine;
    private int _lastDialogueBlockingFrame = -100;
    private int _lastScreenW = -1;
    private int _lastScreenH = -1;

    private static Sprite _whiteSprite;
    private static Sprite WhiteSprite
    {
        get
        {
            if (_whiteSprite == null)
            {
                Texture2D tex = Texture2D.whiteTexture;
                _whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
            return _whiteSprite;
        }
    }

    public bool IsEquipped => _equipped;
    public int ShotCount => _shotCount;
    public event System.Action OnViewfinderOpened;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        _sfxSource = gameObject.AddComponent<AudioSource>();
        _sfxSource.playOnAwake = false;
        _sfxSource.spatialBlend = 0f;
    }

    private void OnDisable()
    {
        RestoreEverythingOnTeardown();
    }

    private void OnDestroy()
    {
        RestoreEverythingOnTeardown();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void EquipCamera(AudioClip shutterClickClip = null)
    {
        _shutterClickClip = shutterClickClip;
        _equipped = true;
        _exitLocked = false;
        _zoomLevel = 1.0f;
        _recElapsed = 0f;

        ResolvePlayerAndCamera();
        CachePlatformProps();
        BuildHandheldModel();
        EnsureViewfinderHud();

        if (_fpc != null)
        {
            _fpc.externalZoomOverride = true;
        }

        SetViewfinderOpen(false);
        ApplyCameraCullingMask(false);
        CameraOnlyProp.RefreshSceneCameraOnlyProps();
        CameraOnlyProp.NotifyViewfinderStateChanged(false);
    }

    public void UnequipCamera()
    {
        _exitLocked = false;
        _equipped = false;
        SetViewfinderOpen(false);

        if (_fpc != null)
        {
            _fpc.externalZoomOverride = false;
        }

        RestorePlatformPropLayers();
        RestoreCameraState();
        CameraOnlyProp.NotifyViewfinderStateChanged(false);
        DestroyVisualsAndUi();
    }

    public void RegisterCameraOnlyRoot(GameObject root)
    {
        if (root == null) return;
        if (!_cameraOnlyRoots.Contains(root))
        {
            _cameraOnlyRoots.Add(root);
        }

        int targetLayer = CameraOnlyLayer;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t != null)
            {
                t.gameObject.layer = targetLayer;
            }
        }

        foreach (Light l in root.GetComponentsInChildren<Light>(true))
        {
            if (l != null && !_cameraOnlyLights.Contains(l))
            {
                _cameraOnlyLights.Add(l);
                l.enabled = _viewfinderOpen;
            }
        }

        ApplyCameraCullingMask(_viewfinderOpen);
    }

    public void ClearCameraOnlyRoots()
    {
        _cameraOnlyRoots.Clear();
        _cameraOnlyLights.Clear();
    }

    public void SetExitLocked(bool locked)
    {
        _exitLocked = locked;
        if (_mobileButtonsRoot != null && _viewfinderOpen && Story.MobileUIAdapter.IsMobile)
        {
            _mobileButtonsRoot.SetActive(!locked);
        }
        RefreshHintTexts(NpcInteractionText.Instance != null && NpcInteractionText.Instance.IsAimingAtGhost);
    }

    public void SetViewfinderOpen(bool open)
    {
        if (open && !_equipped) return;

        bool wasOpen = _viewfinderOpen;
        _viewfinderOpen = open;
        if (!open)
        {
            _zoomLevel = 1.0f;
        }

        if (_handheldRoot != null)
        {
            _handheldRoot.SetActive(_equipped && !open);
        }

        if (_viewfinderPanel != null)
        {
            _viewfinderPanel.SetActive(_equipped && open);
        }

        if (_idleEquipHintText != null)
        {
            _idleEquipHintText.gameObject.SetActive(_equipped && !open && !Story.MobileUIAdapter.IsMobile);
        }

        if (_mobileButtonsRoot != null)
        {
            bool showMobile = _equipped && Story.MobileUIAdapter.IsMobile && !(open && _exitLocked);
            _mobileButtonsRoot.SetActive(showMobile);
            if (_mobileToggleLabel != null)
            {
                _mobileToggleLabel.text = open ? "EXIT" : "CAM";
            }
            if (_mobileZoomControlsRoot != null)
            {
                _mobileZoomControlsRoot.SetActive(showMobile && open);
            }
        }

        if (open)
        {
            HidePlatformPropsForCamera();
        }
        else
        {
            RestorePlatformPropLayers();
        }

        for (int i = 0; i < _cameraOnlyLights.Count; i++)
        {
            if (_cameraOnlyLights[i] != null)
            {
                _cameraOnlyLights[i].enabled = open;
            }
        }

        ApplyCameraCullingMask(open);
        CameraOnlyProp.NotifyViewfinderStateChanged(open);
        UpdateViewfinderMatteLayout(force: true);

        if (!open && _playerCam != null && _hasSavedCameraState)
        {
            _playerCam.fieldOfView = _baseFov;
        }

        if (open && !wasOpen)
        {
            OnViewfinderOpened?.Invoke();
        }
    }

    private void Update()
    {
        if (!_equipped) return;

        ResolvePlayerAndCamera();

        bool dialogueBlocking = ConversationUI.IsAnyActive ||
                                (NpcDialogueManager.Instance != null && NpcDialogueManager.Instance.IsDialogueRunning) ||
                                MetroFuseBoxPuzzle.IsAnyInspecting ||
                                (Story.MobilePauseMenu.Instance != null && Story.MobilePauseMenu.Instance.isPaused);
        if (dialogueBlocking)
        {
            _lastDialogueBlockingFrame = Time.frameCount;
        }
        bool inputCooldown = dialogueBlocking || Time.frameCount <= _lastDialogueBlockingFrame + 2;

        // Handheld bob when viewfinder is closed
        if (!_viewfinderOpen && _handheldRoot != null && _handheldRoot.activeSelf)
        {
            bool walking = _fpc != null && _fpc.IsWalking && _fpc.playerCanMove;
            _bobTimer = walking ? (_bobTimer + Time.deltaTime * 8.5f) : 0f;
            float bobX = walking ? Mathf.Cos(_bobTimer * 0.5f) * 0.008f : 0f;
            float bobY = walking ? Mathf.Sin(_bobTimer) * 0.008f : Mathf.Sin(Time.time * 1.4f) * 0.002f;
            _handheldRoot.transform.localPosition = _handheldBaseLocalPos + new Vector3(bobX, bobY, 0f);
        }

        // Toggle viewfinder with RMB, F, or C (only when not in dialogue / pause / exit-locked)
        if (!inputCooldown && !_exitLocked)
        {
            bool togglePressed = Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.C);
            if (togglePressed)
            {
                SetViewfinderOpen(!_viewfinderOpen);
            }
        }

        if (!_viewfinderOpen)
        {
            if (_idleEquipHintText != null)
            {
                bool showIdleHint = _equipped && !inputCooldown && !Story.MobileUIAdapter.IsMobile;
                if (_idleEquipHintText.gameObject.activeSelf != showIdleHint)
                    _idleEquipHintText.gameObject.SetActive(showIdleHint);
            }
            return;
        }

        UpdateViewfinderMatteLayout(force: false);

        // Update REC timer + blinking red indicator
        _recElapsed += Time.deltaTime;
        if (_recText != null)
        {
            int mins = Mathf.FloorToInt(_recElapsed / 60f);
            int secs = Mathf.FloorToInt(_recElapsed % 60f);
            _recText.text = $"REC  {mins:00}:{secs:00}";
        }
        if (_recDotImage != null)
        {
            bool blinkOn = (Mathf.FloorToInt(Time.time * 2.0f) % 2) == 0;
            Color dc = _recDotImage.color;
            dc.a = blinkOn ? 1f : 0.15f;
            _recDotImage.color = dc;
        }

        // Zoom via scroll wheel
        if (!inputCooldown)
        {
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                AdjustZoom(Mathf.Sign(scroll) * ZoomStep);
            }
        }

        // Smooth camera FOV zoom while viewfinder is open
        if (_playerCam != null && _hasSavedCameraState)
        {
            float targetFov = _baseFov / Mathf.Clamp(_zoomLevel, MinZoom, MaxZoom);
            _playerCam.fieldOfView = Mathf.Lerp(_playerCam.fieldOfView, targetFov, Time.deltaTime * 12f);
        }

        bool aimingGhost = !inputCooldown &&
                           NpcInteractionText.Instance != null &&
                           NpcInteractionText.Instance.IsAimingAtGhost;

        RefreshHintTexts(aimingGhost);
        UpdateAfReticleColor(aimingGhost);

        // Shutter photo capture (pure black blink) when clicking LMB and not talking to the ghost
        if (!inputCooldown && !_exitLocked && !aimingGhost && Input.GetMouseButtonDown(0))
        {
            bool pointerOverUi = UnityEngine.EventSystems.EventSystem.current != null &&
                                 UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            if (!pointerOverUi || Cursor.lockState == CursorLockMode.Locked)
            {
                TriggerShutterPhoto();
            }
        }
    }

    public void AdjustZoom(float delta)
    {
        _zoomLevel = Mathf.Clamp(Mathf.Round((_zoomLevel + delta) * 10f) / 10f, MinZoom, MaxZoom);
        UpdateZoomVisuals();
    }

    public void TriggerShutterPhoto()
    {
        _shotCount++;
        if (_shotCounterText != null)
        {
            _shotCounterText.text = _shotCount.ToString("D4");
        }

        if (_sfxSource != null && _shutterClickClip != null)
        {
            _sfxSource.pitch = 1.45f;
            _sfxSource.PlayOneShot(_shutterClickClip, 0.55f);
        }

        if (_shutterCoroutine != null)
        {
            StopCoroutine(_shutterCoroutine);
        }
        _shutterCoroutine = StartCoroutine(ShutterBlinkRoutine());
    }

    private IEnumerator ShutterBlinkRoutine()
    {
        if (_shutterRoot == null || _shutterOverlay == null) yield break;
        _shutterRoot.SetActive(true);
        _shutterOverlay.color = Color.black;
        yield return new WaitForSecondsRealtime(0.11f);
        _shutterOverlay.color = new Color(0f, 0f, 0f, 0f);
        _shutterRoot.SetActive(false);
        _shutterCoroutine = null;
    }

    private void ResolvePlayerAndCamera()
    {
        if (_fpc == null)
        {
            _fpc = FirstPersonController.ActiveInstance ?? FindAnyObjectByType<FirstPersonController>();
        }
        if (_playerCam == null)
        {
            if (_fpc != null && _fpc.playerCamera != null)
                _playerCam = _fpc.playerCamera;
            else
                _playerCam = Camera.main;
        }
        if (_playerCam != null && !_hasSavedCameraState)
        {
            _baseFov = _playerCam.fieldOfView > 10f ? _playerCam.fieldOfView : 60f;
            _baseCullingMask = _playerCam.cullingMask;
            _hasSavedCameraState = true;
        }
    }

    private void ApplyCameraCullingMask(bool viewfinderOpen)
    {
        ResolvePlayerAndCamera();
        if (_playerCam == null || !_hasSavedCameraState) return;

        int camOnlyBit = 1 << CameraOnlyLayer;
        int hiddenPropBit = 1 << CameraHiddenPropLayer;
        if (viewfinderOpen)
        {
            _playerCam.cullingMask = (_baseCullingMask | camOnlyBit) & ~hiddenPropBit;
        }
        else
        {
            _playerCam.cullingMask = _baseCullingMask & ~camOnlyBit;
        }
    }

    private void RestoreCameraState()
    {
        if (_playerCam != null && _hasSavedCameraState)
        {
            _playerCam.cullingMask = _baseCullingMask;
            _playerCam.fieldOfView = _baseFov;
        }
        _hasSavedCameraState = false;
    }

    private void CachePlatformProps()
    {
        if (_propOriginalLayers.Count > 0) return;

        GameObject floor1 = GameObject.Find("Floor1");
        if (floor1 != null)
        {
            Transform interiors = floor1.transform.Find("Metro/Interiors");
            if (interiors != null)
            {
                CachePropsRecursive(interiors);
            }

            string[] propRoots =
            {
                "VendingMachine_Interactable",
                "Store_Interactable",
                "Beggr",
                "StationKeycard",
                "ElementToFind",
                "TeddyFindQuest_ToyHunt",
                "NPC_Box_01",
                "NPC_Box_02"
            };

            for (int i = 0; i < propRoots.Length; i++)
            {
                Transform t = floor1.transform.Find(propRoots[i]);
                if (t != null)
                {
                    CachePropsRecursive(t);
                }
            }
        }

        GameObject teddy = GameObject.Find("Teddy_Bear_Box");
        if (teddy != null)
        {
            CachePropsRecursive(teddy.transform);
        }
    }

    private void CachePropsRecursive(Transform root)
    {
        if (root == null) return;
        int camOnlyLayer = CameraOnlyLayer;
        foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
        {
            if (tr == null) continue;
            GameObject go = tr.gameObject;
            if (go.GetComponent<Light>() != null) continue;
            if (go.layer == camOnlyLayer) continue;
            if (go.GetComponentInParent<CameraOnlyProp>(true) != null) continue;
            if (go.GetComponentInParent<GManTeddyWatcher>(true) != null) continue;
            if (CameraOnlyProp.HasCameraOnlyTagInParents(tr)) continue;

            string lowerName = go.name.ToLowerInvariant();
            if (lowerName.Contains("light") || lowerName.Contains("lamp")) continue;
            if (_cameraOnlyRoots.Exists(r => r != null && tr.IsChildOf(r.transform))) continue;

            if (!_propOriginalLayers.ContainsKey(go))
            {
                _propOriginalLayers[go] = go.layer;
            }
        }
    }

    private void HidePlatformPropsForCamera()
    {
        CachePlatformProps();
        int hiddenLayer = CameraHiddenPropLayer;
        foreach (var kvp in _propOriginalLayers)
        {
            if (kvp.Key != null)
            {
                kvp.Key.layer = hiddenLayer;
            }
        }
        _propsHidden = true;
    }

    private void RestorePlatformPropLayers()
    {
        if (!_propsHidden) return;
        foreach (var kvp in _propOriginalLayers)
        {
            if (kvp.Key != null)
            {
                kvp.Key.layer = kvp.Value;
            }
        }
        _propsHidden = false;
    }

    private void BuildHandheldModel()
    {
        if (_handheldRoot != null || _playerCam == null) return;

        _handheldRoot = new GameObject("HandheldPolaroidCamera");
        _handheldRoot.transform.SetParent(_playerCam.transform, false);
        _handheldRoot.transform.localPosition = _handheldBaseLocalPos;
        _handheldRoot.transform.localRotation = Quaternion.Euler(-6f, -24f, 2f);

        MetroPolaroidCameraProp.BuildCameraVisual(_handheldRoot.transform, includeGroundLight: false, targetLayer: _playerCam.gameObject.layer);
    }

    private void EnsureViewfinderHud()
    {
        if (_hudRoot != null) return;

        _hudRoot = new GameObject("MetroCameraViewfinderCanvas");
        _hudRoot.layer = 5;
        Canvas canvas = _hudRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ViewfinderCanvasSortOrder;

        CanvasScaler scaler = _hudRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // Idle hint shown before raising the camera
        _idleEquipHintText = CreateLabel("IdleEquipHint", _hudRoot.transform, "RMB / F — Camera", 22f, TextAlignmentOptions.BottomRight, Color.white);
        RectTransform idleRt = _idleEquipHintText.rectTransform;
        idleRt.anchorMin = new Vector2(0.65f, 0.03f);
        idleRt.anchorMax = new Vector2(0.97f, 0.10f);
        idleRt.offsetMin = Vector2.zero;
        idleRt.offsetMax = Vector2.zero;

        // Viewfinder panel
        _viewfinderPanel = new GameObject("ViewfinderPanel", typeof(RectTransform));
        _viewfinderPanel.transform.SetParent(_hudRoot.transform, false);
        StretchFull(_viewfinderPanel.GetComponent<RectTransform>());

        // Outer 4 black matte bars framing exact 4:3 aperture
        _topMatte = CreateSolidRect("TopMatte", _viewfinderPanel.transform, Color.black);
        _bottomMatte = CreateSolidRect("BottomMatte", _viewfinderPanel.transform, Color.black);
        _leftMatte = CreateSolidRect("LeftMatte", _viewfinderPanel.transform, Color.black);
        _rightMatte = CreateSolidRect("RightMatte", _viewfinderPanel.transform, Color.black);

        GameObject apertureGo = new GameObject("Aperture4x3", typeof(RectTransform));
        apertureGo.transform.SetParent(_viewfinderPanel.transform, false);
        _apertureRt = apertureGo.GetComponent<RectTransform>();

        BuildApertureGuides(_apertureRt);
        BuildTopHudRow(_apertureRt);
        BuildBottomHudRow(_apertureRt);

        // Controls prompt centered in bottom black margin
        _controlsHintText = CreateLabel(
            "ControlsHint",
            _bottomMatte,
            "LMB — shoot    RMB — exit    Wheel — zoom",
            22f,
            TextAlignmentOptions.Center,
            new Color(0.93f, 0.93f, 0.93f, 0.96f)
        );
        StretchFull(_controlsHintText.rectTransform);

        // Shutter pure-black blink overlay
        _shutterRoot = new GameObject("CameraShutterCanvas");
        Canvas shutterCanvas = _shutterRoot.AddComponent<Canvas>();
        shutterCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        shutterCanvas.sortingOrder = ShutterCanvasSortOrder;
        RectTransform shutterRt = CreateSolidRect("BlackShutter", _shutterRoot.transform, Color.black);
        StretchFull(shutterRt);
        _shutterOverlay = shutterRt.GetComponent<Image>();
        _shutterRoot.SetActive(false);

        BuildMobileOverlayButtons();
        UpdateZoomVisuals();
        UpdateViewfinderMatteLayout(force: true);
    }

    private void BuildMobileOverlayButtons()
    {
        if (!Story.MobileUIAdapter.IsMobile) return;

        _mobileButtonsRoot = new GameObject("MetroCameraMobileButtons");
        Canvas mCanvas = _mobileButtonsRoot.AddComponent<Canvas>();
        mCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        mCanvas.sortingOrder = MobileButtonsSortOrder;

        CanvasScaler scaler = _mobileButtonsRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        _mobileButtonsRoot.AddComponent<GraphicRaycaster>();

        Button toggleBtn = CreateTouchButton("ToggleCamButton", _mobileButtonsRoot.transform, new Vector2(0.84f, 0.78f), new Vector2(0.97f, 0.87f), "CAM", out _mobileToggleLabel);
        toggleBtn.onClick.AddListener(() =>
        {
            if (!_exitLocked && !ConversationUI.IsAnyActive)
                SetViewfinderOpen(!_viewfinderOpen);
        });

        _mobileZoomControlsRoot = new GameObject("MobileZoomControls", typeof(RectTransform));
        _mobileZoomControlsRoot.transform.SetParent(_mobileButtonsRoot.transform, false);
        StretchFull(_mobileZoomControlsRoot.GetComponent<RectTransform>());

        Button zoomInBtn = CreateTouchButton("ZoomInButton", _mobileZoomControlsRoot.transform, new Vector2(0.88f, 0.62f), new Vector2(0.96f, 0.71f), "+", out _);
        zoomInBtn.onClick.AddListener(() => AdjustZoom(ZoomStep));

        Button zoomOutBtn = CreateTouchButton("ZoomOutButton", _mobileZoomControlsRoot.transform, new Vector2(0.88f, 0.51f), new Vector2(0.96f, 0.60f), "-", out _);
        zoomOutBtn.onClick.AddListener(() => AdjustZoom(-ZoomStep));

        _mobileZoomControlsRoot.SetActive(false);
        _mobileButtonsRoot.SetActive(false);
    }

    private void BuildApertureGuides(RectTransform aperture)
    {
        // Rule-of-thirds faint grid lines
        Color gridCol = new Color(1f, 1f, 1f, 0.16f);
        CreateLine("GridV1", aperture, new Vector2(0.3333f, 0f), new Vector2(0.3333f, 1f), new Vector2(1.5f, 0f), gridCol);
        CreateLine("GridV2", aperture, new Vector2(0.6667f, 0f), new Vector2(0.6667f, 1f), new Vector2(1.5f, 0f), gridCol);
        CreateLine("GridH1", aperture, new Vector2(0f, 0.3333f), new Vector2(1f, 0.3333f), new Vector2(0f, 1.5f), gridCol);
        CreateLine("GridH2", aperture, new Vector2(0f, 0.6667f), new Vector2(1f, 0.6667f), new Vector2(0f, 1.5f), gridCol);

        // Outer L-shaped corner brackets
        CreateCornerBracket(aperture, new Vector2(0f, 1f), new Vector2(10f, -10f), +1f, -1f, 54f, 3f, Color.white);
        CreateCornerBracket(aperture, new Vector2(1f, 1f), new Vector2(-10f, -10f), -1f, -1f, 54f, 3f, Color.white);
        CreateCornerBracket(aperture, new Vector2(0f, 0f), new Vector2(10f, 10f), +1f, +1f, 54f, 3f, Color.white);
        CreateCornerBracket(aperture, new Vector2(1f, 0f), new Vector2(-10f, 10f), -1f, +1f, 54f, 3f, Color.white);

        // Center AF focus bracket box + dot
        _afCornerImages.Clear();
        const float afHalfW = 68f;
        const float afHalfH = 46f;
        CreateCornerBracket(aperture, new Vector2(0.5f, 0.5f), new Vector2(-afHalfW, +afHalfH), +1f, -1f, 22f, 2.5f, Color.white, _afCornerImages);
        CreateCornerBracket(aperture, new Vector2(0.5f, 0.5f), new Vector2(+afHalfW, +afHalfH), -1f, -1f, 22f, 2.5f, Color.white, _afCornerImages);
        CreateCornerBracket(aperture, new Vector2(0.5f, 0.5f), new Vector2(-afHalfW, -afHalfH), +1f, +1f, 22f, 2.5f, Color.white, _afCornerImages);
        CreateCornerBracket(aperture, new Vector2(0.5f, 0.5f), new Vector2(+afHalfW, -afHalfH), -1f, +1f, 22f, 2.5f, Color.white, _afCornerImages);

        RectTransform dotRt = CreateSolidRect("AF_CenterDot", aperture, Color.white);
        dotRt.anchorMin = dotRt.anchorMax = new Vector2(0.5f, 0.5f);
        dotRt.sizeDelta = new Vector2(5f, 5f);
        _afCornerImages.Add(dotRt.GetComponent<Image>());
    }

    private void BuildTopHudRow(RectTransform aperture)
    {
        // Top-left red REC dot + "REC  00:00"
        RectTransform redDotRt = CreateSolidRect("REC_Dot", aperture, new Color(0.92f, 0.16f, 0.16f, 1f));
        redDotRt.anchorMin = redDotRt.anchorMax = new Vector2(0f, 1f);
        redDotRt.anchoredPosition = new Vector2(46f, -38f);
        redDotRt.sizeDelta = new Vector2(11f, 11f);
        _recDotImage = redDotRt.GetComponent<Image>();

        _recText = CreateLabel("REC_Label", aperture, "REC  00:00", 23f, TextAlignmentOptions.Left, Color.white);
        _recText.rectTransform.anchorMin = _recText.rectTransform.anchorMax = new Vector2(0f, 1f);
        _recText.rectTransform.pivot = new Vector2(0f, 0.5f);
        _recText.rectTransform.anchoredPosition = new Vector2(64f, -38f);
        _recText.rectTransform.sizeDelta = new Vector2(220f, 36f);

        // Top-center 4-digit shot counter
        _shotCounterText = CreateLabel("ShotCounter", aperture, _shotCount.ToString("D4"), 23f, TextAlignmentOptions.Center, Color.white);
        _shotCounterText.rectTransform.anchorMin = _shotCounterText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        _shotCounterText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        _shotCounterText.rectTransform.anchoredPosition = new Vector2(0f, -38f);
        _shotCounterText.rectTransform.sizeDelta = new Vector2(140f, 36f);

        // Top-right 100% + 3-bar horizontal battery icon
        TMP_Text battLabel = CreateLabel("BatteryText", aperture, "100%", 21f, TextAlignmentOptions.Right, Color.white);
        battLabel.rectTransform.anchorMin = battLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
        battLabel.rectTransform.pivot = new Vector2(1f, 0.5f);
        battLabel.rectTransform.anchoredPosition = new Vector2(-94f, -38f);
        battLabel.rectTransform.sizeDelta = new Vector2(100f, 34f);

        BuildBatteryIcon(aperture, new Vector2(-46f, -38f));
    }

    private void BuildBatteryIcon(RectTransform aperture, Vector2 topRightPos)
    {
        GameObject batt = new GameObject("BatteryIcon", typeof(RectTransform));
        batt.transform.SetParent(aperture, false);
        RectTransform rt = batt.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = topRightPos;
        rt.sizeDelta = new Vector2(40f, 20f);

        // Outline
        RectTransform topBar = CreateSolidRect("B_Top", rt, Color.white);
        topBar.anchorMin = new Vector2(0f, 1f); topBar.anchorMax = new Vector2(0.92f, 1f); topBar.sizeDelta = new Vector2(0f, 2f);
        RectTransform botBar = CreateSolidRect("B_Bot", rt, Color.white);
        botBar.anchorMin = new Vector2(0f, 0f); botBar.anchorMax = new Vector2(0.92f, 0f); botBar.sizeDelta = new Vector2(0f, 2f);
        RectTransform leftBar = CreateSolidRect("B_Left", rt, Color.white);
        leftBar.anchorMin = new Vector2(0f, 0f); leftBar.anchorMax = new Vector2(0f, 1f); leftBar.sizeDelta = new Vector2(2f, 0f);
        RectTransform rightBar = CreateSolidRect("B_Right", rt, Color.white);
        rightBar.anchorMin = new Vector2(0.92f, 0f); rightBar.anchorMax = new Vector2(0.92f, 1f); rightBar.sizeDelta = new Vector2(2f, 0f);

        RectTransform nub = CreateSolidRect("B_Nub", rt, Color.white);
        nub.anchorMin = nub.anchorMax = new Vector2(1f, 0.5f);
        nub.sizeDelta = new Vector2(4f, 10f);

        for (int i = 0; i < 3; i++)
        {
            RectTransform seg = CreateSolidRect($"B_Seg_{i}", rt, Color.white);
            seg.anchorMin = new Vector2(0.08f + i * 0.27f, 0.22f);
            seg.anchorMax = new Vector2(0.30f + i * 0.27f, 0.78f);
            seg.offsetMin = Vector2.zero;
            seg.offsetMax = Vector2.zero;
        }
    }

    private void BuildBottomHudRow(RectTransform aperture)
    {
        // Bottom-left stacked AF-S / ISO 200
        TMP_Text bottomLeft = CreateLabel("SpecLeft", aperture, "AF-S\nISO 200", 21f, TextAlignmentOptions.Left, Color.white);
        bottomLeft.rectTransform.anchorMin = bottomLeft.rectTransform.anchorMax = new Vector2(0f, 0f);
        bottomLeft.rectTransform.pivot = new Vector2(0f, 0f);
        bottomLeft.rectTransform.anchoredPosition = new Vector2(46f, 28f);
        bottomLeft.rectTransform.sizeDelta = new Vector2(180f, 64f);

        // Bottom-right stacked F3.5 / 1/125
        TMP_Text bottomRight = CreateLabel("SpecRight", aperture, "F3.5\n1/125", 21f, TextAlignmentOptions.Right, Color.white);
        bottomRight.rectTransform.anchorMin = bottomRight.rectTransform.anchorMax = new Vector2(1f, 0f);
        bottomRight.rectTransform.pivot = new Vector2(1f, 0f);
        bottomRight.rectTransform.anchoredPosition = new Vector2(-46f, 28f);
        bottomRight.rectTransform.sizeDelta = new Vector2(180f, 64f);

        // Bottom-center zoom readout + 11-tick ruler scale + yellow marker
        _zoomReadoutText = CreateLabel("ZoomReadout", aperture, "x1,0", 22f, TextAlignmentOptions.Center, Color.white);
        _zoomReadoutText.rectTransform.anchorMin = _zoomReadoutText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        _zoomReadoutText.rectTransform.pivot = new Vector2(0.5f, 0f);
        _zoomReadoutText.rectTransform.anchoredPosition = new Vector2(0f, 54f);
        _zoomReadoutText.rectTransform.sizeDelta = new Vector2(120f, 34f);

        GameObject ruler = new GameObject("ZoomRuler", typeof(RectTransform));
        ruler.transform.SetParent(aperture, false);
        RectTransform rulerRt = ruler.GetComponent<RectTransform>();
        rulerRt.anchorMin = rulerRt.anchorMax = new Vector2(0.5f, 0f);
        rulerRt.pivot = new Vector2(0.5f, 0.5f);
        rulerRt.anchoredPosition = new Vector2(0f, 34f);
        rulerRt.sizeDelta = new Vector2(_zoomScaleHalfWidth * 2f, 24f);

        RectTransform horizLine = CreateSolidRect("RulerAxis", rulerRt, new Color(1f, 1f, 1f, 0.78f));
        horizLine.anchorMin = new Vector2(0f, 0.5f);
        horizLine.anchorMax = new Vector2(1f, 0.5f);
        horizLine.sizeDelta = new Vector2(0f, 2f);

        for (int i = 0; i <= 10; i++)
        {
            float tx = -_zoomScaleHalfWidth + (_zoomScaleHalfWidth * 2f) * (i / 10f);
            bool major = (i == 0 || i == 5 || i == 10);
            RectTransform tick = CreateSolidRect($"Tick_{i}", rulerRt, new Color(1f, 1f, 1f, 0.85f));
            tick.anchorMin = tick.anchorMax = new Vector2(0.5f, 0.5f);
            tick.anchoredPosition = new Vector2(tx, 0f);
            tick.sizeDelta = new Vector2(2f, major ? 18f : 11f);
        }

        _zoomYellowMarker = CreateSolidRect("ZoomYellowMarker", rulerRt, new Color(0.95f, 0.84f, 0.28f, 1f));
        _zoomYellowMarker.anchorMin = _zoomYellowMarker.anchorMax = new Vector2(0.5f, 0.5f);
        _zoomYellowMarker.sizeDelta = new Vector2(4f, 26f);
    }

    private void UpdateZoomVisuals()
    {
        if (_zoomReadoutText != null)
        {
            _zoomReadoutText.text = $"x{_zoomLevel:0.0}".Replace('.', ',');
        }
        if (_zoomYellowMarker != null)
        {
            float t = Mathf.InverseLerp(MinZoom, MaxZoom, _zoomLevel);
            float xPos = Mathf.Lerp(-_zoomScaleHalfWidth, _zoomScaleHalfWidth, t);
            _zoomYellowMarker.anchoredPosition = new Vector2(xPos, 0f);
        }
    }

    private void RefreshHintTexts(bool aimingGhost)
    {
        if (_controlsHintText == null) return;

        bool hideDuringConversation = ConversationUI.IsAnyActive ||
                                      (NpcDialogueManager.Instance != null && NpcDialogueManager.Instance.IsDialogueRunning);
        if (_controlsHintText.gameObject.activeSelf != !hideDuringConversation)
        {
            _controlsHintText.gameObject.SetActive(!hideDuringConversation);
        }

        if (_exitLocked)
        {
            _controlsHintText.text = "";
        }
        else if (aimingGhost)
        {
            _controlsHintText.text = Story.MobileUIAdapter.IsMobile
                ? "Tap to talk"
                : "LMB / E — talk    RMB — exit    Wheel — zoom";
        }
        else
        {
            _controlsHintText.text = Story.MobileUIAdapter.IsMobile
                ? "Pinch / +/- — zoom    EXIT — close"
                : "LMB — shoot    RMB — exit    Wheel — zoom";
        }
    }

    private void UpdateAfReticleColor(bool aimingGhost)
    {
        Color col = aimingGhost ? new Color(0.36f, 0.88f, 0.90f, 1f) : Color.white;
        for (int i = 0; i < _afCornerImages.Count; i++)
        {
            if (_afCornerImages[i] != null)
            {
                _afCornerImages[i].color = col;
            }
        }
    }

    private void UpdateViewfinderMatteLayout(bool force)
    {
        if (_apertureRt == null || _viewfinderPanel == null) return;
        if (Screen.width <= 0 || Screen.height <= 0) return;
        if (!force && Screen.width == _lastScreenW && Screen.height == _lastScreenH) return;

        _lastScreenW = Screen.width;
        _lastScreenH = Screen.height;

        float screenAspect = _lastScreenH > 0 ? (float)_lastScreenW / _lastScreenH : (16f / 9f);
        const float targetAspect = 4f / 3f;

        float topMarginNorm = 0.08f;
        float bottomMarginNorm = 0.11f;
        float availHeightNorm = 1f - topMarginNorm - bottomMarginNorm;
        float widthNorm = availHeightNorm * (targetAspect / Mathf.Max(0.5f, screenAspect));

        if (widthNorm > 0.92f)
        {
            widthNorm = 0.92f;
            availHeightNorm = widthNorm * (screenAspect / targetAspect);
            float remainingY = 1f - availHeightNorm;
            topMarginNorm = remainingY * 0.42f;
            bottomMarginNorm = remainingY * 0.58f;
        }

        float xMin = 0.5f - widthNorm * 0.5f;
        float xMax = 0.5f + widthNorm * 0.5f;
        float yMin = bottomMarginNorm;
        float yMax = 1f - topMarginNorm;

        SetNormalizedRect(_apertureRt, xMin, yMin, xMax, yMax);
        SetNormalizedRect(_topMatte, 0f, yMax, 1f, 1f);
        SetNormalizedRect(_bottomMatte, 0f, 0f, 1f, yMin);
        SetNormalizedRect(_leftMatte, 0f, yMin, xMin, yMax);
        SetNormalizedRect(_rightMatte, xMax, yMin, 1f, yMax);
    }

    private static void SetNormalizedRect(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
    {
        if (rt == null) return;
        rt.anchorMin = new Vector2(xMin, yMin);
        rt.anchorMax = new Vector2(xMax, yMax);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void StretchFull(RectTransform rt)
    {
        if (rt == null) return;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static RectTransform CreateSolidRect(string objName, Transform parent, Color col)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.sprite = WhiteSprite;
        img.color = col;
        img.raycastTarget = false;
        return go.GetComponent<RectTransform>();
    }

    private static void CreateLine(string objName, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 sizeDelta, Color col)
    {
        RectTransform rt = CreateSolidRect(objName, parent, col);
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.sizeDelta = sizeDelta;
    }

    private static void CreateCornerBracket(
        Transform parent,
        Vector2 anchor,
        Vector2 cornerPos,
        float dirX,
        float dirY,
        float length,
        float thickness,
        Color col,
        List<Image> collectImages = null)
    {
        RectTransform h = CreateSolidRect("BracketH", parent, col);
        h.anchorMin = h.anchorMax = anchor;
        h.pivot = new Vector2(dirX > 0 ? 0f : 1f, dirY > 0 ? 0f : 1f);
        h.anchoredPosition = cornerPos;
        h.sizeDelta = new Vector2(length, thickness);

        RectTransform v = CreateSolidRect("BracketV", parent, col);
        v.anchorMin = v.anchorMax = anchor;
        v.pivot = new Vector2(dirX > 0 ? 0f : 1f, dirY > 0 ? 0f : 1f);
        v.anchoredPosition = cornerPos;
        v.sizeDelta = new Vector2(thickness, length);

        if (collectImages != null)
        {
            collectImages.Add(h.GetComponent<Image>());
            collectImages.Add(v.GetComponent<Image>());
        }
    }

    private static TMP_Text CreateLabel(string objName, Transform parent, string text, float fontSize, TextAlignmentOptions align, Color col)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (NpcDialogueManager.DefaultDialogueFont != null)
        {
            tmp.font = NpcDialogueManager.DefaultDialogueFont;
        }
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = align;
        tmp.color = col;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }

    private static Button CreateTouchButton(string objName, Transform parent, Vector2 aMin, Vector2 aMax, string labelText, out TMP_Text outLabel)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = go.GetComponent<Image>();
        img.sprite = WhiteSprite;
        img.color = new Color(0.08f, 0.08f, 0.09f, 0.78f);

        Button btn = go.GetComponent<Button>();
        outLabel = CreateLabel("Label", rt, labelText, 24f, TextAlignmentOptions.Center, Color.white);
        StretchFull(outLabel.rectTransform);
        return btn;
    }

    private void DestroyVisualsAndUi()
    {
        if (_handheldRoot != null)
        {
            DestroyObjectSafe(_handheldRoot);
            _handheldRoot = null;
        }
        if (_hudRoot != null)
        {
            DestroyObjectSafe(_hudRoot);
            _hudRoot = null;
        }
        if (_mobileButtonsRoot != null)
        {
            DestroyObjectSafe(_mobileButtonsRoot);
            _mobileButtonsRoot = null;
        }
        if (_shutterRoot != null)
        {
            DestroyObjectSafe(_shutterRoot);
            _shutterRoot = null;
        }
        _viewfinderPanel = null;
        _recText = null;
        _recDotImage = null;
        _shotCounterText = null;
        _zoomReadoutText = null;
        _zoomYellowMarker = null;
        _controlsHintText = null;
        _idleEquipHintText = null;
        _afCornerImages.Clear();
    }

    private void RestoreEverythingOnTeardown()
    {
        _viewfinderOpen = false;
        _equipped = false;
        _exitLocked = false;
        if (_fpc != null)
        {
            _fpc.externalZoomOverride = false;
        }
        RestorePlatformPropLayers();
        RestoreCameraState();
        DestroyVisualsAndUi();
    }

    private static void DestroyObjectSafe(GameObject go)
    {
        if (go == null) return;
        if (Application.isPlaying)
            Destroy(go);
        else
            DestroyImmediate(go);
    }
}
