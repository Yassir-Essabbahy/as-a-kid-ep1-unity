using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>Keep both station bakes in the same atlas layout and probe order.</summary>
public static class StationLightingBaker
{
    const string Folder = "Assets/Barzakh/Emergency";

    [MenuItem("Tools/Barzakh/Bake station and blackout")]
    public static void Bake()
    {
        var scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || Lightmapping.isRunning || SceneManager.sceneCount != 1 ||
            scene.path != "Assets/Scenes/Story.unity" || scene.isDirty)
            throw new InvalidOperationException("Save Story and open it alone in Edit mode before baking.");

        var station = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<StationLighting>()).Single();
        if (!station.platformReflection || station.platformReflection.mode != ReflectionProbeMode.Baked ||
            station.platformCircuit.Length == 0 || station.platformCircuit.Any(l => !l || !l.enabled ||
                l.lightmapBakeType != LightmapBakeType.Baked))
            throw new InvalidOperationException("Check the baked platform lights and reflection probe before baking.");

        void Circuit(bool dark)
        {
            foreach (var light in station.platformCircuit) light.enabled = !dark;
            station.SetFixtureMaterials(dark);
        }

        // Keep the standby results in memory until we know the normal bake can use them.
        // Never save the scene with the power switched off.
        byte[][] colors, directions;
        byte[] reflection;
        Vector3[] positions;
        SphericalHarmonicsL2[] coefficients;
        (MeshRenderer renderer, int atlas, Vector4 uv)[] layout;
        try
        {
            Circuit(true);
            BakeCurrentState();
            var maps = LightmapSettings.lightmaps;
            colors = maps.Select(m => Read(m.lightmapColor)).ToArray();
            directions = maps.Select(m => Read(m.lightmapDir)).ToArray();
            reflection = Read(station.platformReflection.bakedTexture);
            positions = LightmapSettings.lightProbes.positions;
            coefficients = LightmapSettings.lightProbes.bakedProbes;
            layout = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>())
                .Where(r => r.lightmapIndex >= 0 && r.lightmapIndex < maps.Length)
                .Select(r => (r, r.lightmapIndex, r.lightmapScaleOffset)).ToArray();
        }
        finally
        {
            Circuit(false);
        }

        BakeCurrentState();
        var normal = LightmapSettings.lightmaps;
        if (colors.Length != normal.Length || layout.Any(item => item.atlas != item.renderer.lightmapIndex ||
            (item.renderer.lightmapScaleOffset - item.uv).sqrMagnitude > 1e-8f))
            throw new InvalidOperationException("Lightmap packing changed between bakes. Check the static meshes.");

        var points = LightmapSettings.lightProbes.positions;
        if (positions.Length != points.Length) throw new InvalidOperationException("Probe count changed during baking.");
        var standby = new float[points.Length * 27];
        int offset = 0;
        foreach (var point in points)
        {
            // Unity can reorder probes during tetrahedralization.
            int index = Array.FindIndex(positions, p => (point - p).sqrMagnitude < 1e-6f);
            if (index < 0) throw new InvalidOperationException("Probe positions changed during baking.");
            for (int channel = 0; channel < 3; channel++)
                for (int band = 0; band < 9; band++)
                    standby[offset++] = coefficients[index][channel, band];
        }

        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Barzakh", "Emergency");
        var light = new Texture2D[normal.Length];
        var direction = new Texture2D[normal.Length];
        for (int i = 0; i < normal.Length; i++)
        {
            light[i] = Store(normal[i].lightmapColor, $"Standby-{i}", colors[i]);
            direction[i] = Store(normal[i].lightmapDir, $"Standby-{i}-direction", directions[i]);
        }
        station.emergencyReflection = Store((Cubemap)station.platformReflection.bakedTexture, "Standby-reflection", reflection);
        station.emergencyLight = light;
        station.emergencyDirection = direction;
        station.emergencyProbeCoefficients = standby;
        EditorUtility.SetDirty(station);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save the station bakes.");
        AssetDatabase.SaveAssets();
        Debug.Log($"Baked both station states with {normal.Length} directional atlases, {layout.Length} renderers and {points.Length} probes.");
    }

    static void BakeCurrentState()
    {
        if (!Lightmapping.Bake() || LightmapSettings.lightmaps.Length == 0 || !LightmapSettings.lightProbes)
            throw new InvalidOperationException("Station bake failed or was cancelled.");
    }

    static byte[] Read(Texture source) => File.ReadAllBytes(AssetDatabase.GetAssetPath(source));

    static T Store<T>(T source, string name, byte[] pixels) where T : Texture
    {
        string path = AssetDatabase.GetAssetPath(source);
        string target = $"{Folder}/{name}{Path.GetExtension(path)}";
        // Copy the import settings on first use, then preserve the asset reference on subsequent bakes.
        if (!File.Exists(target) && !AssetDatabase.CopyAsset(path, target))
            throw new IOException("Cannot create " + target);
        File.WriteAllBytes(target, pixels);
        AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var texture = AssetDatabase.LoadAssetAtPath<T>(target);
        if (!texture || texture.width != source.width || texture.height != source.height)
            throw new IOException("Invalid standby texture " + target);
        return texture;
    }
}
