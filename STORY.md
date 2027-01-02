# As A Kid — Episode 1: Full Story (From First to Last)

> **Genre:** PSX-Style First-Person Psychological Narrative / Horror  
> **Languages Supported:** English (`en`), French (`fr`), Arabic (`ar`), and Darija (`darija`) via [`Assets/Resources/Localization/dialogue.csv`](Assets/Resources/Localization/dialogue.csv)  
> **Scene Progression:** [`MainMenu`](Assets/Scenes/MainMenu.unity) → [`House_Export`](Assets/Scenes/House_Export.unity) → [`Start`](Assets/Scenes/Start.unity) → [`Story`](Assets/Scenes/Story.unity) → [`MoroccanBeach`](Assets/Scenes/MoroccanBeach.unity) → [`Ending`](Assets/Scenes/Ending.unity) → [`Credits`](Assets/Scenes/Credits.unity)

---

## Core Premise & Characters

The protagonist (**Child**) is never given a spoken name. Recently discharged from the hospital after a drowning incident at the beach, he is returning to school for the first time. During that afternoon at the shore, the current carried him out, and his **Big Brother** pulled him back to land and drowned saving him. Consumed by survivor's guilt, the boy believes his brother died because he called out for help, and he keeps saving an empty place beside him at home, in class, and in his mind.

Inside his mind, that grief unfolds in one underground metro station revisited across three visits, where he saves a seat for his late brother. His stuffed teddy bear, **Doudou** (`دودو` in Arabic/Darija, `{TEDDY_NAME}` in dialogue data), watches silently from high spots during the station visits before speaking in the dark room and on the beach as the coping shield he built out of fear.

| Character | Role in Episode 1 |
|---|---|
| **Child** | Unnamed schoolboy protagonist returning to school and saving a seat for his late brother |
| **Big Brother** | The boy's late older brother who drowned pulling him back to shore, seen across the tracks through the camera viewfinder |
| **Doudou (`{TEDDY_NAME}`)** | His worn teddy bear who watches silently during the station visits, speaks in the dark room, and confronts him on the beach |
| **Mama (Mother)** | Wakes him for school at home, insists he hand his medical clearance certificate to the headmaster, sits on the platform, and meets with Baba and the Teacher in the lit office |
| **Baba (Father)** | Advises him to go straight to school and straight back home, waits on the platform, and speaks with Mama and the Teacher in the lit office |
| **Teacher** | Lectures the morning class (`Page 54`), sits on the platform, meets privately with the parents in the office about the boy saving a chair with his bag, and calls for help when he collapses in class |
| **Platform Passengers** | Familiar figures (`Neighbor`, `Shop Owner`, and `Old Traveler`) waiting on the platform benches whose single lines shift between the first and second visits |
| **Brother's Friend** | Boy who appears beside the bench on the third visit and leaves the brother's camera on the saved seat |

---

## Act 0 — Main Menu ([`MainMenu.unity`](Assets/Scenes/MainMenu.unity))

- **Entry Point:** Player selects **Episodes → Episode 1: Metro → Play** (or configured first scene `House_Export`).
- Selecting **Options** lets the player choose the language (`English`, `Arabic`, `French`, `Darija`), mouse/touch sensitivity, audio volume, FPS cap (`60 FPS` toggle), and HUD FPS counter.
- Pressing **Play** resets session flags (`HasSeenIntroThisSession`, `IsEndingActive`, `Metro_TicketFound`) and fades into [`House_Export.unity`](Assets/Scenes/House_Export.unity).

---

## Act I — Morning at Home ([`House_Export.unity`](Assets/Scenes/House_Export.unity))

### 1.1 Bedroom Wake-Up Cinematic
- The screen opens from darkness on a pillow perspective inside the boy's bedroom.
- **Mama** stands in the open bedroom doorway and calls out (`mama_doorway_wake`):
  > **Mama:** *"Yallah fyeq a wlidi, nod lmdrassa..."*
- Mama steps back and pulls the bedroom door shut (`Door5`) before returning to the kitchen stove (`Cooking_Loop`).
- An alarm clock (`AlarmClock`) rings while muffled by sleep (`550 Hz` → `1800 Hz` → `22000 Hz` low-pass filter) across three slow eyelid blinks (`EyelidBlink`).
- Reaching the clock stops the alarm with a click (`ClockClick`), followed by a morning breath sigh (`MorningBreath`), quiet morning birds ambience (`Birds.mp3`), and a smooth 5-second transition sitting up and standing beside the bed.

