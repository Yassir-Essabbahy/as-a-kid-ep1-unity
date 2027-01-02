# As A Kid — Episode 1 (`as-a-kid-ep1-unity`)

A PSX-style first-person psychological adventure for PC and Android. The repository targets Unity 6 (`6000.4.4f1`) with Universal Render Pipeline 17.4. The Barzakh station was baked and tested in Unity `6000.5.5f1` with URP 17.5.

For the complete narrative walkthrough and dialogue script from first scene to last, see [`STORY.md`](STORY.md).

---

## Episode 1 Build Scene Flow

Defined in [`ProjectSettings/EditorBuildSettings.asset`](ProjectSettings/EditorBuildSettings.asset):

1. [`Assets/Scenes/MainMenu.unity`](Assets/Scenes/MainMenu.unity) — Title screen, Episodes menu, Options (Language, Sensitivity, Sound, 60 FPS Lock, FPS Counter), and Credits trigger
2. [`Assets/Scenes/House_Export.unity`](Assets/Scenes/House_Export.unity) — Act I: Morning wake-up cinematic (`Mama` at the doorway, 3 blinks, alarm clock), washing face, dressing & taking backpack, getting the medical certificate from `Mama`, and leaving for school
3. [`Assets/Scenes/Start.unity`](Assets/Scenes/Start.unity) — Act II: Seated classroom lecture (`Teacher`), desk clue inspection (Pen, Drawing, Desk Carving), opening Page 54, and dream transition
4. [`Assets/Scenes/Story.unity`](Assets/Scenes/Story.unity) — In Act III the boy returns to the same station three times. A schoolbag, an unpunched ticket and a borrowed camera reveal who he saved a seat for.
5. [`Assets/Scenes/MoroccanBeach.unity`](Assets/Scenes/MoroccanBeach.unity) — Act IV: Shoreline confrontation with `Doudou`, gathering 3 Wood Logs and 1 Sail Cloth to build the 4-stage raft, and choosing between two endings
6. [`Assets/Scenes/Ending.unity`](Assets/Scenes/Ending.unity) — Act V: Classroom awakening (`Teacher` calling out while the boy has collapsed at his desk)
7. [`Assets/Scenes/Credits.unity`](Assets/Scenes/Credits.unity) — 4-shot Cinemachine vignette credits sequence returning to `MainMenu`

*(Note: `Assets/Scenes/Backrooms.unity` is present in `Assets/Scenes/` but disabled (`enabled: 0`) in build settings.)*

---

## Key Systems & Tooling

- **Multilingual Localization & RTL UI (`en`, `fr`, `ar`, `darija`)**
  - [`Assets/Resources/Localization/dialogue.csv`](Assets/Resources/Localization/dialogue.csv) contains the English, French, Arabic and Moroccan Darija lines and prompts.
  - [`LocalizationManager`](Assets/Scripts/Dialogue/LocalizationManager.cs) provides runtime lookup, automatic Arabic RTL shaping (`RTLTMPro`), fallback font setup, and `LocalizeStaticSceneUI()`.
  - [`DialogueWorkflowEditorWindow`](Assets/Editor/DialogueWorkflowEditorWindow.cs) (**Tools → Dialogue & Translation Manager** / **Window → Dialogue & Translation Manager**) organizes story dialogue, prompts, and UI strings in playthrough order for editing and translation review.
