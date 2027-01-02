using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Switch the baked platform between mains and trackside emergency lighting.</summary>
public sealed class StationLighting : MonoBehaviour
{
    [Tooltip("Baked lights that go out with the platform circuit.")]
    public Light[] platformCircuit;
    public MeshRenderer[] tubes;
    public Material tubeOn, tubeOff;
    public MeshRenderer[] televisions;
    public Material timetableOn, timetableOff;
    public ReflectionProbe platformReflection;
    public Cubemap emergencyReflection;
    public Texture2D[] emergencyLight, emergencyDirection;
    [HideInInspector] public float[] emergencyProbeCoefficients;
    public MeshRenderer[] officePanes;
    public Material officeGlow;
    public GameObject threshold, doorSpill;

    LightmapData[] daylight;
    LightProbes normalProbes, standbyProbes;
    float originalFog;
    public bool IsDark { get; private set; }

    // Bakes and gameplay must show the same fixtures in each state.
    public void SetFixtureMaterials(bool dark)
    {
        foreach (var tube in tubes) tube.sharedMaterial = dark ? tubeOff : tubeOn;
        foreach (var screen in televisions) screen.sharedMaterial = dark ? timetableOff : timetableOn;
    }

    public void SetBlackout(bool dark)
    {
        if (dark == IsDark) return;
        if (dark && (emergencyLight == null || emergencyLight.Length == 0 ||
            emergencyLight.Length != LightmapSettings.lightmaps.Length ||
            emergencyDirection == null || emergencyDirection.Length != emergencyLight.Length))
        {
            Debug.LogError("The standby bake does not match the platform lightmaps.", this);
            return;
        }
        IsDark = dark;
        SetFixtureMaterials(dark);
        if (platformReflection && emergencyReflection)
        {
            platformReflection.customBakedTexture = dark ? emergencyReflection : null;
            platformReflection.mode = dark ? ReflectionProbeMode.Custom : ReflectionProbeMode.Baked;
        }
        if (dark)
        {
            daylight = LightmapSettings.lightmaps;
            originalFog = RenderSettings.fogDensity;
            var emergency = new LightmapData[emergencyLight.Length];
            for (int i = 0; i < emergency.Length; ++i)
                emergency[i] = new LightmapData { lightmapColor = emergencyLight[i], lightmapDir = emergencyDirection[i] };
            LightmapSettings.lightmaps = emergency;
            var probes = LightmapSettings.lightProbes;
            if (probes != null && emergencyProbeCoefficients != null &&
                probes.count * 27 == emergencyProbeCoefficients.Length)
            {
                normalProbes = probes;
                standbyProbes = Instantiate(probes);
                var dim = new SphericalHarmonicsL2[probes.count];
                int k = 0;
                for (int i = 0; i < dim.Length; ++i)
                for (int channel = 0; channel < 3; ++channel)
                for (int n = 0; n < 9; ++n)
                    dim[i][channel, n] = emergencyProbeCoefficients[k++];
                standbyProbes.bakedProbes = dim;
                LightmapSettings.lightProbes = standbyProbes;
            }
            RenderSettings.fogDensity = originalFog * 1.45f;
        }
        else
        {
            LightmapSettings.lightmaps = daylight;
            if (normalProbes && LightmapSettings.lightProbes == standbyProbes)
                LightmapSettings.lightProbes = normalProbes;
            if (standbyProbes)
            {
                Destroy(standbyProbes);
                standbyProbes = null;
            }
            RenderSettings.fogDensity = originalFog;
        }
    }

    void OnDisable()
    {
        if (IsDark && gameObject.scene == UnityEngine.SceneManagement.SceneManager.GetActiveScene())
            SetBlackout(false);
        else if (standbyProbes) Destroy(standbyProbes);
    }

    public void LightOffice()
    {
        foreach (var pane in officePanes) pane.sharedMaterial = officeGlow;
        threshold.SetActive(true);
        doorSpill.SetActive(true);
    }
}