### 1.2 Morning Routine Objectives
Managed by [`HouseObjectiveController`](Assets/House/Scripts/HouseObjectiveController.cs):

1. **Wash Face (`phase = 0` — `house_objective_wash_face`):**
   - Attempting to put on clothes, grab the backpack, or talk to Mama beforehand prompts the boy or Mama to send him to the bathroom first (`house_need_wash_face` / `mama_remind_wash_face`).
   - Interacting with the bathroom washbasin ([`HouseWashBasinInteractable`](Assets/House/Scripts/HouseWashBasinInteractable.cs)) tilts the camera down into darkness while water splashes (`WaterSplashFace.wav`), then opens eyes with a refreshed sigh:
     > *"Face washed. Feeling awake!"* (`house_face_washed`)
2. **Get Dressed & Take Backpack (`phase = 1` — `house_objective_get_dressed`):**
   - Opening the wardrobe doors ([`HouseWardrobeInteractable`](Assets/House/Scripts/HouseWardrobeInteractable.cs)) and interacting again puts on school clothes during a quick dip to black (`ClothRustle.wav`).
   - Interacting with the school bag ([`HouseBackpackInteractable`](Assets/House/Scripts/HouseBackpackInteractable.cs)) collects the backpack.
3. **Talk to Mama (`phase = 2` — `house_objective_talk_mom`):**
   - Talking to **Mama** in the kitchen ([`HouseMamaDialogue`](Assets/House/Scripts/HouseMamaDialogue.cs)) reveals the fragile state behind his return to school (`mama_house_envelope`):
     > **Mama:** *"Take this. Hand it directly to the headmaster (Al-Mudir). Don't lose it... we had a hard time convincing the doctor you were ready to go back."*
   - Speaking to her again repeats `mama_house_reminder`: *"Don't lose that certificate. Head straight to school!"*
   - Optionally talking to **Baba** seated in the living room ([`HouseBabaDialogue`](Assets/House/Scripts/HouseBabaDialogue.cs)) gives `baba_house_advice`:
     > **Baba:** *"Watch the road. Straight to school, straight back home. No wandering off."*
   - Exploring the house reveals quiet environmental details: an always-empty fridge (`fridge_comment`), a cabinet he could hide inside from his mom (`cabinet_comment`), a room Dad forbids entering (`door_locked`), and locked drawers/windows.
4. **Leave for School (`phase = 3` — `house_objective_go_school`):**
   - Interacting with the front door before getting Mama's papers gives `house_need_talk_mom`. Once spoken to Mama, the front door reads **"Leave for School"** (`prompt_leave_school`) and fades out into [`Start.unity`](Assets/Scenes/Start.unity).

---

## Act II — The Classroom & Page 54 ([`Start.unity`](Assets/Scenes/Start.unity))

### 2.1 Seated Lecture & Desk Clues
Controlled by [`ClassroomGazeScene`](Assets/Scripts/Dialogue/ClassroomGazeScene.cs):
- The protagonist sits at his desk looking toward the front of the room while the **Teacher** begins class:
  - `classroom_intro_01`: *"Teacher: Good morning, everyone... We have fallen far behind on this week's lessons."*
  - `classroom_intro_02`: *"Teacher: We'll begin immediately. Time moves faster than you think."*
  - `classroom_intro_03`: *"Teacher: Let's start right away."*
- The book on the desk cannot be opened yet (`desk_book_locked_01`: *"I should listen to what the teacher is saying first."*).
- Meanwhile, the boy inspects three required items on his desk ([`ClassroomDeskInteractable`](Assets/Scripts/Dialogue/ClassroomDeskInteractable.cs)), each surfacing quiet fragments of his trauma:
  1. **Pen (`desk_pen_01`):** *"My favorite pen... its plastic smells just like the hospital gift shop."*
  2. **Drawing (`desk_doodle_01`):** *"I drew a wooden boat sinking in grey waves..."*
  3. **Desk Carving (`desk_carving_01`):** *"Someone carved 'WAKE UP' here."*

### 2.2 Opening Page 54
- Once the lecture lines finish and all three desk clues are inspected, the Teacher calls (`classroom_intro_04`):
  > **Teacher:** *"Could everyone please open page 54? Now."*