- **Station Gameplay, Controls & Touch Input**
  - [`WaitingPlatformLoopController`](Assets/Scripts/Story/WaitingPlatformLoopController.cs), [`StationInteraction`](Assets/Scripts/Story/StationInteraction.cs), [`MetroFuseBoxPuzzle`](Assets/Scripts/Elevator/MetroFuseBoxPuzzle.cs), [`ConversationUI`](Assets/Scripts/Conversation/ConversationUI.cs), and [`MetroStorySequenceController`](Assets/Scripts/Story/MetroStorySequenceController.cs) drive the three-visit station loop, service landing breaker cabinet, three-question conversation across the track, lit office cinematic, and dark room transition.
  - Aim at the object or person and press `E`, click, or tap the [center reticle](Assets/Scripts/UI/CenterInteractionReticle.cs). After the train leaves, turn back toward the starting point and open the illuminated office door.
  - Inside [`MetroFuseBoxPuzzle`](Assets/Scripts/Elevator/MetroFuseBoxPuzzle.cs), switches respond to clicks, taps, or PC keys `1`–`5`, and `Escape` or `E` exits inspection.
  - [`MetroPolaroidCameraController`](Assets/Scripts/Story/MetroPolaroidCameraController.cs) runs a live 4∶3 viewfinder. Use `F`, right-click or `C` to raise or lower it. Scroll to zoom from 1× to 3×. Press `Esc` to lower it. On touchscreens, use `CAM`, `+` and `−`. It never takes or stores photographs.
  - [`FirstPersonController`](Assets/ModularFirstPersonController/FirstPersonController/FirstPersonController.cs) and [`MobileTouchControls`](Assets/ModularFirstPersonController/FirstPersonController/MobileTouchControls.cs) provide multi-touch analog movement (`260x260` `JoystickBase` with safe-area clamping and `ActivePointer` tracking), right-side camera look, and mobile Interact/Drop buttons.
  - [`MobileControlsSetup`](Assets/Editor/MobileControlsSetup.cs) (**Tools → Setup Mobile Touch Controls**), [`SafeAreaHandler`](Assets/Scripts/UI/SafeAreaHandler.cs), [`MobileUIAdapter`](Assets/Scripts/UI/MobileUIAdapter.cs), and [`MobilePauseMenu`](Assets/Scripts/UI/MobilePauseMenu.cs) handle mobile layout, notches, prompt adaptation, and pause menus.
- **Station Look, URP Rendering & Settings**
  - Quality profiles in [`ProjectSettings/QualitySettings.asset`](ProjectSettings/QualitySettings.asset) map **`Mobile` (`0`)** to Android/iOS (`Mobile_RPAsset` + `Mobile_Renderer`) and **`PC` (`1`)** to Standalone (`PC_RPAsset` + `PC_Renderer`).
  - [`Story`](Assets/Scenes/Story.unity) selects the [station renderer](Assets/Settings/Station_Renderer.asset) on both quality profiles. It runs ambient occlusion and a [lens pass](Assets/Barzakh/StationLens.shader) with fine grain, subtle color separation at the edges and soft highlights. The other scenes keep their existing renderers.
  - The three bays retain their original PSX wall tiles and Moroccan prints. Four overhead fixtures light the worn platform tiles. Three yellow lamps on the far wall stay on during the outage. A double-sided clock follows the train, and the original TV pair uses the [station TV shader](Assets/Barzakh/StationTV.shader) for warm emissive timetable lettering. See [material and recording credits](Docs/Barzakh-sources.md).
  - [`GameSettingsManager`](Assets/Scripts/Settings/GameSettingsManager.cs) provides runtime language, sensitivity, audio volume, `60 FPS` cap toggle, and HUD FPS counter settings.

---

## Working on the station

Open [`Assets/Scenes/Story.unity`](Assets/Scenes/Story.unity) on its own. The numbered Story scenes are earlier studies. Use **Tools → Barzakh → Verify open Story scene** in Edit mode to check the episode route, interaction volumes, cast, camera layers, displays, localization and lighting references.

After changing static geometry, the lamps or the probe layout, save the scene and choose **Tools → Barzakh → Bake station and blackout**. The [baker](Assets/Editor/StationLightingBaker.cs) renders both states, checks atlas placement and reorders the emergency light probes to match the normal bake. Keep the updated scene, [normal lighting data](Assets/Scenes/Story/) and [emergency maps](Assets/Barzakh/Emergency/) together. A single regular light bake can invalidate the other state's atlas layout.

Keep the original poster meshes on **Blend Probes** with their light sample anchors. Their imported meshes lack the secondary UV set needed for lightmapping.

## Project Documentation

- [`STORY.md`](STORY.md) — Complete Episode 1 narrative from start to finish
- [`Docs/Barzakh-sources.md`](Docs/Barzakh-sources.md) — Surface, prop, and field-recording attributions for the underground station
- [`DIALOGUE_WAITING_PLATFORM_REVIEW.md`](DIALOGUE_WAITING_PLATFORM_REVIEW.md) — Archived dialogue review from an earlier `Story 1.unity` Waiting Platform draft
- [`Assets/DEVLOG.md`](Assets/DEVLOG.md) — Chronological development log covering early prototypes through Episode 1 completion, optimizations, and mobile polish
- [`MIGRATION_REPORT.md`](MIGRATION_REPORT.md) & [`MIGRATION_PLAN.md`](MIGRATION_PLAN.md) — Integration notes for `House_Export.unity`
