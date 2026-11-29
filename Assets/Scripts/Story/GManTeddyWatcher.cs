using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// G-Man-style silent watcher using the Teddy Bear model.
/// Has zero colliders, zero audio, and zero interaction — it only stands motionless
/// at a vantage point and slowly rotates to keep watching the player's camera.
/// </summary>
[AddComponentMenu("Story/G-Man Teddy Watcher")]
public class GManTeddyWatcher : MonoBehaviour
{
    public const float PrefabBaseModelScale = 5.5f;

    [Header("Silent Stare Tuning")]
    public float lookSmoothSpeed = 3.5f;
    public float minPitchDegrees = -18f;
    public float maxPitchDegrees = 22f;
    public bool trackVerticalPitch = true;
    public bool autoMatchCameraLayer = true;

    private bool _hasInitializedLook = false;
    private int _appliedLayer = -1;

    private void Awake()
    {
        StripAllColliders();
        ApplyActiveCameraLayer();
    }

    private void Start()
    {
        StripAllColliders();
        ApplyActiveCameraLayer();
    }

    public void SnapLookNextFrame()
    {
        _hasInitializedLook = false;
    }

    public void SetVisualScale(float desiredModelScale)
    {
        float factor = desiredModelScale / PrefabBaseModelScale;
        transform.localScale = Vector3.one * factor;
    }

    public void ApplyActiveCameraLayer()
    {
        if (!autoMatchCameraLayer) return;

        Camera cam = ResolvePlayerCamera();
        int targetLayer = 3; // Gameplay
        if (cam != null)
        {
            bool seesGameplay = (cam.cullingMask & (1 << 3)) != 0;
            bool seesDefault = (cam.cullingMask & 1) != 0;
            if (seesGameplay)
                targetLayer = 3;
            else if (seesDefault)
                targetLayer = 0;
        }

        if (_appliedLayer == targetLayer) return;
        _appliedLayer = targetLayer;

        foreach (Transform tr in GetComponentsInChildren<Transform>(true))
        {
            if (tr != null)
            {
                tr.gameObject.layer = targetLayer;
            }
        }
    }

    private void LateUpdate()
    {
        if (autoMatchCameraLayer)
        {
            ApplyActiveCameraLayer();
        }

        Camera cam = ResolvePlayerCamera();
        if (cam == null) return;

        Vector3 eyeOrigin = transform.position + Vector3.up * 0.25f;
        Vector3 toCam = cam.transform.position - eyeOrigin;
        if (toCam.sqrMagnitude < 0.001f) return;

        float targetYaw = Mathf.Atan2(toCam.x, toCam.z) * Mathf.Rad2Deg;
        float targetPitch = 0f;
        if (trackVerticalPitch)
        {
            float flatDist = Mathf.Sqrt(toCam.x * toCam.x + toCam.z * toCam.z);
            if (flatDist > 0.001f)
            {
                targetPitch = -Mathf.Atan2(toCam.y, flatDist) * Mathf.Rad2Deg;
                targetPitch = Mathf.Clamp(targetPitch, minPitchDegrees, maxPitchDegrees);
            }
        }

        Quaternion targetRot = Quaternion.Euler(targetPitch, targetYaw, 0f);
        if (!_hasInitializedLook)
        {
            transform.rotation = targetRot;
            _hasInitializedLook = true;
        }
        else
        {
            float step = 1f - Mathf.Exp(-lookSmoothSpeed * Time.unscaledDeltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, step);
        }
    }

    private void StripAllColliders()
    {
        foreach (Collider col in GetComponentsInChildren<Collider>(true))
        {
            if (col != null)
            {
                col.enabled = false;
                Destroy(col);
            }
        }
    }

    private static Camera ResolvePlayerCamera()
    {
        FirstPersonController fpc = FirstPersonController.ActiveInstance;
        if (fpc != null && fpc.playerCamera != null)
        {
            return fpc.playerCamera;
        }
        return Camera.main;
    }
}

/// <summary>
/// Automatically places and relocates GManTeddyWatcher_Auto across all playable scenes
/// in the gameflow and across Metro Loop 1, Loop 2, and Loop 3.
/// </summary>
public class GManTeddySceneDirector : MonoBehaviour
{
    private static GManTeddySceneDirector _instance;

    private GManTeddyWatcher _watcher;
    private string _currentSceneName = "";
    private int _lastMetroPhase = -1;
    private bool _isAutoSpawned = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (_instance != null) return;

        GameObject go = new GameObject("GManTeddySceneDirector");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<GManTeddySceneDirector>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Start()
    {
        SetupForScene(SceneManager.GetActiveScene().name);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetupForScene(scene.name);
    }