- Interacting with the book blends the camera down onto the desk as the cover opens. The boy's internal monologue begins:
  - `player_intro_01`: *"I have no energy left for this... Didn't we study this last week? Or did those days pass while I was gone?"*
  - `player_intro_02` / `lookback_book_01`: *"Wait... this dark illustration on the page was never here before."*
  - `lookback_book_02`: *"It feels as if... it is opening its mouth to call me."*
- As the wall clock ticks away and muffles out beneath a swelling sub-bass rumble, the camera pushes deep into the dark illustration on Page 54 and dissolves into [`Story.unity`](Assets/Scenes/Story.unity).

---

## Act III — The Underground Station ([`Story.unity`](Assets/Scenes/Story.unity))

Orchestrated by [`WaitingPlatformLoopController`](Assets/Scripts/Story/WaitingPlatformLoopController.cs) alongside [`MetroStorySequenceController`](Assets/Scripts/Story/MetroStorySequenceController.cs), [`StationLighting`](Assets/Scripts/Story/StationLighting.cs), and [`MetroPolaroidCameraController`](Assets/Scripts/Story/MetroPolaroidCameraController.cs). After [`FallCutscene`](Assets/Scripts/Cutscenes/FallCutscene.cs) fades in as the boy rises from the floor, the act takes place in a single underground station across three visits. The platform pairs original PSX walls and worn tile flooring with cool white overhead lamps, warm lamps along the opposite track wall, and one hanging ivory-text arrival display. Wall signboards and decorative colored bands are absent, and the station contains no elevator and no door knocking. On each visit, Doudou watches silently from a high vantage point ([`GManTeddyWatcher`](Assets/Scripts/Story/GManTeddyWatcher.cs)).

### 3.1 First visit — Saving the seat
- Six familiar passengers wait along the platform (`Neighbor`, `Shop Owner`, `Old Traveler`, `Teacher`, `Mama`, and `Baba`), and talking to any of them plays a brief single Visit 1 line (`seat_*_1`).
- The opening objective (`seat_obj_first`) tells the boy to save a seat with his schoolbag. Interacting at the first bench ([`StationInteraction`](Assets/Scripts/Story/StationInteraction.cs), `seat_save`) places the bag on the saved spot.
  > **Child** — *"He likes the window."* (`seat_wait`)
- An electrical short drops the station into emergency lighting (`StationLighting.SetBlackout(true)`), and the objective points to the breaker cabinet on the service landing (`seat_obj_breaker`).
- Inspecting [`MetroFuseBoxPuzzle`](Assets/Scripts/Elevator/MetroFuseBoxPuzzle.cs) lets the player flip breaker switches **1, 2, 4, and 5 down** and leave the center switch (**3**) up to restore the station lights (`StationLighting.SetBlackout(false)`). Switches respond to clicks, taps, or PC keys `1`–`5`, and `Escape` or `E` exits inspection.
- Once the solved breaker cabinet closes, the screen fades to black and resets the boy to the starting point for Visit 2.

### 3.2 Second visit — The spare ticket
- On the second visit, the six passengers turn their gaze to track the boy (`NpcLookAt`) and each have a new line (`seat_*_2`).
- The objective (`seat_obj_second`) points back to the seat beside his bag, where an unpunched spare ticket lies.
- Interacting with the ticket (`seat_ticket`) plays a paper rustle and the boy's line (`seat_two`).
  > **Child** — *"Two tickets to the beach. Only mine's punched."*
- Ocean waves rise softly before the screen fades to black and returns the boy to the starting point for Visit 3.

### 3.3 Third visit — Through the viewfinder
- On the third visit, the six passengers and the schoolbag are gone, station ambience drops quiet, and **Brother's Friend** (`seat_friend_name`) stands by the bench with a camera placed on the seat.
- Speaking with him (`seat_obj_friend`, `seat_friend`) points to the camera on the seat.
  > **Brother's Friend** — *"Your brother lent it to me. I put it on the seat for you."*
