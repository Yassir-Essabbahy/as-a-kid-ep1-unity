#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>Checks the open episode scene without playing, loading, saving or modifying scenes.</summary>
public static class MetroStoryVerificationTest
{
    public struct TestResult
    {
        public string testName;
        public bool passed;
        public string details;
    }

    [MenuItem("Tools/Barzakh/Verify open Story scene")]
    public static void Verify()
    {
        var tests = RunAllTests();
        var failed = tests.Where(t => !t.passed).ToList();
        foreach (var test in failed) Debug.LogError(test.testName + " — " + test.details);
        Debug.Log($"Barzakh verification passed {tests.Count - failed.Count}/{tests.Count} checks.");
    }

    public static List<TestResult> RunAllTests()
    {
        var results = new List<TestResult>();
        void Check(string name, Func<bool> test, string failure)
        {
            bool ok;
            try { ok = test(); }
            catch (Exception e) { ok = false; failure += " " + e.Message; }
            results.Add(new TestResult { testName = name, passed = ok, details = ok ? "OK" : failure });
        }

        var scene = SceneManager.GetActiveScene();
        Check("Story scene", () => !Application.isPlaying && scene.path == "Assets/Scenes/Story.unity",
            "Open Assets/Scenes/Story.unity in Edit mode.");
        if (!results[0].passed) return results;

        var roots = scene.GetRootGameObjects();
        T[] All<T>() where T : Component => roots.SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
        var nodes = All<Transform>();
        var loops = All<WaitingPlatformLoopController>();
        Check("Episode route", () =>
        {
            var path = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var episode = new[] { "MainMenu", "House_Export", "Start", "Story", "MoroccanBeach", "Ending", "Credits" };
            return episode.Select(n => $"Assets/Scenes/{n}.unity").SequenceEqual(path) && path.All(File.Exists);
        }, "Check the enabled opening, station, beach, ending and credits in Build Profiles.");
        Check("Scene scripts", () => nodes.All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0),
            "At least one object has a missing script.");
        Check("Station controller", () => loops.Length == 1 && loops[0].isActiveAndEnabled,
            "Expected one active WaitingPlatformLoopController.");
        if (loops.Length != 1) return results;
        var loop = loops[0];
        var lighting = loop.lighting;
        var story = loop.story;

