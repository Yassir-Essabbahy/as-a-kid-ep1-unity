# As A Kid | Episode 1

A solo-developed Moroccan psychological horror game made in Unity.

- 6,000+ downloads on itch.io
- Retro PSX visuals, narrative and environmental interactions

[Play the demo](https://yassir001.itch.io/as-a-kid-demo)

<details>
<summary>Technical documentation</summary>

## 🌟 Key Highlights & Milestones

* **6,000+ Downloads on itch.io**: Featured and played by numerous indie horror content creators worldwide.
* **Full Darija & English Localization**: Custom-engineered multi-language subtitle and dialogue system supporting both Darija (Moroccan Arabic) and English.
* **Retro PSX / VHS Aesthetic**: Implements custom vertex snapping, affine texture mapping, retro color palettes, and CRT scanline post-processing.
* **Expanding Universe**: Currently in active development of the sequel, *As A Kid: Barzakh*.

---

## 🕹️ Narrative & Gameplay Mechanics

### 1. Complex Narrative Sequencing
The game is driven by modular event-driven sequence managers:
* **Metro Corridor Sequence** (`MetroStorySequenceController.cs`): Orchestrates cinematic train arrival events, flickering lighting, environmental sound cues, and psychological manifestations.
* **Classroom Gaze Mechanic** (`ClassroomGazeScene.cs`): Detects player viewing angle and field-of-view; triggers chilling psychological events only when the player looks away or stares into specific dark corners.
* **Liminal Elevator State Machine** (`FloorManager.cs`, `ElevatorButton.cs`): Dynamic multi-floor transitions reflecting fragmented childhood memories.
* **Escape / Raft Construction Quest** (`RaftPlayerInteraction.cs`, `RaftBuildArea.cs`, `BeachEndingController.cs`): Interactive object collection and multi-stage assembly culminating in a bittersweet narrative finale.

### 2. Dialogue & Localization Engine
* Custom **`LocalizationManager`** supporting real-time language toggling (English / Darija) with CSV/JSON lookup tables.
* Decoupled dialogue events (`DialogueManager.cs`, `DialogueInputAdvancer.cs`, `DialogueFadeScreen.cs`) synchronizing audio voice lines, subtitles, and cinematic camera cuts.

### 3. Tactile Inspection & Interaction
* Raycast-driven physical interaction pipeline allowing inspection, pickup, and rotation of nostalgia-laden props (school bags, cassette tapes, domestic utensils).

---

## 🏗️ Technical Architecture & Script Hierarchy

```
Assets/Scripts/
├── Dialogue/
│   ├── LocalizationManager.cs          # Multi-language table lookup (Darija / English)
│   ├── DialogueManager.cs              # Dialogue state machine & UI typewriter effect
│   ├── DialogueInputAdvancer.cs        # Input handling for narrative branching
│   ├── CameraCutsceneController.cs     # Cinematic focus switching during dialogue
│   └── ClassroomGazeScene.cs           # Gaze-tracking psych mechanics in the classroom
├── Story/
│   ├── MetroStorySequenceController.cs # Master narrative controller for metro chapter (41KB)
│   ├── ClassroomEndingController.cs    # Classroom transition & puzzle logic
│   ├── PoolStoryManager.cs             # Dream sequence pool puzzle
│   └── DoorInteractable.cs             # Physical door pivots, locks, and keys
├── Raft/
│   ├── RaftPlayerInteraction.cs        # Crafting & item placement mechanics
│   ├── RaftBuildArea.cs                # Socket collision system for assembly
│   └── BeachEndingController.cs        # Cinematic beach sequence controller
├── Elevator/
│   ├── FloorManager.cs                 # Multi-floor dispatching & room loading
│   └── ElevatorButton.cs               # Interactive 3D elevator keypad
├── Carry/
│   ├── CarryableItem.cs                # Rigidbody physics item pickup & carry
│   └── TeddyFindQuest.cs               # Key story item quest manager
└── Screen/
    └── ScreenFader.cs                  # Smooth visual transitions between chapters
```

---

## 🎨 Art, Shaders & Sound Design

* **PSX Retro Shaders**: Built on Unity URP with custom render passes to simulate 32-bit hardware quirks: vertex coordinate truncation, low internal resolution scaling, and affine texture warping.
* **Atmospheric Soundscape**: Multi-layered ambient audio design with dynamic reverb zones capturing the quiet dread of empty concrete stairwells, metro subways, and rainy Moroccan streets.
* **Original 3D Modeling**: Handcrafted low-poly 3D models modeled in Blender, using authentic Moroccan architectural references, furniture, and textures.

---

## 🎮 Controls

| Action | Keyboard & Mouse |
| :--- | :--- |
| **Move** | `W`, `A`, `S`, `D` |
| **Look** | Mouse |
| **Interact / Inspect** | `E` or `Left Click` |
| **Advance Dialogue** | `Space` or `Left Click` |
| **Sprint** | `Left Shift` |
| **Pause Menu** | `Escape` |

---

## 💻 Unity Project Setup

### Requirements
* **Unity Version**: Unity 6 (6000.0+) or Unity 2022.3 LTS with Universal Render Pipeline (URP).
* **Render Pipeline**: Universal RP.

### Instructions
1. Clone the repository:
   ```bash
   git clone https://github.com/Yassir-Essabbahy/as-a-kid-ep1-unity.git
   ```
2. Open **Unity Hub** and click **Add** > **Add project from disk**.
3. Select the `as-a-kid-ep1-unity` root directory.
4. Open the project with Unity 6 (recommended) or Unity 2022.3 LTS.
5. In the Project window, navigate to `Assets/Scenes/` and load the start scene: `MainMenu.unity` or `IntroScene.unity`.
6. Press **Play** in the editor.

---

## 👨‍💻 Developer & Community

**Yassir ESSABAHY**  
* Solo Indie Game Developer & 3D Technical Artist  
* Itch.io: [yassir001.itch.io](https://yassir001.itch.io/)  
* Portfolio: [yassir-essabbahy.cv](https://yassir-essabbahy.cv)  
* LinkedIn: [linkedin.com/in/yessir001](https://www.linkedin.com/in/yessir001/)

</details>