- Picking up the camera (`seat_obj_camera`, `prompt_pickup_camera`) equips [`MetroPolaroidCameraController`](Assets/Scripts/Story/MetroPolaroidCameraController.cs) as a live viewfinder with `1x` to `3x` zoom and no shutter, photographs, or album.
- Raising the viewfinder (`F`, right mouse button, or `C` on PC, `CAM` on mobile, mouse wheel or `+`/`-` to zoom, `Escape` to lower) and looking across the tracks reveals a waiting train at the platform with **Big Brother** standing at the open doorway.
- Interacting across the track through the live viewfinder (`seat_obj_train`) opens the three-question conversation ([`ConversationUI`](Assets/Scripts/Conversation/ConversationUI.cs)) with Big Brother (`npc_brother_ghost_*`).
  - **Greeting (`npc_brother_ghost_greeting`)** — *"Hey, little brother. Still need both hands to hold it?"*
  - **Q1 (`npc_brother_ghost_q1`)** — *"Did you see where I put my bag?"* → *"I saw. You saved me the window seat again."* (`npc_brother_ghost_a1`)
  - **Q2 (`npc_brother_ghost_q2`)** — *"Aren't you coming home?"* → *"I can't come with you. Mama's waiting for you, though."* (`npc_brother_ghost_a2`)
  - **Q3 (`npc_brother_ghost_q3`)** — *"What if I hadn't called you?"* → *"I was already in the water. You didn't do anything wrong."* (`npc_brother_ghost_a3`)
- When all three questions finish, the viewfinder stays open while the train doors beep and slide shut, Big Brother disappears behind them, and the train rolls away down the tunnel.
- After the departure finishes, the camera unequips, a PA chime sounds, and [`StationLighting.LightOffice()`](Assets/Scripts/Story/StationLighting.cs) illuminates the office behind the starting point (`seat_obj_office`).

### 3.4 The lit office
- The boy returns to the lit [office door](Assets/Scripts/Story/DoorInteractable.cs) behind his starting point. Opening it cuts to the meeting already in progress.
- Station ambience drops silent as the camera cuts across **Teacher**, **Mother**, and **Father** seated inside the office, unaware of the boy (`cinematic_01`–`08`).
  - **Teacher** — *"He put his bag on the chair beside him this morning."*
  - **Mother** — *"At home he still sets a place for his brother."*
  - **Father** — *"Last night he asked me if his brother could hear him underwater."*
  - **Teacher** — *"What happened that day?"*
  - **Father** — *"The current took him out. His big brother got him back to shore. He drowned saving him."*
  - **Mother** — *"He keeps saying he should've kept quiet. That his brother went in because he called."*
  - **Teacher** — *"I asked him to move the bag. I wish I'd known."*
  - **Child** — *"I told her you were coming."*

### 3.5 The Dark Room — Doudou
- The office fades into the pitch-dark void (`DarkRoom_Environment`, `DarkRoomRoutine`), where **Doudou** emerges under a warm point light and glides closer across four lines (`darkroom_01`–`04`).
  - **Doudou** — *"You can sit down now."*
  - **Child** — *"What if I forget his voice?"*
  - **Doudou** — *"What did he say when you got to the sand?"*
  - **Child** — *"Look at me. Keep looking at me."*
- As the light dims back into darkness, the scene transitions to [`MoroccanBeach.unity`](Assets/Scenes/MoroccanBeach.unity).

---

## Act IV — The Shore & The Choice ([`MoroccanBeach.unity`](Assets/Scenes/MoroccanBeach.unity))

### 4.1 Confrontation by the Ocean ([`BeachIntroController`](Assets/Scripts/Raft/BeachIntroController.cs))
- The boy stands beside a wooden beach table facing Doudou while the camera pans between him and the ocean surf (`beach_intro_01`–`06`):
  > **Doudou:** *"Do you know, little one? I have always wondered... if you woke up one day fully healed... if you stopped feeling this terror... would I cease to exist?"*  
  > **Child:** *"You are my friend, Doudou. I will never forget you."*  
  > **Doudou:** *"I am not your friend in the way you imagine. I am merely a beautiful idea forged out of fear so that you might survive. I am the wall you built between yourself and the operating rooms and the exhausted faces of doctors. But walls turn into prisons if left standing for too long... The boat is ready on the beach. And now, you must decide how you will cross to the other shore."*  
  > **Child:** *"The boat... I have to decide how to let go."*

