using UnityEngine;

/// <summary>
/// Physical retro Polaroid camera pickup dropped behind the Bully on the final loop.
/// Implements IInteractable so NpcInteractionText prompts and picks it up cleanly on PC & Mobile.
/// </summary>
[DisallowMultipleComponent]
public class MetroPolaroidCameraProp : MonoBehaviour, IInteractable
{
    public event System.Action OnPickedUp;

    [SerializeField] private float minGroundY = 1.44f;

    private bool _pickedUp = false;
    private Rigidbody _rb;

    public string PromptMessage => _pickedUp
        ? string.Empty
        : LocalizationManager.Resolve("prompt_pickup_camera", "Pick up camera");

    public void Interact()
    {
        if (_pickedUp)
            return;

        _pickedUp = true;

        foreach (var col in GetComponentsInChildren<Collider>(true))
        {
            if (col != null) col.enabled = false;
        }

        OnPickedUp?.Invoke();

        if (Application.isPlaying)
        {
            Destroy(gameObject);
        }
        else
        {
            DestroyImmediate(gameObject);
        }
    }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (!Application.isPlaying || _pickedUp)
            return;

        if (transform.position.y < minGroundY)
        {
            Vector3 p = transform.position;
            p.y = minGroundY;
            transform.position = p;

            if (_rb != null)
            {
                Vector3 v = _rb.linearVelocity;
                if (v.y < 0f) v.y = 0f;
                _rb.linearVelocity = v;
            }
        }
    }

    /// <summary>
    /// Spawns a physical dropped camera prop behind the Bully with generous pickup collider and floor safety.
    /// </summary>
    public static MetroPolaroidCameraProp SpawnDroppedCamera(Vector3 spawnPos, Vector3 tossVelocity, float groundFloorY = 1.44f)
    {
        GameObject root = new GameObject("Loop3_DroppedCameraProp");
        root.layer = 3; // Gameplay raycast layer
        root.transform.position = spawnPos;
        root.transform.rotation = Quaternion.Euler(4f, 32f, -6f);

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.size = new Vector3(0.36f, 0.24f, 0.28f);
        box.center = Vector3.zero;

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 0.8f;
        rb.linearDamping = 1.6f;
        rb.angularDamping = 2.8f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        if (Application.isPlaying)
        {
            rb.linearVelocity = tossVelocity;
            rb.angularVelocity = new Vector3(1.5f, 3.2f, -1.2f);
        }

        MetroPolaroidCameraProp prop = root.AddComponent<MetroPolaroidCameraProp>();
        prop.minGroundY = groundFloorY;

        BuildCameraVisual(root.transform, includeGroundLight: true, targetLayer: 3);
        return prop;
    }

    /// <summary>
    /// Builds a retro Polaroid-style handheld camera model matching the Unholy Pepperoni reference aesthetic.
    /// </summary>
    public static GameObject BuildCameraVisual(Transform parent, bool includeGroundLight = false, int targetLayer = 0)
    {
        GameObject visualRoot = new GameObject("PolaroidCameraVisual");
        visualRoot.layer = targetLayer;
        if (parent != null)
        {
            visualRoot.transform.SetParent(parent, false);
        }

        Material tealMat = CreateSolidMaterial(new Color(0.11f, 0.30f, 0.32f, 1f), 0.10f, 0.38f);
        Material yellowMat = CreateSolidMaterial(new Color(0.92f, 0.74f, 0.16f, 1f), 0.08f, 0.42f);
        Material darkPlasticMat = CreateSolidMaterial(new Color(0.06f, 0.07f, 0.08f, 1f), 0.12f, 0.45f);
        Material metalMat = CreateSolidMaterial(new Color(0.64f, 0.67f, 0.70f, 1f), 0.82f, 0.65f);
        Material glassMat = CreateSolidMaterial(new Color(0.02f, 0.04f, 0.06f, 1f), 0.20f, 0.92f);
        Material flashMat = CreateSolidMaterial(new Color(0.75f, 0.80f, 0.84f, 1f), 0.10f, 0.75f, new Color(0.15f, 0.18f, 0.20f));
        Material ledMat = CreateSolidMaterial(new Color(0.15f, 0.95f, 0.55f, 1f), 0f, 0.5f, new Color(0.25f, 1.4f, 0.7f));

        // Main boxy body
        CreatePart(PrimitiveType.Cube, "Body", visualRoot.transform, Vector3.zero, Vector3.zero, new Vector3(0.185f, 0.125f, 0.115f), tealMat, targetLayer);

        // Iconic yellow left-side accent trim
        CreatePart(PrimitiveType.Cube, "LeftYellowAccent", visualRoot.transform, new Vector3(-0.086f, 0.002f, 0f), Vector3.zero, new Vector3(0.020f, 0.108f, 0.104f), yellowMat, targetLayer);

        // Top viewfinder & flash housing bump
        CreatePart(PrimitiveType.Cube, "TopHousing", visualRoot.transform, new Vector3(-0.006f, 0.076f, -0.004f), Vector3.zero, new Vector3(0.125f, 0.032f, 0.084f), darkPlasticMat, targetLayer);

        // Rear dark screen / panel + 4 small round buttons (visible when held in hand)
        CreatePart(PrimitiveType.Cube, "RearPanel", visualRoot.transform, new Vector3(0f, 0.006f, -0.058f), Vector3.zero, new Vector3(0.140f, 0.082f, 0.006f), darkPlasticMat, targetLayer);
        for (int i = 0; i < 4; i++)
        {
            float bx = -0.045f + i * 0.030f;
            CreatePart(PrimitiveType.Cylinder, $"RearButton_{i}", visualRoot.transform, new Vector3(bx, -0.045f, -0.059f), new Vector3(90f, 0f, 0f), new Vector3(0.011f, 0.004f, 0.011f), metalMat, targetLayer);
        }
        CreatePart(PrimitiveType.Cube, "RearViewfinderGlass", visualRoot.transform, new Vector3(0f, 0.076f, -0.047f), Vector3.zero, new Vector3(0.034f, 0.018f, 0.006f), glassMat, targetLayer);
        CreatePart(PrimitiveType.Sphere, "ReadyLED", visualRoot.transform, new Vector3(0.036f, 0.076f, -0.048f), Vector3.zero, new Vector3(0.008f, 0.008f, 0.008f), ledMat, targetLayer);

        // Front protruding lens barrel + glossy inner glass
        CreatePart(PrimitiveType.Cylinder, "LensOuter", visualRoot.transform, new Vector3(0.006f, -0.006f, 0.068f), new Vector3(90f, 0f, 0f), new Vector3(0.074f, 0.018f, 0.074f), darkPlasticMat, targetLayer);
        CreatePart(PrimitiveType.Cylinder, "LensRim", visualRoot.transform, new Vector3(0.006f, -0.006f, 0.074f), new Vector3(90f, 0f, 0f), new Vector3(0.062f, 0.015f, 0.062f), metalMat, targetLayer);
        CreatePart(PrimitiveType.Cylinder, "LensGlass", visualRoot.transform, new Vector3(0.006f, -0.006f, 0.078f), new Vector3(90f, 0f, 0f), new Vector3(0.050f, 0.015f, 0.050f), glassMat, targetLayer);

        // Front flash & silver shutter button
        CreatePart(PrimitiveType.Cube, "FlashWindow", visualRoot.transform, new Vector3(-0.042f, 0.076f, 0.038f), Vector3.zero, new Vector3(0.042f, 0.020f, 0.006f), flashMat, targetLayer);
        CreatePart(PrimitiveType.Cylinder, "ShutterButton", visualRoot.transform, new Vector3(0.062f, 0.068f, 0.022f), Vector3.zero, new Vector3(0.022f, 0.008f, 0.022f), metalMat, targetLayer);

        if (includeGroundLight)
        {
            GameObject lightGo = new GameObject("CameraPickupBeaconLight");
            lightGo.layer = targetLayer;
            lightGo.transform.SetParent(visualRoot.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);

            Light beacon = lightGo.AddComponent<Light>();
            beacon.type = LightType.Point;
            beacon.color = new Color(0.92f, 0.96f, 0.90f, 1f);
            beacon.intensity = 1.15f;
            beacon.range = 2.3f;
            beacon.shadows = LightShadows.None;
        }

        return visualRoot;
    }

    private static GameObject CreatePart(
        PrimitiveType type,
        string partName,
        Transform parent,
        Vector3 localPos,
        Vector3 localEuler,
        Vector3 localScale,
        Material mat,
        int layer)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.layer = layer;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localEulerAngles = localEuler;
        part.transform.localScale = localScale;

        Collider col = part.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying)
                Destroy(col);
            else
                DestroyImmediate(col);
        }

        MeshRenderer mr = part.GetComponent<MeshRenderer>();
        if (mr != null && mat != null)
        {
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        return part;
    }

    private static Material CreateSolidMaterial(Color baseColor, float metallic, float smoothness, Color? emission = null)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.SetColor("_BaseColor", baseColor);
        mat.color = baseColor;
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
        }
        return mat;
    }
}