    private void SetupForScene(string sceneName)
    {
        _currentSceneName = sceneName ?? "";
        _lastMetroPhase = -1;
        _watcher = null;
        _isAutoSpawned = false;

        if (string.IsNullOrEmpty(_currentSceneName)) return;

        string lower = _currentSceneName.ToLowerInvariant();
        if (lower == "mainmenu" || lower == "credits")
        {
            return;
        }

        // Respect any manually placed GManTeddyWatcher already in the scene
        GManTeddyWatcher existing = FindAnyObjectByType<GManTeddyWatcher>(FindObjectsInactive.Include);
        if (existing != null)
        {
            _watcher = existing;
            _isAutoSpawned = false;
            return;
        }

        GameObject prefab = Resources.Load<GameObject>("GManTeddyWatcher");
        if (prefab == null)
        {
            Debug.LogWarning("[GManTeddySceneDirector] Resources/GManTeddyWatcher prefab not found.");
            return;
        }

        GameObject spawned = Instantiate(prefab);
        spawned.name = "GManTeddyWatcher_Auto";
        _watcher = spawned.GetComponent<GManTeddyWatcher>();
        if (_watcher == null)
        {
            _watcher = spawned.AddComponent<GManTeddyWatcher>();
        }
        _isAutoSpawned = true;

        ApplyScenePlacement(lower);
    }

    private void ApplyScenePlacement(string lowerSceneName)
    {
        if (_watcher == null) return;

        if (lowerSceneName == "story" || lowerSceneName == "story 2")
        {
            UpdateMetroLoopPlacement(force: true);
        }
        else if (lowerSceneName == "house_export")
        {
            Vector3 pos = RaycastSurfaceDown(new Vector3(95.20f, 6.55f, 120.50f), 2.0f, 6.55f);
            PlaceWatcher(pos, 5.0f);
        }
        else if (lowerSceneName == "start" || lowerSceneName == "ending")
        {
            Vector3 pos = RaycastSurfaceDown(new Vector3(3.85f, 2.35f, 5.45f), 1.5f, 2.35f);
            PlaceWatcher(pos, 5.0f);
        }
        else if (lowerSceneName == "moroccanbeach")
        {
            Vector3 pos = RaycastSurfaceDown(new Vector3(37.50f, 18.0f, 18.80f), 0.5f, 9.50f);
            PlaceWatcher(pos, 11.0f);
            UpdateBeachVisibility();
        }
    }

    private void Update()
    {
        if (_watcher == null) return;

        string lower = _currentSceneName.ToLowerInvariant();
        if ((lower == "story" || lower == "story 2") && _isAutoSpawned)
        {
            UpdateMetroLoopPlacement(force: false);
        }
        else if (lower == "moroccanbeach")
        {
            UpdateBeachVisibility();
        }
    }

    private void UpdateMetroLoopPlacement(bool force)
    {
        WaitingPlatformLoopController loopCtrl = WaitingPlatformLoopController.Instance;
        int phaseInt = loopCtrl != null ? (int)loopCtrl.CurrentPhase : 0;

        int bucket;
        if (loopCtrl == null || loopCtrl.CurrentPhase <= WaitingPlatformLoopController.LoopPhase.Loop1_JumpscareCollapse)
        {
            bucket = 1;
        }
        else if (loopCtrl.CurrentPhase <= WaitingPlatformLoopController.LoopPhase.Loop2_JumpscareCollapse)
        {
            bucket = 2;
        }
        else
        {
            bucket = 3;
        }

        if (!force && bucket == _lastMetroPhase) return;
        _lastMetroPhase = bucket;

        if (bucket == 1)
        {
            // Perched atop Vending_machine
            PlaceWatcher(new Vector3(-43.18f, 3.76f, 11.92f), 5.5f);
        }
        else if (bucket == 2)
        {
            // Top edge of platform stairs landing looking down at player
            PlaceWatcher(new Vector3(-40.20f, 5.58f, 53.60f), 6.5f);
        }
        else
        {
            // Perched atop suspended StationTV watching platform & tracks
            PlaceWatcher(new Vector3(-40.08f, 4.97f, 17.78f), 5.5f);
        }
    }

    private void UpdateBeachVisibility()
    {
        if (_watcher == null) return;
        bool introRunning = BeachIntroController.Instance != null && BeachIntroController.Instance.IsIntroRunning;
        bool shouldShow = !introRunning;
        if (_watcher.gameObject.activeSelf != shouldShow)
        {
            _watcher.gameObject.SetActive(shouldShow);
            if (shouldShow)
            {
                _watcher.SnapLookNextFrame();
            }
        }
    }

    private void PlaceWatcher(Vector3 worldPos, float visualScale)
    {
        if (_watcher == null) return;
        _watcher.transform.position = worldPos;
        _watcher.SetVisualScale(visualScale);
        _watcher.SnapLookNextFrame();
        _watcher.ApplyActiveCameraLayer();
    }

    private static Vector3 RaycastSurfaceDown(Vector3 probePos, float extraUpOffset, float fallbackY)
    {
        Vector3 origin = new Vector3(probePos.x, probePos.y + extraUpOffset, probePos.z);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return new Vector3(probePos.x, hit.point.y, probePos.z);
        }
        return new Vector3(probePos.x, fallbackY, probePos.z);
    }
}
