using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Marks a prop (and optionally its children) as visible ONLY while the player's
/// Polaroid camera viewfinder is open.
/// Designers can either attach this component directly OR simply set the GameObject's
/// Tag to "CameraOnly" (or Layer to "CameraOnly") — this system discovers it on scene load
/// and hides it until MetroPolaroidCameraController opens the viewfinder.
/// </summary>
[AddComponentMenu("Story/Camera Only Prop")]
public class CameraOnlyProp : MonoBehaviour
{
    public const string CameraOnlyTag = "CameraOnly";

    [Header("Visibility Behavior")]
    public bool affectChildren = true;
    public bool toggleChildLights = true;
    public bool disableCollidersWhenHidden = true;

    private static readonly List<CameraOnlyProp> RegisteredProps = new List<CameraOnlyProp>();
    private static readonly Dictionary<Camera, int> SavedCameraMasks = new Dictionary<Camera, int>();
    private static bool _sceneHooked = false;

    private readonly List<Light> _cachedLights = new List<Light>();
    private readonly List<Collider> _initiallyEnabledColliders = new List<Collider>();
    private bool _cachedComponents = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        RegisteredProps.Clear();
        SavedCameraMasks.Clear();
        _sceneHooked = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapAfterSceneLoad()
    {
        if (!_sceneHooked)
        {
            _sceneHooked = true;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }
        RefreshSceneCameraOnlyProps();
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SavedCameraMasks.Clear();
        RefreshSceneCameraOnlyProps();
    }

    private void OnEnable()
    {
        if (!RegisteredProps.Contains(this))
        {
            RegisteredProps.Add(this);
        }
        CacheChildComponents();
        ApplyState(MetroPolaroidCameraController.IsViewfinderOpen);
    }

    private void OnDestroy()
    {
        RegisteredProps.Remove(this);
    }

    /// <summary>
    /// Safe tag comparison that never throws an exception if a project tag doesn't exist.
    /// </summary>
    public static bool SafeCompareTag(GameObject go, string tagName)
    {
        if (go == null || string.IsNullOrEmpty(tagName)) return false;
        try
        {
            return go.CompareTag(tagName);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Returns true if the transform or any ancestor carries the CameraOnly tag or CameraOnlyProp component.
    /// </summary>
    public static bool HasCameraOnlyTagInParents(Transform t)
    {
        while (t != null)
        {
            if (SafeCompareTag(t.gameObject, CameraOnlyTag) || t.GetComponent<CameraOnlyProp>() != null)
            {
                return true;
            }
            t = t.parent;
        }
        return false;
    }

    /// <summary>
    /// Scans the active scene for objects with CameraOnlyProp, Tag == "CameraOnly", or Layer == CameraOnly,
    /// ensures they are registered, applies current viewfinder visibility, and masks CameraOnly out of
    /// all gameplay cameras when the viewfinder is closed.
    /// </summary>
    public static void RefreshSceneCameraOnlyProps()
    {
        RegisteredProps.RemoveAll(p => p == null);

        int camOnlyLayer = MetroPolaroidCameraController.CameraOnlyLayer;
        Transform[] allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null) continue;

            // Skip dynamic roots managed by WaitingPlatformLoopController
            if (IsUnderManagedDynamicRoot(tr)) continue;

            GameObject go = tr.gameObject;
            bool hasComponent = go.GetComponent<CameraOnlyProp>() != null;
            bool hasTag = SafeCompareTag(go, CameraOnlyTag);
            bool hasLayer = go.layer == camOnlyLayer;

            if (!hasComponent && !hasTag && !hasLayer) continue;

            // If an ancestor already handles this hierarchy via affectChildren, skip redundant child registration
            Transform parent = tr.parent;
            if (!hasComponent && parent != null && parent.GetComponentInParent<CameraOnlyProp>(true) != null)
            {
                continue;
            }
            if (!hasComponent && parent != null && HasTaggedOrLayeredAncestor(parent, camOnlyLayer))
            {
                continue;
            }

            CameraOnlyProp prop = go.GetComponent<CameraOnlyProp>();
            if (prop == null)
            {
                prop = go.AddComponent<CameraOnlyProp>();
            }
            if (!RegisteredProps.Contains(prop))
            {
                RegisteredProps.Add(prop);
            }
        }

        bool open = MetroPolaroidCameraController.IsViewfinderOpen;
        for (int i = 0; i < RegisteredProps.Count; i++)
        {
            if (RegisteredProps[i] != null)
            {
                RegisteredProps[i].ApplyState(open);
            }
        }

        EnsureAllGameplayCamerasMask(open);
    }