        Check("Three platform modules", () =>
        {
            var shell = roots.Single(g => g.name == "Floor1").transform.Find("Metro/Structure");
            var modules = shell.GetComponentsInChildren<MeshRenderer>().Where(r => r.transform.parent == shell)
                .OrderBy(r => r.bounds.center.z).ToArray();
            return modules.Select(r => r.name).SequenceEqual(new[] { "P1", "P2", "P3" }) &&
                Enumerable.Range(1, 2).All(i => Mathf.Abs(modules[i].bounds.min.z - modules[i-1].bounds.max.z) < .01f);
        }, "Expected three contiguous station bays with seams under a centimetre.");
        Check("Single platform", () => All<FloorManager>().Length == 0 && All<ElevatorButton>().Length == 0 &&
            !nodes.Any(t => t.name == "Floor2" || t.name == "Floor3" || t.name.Contains("Elevator")),
            "Remove leftover upper platforms or elevator objects.");
        Check("Wake and controls", () => loop.player && loop.player.playerCamera && loop.fader && story &&
            story.objectiveText && All<FallCutscene>().Any(f => f.isActiveAndEnabled) &&
            All<NpcInteractionText>().Any(t => t.isActiveAndEnabled), "Check the player, wake-up, fader, prompts and objective.");
        Check("Bench interactions", () =>
        {
            var targets = new[] { loop.bagReach, loop.ticketReach, loop.cameraReach };
            return loop.bag && loop.reservedPlace && loop.ticket && loop.pocketCamera &&
                targets.Select(t => t.action).SequenceEqual(new[] { StationInteraction.Action.SaveSeat,
                    StationInteraction.Action.ReadTicket, StationInteraction.Action.TakeCamera }) &&
                targets.All(t => t.station == loop && t.GetComponent<BoxCollider>().isTrigger) &&
                targets[0].isActiveAndEnabled && !targets[1].isActiveAndEnabled && !targets[2].isActiveAndEnabled;
        }, "Wire the bag, spare ticket and camera to their own trigger volumes. Only the bag starts enabled.");
        Check("Breaker solution", () => loop.breaker &&
            loop.breaker.targetPattern.SequenceEqual(new[] { true, true, false, true, true }) &&
            loop.breaker.switchTriggers.Length == 5 && loop.breaker.switchTriggers.All(s => s.switchTransform),
            "Check the five switch targets and the 1, 2, 4, 5 solution.");
        Check("Platform cast", () => loop.passengers.Select(n => n.NpcId).OrderBy(id => id)
            .SequenceEqual(new[] { "baba", "mama", "neighbor", "shopowner", "teacher", "traveler" }) &&
            loop.passengers.All(n => n.isActiveAndEnabled && n.GetComponent<Collider>()) && loop.friend && loop.brother,
            "Verify all six passengers, the friend, the brother and their conversation colliders.");
        Check("Viewfinder reveal", () => loop.viewfinder && loop.train && loop.leftDoor && loop.rightDoor &&
            loop.brother.transform.IsChildOf(loop.train) && !loop.train.gameObject.activeSelf &&
            loop.train.GetComponentsInChildren<Renderer>(true).All(r => r.gameObject.layer == MetroPolaroidCameraController.CameraOnlyLayer) &&
            (loop.player.playerCamera.cullingMask & 1 << MetroPolaroidCameraController.CameraOnlyLayer) == 0,
            "Check the hidden train, the two doors and the camera-only render layer.");
        Check("Field recordings", () => loop.effects && loop.carriage && loop.paper && loop.oceanWavesClip &&
            loop.electricShortClip && loop.trainDoor && loop.rolling && loop.paChimeClip,
            "Check the two audio sources and station recordings.");
        Check("Office and dark room", () => loop.upstairsMeetingRoom && story.doorObject && story.doorTrigger &&
            story.doorObject.transform.position.z < loop.player.transform.position.z && story.interrogationWideVCam &&
            story.interrogationTeacherVCam && story.interrogationMotherVCam && story.interrogationFatherVCam &&
            story.darkRoomObject && story.darkRoomVcam && lighting.officeGlow && lighting.officePanes.Length > 0 &&
            lighting.threshold && lighting.doorSpill, "Check the office behind spawn, its light cue and the cinematic cameras.");
        Check("Station renderer", () => RendererReady(loop.player.playerCamera),
            "Check the station lens shader, camera and both quality profiles.");
        Check("Light fixtures", () =>
        {
            var lamps = lighting.GetComponentsInChildren<Light>().Where(l => l.enabled).ToArray();
            return lighting.platformCircuit.Length == 5 && lighting.platformCircuit.All(l => l && l.enabled) &&
                lighting.tubes.Length == 8 && lighting.tubes.All(r => r && r.sharedMaterial == lighting.tubeOn) &&
                lighting.tubeOff && lamps.Count(l => l.name.StartsWith("Platform ")) == 4 &&
                lamps.Count(l => l.name.StartsWith("Sodium ")) == 3 && lamps.All(l => l.lightmapBakeType == LightmapBakeType.Baked);
        }, "Check the four twin tubes, three track lamps and baked lamp modes.");
        Check("Bakes and probes", () => LightingReady(lighting),
            "Regenerate both lightmap sets and the matching light and reflection probes.");
        Check("Timetable and arrivals", () =>
        {
            var board = All<StationArrivalDisplay>().Single();
            return board.station == loop && board.service && board.faces.Length == 2 && board.faces.All(t => t && t.font) &&
                lighting.televisions.Length == 2 && lighting.televisions.All(r => r && r.sharedMaterial == lighting.timetableOn) &&
                lighting.timetableOn.GetTexture("_EmissionMap") && lighting.timetableOff && !ShaderUtil.ShaderHasError(lighting.timetableOn.shader) &&
                !nodes.Any(t => t.name == "Wayfinding band" || t.name == "Platform board" || t.name == "Platform frieze");
        }, "Check both TV screens, their emission map and the live arrival display. Remove obsolete bands or wall signs.");
        Check("Wall art", () =>
        {
            var prints = nodes.Single(t => t.name == "Wall art").GetComponentsInChildren<MeshRenderer>()
                .Where(r => r.name != "Mount").OrderBy(r => r.bounds.center.z).ToArray();
            return prints.Length >= 6 && prints.All(r => r.enabled && r.sharedMaterial.mainTexture && r.probeAnchor &&
                r.lightProbeUsage == LightProbeUsage.BlendProbes && r.lightmapIndex < 0) &&
                prints.Any(r => r.sharedMaterial.mainTexture.name == "TrainSystemTexture") &&
                Enumerable.Range(1, prints.Length - 1).All(i => !prints[i].bounds.Intersects(prints[i-1].bounds));
        }, "Keep the original prints clear of each other and lit by probes. Their meshes have no secondary UVs.");
        Check("Episode localization", () => HasDialogue(loop),
            "Verify the CSV header, duplicate keys, empty translations, station exchanges and beach transition.");
        return results;
    }

    static bool RendererReady(Camera camera)
    {
        var urp = camera.GetComponent<UniversalAdditionalCameraData>();
        int index = new SerializedObject(urp).FindProperty("m_RendererIndex").intValue;
        var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Station_Renderer.asset");
        var feature = data.rendererFeatures.OfType<FullScreenPassRendererFeature>().Single();
        if (!urp.renderPostProcessing || !feature.isActive || !feature.passMaterial ||
            ShaderUtil.ShaderHasError(feature.passMaterial.shader)) return false;
        foreach (string target in new[] { "PC", "Mobile" })
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"Assets/Settings/{target}_RPAsset.asset");
            var renderers = new SerializedObject(asset).FindProperty("m_RendererDataList");
            if (index <= 0 || renderers.arraySize <= index || renderers.GetArrayElementAtIndex(index).objectReferenceValue != data)
                return false;
        }
        return true;
    }

    static bool LightingReady(StationLighting station)
    {
        var maps = LightmapSettings.lightmaps;
        if (maps.Length == 0 || maps.Length != station.emergencyLight.Length || maps.Length != station.emergencyDirection.Length)
            return false;
        bool Match(Texture a, Texture b) => a && b && a != b && a.width == b.width && a.height == b.height;
        for (int i = 0; i < maps.Length; ++i)
            if (!Match(maps[i].lightmapColor, station.emergencyLight[i]) ||
                !Match(maps[i].lightmapDir, station.emergencyDirection[i])) return false;
        var probes = LightmapSettings.lightProbes;
        return probes && probes.count > 0 && station.emergencyProbeCoefficients.Length == 27 * probes.count &&
            station.platformReflection && Match(station.platformReflection.bakedTexture, station.emergencyReflection);
    }

    static bool HasDialogue(WaitingPlatformLoopController loop)
    {
        var rows = File.ReadLines("Assets/Resources/Localization/dialogue.csv")
            .Where(line => !string.IsNullOrWhiteSpace(line) && !line.StartsWith("#")).ToArray();
        if (rows[0] != "key,en,fr,ar,darija") return false;
        var keys = new HashSet<string>();
        foreach (string line in rows.Skip(1))
        {
            var columns = LocalizationManager.ParseLine(line);
            if (columns.Length != 5 || columns.Any(string.IsNullOrWhiteSpace) || !keys.Add(columns[0])) return false;
        }
        var required = new List<string>
        {
            "seat_talk", "seat_save", "seat_wait", "seat_ticket", "seat_two", "seat_friend", "seat_friend_done", "seat_office_open",
            "prompt_pickup_camera", "prompt_open_fusebox", "npc_brother_ghost_greeting", "npc_brother_ghost_done",
            "teacher_ending_01", "teacher_ending_02"
        };
        foreach (var npc in loop.passengers)
            for (int i = 1; i <= 2; i++) required.Add($"seat_{npc.NpcId}_{i}");
        foreach (var obj in "first breaker second friend camera train touch raise office".Split(' ')) required.Add("seat_obj_" + obj);
        for (int i = 1; i <= 3; i++)
        {
            required.Add("npc_brother_ghost_q" + i);
            required.Add("npc_brother_ghost_a" + i);
        }
        for (int i = 1; i <= 8; i++) required.Add($"cinematic_{i:00}");
        for (int i = 1; i <= 4; i++) required.Add($"darkroom_{i:00}");
        for (int i = 1; i <= 6; i++) required.Add($"beach_intro_{i:00}");
        return required.All(keys.Contains);
    }
}
#endif