### 4.2 Gathering & Building the Raft ([`RaftPlayerInteraction`](Assets/Scripts/Raft/RaftPlayerInteraction.cs) & [`RaftBuildArea`](Assets/Scripts/Raft/RaftBuildArea.cs))
- The HUD displays `Wood: 0/3` and `Cloth: 0/1`.
- Carrying one piece at a time across the sand, the player builds the 4 stages of the raft at the shoreline:
  1. **Foundation Logs** (`Wood Log` 1/3)
  2. **Main Decking** (`Wood Log` 2/3)
  3. **Front Decking** (`Wood Log` 3/3)
  4. **White Cloth Sail** (`Sail Cloth` 1/1)
- Once complete (`Boat: Ready!`), Doudou calls out (`beach_ending_ready`): *"The boat is ready. How will you say goodbye?"*

### 4.3 The Final Choice — Two Endings ([`BeachEndingController`](Assets/Scripts/Raft/BeachEndingController.cs))
Interacting with the finished raft opens the final decision (`beach_choice_prompt`: *"How will you cross?"*):

- **Path A — Leave Doudou Behind (`beach_choice_leave`):** *"Leave him on the sand and walk into the water"*
  - The boy steps onto the raft and drifts out to sea while the camera looks back at Doudou left on the shore. As the waves muffle away, Doudou says goodbye (`beach_farewell_path_a`):
    > **Doudou:** *"You were always brave, little one... Go and live your life. My purpose is fulfilled now."*

- **Path B — Send Doudou Away (`beach_choice_send`):** *"Put Doudou on the boat and cast him into the waves"*
  - The objective shifts to taking Doudou from the table (`beach_tracker_take_teddy`) and carrying him to the raft (`beach_tracker_bring_teddy`).
  - Placing Doudou upright on the wooden deck pushes the little raft out into the waves as the boy watches from the beach (`beach_teddy_farewell` / `beach_farewell_path_b`):
    > **Doudou:** *"If this is what you need to forgive yourself... then take your freedom. I love you, even as you cast me into the storm."*

Both endings fade to black as the ocean sound fades beneath a low-pass filter, transitioning into [`Ending.unity`](Assets/Scenes/Ending.unity).

---

## Act V — Waking in Class & End Credits ([`Ending.unity`](Assets/Scenes/Ending.unity) → [`Credits.unity`](Assets/Scenes/Credits.unity))

### 5.1 The Classroom Reality ([`Ending.unity`](Assets/Scenes/Ending.unity))
- Controlled by [`ClassroomEndingController`](Assets/Scripts/Story/ClassroomEndingController.cs), soft credits music begins (`CreditsMusic` at `0.22` volume) inside cinematic letterbox bars.
- The camera opens on the classroom wall clock (`ClockVCam`), then smoothly blends down to the **Teacher** looking directly at the protagonist collapsed at his desk:
  - `teacher_ending_01`: *"Teacher: Hey! Can you hear me?! Open your eyes!"*
  - `teacher_ending_02`: *"Teacher: Go get the principal immediately!!"*
- Everything from opening Page 54 onward — the underground station, the train across the tracks, the overheard office meeting, and the beach raft — took place inside his mind in the moments after he fainted at his desk.
- The screen fades cleanly into [`Credits.unity`](Assets/Scenes/Credits.unity) without interrupting the music.

### 5.2 End Credits ([`Credits.unity`](Assets/Scenes/Credits.unity))
Controlled by [`CreditsSequenceController`](Assets/Scripts/Credits/CreditsSequenceController.cs), the music swells to full volume across four chronological vignettes echoing Episode 1:
1. **Metro Platform & Train Wipe** (`vcamMetro` + [`CreditsTrainMover`](Assets/Scripts/Credits/CreditsTrainMover.cs)) — *EPISODE 1: AS A KID*
2. **Moroccan Beach Table with Lone Teddy & Ocean** (`vcamBeachTeddy`) — *STORY & CREATIVE DIRECTION / ENVIRONMENT & LEVEL DESIGN: Yassir Essabbahy*
3. **Empty Classroom & Wall Clock** (`vcamClassroom`) — *GAMEPLAY SYSTEMS & CINEMATICS / SOUND DESIGN & AUDIO: Core Team*
4. **Open Ocean with Drifting Raft** (`vcamRaftOcean` + [`CreditsRaftBobber`](Assets/Scripts/Credits/CreditsRaftBobber.cs)) — *SPECIAL THANKS: To everyone who supported this journey. Thank you for playing.*

After fading to black, tapping or pressing any key (`credits_return_prompt`) returns to [`MainMenu.unity`](Assets/Scenes/MainMenu.unity).