    public static void NotifyViewfinderStateChanged(bool viewfinderOpen)
    {
        RefreshSceneCameraOnlyProps();
        for (int i = 0; i < RegisteredProps.Count; i++)
        {
            if (RegisteredProps[i] != null)
            {
                RegisteredProps[i].ApplyState(viewfinderOpen);
            }
        }
        EnsureAllGameplayCamerasMask(viewfinderOpen);
    }

    public static void EnsureAllGameplayCamerasMask(bool viewfinderOpen)
    {
        int camOnlyBit = 1 << MetroPolaroidCameraController.CameraOnlyLayer;
        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
        {
            Camera cam = cameras[i];
            if (cam == null) continue;

            // Only touch main/gameplay/player cameras; leave dedicated render-texture or UI cams alone unless they include CameraOnly
            bool isGameplayCam = cam.CompareTag("MainCamera") ||
                                 cam.name.Contains("PlayerCamera") ||
                                 cam.name.Contains("Main Camera");
            if (!isGameplayCam) continue;

            if (!SavedCameraMasks.ContainsKey(cam))
            {
                SavedCameraMasks[cam] = cam.cullingMask;
            }

            if (viewfinderOpen)
            {
                cam.cullingMask |= camOnlyBit;
            }
            else
            {
                cam.cullingMask &= ~camOnlyBit;
            }
        }
    }

    private static bool IsUnderManagedDynamicRoot(Transform tr)
    {
        while (tr != null)
        {
            if (tr.name == "PhantomTrain_Loop3" || tr.name == "StairsGhostRunner_Loop3")
            {
                return true;
            }
            tr = tr.parent;
        }
        return false;
    }

    private static bool HasTaggedOrLayeredAncestor(Transform t, int camOnlyLayer)
    {
        while (t != null)
        {
            if (SafeCompareTag(t.gameObject, CameraOnlyTag) || t.gameObject.layer == camOnlyLayer)
            {
                return true;
            }
            t = t.parent;
        }
        return false;
    }

    private void CacheChildComponents()
    {
        if (_cachedComponents) return;
        _cachedComponents = true;

        _cachedLights.Clear();
        _initiallyEnabledColliders.Clear();

        if (affectChildren)
        {
            GetComponentsInChildren(true, _cachedLights);
            var cols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && cols[i].enabled)
                {
                    _initiallyEnabledColliders.Add(cols[i]);
                }
            }
        }
        else
        {
            Light l = GetComponent<Light>();
            if (l != null) _cachedLights.Add(l);
            var cols = GetComponents<Collider>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && cols[i].enabled)
                {
                    _initiallyEnabledColliders.Add(cols[i]);
                }
            }
        }
    }

    public void ApplyState(bool viewfinderOpen)
    {
        CacheChildComponents();

        int camOnlyLayer = MetroPolaroidCameraController.CameraOnlyLayer;
        if (affectChildren)
        {
            foreach (Transform tr in GetComponentsInChildren<Transform>(true))
            {
                if (tr != null)
                {
                    tr.gameObject.layer = camOnlyLayer;
                }
            }
        }
        else
        {
            gameObject.layer = camOnlyLayer;
        }

        if (toggleChildLights)
        {
            for (int i = 0; i < _cachedLights.Count; i++)
            {
                if (_cachedLights[i] != null)
                {
                    _cachedLights[i].enabled = viewfinderOpen;
                }
            }
        }

        if (disableCollidersWhenHidden)
        {
            for (int i = 0; i < _initiallyEnabledColliders.Count; i++)
            {
                if (_initiallyEnabledColliders[i] != null)
                {
                    _initiallyEnabledColliders[i].enabled = viewfinderOpen;
                }
            }
        }
    }
}
