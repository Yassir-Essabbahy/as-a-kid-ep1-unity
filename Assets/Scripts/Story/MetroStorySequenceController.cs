using System;
using System.Collections;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MetroStorySequenceController : MonoBehaviour
{
    private static MetroStorySequenceController _instance;
    public static MetroStorySequenceController Instance
    {
        get
        {
            if (_instance == null)
                _instance = FindAnyObjectByType<MetroStorySequenceController>();
            return _instance;
        }
        private set => _instance = value;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    public static string GetLoc(string key)
    {
        string text = key;
        try
        {
            if (LocalizationManager.Instance != null)
                text = LocalizationManager.Instance.Get(key);
            else
            {
                var loc = FindAnyObjectByType<LocalizationManager>();
                if (loc != null)
                    text = loc.Get(key);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[MetroStory] GetLoc error for '{key}': {e.Message}");
        }

        if (!string.IsNullOrEmpty(text) && text.Contains("{TEDDY_NAME}"))
        {
            text = text.Replace("{TEDDY_NAME}", TeddyName);
        }
        if (!string.IsNullOrEmpty(text) && text.Contains("{CHILD_NAME}"))
        {
            text = text.Replace("{CHILD_NAME}", ChildName);
        }

        return text;
    }

    private IEnumerator SafeShowDialogue(
        string[] lines,
        bool hasChoice = false,
        Color? dialogueColor = null,
        TMP_FontAsset dialogueFont = null,
        Action<int, string> onLineStarted = null)
    {
        var diag = NpcDialogueManager.Instance;
        if (diag == null)
            diag = FindAnyObjectByType<NpcDialogueManager>();

        if (diag != null && Application.isPlaying)
        {
            yield return StartCoroutine(diag.ShowDialogue(
                lines,
                hasChoice: hasChoice,
                dialogueColor: dialogueColor ?? Color.white,
                dialogueFont: dialogueFont,
                voiceSource: null,
                voiceClips: null,
                onLineStarted: onLineStarted
            ));
        }
        else
        {
            if (diag != null && !Application.isPlaying)
            {
                Debug.Log($"[MetroStory EditMode] Simulating dialogue ({lines.Length} lines)");
            }
            else
            {
                Debug.LogWarning("[MetroStory] NpcDialogueManager not available. Skipping dialogue wait.");
            }
            yield return null;
        }
    }

    public enum StoryPhase
    {
        Floor1_Exploration = 0,     // 0: Floor 1 - talk to NPCs (Neighbor, Shop Owner), search for Transit Pass
        Floor1_ElevatorReady = 1,   // 1: Floor 1 - Elevator unlocked, objective points up stairs
        Elevator_Travel = 2,        // 2: Inside elevator - doors close, travelling
        Elevator_TrainFalseStop = 3,// 3: False stop - doors open onto void track, train speeds past
        Floor3_Arrival = 4,         // 4: Arrived at Floor 3 - doors open, explore Floor 3
        Floor3_NpcEncounter = 5,    // 5: Floor 3 - Meet Bully and inspect Floor 3 clues
        TeddyTurn = 9,              // 9: Teddy says "Wake up" -> door knocking starts
        DoorWaiting = 10,           // 10: Player walks to Door on Floor 3
        BehindDoorCinematic = 11,   // 11: Teacher, Mother, Father cinematic
        ChildEpisode = 12,          // 12: Child seizure / panic episode
        FinalTeddyMoment = 13,      // 13: Final calm teddy view on Floor 3
        EndOfPrototype = 14,        // 14: Fade to black, End UI, Restart
        DarkRoom_Reveal = 15,       // 15: Teddy explains brother is gone and reveals he is imagination
        MoroccanBeach_Transition = 16, // 16: Transition directly to MoroccanBeach scene
        Classroom_Return = 17,       // 17: Return to S1 classroom scene
        Classroom_ClockShot = 18,    // 18: Camera focused on clock moving forward
        Classroom_TeacherEnding = 19,// 19: Teacher asks "Are you with us?"
        EndOfEpisode = 20            // 20: Fade to black, END OF EPISODE screen, restart
    }

    [Header("Teddy Identity (Single Source of Truth)")]
    [Tooltip("The single variable storing the teddy bear's name.")]
    public string teddyName = "Doudou";
    public static string TeddyName
    {
        get
        {
            if (LocalizationManager.Instance != null && LocalizationManager.Instance.IsCurrentLanguageRTL)
                return "دودو";
            return "Doudou";
        }
    }

    [Header("Child Identity")]
    public string childName = "";
    public static string ChildName => "";

    [Header("Current Phase")]
    public StoryPhase currentPhase = StoryPhase.Floor1_Exploration;

    public bool IsTrainSuppressed =>
        currentPhase == StoryPhase.BehindDoorCinematic ||
        currentPhase == StoryPhase.DarkRoom_Reveal ||
        currentPhase == StoryPhase.MoroccanBeach_Transition;

    [Header("Floor 1 Exploration Tasks")]
    public bool transitPassCollected = false;
    public bool vendingMachineInspected = false;
    public bool intercomInspected = false;
    public bool ticketBoothInspected = false;
    public bool isPowerRestored = false;
    public bool fuseBoxInspected = false;
    public bool neighborGaveAdvice = false;
    public bool IsElevatorUnlocked => transitPassCollected;

    [Header("Floor 3 Exploration Tasks")]
    public bool departureBoardInspected = false;
    public bool teddyLostPieceCollected = false;
    public GameObject floor3BullyObject;

    [Header("NPC References")]
    public NpcConversation neighborConversation;
    public NpcConversation shopOwnerConversation;
    public NpcConversation bullyConversation;

    [Header("NPC Spoken Status")]
    public bool neighborSpoken = false;
    public bool shopOwnerSpoken = false;
    public bool bullySpoken = false;

    public bool AllFloor1NpcsSpoken => neighborSpoken && shopOwnerSpoken;
    public bool AllNpcsSpoken => neighborSpoken && shopOwnerSpoken && bullySpoken;

    [Header("Teddy References")]
    public GameObject teddyBearObject;
    public NpcConversation teddyConversation;
    public CarryableItem teddyCarryable;



    [Header("Door & Cinematic")]
    public GameObject doorObject;
    public AudioSource doorAudioSource;
    public BoxCollider doorTrigger;
    public CinemachineCamera behindDoorVcam;
    public CinemachineCamera finalTeddyVcam;
    public Transform teacherTransform;
    public Transform motherTransform;
    public Transform fatherTransform;

    [Header("Interrogation Cinematic Cameras")]
    public CinemachineCamera interrogationWideVCam;
    public CinemachineCamera interrogationTeacherVCam;
    public CinemachineCamera interrogationMotherVCam;
    public CinemachineCamera interrogationFatherVCam;
    public CinemachineCamera interrogationDramaticVCam;

    [Header("Dark Room Staging")]
    public GameObject darkRoomObject;
    public CinemachineCamera darkRoomVcam;

    [Header("Player References")]
    public FirstPersonController fpsController;
    public Transform playerCamera;
    public CinemachineBrain cinemachineBrain;

    [Header("UI References")]
    public GameObject endPrototypePanel;
    public Button restartButton;
    public ScreenFader screenFader;
    public TextMeshProUGUI objectiveText;

    private bool sequenceBusy = false;
    private bool hasMetTeddyFirstTime = false;
    private string _lastObjectiveKey = "obj_find_teddy";
    private string _lastObjectiveFallback = "Find Teddy...";
    private float _darkRoomTargetZ = 2.15f;
    private float _darkRoomLightTargetIntensity = 1.10f;
    private bool _darkRoomApproachActive = false;

    private bool IsTeddyHiddenForGameplay => WaitingPlatformLoopController.Instance != null;

    public void SetObjective(string key, string fallback = null)
    {
        _lastObjectiveKey = key;
        _lastObjectiveFallback = fallback;
        if (objectiveText == null) return;
        objectiveText.gameObject.SetActive(true);
        string text = string.IsNullOrEmpty(key) ? (fallback ?? "") : LocalizationManager.Resolve(key, fallback);
        LocalizationManager.ApplyText(objectiveText, text, preserveAlignment: true);
    }

    private void OnDestroy()
    {
        if (LocalizationManager.ExistingInstance != null)
        {
            LocalizationManager.ExistingInstance.OnLanguageChanged -= HandleLanguageChanged;
        }
    }

    private void HandleLanguageChanged(string _)
    {
        if (objectiveText != null && objectiveText.gameObject.activeInHierarchy && !string.IsNullOrEmpty(_lastObjectiveKey))
        {
            SetObjective(_lastObjectiveKey, _lastObjectiveFallback);
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        currentPhase = StoryPhase.Floor1_Exploration;
        bullySpoken = false;
        neighborSpoken = false;
        shopOwnerSpoken = false;
        sequenceBusy = false;
        hasMetTeddyFirstTime = false;

        if (!transitPassCollected)
        {
            PlayerPrefs.DeleteKey("Metro_TicketFound");
            PlayerPrefs.Save();
        }
    }

    private void Start()
    {
        ResolveReferences();
        HookConversations();

        if (doorTrigger != null)
            doorTrigger.enabled = false;

        if (endPrototypePanel != null)
            endPrototypePanel.SetActive(false);

        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(RestartSequence);
            restartButton.onClick.AddListener(RestartSequence);
        }

        if (LocalizationManager.Instance != null)
        {
            LocalizationManager.Instance.OnLanguageChanged -= HandleLanguageChanged;
            LocalizationManager.Instance.OnLanguageChanged += HandleLanguageChanged;
        }
        if (IsTeddyHiddenForGameplay)
        {
            hasMetTeddyFirstTime = true;
            if (teddyBearObject != null)
            {
                teddyBearObject.SetActive(false);
            }
            var tt = GameObject.Find("TeddyTrigger");
            if (tt != null)
            {
                var dtz = tt.GetComponent<DialogueTriggerZone>();
                if (dtz != null)
                {
                    dtz.MarkTriggered();
                    dtz.enabled = false;
                }
                tt.SetActive(false);
            }
        }
        else
        {
            SetObjective("obj_find_teddy", "Find Teddy...");
        }

        ResetCinematicCameras();
        if (cinemachineBrain != null)
            cinemachineBrain.enabled = false;

        if (fpsController != null)
        {
            fpsController.SetControlLocked(false);
            fpsController.lockCursor = true;
            if (!Application.isMobilePlatform)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            if (fpsController.playerCamera != null)
            {
                fpsController.playerCamera.transform.localPosition = Vector3.zero;
                fpsController.playerCamera.transform.localRotation = Quaternion.identity;
            }
        }
    }

    private void Update()
    {
        if (currentPhase == StoryPhase.EndOfPrototype)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartSequence();
            }
            return;
        }

        // Grounded first encounter with Teddy sitting on the metro bench (no mid-air snapping)
        if (Application.isPlaying &&
            !IsTeddyHiddenForGameplay &&
            currentPhase == StoryPhase.Floor1_Exploration &&
            !hasMetTeddyFirstTime &&
            !sequenceBusy &&
            !IsTeddyCarried &&
            teddyBearObject != null &&
            teddyBearObject.activeInHierarchy &&
            fpsController != null)
        {
            Vector3 pPos = fpsController.transform.position;
            Vector3 tPos = teddyBearObject.transform.position;
            float flatDist = Vector2.Distance(new Vector2(pPos.x, pPos.z), new Vector2(tPos.x, tPos.z));
            if (flatDist <= 2.3f && Mathf.Abs(pPos.y - tPos.y) <= 2.5f)
            {
                var dm = NpcDialogueManager.Instance ?? FindAnyObjectByType<NpcDialogueManager>();
                if (dm == null || !dm.IsDialogueRunning)
                {
                    StartFirstTeddyMeeting();
                }
            }
        }
    }

    public void ResolveReferences()
    {
        if (fpsController == null)
            fpsController = FindAnyObjectByType<FirstPersonController>();

        if (fpsController != null && playerCamera == null && fpsController.playerCamera != null)
            playerCamera = fpsController.playerCamera.transform;

        if (cinemachineBrain == null && playerCamera != null)
            cinemachineBrain = playerCamera.GetComponent<CinemachineBrain>();

        if (screenFader == null)
            screenFader = FindAnyObjectByType<ScreenFader>();

        if (teddyBearObject == null)
            teddyBearObject = GameObject.Find("Teddy_Bear_Box");

        if (teddyBearObject != null)
        {
            if (teddyConversation == null)
                teddyConversation = teddyBearObject.GetComponent<NpcConversation>();
            if (teddyCarryable == null)
                teddyCarryable = teddyBearObject.GetComponent<CarryableItem>();
        }

        if (darkRoomObject == null)
            darkRoomObject = GameObject.Find("DarkRoom_Environment");
        if (darkRoomVcam == null)
        {
            var dv = GameObject.Find("DarkRoomVcam");
            if (dv != null) darkRoomVcam = dv.GetComponent<CinemachineCamera>();
        }

        if (interrogationWideVCam == null)
            interrogationWideVCam = GameObject.Find("Interrogation_WideVCam")?.GetComponent<CinemachineCamera>();
        if (interrogationTeacherVCam == null)
            interrogationTeacherVCam = GameObject.Find("Interrogation_TeacherVCam")?.GetComponent<CinemachineCamera>();
        if (interrogationMotherVCam == null)
            interrogationMotherVCam = GameObject.Find("Interrogation_MotherVCam")?.GetComponent<CinemachineCamera>();
        if (interrogationFatherVCam == null)
            interrogationFatherVCam = GameObject.Find("Interrogation_FatherVCam")?.GetComponent<CinemachineCamera>();
        if (interrogationDramaticVCam == null)
            interrogationDramaticVCam = GameObject.Find("Interrogation_DramaticVCam")?.GetComponent<CinemachineCamera>();

        if (behindDoorVcam == null)
            behindDoorVcam = interrogationWideVCam ?? GameObject.Find("BehindDoorVcam")?.GetComponent<CinemachineCamera>();

        if (teacherTransform == null)
            teacherTransform = GameObject.Find("Teacher")?.transform;
        if (motherTransform == null)
            motherTransform = GameObject.Find("Mother")?.transform;
        if (fatherTransform == null)
            fatherTransform = GameObject.Find("Father")?.transform;

        if (neighborConversation == null)
        {
            var neighbor = GameObject.Find("Floor1/Neigbhor_NPC") ?? GameObject.Find("Neigbhor_NPC");
            if (neighbor != null) neighborConversation = neighbor.GetComponent<NpcConversation>();
        }

        if (shopOwnerConversation == null)
        {
            var shopOwner = GameObject.Find("Floor1/ShopOwner_NPC") ?? GameObject.Find("ShopOwner_NPC");
            if (shopOwner != null) shopOwnerConversation = shopOwner.GetComponent<NpcConversation>();
        }

        if (bullyConversation == null)
        {
            var allBullys = Resources.FindObjectsOfTypeAll<NpcConversation>();
            foreach (var c in allBullys)
            {
                if ((c.gameObject.scene == gameObject.scene || c.gameObject.scene.name == "Story" || c.gameObject.scene.name == "Gameplay3") && c.gameObject.name == "Bully_NPC")
                {
                    bullyConversation = c;
                    break;
                }
            }
        }

        var elevBtn = FindAnyObjectByType<ElevatorButton>();
        if (elevBtn != null)
        {
            elevBtn.OnElevatorRideStarted -= OnElevatorStarted;
            elevBtn.OnElevatorRideStarted += OnElevatorStarted;
            elevBtn.OnFalseStopTriggered -= OnElevatorFalseStop;
            elevBtn.OnFalseStopTriggered += OnElevatorFalseStop;
            elevBtn.OnArrivalOnNewFloor -= () => OnFloorArrived(1);
            elevBtn.OnArrivalOnNewFloor += () => OnFloorArrived(1);
        }


    }

    private void HookConversations()
    {
        if (neighborConversation != null)
        {
            neighborConversation.OnConversationFinished -= HandleNeighborFinished;
            neighborConversation.OnConversationFinished += HandleNeighborFinished;
        }

        if (shopOwnerConversation != null)
        {
            shopOwnerConversation.OnConversationFinished -= HandleShopOwnerFinished;
            shopOwnerConversation.OnConversationFinished += HandleShopOwnerFinished;
        }

        if (bullyConversation != null)
        {
            bullyConversation.OnConversationFinished -= HandleBullyFinished;
            bullyConversation.OnConversationFinished += HandleBullyFinished;
        }
    }

    private void HandleNeighborFinished()
    {
        if (fuseBoxInspected && !neighborGaveAdvice)
        {
            neighborGaveAdvice = true;
            Debug.Log("[MetroStory] Neighbor gave electrical advice!");
            SetObjective("obj_restore_circuit", "Restore the circuit...");

            if (neighborConversation != null)
            {
                neighborConversation.lineKeys = new string[] {
                    "neighbor_fuse_reminder_01"
                };
                neighborConversation.HasPlayed = false;
                neighborConversation.playOnce = false;
            }
        }

        OnNpcSpoken(0);
    }

    public void OnFuseBoxInspected()
    {
        if (fuseBoxInspected) return;
        fuseBoxInspected = true;
        Debug.Log("[MetroStory] Fusebox inspected! Neighbor advice quest activated.");

        SetObjective("obj_neighbor_knows", "The neighbor might know...");

        if (neighborConversation != null)
        {
            neighborConversation.lineKeys = new string[] {
                "neighbor_fuse_advice_01",
                "neighbor_fuse_advice_02",
                "neighbor_fuse_advice_03",
                "neighbor_fuse_advice_04",
                "neighbor_fuse_advice_05"
            };
            neighborConversation.HasPlayed = false;
            neighborConversation.playOnce = false;
        }
    }
    private void HandleShopOwnerFinished() => OnNpcSpoken(1);
    private void HandleBullyFinished() => OnNpcSpoken(2);

    public void OnNpcSpoken(int npcIndex)
    {
        switch (npcIndex)
        {
            case 0:
                neighborSpoken = true;
                Debug.Log("[MetroStory] Neighbor conversation finished.");
                break;
            case 1:
                shopOwnerSpoken = true;
                Debug.Log("[MetroStory] Shop Owner conversation finished.");
                break;
            case 2:
                bullySpoken = true;
                Debug.Log("[MetroStory] Bully conversation finished.");
                break;
        }

        if (npcIndex == 0 || npcIndex == 1)
        {
            CheckFloor1Progress();
        }
        else if (npcIndex == 2)
        {
            CheckFloor3Progress();
        }
    }

    public void OnPlaceholderInteracted(InteractivePlaceholderItem item)
    {
        if (item == null) return;
        switch (item.itemType)
        {
            case InteractivePlaceholderItem.PlaceholderType.Floor1_TransitCard:
                transitPassCollected = true;
                Debug.Log("[MetroStory] Transit Keycard collected!");
                CheckFloor1Progress();
                break;
            case InteractivePlaceholderItem.PlaceholderType.Floor1_VendingMachine:
                vendingMachineInspected = true;
                Debug.Log("[MetroStory] Vending machine inspected.");
                CheckFloor1Progress();
                break;
            case InteractivePlaceholderItem.PlaceholderType.Floor1_Intercom:
                intercomInspected = true;
                Debug.Log("[MetroStory] Intercom inspected.");
                CheckFloor1Progress();
                break;
            case InteractivePlaceholderItem.PlaceholderType.Floor1_TicketBooth:
                ticketBoothInspected = true;
                Debug.Log("[MetroStory] Ticket booth inspected.");
                break;
            case InteractivePlaceholderItem.PlaceholderType.Floor3_DepartureBoard:
                departureBoardInspected = true;
                Debug.Log("[MetroStory] Departure board inspected.");
                CheckFloor3Progress();
                break;
            case InteractivePlaceholderItem.PlaceholderType.Floor3_LostTeddyPiece:
                teddyLostPieceCollected = true;
                Debug.Log("[MetroStory] Lost teddy ribbon collected.");
                CheckFloor3Progress();
                break;
        }
    }

    public void OnPowerRestored()
    {
        isPowerRestored = true;
        Debug.Log("[MetroStory] Elevator power restored via fuse box puzzle!");

        // Suppress any legacy ticket-quest trigger zone so it never fires after power restoration
        var tfq = FindAnyObjectByType<TeddyFindQuest>();
        if (tfq != null)
        {
            if (WaitingPlatformLoopController.Instance == null)
            {
                tfq.questActive = true;
            }
            var dtz = tfq.GetComponent<DialogueTriggerZone>();
            if (dtz != null)
            {
                dtz.MarkTriggered();
                dtz.enabled = false;
            }
        }

        if (WaitingPlatformLoopController.Instance != null)
        {
            return;
        }

        if (IsElevatorUnlocked)
        {
            currentPhase = StoryPhase.Floor1_ElevatorReady;
            SetObjective("obj_head_upstairs", "Head upstairs...");
        }
        else
        {
            StartCoroutine(PowerRestoredTeddyRoutine());
        }
    }

    private IEnumerator PowerRestoredTeddyRoutine()
    {
        // Wait for fusebox surge & camera to finish closing inspection back to player
        yield return new WaitForSeconds(1.8f);

        while (MetroFuseBoxPuzzle.Instance != null && (MetroFuseBoxPuzzle.Instance.isInspecting || (MetroFuseBoxPuzzle.Instance.IsPlayerNear && Input.GetKey(KeyCode.E))))
        {
            yield return null;
        }

        while (NpcDialogueManager.Instance != null && NpcDialogueManager.Instance.IsDialogueRunning)
        {
            yield return null;
        }

        // Set objective
        SetObjective("obj_head_upstairs", "Head upstairs...");

        // Companion Bear speaks to the player!
        string line1 = GetLoc("teddy_metro_03");
        string line2 = GetLoc("teddy_metro_04");

        yield return StartCoroutine(SafeShowDialogue(
            new string[] { line1, line2 },
            hasChoice: false,
            dialogueColor: NpcDialogueManager.GetSpeakerColor("teddy"),
            dialogueFont: NpcDialogueManager.DefaultDialogueFont
        ));
    }

    public void OnElevatorTicketTriggered()
    {
        if (WaitingPlatformLoopController.Instance != null) return;
        if (!IsElevatorUnlocked)
        {
            SetObjective("obj_need_ticket", "Need a ticket...");
        }
    }

    public void CheckFloor1Progress()
    {
        if (currentPhase == StoryPhase.Floor1_Exploration && IsElevatorUnlocked)
        {
            if (isPowerRestored)
            {
                currentPhase = StoryPhase.Floor1_ElevatorReady;
                Debug.Log("[MetroStory] Floor 1 requirements met & power restored. Elevator is unlocked!");
                SetObjective("obj_head_upstairs", "Head upstairs...");
            }
            else
            {
                Debug.Log("[MetroStory] Floor 1 people spoken/pass collected, but elevator has no power!");
                SetObjective("obj_grid_dead", "The grid is dead...");
            }
        }
    }

    private bool isPostBullySequenceStarted = false;

    public void CheckFloor3Progress()
    {
        if (bullySpoken && !isPostBullySequenceStarted)
        {
            isPostBullySequenceStarted = true;
            Debug.Log("[MetroStory] Bully spoken on Floor 3. Waiting 1.5 seconds then starting Teddy sequence...");
            StartCoroutine(AutoTriggerTeddyRoutine());
        }
    }

    private bool isAutoTriggeringTeddy = false;

    private IEnumerator AutoTriggerTeddyRoutine()
    {
        isAutoTriggeringTeddy = true;
        SetObjective("", "...");

        if (Application.isPlaying)
        {
            yield return new WaitForSeconds(1.5f);
        }
        else
        {
            yield return null;
        }

        isAutoTriggeringTeddy = false;
        yield return StartCoroutine(TeddyTurnRoutine());
    }

    public void OnElevatorStarted()
    {
        currentPhase = StoryPhase.Elevator_Travel;
        SetObjective("", "...");
        Debug.Log("[MetroStory] Elevator travel started.");
    }

    public void OnElevatorFalseStop()
    {
        currentPhase = StoryPhase.Elevator_TrainFalseStop;
        Debug.Log("[MetroStory] Elevator false stop triggered on void track.");
    }

    public void OnFloorArrived(int floorIndex)
    {
        currentPhase = StoryPhase.Floor3_Arrival;
        ActivateFloor3StoryElements();
        SetObjective("obj_where_are_we", "Where are we...?");
        Debug.Log($"[MetroStory] Arrived on Floor 3 (Index {floorIndex}).");
    }

    public void ActivateFloor3StoryElements()
    {
        if (floor3BullyObject != null)
            floor3BullyObject.SetActive(true);

        if (bullyConversation == null)
        {
            var allBullys = Resources.FindObjectsOfTypeAll<NpcConversation>();
            foreach (var c in allBullys)
            {
                if ((c.gameObject.scene == gameObject.scene || c.gameObject.scene.name == "Story" || c.gameObject.scene.name == "Gameplay3") && c.gameObject.name == "Bully_NPC")
                {
                    bullyConversation = c;
                    break;
                }
            }
        }

        if (bullyConversation != null)
        {
            bullyConversation.OnConversationFinished -= HandleBullyFinished;
            bullyConversation.OnConversationFinished += HandleBullyFinished;
        }

        if (doorObject != null)
            doorObject.SetActive(true);

        var f1 = GameObject.Find("Floor1");
        if (f1 != null && f1.activeSelf)
            f1.SetActive(false);

        var f3 = GameObject.Find("Floor3");
        if (f3 != null)
        {
            if (!f3.activeSelf) f3.SetActive(true);
            var doorInF3 = f3.transform.Find("Door_Behind");
            if (doorInF3 != null) doorInF3.gameObject.SetActive(true);
            var interrog = f3.transform.Find("interrogation");
            if (interrog != null) interrog.gameObject.SetActive(true);
        }
    }

    public bool IsTeddyCarried
    {
        get
        {
            if (teddyCarryable != null) return teddyCarryable.IsBeingCarried;
            var tb = GameObject.Find("Teddy_Bear_Box");
            var c = tb != null ? tb.GetComponent<CarryableItem>() : null;
            return c != null && c.IsBeingCarried;
        }
    }

    public void EnsureTeddyCarried()
    {
        if (IsTeddyHiddenForGameplay)
        {
            return;
        }

        if (teddyCarryable == null)
        {
            if (teddyBearObject != null)
                teddyCarryable = teddyBearObject.GetComponent<CarryableItem>();
            else
            {
                var tb = GameObject.Find("Teddy_Bear_Box");
                if (tb != null)
                {
                    teddyBearObject = tb;
                    teddyCarryable = tb.GetComponent<CarryableItem>();
                }
            }
        }

        if (teddyCarryable != null && !teddyCarryable.IsBeingCarried)
        {
            Transform cp = null;
            if (fpsController != null)
            {
                cp = fpsController.GetComponentInChildren<Camera>()?.transform.Find("CarryPoint") 
                     ?? fpsController.transform.Find("CarryPoint");
            }
            if (cp == null && playerCamera != null)
            {
                cp = playerCamera.Find("CarryPoint");
            }
            if (cp == null)
            {
                var foundCp = GameObject.Find("CarryPoint");
                if (foundCp != null) cp = foundCp.transform;
            }

            if (cp != null)
            {
                teddyCarryable.StartCarrying(cp);
                Debug.Log("[MetroStory] Teddy snapped to player's CarryPoint.");
            }
        }
    }

    private void StartFirstTeddyMeeting()
    {
        if (hasMetTeddyFirstTime) return;
        hasMetTeddyFirstTime = true;

        var tt = GameObject.Find("TeddyTrigger");
        if (tt != null)
        {
            var dtz = tt.GetComponent<DialogueTriggerZone>();
            if (dtz != null)
            {
                dtz.MarkTriggered();
                dtz.enabled = false;
            }
        }
        if (teddyConversation != null)
        {
            teddyConversation.HasPlayed = true;
        }

        // Teddy remains seated on the bench while talking for the first time, then is picked up afterward
        StartCoroutine(PlaySimpleTeddyLines(
            new string[] {
                GetLoc("teddy_metro_01"),
                GetLoc("teddy_metro_02")
            },
            advanceObjectiveAfterFirstTalk: true));
    }

    public bool TryHandleTeddyInteraction()
    {
        if (IsTeddyHiddenForGameplay)
        {
            return false;
        }

        var dm = NpcDialogueManager.Instance ?? FindAnyObjectByType<NpcDialogueManager>();
        if (dm != null && !dm.IsDialogueRunning)
        {
            sequenceBusy = false;
        }

        if (sequenceBusy || isAutoTriggeringTeddy)
        {
            Debug.Log("[MetroStory] Sequence currently busy, ignoring Teddy interaction.");
            return true;
        }

        if (currentPhase == StoryPhase.Floor1_Exploration || currentPhase == StoryPhase.Floor1_ElevatorReady)
        {
            if (!IsElevatorUnlocked)
            {
                if (isPowerRestored)
                {
                    hasMetTeddyFirstTime = true;
                    EnsureTeddyCarried();
                    StartCoroutine(PlaySimpleTeddyLines(new string[] {
                        GetLoc("teddy_metro_03"),
                        GetLoc("teddy_metro_04")
                    }));
                }
                else
                {
                    if (!hasMetTeddyFirstTime && !IsTeddyCarried)
                    {
                        StartFirstTeddyMeeting();
                    }
                    else
                    {
                        EnsureTeddyCarried();
                        StartCoroutine(PlaySimpleTeddyLines(new string[] {
                            GetLoc("teddy_metro_01"),
                            GetLoc("teddy_metro_02")
                        }));
                    }
                }
                return true;
            }
            else
            {
                hasMetTeddyFirstTime = true;
                EnsureTeddyCarried();
                StartCoroutine(PlaySimpleTeddyLines(new string[] {
                    GetLoc("teddy_metro_06")
                }));
                return true;
            }
        }
        else if (currentPhase == StoryPhase.Floor3_Arrival || currentPhase == StoryPhase.Floor3_NpcEncounter || bullySpoken)
        {
            EnsureTeddyCarried();
            if (!bullySpoken)
            {
                StartCoroutine(PlaySimpleTeddyLines(new string[] {
                    GetLoc("teddy_floor3_hint_01"),
                    GetLoc("teddy_floor3_hint_02")
                }));
                return true;
            }
            else
            {
                if (!isPostBullySequenceStarted)
                {
                    isPostBullySequenceStarted = true;
                    StartCoroutine(TeddyTurnRoutine());
                }
                return true;
            }
        }

        return false;
    }

    private IEnumerator PlaySimpleTeddyLines(string[] rawLines, bool advanceObjectiveAfterFirstTalk = false)
    {
        sequenceBusy = true;
        if (fpsController != null) fpsController.SetControlLocked(true);

        yield return StartCoroutine(SafeShowDialogue(
            rawLines,
            hasChoice: false,
            dialogueColor: Color.white,
            dialogueFont: null
        ));

        // After first grounded talk on the bench, pick Teddy up cleanly into the player's hands
        EnsureTeddyCarried();

        if (WaitingPlatformLoopController.Instance == null &&
            advanceObjectiveAfterFirstTalk &&
            currentPhase == StoryPhase.Floor1_Exploration &&
            !IsElevatorUnlocked)
        {
            if (isPowerRestored)
                SetObjective("obj_head_upstairs", "Head upstairs...");
            else if (fuseBoxInspected)
                SetObjective(neighborGaveAdvice ? "obj_restore_circuit" : "obj_neighbor_knows",
                             neighborGaveAdvice ? "Restore the circuit..." : "The neighbor might know...");
            else
                SetObjective("obj_need_ticket", "Need a ticket...");
        }

        if (fpsController != null) fpsController.SetControlLocked(false);
        sequenceBusy = false;
    }

    public IEnumerator TeddyTurnRoutine()
    {
        currentPhase = StoryPhase.TeddyTurn;
        sequenceBusy = true;
        EnsureTeddyCarried();

        if (objectiveText != null) objectiveText.gameObject.SetActive(false);
        if (fpsController != null) fpsController.SetControlLocked(true);

        string[] turnLines = new string[] {
            GetLoc("teddy_met_people_01"),
            GetLoc("turn_02"),
            GetLoc("turn_03"),
            GetLoc("turn_04"),
            GetLoc("turn_05"),
            GetLoc("turn_06")
        };

        yield return StartCoroutine(SafeShowDialogue(
            turnLines,
            hasChoice: false,
            dialogueColor: Color.white,
            dialogueFont: null
        ));

        if (doorAudioSource != null)
        {
            // Ensure no elevator loop audio is played on door
            if (doorAudioSource.clip != null && doorAudioSource.clip.name.ToLower().Contains("elevator"))
            {
                doorAudioSource.Stop();
                doorAudioSource.clip = null;
            }
            else if (doorAudioSource.clip != null && !doorAudioSource.isPlaying)
            {
                doorAudioSource.Play();
            }
        }

        if (doorTrigger != null)
            doorTrigger.enabled = true;

        currentPhase = StoryPhase.DoorWaiting;

        SetObjective("obj_behind_door", "Behind the door...");

        if (fpsController != null) fpsController.SetControlLocked(false);
        sequenceBusy = false;
        Debug.Log("[MetroStory] Teddy's turn finished. Door trigger active!");
    }

    public void PrepareDoorWaiting(GameObject targetDoorObject, BoxCollider targetDoorTrigger)
    {
        if (targetDoorObject != null) doorObject = targetDoorObject;
        if (targetDoorTrigger != null) doorTrigger = targetDoorTrigger;
        if (doorTrigger != null) doorTrigger.enabled = true;
        sequenceBusy = false;
        currentPhase = StoryPhase.DoorWaiting;
    }

    public void OnDoorInteracted()
    {
        if (currentPhase != StoryPhase.DoorWaiting || sequenceBusy) return;
        StartCoroutine(BehindDoorCinematicRoutine());
    }

    public void SilenceOutsideAmbience()
    {
        if (!Application.isPlaying) return;

        Debug.Log("[MetroStory] Silencing all outside ambience for interrogation room entrance...");

        if (doorAudioSource != null)
        {
            doorAudioSource.Stop();
        }

        var allAudio = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include);
        var behindRoom = GameObject.Find("BehindDoorRoom");
        if (behindRoom == null) behindRoom = GameObject.Find("interrogation");
        var upstairsRoom = GameObject.Find("UpstairsMeetingRoom");

        foreach (var audio in allAudio)
        {
            if (audio == null) continue;

            // Preserve character dialogue/voice audio sources and any audio inside BehindDoorRoom / UpstairsMeetingRoom
            if (teacherTransform != null && audio.transform.IsChildOf(teacherTransform)) continue;
            if (motherTransform != null && audio.transform.IsChildOf(motherTransform)) continue;
            if (fatherTransform != null && audio.transform.IsChildOf(fatherTransform)) continue;
            if (behindRoom != null && audio.transform.IsChildOf(behindRoom.transform)) continue;
            if (upstairsRoom != null && audio.transform.IsChildOf(upstairsRoom.transform)) continue;

            audio.mute = true;
            audio.Stop();
        }
    }

    public IEnumerator BehindDoorCinematicRoutine()
    {
        sequenceBusy = true;
        currentPhase = StoryPhase.BehindDoorCinematic;

        if (doorTrigger != null) doorTrigger.enabled = false;
        if (objectiveText != null) objectiveText.gameObject.SetActive(false);

        // Hide any interact UI prompt
        var interactTextObj = GameObject.Find("Canvas/InteractText");
        if (interactTextObj != null)
        {
            var txt = interactTextObj.GetComponent<TMPro.TextMeshProUGUI>();
            if (txt != null) txt.text = "";
            interactTextObj.SetActive(false);
        }

        // Teddy bear CANNOT be with the player in the teacher scene
        if (teddyCarryable != null)
        {
            if (teddyCarryable.IsBeingCarried)
            {
                teddyCarryable.StopCarrying();
            }
        }
        if (teddyBearObject != null)
        {
            teddyBearObject.SetActive(false);
        }
        var extraTeddy = GameObject.Find("Teddy_Bear_Box");
        if (extraTeddy != null)
        {
            extraTeddy.SetActive(false);
        }

        // Teacher scene is a pure cinematic, not the player
        if (fpsController != null)
        {
            fpsController.SetControlLocked(true);
            fpsController.SetCrosshairVisible(false);
            var col = fpsController.GetComponent<CapsuleCollider>();
            if (col != null) col.enabled = false;
            var rb = fpsController.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
        }

        var crosshairAndStamina = GameObject.Find("CrosshairAndStamina");
        if (crosshairAndStamina != null)
        {
            crosshairAndStamina.SetActive(false);
        }

        // Hide Floor1 only when interrogation room is not nested under Floor1
        var f1 = GameObject.Find("Floor1");
        if (f1 != null && f1.activeSelf && (doorObject == null || !doorObject.transform.IsChildOf(f1.transform)))
        {
            f1.SetActive(false);
        }

        // Silence outside ambience completely upon room entry
        SilenceOutsideAmbience();

        // Establish initial interrogation camera (Teacher or Wide)
        CinemachineCamera initialInterrogCam = interrogationTeacherVCam != null ? interrogationTeacherVCam : behindDoorVcam;
        SwitchDialogueCamera(initialInterrogCam);

        string[] cinematicLines = IsTeddyHiddenForGameplay
            ? new string[] {
                GetLoc("cinematic_01"),
                GetLoc("cinematic_02"),
                GetLoc("cinematic_03"),
                GetLoc("cinematic_04"),
                GetLoc("cinematic_05"),
                GetLoc("cinematic_06"),
                GetLoc("cinematic_07"),
                GetLoc("cinematic_08")
            }
            : new string[] {
                GetLoc("cinematic_01"),
                GetLoc("cinematic_02"),
                GetLoc("cinematic_03"),
                GetLoc("cinematic_04"),
                GetLoc("cinematic_05"),
                GetLoc("cinematic_06"),
                GetLoc("cinematic_07"),
                GetLoc("cinematic_08"),
                GetLoc("cinematic_09"),
                GetLoc("scream_01")
            };

        yield return StartCoroutine(SafeShowDialogue(
            cinematicLines,
            hasChoice: false,
            dialogueColor: new Color(1f, 0.85f, 0.85f),
            dialogueFont: null,
            onLineStarted: OnBehindDoorCinematicLineStarted
        ));

        // Adults remain unaware of the child; transition straight into the Dark Room Teddy reveal
        yield return StartCoroutine(DarkRoomRoutine());
    }

    public void SwitchDialogueCamera(CinemachineCamera targetVcam)
    {
        if (targetVcam == null)
            targetVcam = interrogationWideVCam != null ? interrogationWideVCam : behindDoorVcam;

        if (targetVcam == null) return;

        ResetCinematicCameras();
        targetVcam.Priority.Value = 200;

        if (playerCamera != null)
        {
            playerCamera.position = targetVcam.transform.position;
            playerCamera.rotation = targetVcam.transform.rotation;
        }

        if (cinemachineBrain != null)
        {
            cinemachineBrain.DefaultBlend = new CinemachineBlendDefinition(
                CinemachineBlendDefinition.Styles.Cut,
                0f
            );
            cinemachineBrain.enabled = true;
        }
    }

    public void ResetCinematicCameras()
    {
        if (behindDoorVcam != null) behindDoorVcam.Priority.Value = 0;
        if (interrogationWideVCam != null) interrogationWideVCam.Priority.Value = 0;
        if (interrogationTeacherVCam != null) interrogationTeacherVCam.Priority.Value = 0;
        if (interrogationMotherVCam != null) interrogationMotherVCam.Priority.Value = 0;
        if (interrogationFatherVCam != null) interrogationFatherVCam.Priority.Value = 0;
        if (interrogationDramaticVCam != null) interrogationDramaticVCam.Priority.Value = 0;

        var pv = GameObject.Find("PlayerVcam")?.GetComponent<CinemachineCamera>();
        if (pv != null) pv.Priority.Value = 0;

        var tz = GameObject.Find("TalkZoomVcam")?.GetComponent<CinemachineCamera>();
        if (tz != null) tz.Priority.Value = 0;
    }

    private void OnBehindDoorCinematicLineStarted(int index, string line)
    {
        switch (index)
        {
            case 0: // Teacher: opening about coming back from hospital
                SwitchDialogueCamera(interrogationTeacherVCam);
                break;
            case 1: // Mother: hospital doctors said lungs cleared / physically fine
                SwitchDialogueCamera(interrogationMotherVCam);
                break;
            case 2: // Father: wakes up crying / asking forgiveness
                SwitchDialogueCamera(interrogationFatherVCam);
                break;
            case 3: // Teacher: asking what happened before hospital
                SwitchDialogueCamera(interrogationTeacherVCam);
                break;
            case 4: // Father: someone went back in to help him / ambulance brought him back
                SwitchDialogueCamera(interrogationFatherVCam);
                break;
            case 5: // Mother: since waking in hospital he thinks it's all his fault
                SwitchDialogueCamera(interrogationMotherVCam);
                break;
            case 6: // Teacher: staying focused on the parents' account (unaware of the boy outside)
                SwitchDialogueCamera(interrogationTeacherVCam);
                break;
            case 7: // Child reaction outside door -> Wide shot
                SwitchDialogueCamera(interrogationWideVCam);
                break;
            case 8: // Teddy reassuring child -> Dramatic overhead/wide
            case 9: // Child scream
                SwitchDialogueCamera(interrogationDramaticVCam);
                break;
            default:
                SwitchDialogueCamera(interrogationWideVCam);
                break;
        }
    }

    public IEnumerator DarkRoomRoutine()
    {
        currentPhase = StoryPhase.DarkRoom_Reveal;
        sequenceBusy = true;

        if (fpsController != null) fpsController.SetControlLocked(true);

        if (screenFader != null && Application.isPlaying)
        {
            bool fadeOutDone = false;
            screenFader.FadeToBlack(1.2f, () => fadeOutDone = true);
            while (!fadeOutDone) yield return null;
        }

        ResetCinematicCameras();

        // Hide station/room geometry so zero outside light leaks into the pitch-black reveal
        var f1 = GameObject.Find("Floor1");
        if (f1 != null && f1.activeSelf) f1.SetActive(false);
        var f3 = GameObject.Find("Floor3");
        if (f3 != null && f3.activeSelf) f3.SetActive(false);
        if (WaitingPlatformLoopController.Instance != null && WaitingPlatformLoopController.Instance.upstairsMeetingRoom != null)
        {
            WaitingPlatformLoopController.Instance.upstairsMeetingRoom.SetActive(false);
        }

        // Force pure pitch-black ambient & fog
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.black;
        RenderSettings.ambientIntensity = 0f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Color.black;
        RenderSettings.fogDensity = 0.42f;

        Camera mainCam = playerCamera != null ? playerCamera.GetComponent<Camera>() : Camera.main;
        if (mainCam != null)
        {
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = Color.black;
            mainCam.cullingMask |= (1 << 3);
            mainCam.fieldOfView = 45f;
        }

        Transform darkTeddy = null;
        Light darkLight = null;

        if (darkRoomObject != null)
        {
            foreach (var tr in darkRoomObject.GetComponentsInChildren<Transform>(true))
            {
                tr.gameObject.layer = 3;
            }
            darkRoomObject.SetActive(true);

            // Hide room walls/floor/ceiling/pedestal for a 100% pitch-black void
            string[] hideParts = { "Floor", "Ceiling", "Wall_N", "Wall_S", "Wall_E", "Wall_W", "Pedestal" };
            for (int i = 0; i < hideParts.Length; i++)
            {
                var part = darkRoomObject.transform.Find(hideParts[i]);
                if (part != null) part.gameObject.SetActive(false);
            }

            darkTeddy = darkRoomObject.transform.Find("DarkRoomTeddy");
            if (darkTeddy != null)
            {
                darkTeddy.gameObject.SetActive(true);
                darkTeddy.localEulerAngles = new Vector3(270f, 180f, 0f);
                darkTeddy.localScale = new Vector3(7.5f, 7.5f, 7.5f);
                darkTeddy.localPosition = new Vector3(0f, 0.88f, 4.8f);
            }

            var lightTr = darkRoomObject.transform.Find("DarkRoomLight");
            if (lightTr != null)
            {
                lightTr.gameObject.SetActive(true);
                darkLight = lightTr.GetComponent<Light>();
                if (darkLight != null)
                {
                    darkLight.type = LightType.Point;
                    darkLight.color = new Color(0.96f, 0.86f, 0.74f, 1f);
                    darkLight.range = 3.6f;
                    darkLight.shadows = LightShadows.None;
                    darkLight.cullingMask = -1;
                    darkLight.intensity = 0f;
                    darkLight.transform.localPosition = new Vector3(0.15f, 1.55f, 4.15f);
                }
            }
        }

        if (darkRoomVcam != null)
        {
            darkRoomVcam.transform.localPosition = new Vector3(0f, 1.20f, 0f);
            darkRoomVcam.transform.localRotation = Quaternion.identity;
            var lens = darkRoomVcam.Lens;
            lens.FieldOfView = 45f;
            darkRoomVcam.Lens = lens;
            SwitchDialogueCamera(darkRoomVcam);
            darkRoomVcam.Priority.Value = 300;
        }

        if (screenFader != null && Application.isPlaying)
        {
            screenFader.FadeFromBlack(0.5f);
        }

        // Beat 1: Pure pitch-black pause, then Teddy emerges slowly out of the darkness
        if (Application.isPlaying)
        {
            yield return new WaitForSeconds(0.85f);

            const float emergeDur = 2.6f;
            float elapsed = 0f;
            while (elapsed < emergeDur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / emergeDur));
                float teddyZ = Mathf.Lerp(4.8f, 2.15f, u);

                if (darkTeddy != null)
                {
                    float yBob = 0.88f + Mathf.Sin(elapsed * 1.6f) * 0.02f;
                    float yaw = 180f + Mathf.Sin(elapsed * 0.9f) * 2.5f;
                    darkTeddy.localPosition = new Vector3(0f, yBob, teddyZ);
                    darkTeddy.localEulerAngles = new Vector3(270f, yaw, 0f);
                }

                if (darkLight != null)
                {
                    darkLight.intensity = Mathf.Lerp(0f, 1.10f, u);
                    darkLight.transform.localPosition = new Vector3(0.15f, 1.55f, Mathf.Max(0.15f, teddyZ - 0.65f));
                }

                RenderSettings.fogDensity = Mathf.Lerp(0.42f, 0.14f, u);
                yield return null;
            }
        }
        else
        {
            if (darkTeddy != null)
            {
                darkTeddy.localPosition = new Vector3(0f, 0.88f, 2.15f);
                darkTeddy.localEulerAngles = new Vector3(270f, 180f, 0f);
            }
            if (darkLight != null)
            {
                darkLight.intensity = 1.10f;
                darkLight.transform.localPosition = new Vector3(0.15f, 1.55f, 1.50f);
            }
            RenderSettings.fogDensity = 0.14f;
        }

        // Beat 2: Teddy continuously glides closer to the camera while explaining what is happening and where he takes you
        _darkRoomTargetZ = 2.15f;
        _darkRoomLightTargetIntensity = 1.10f;
        _darkRoomApproachActive = Application.isPlaying;
        Coroutine approachCo = _darkRoomApproachActive ? StartCoroutine(AnimateDarkRoomTeddyApproachRoutine(darkTeddy, darkLight)) : null;

        string[] darkRoomLines = new string[] {
            GetLoc("darkroom_01"),
            GetLoc("darkroom_02"),
            GetLoc("darkroom_03"),
            GetLoc("darkroom_04"),
            GetLoc("darkroom_05"),
            GetLoc("darkroom_06"),
            GetLoc("darkroom_07"),
            GetLoc("darkroom_08")
        };

        yield return StartCoroutine(SafeShowDialogue(
            darkRoomLines,
            hasChoice: false,
            dialogueColor: NpcDialogueManager.GetSpeakerColor("teddy"),
            dialogueFont: NpcDialogueManager.DefaultDialogueFont,
            onLineStarted: OnDarkRoomLineStarted
        ));

        // Beat 3: Final close lean as the light dims back into darkness -> transition to MoroccanBeach
        _darkRoomApproachActive = false;
        if (approachCo != null) StopCoroutine(approachCo);

        if (Application.isPlaying)
        {
            const float closeFadeDur = 1.1f;
            float fElapsed = 0f;
            float startZ = darkTeddy != null ? darkTeddy.localPosition.z : 0.95f;
            float startInt = darkLight != null ? darkLight.intensity : 2.2f;
            while (fElapsed < closeFadeDur)
            {
                fElapsed += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fElapsed / closeFadeDur));
                float z = Mathf.Lerp(startZ, 0.82f, u);
                if (darkTeddy != null)
                {
                    darkTeddy.localPosition = new Vector3(0f, 0.88f, z);
                    darkTeddy.localEulerAngles = new Vector3(270f, 180f, 0f);
                }
                if (darkLight != null)
                {
                    darkLight.intensity = Mathf.Lerp(startInt, 0f, u);
                    darkLight.transform.localPosition = new Vector3(0.12f, 1.48f, Mathf.Max(0.15f, z - 0.55f));
                }
                yield return null;
            }
        }

        currentPhase = StoryPhase.MoroccanBeach_Transition;
        Debug.Log("[MetroStory] Dark room dialogue finished. Teddy takes the kid to the Moroccan Beach. Transitioning to MoroccanBeach...");

        if (WaitingPlatformLoopController.Instance != null)
        {
            WaitingPlatformLoopController.Instance.NotifyBeachTransitionTriggered();
            if (WaitingPlatformLoopController.Instance.SkipSceneLoadForTesting)
            {
                yield break;
            }
        }

        if (screenFader != null)
        {
            ScreenFader.TransitionToScene("MoroccanBeach", 2.0f, shouldFadeAudio: true);
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("MoroccanBeach");
        }
    }

    private void OnDarkRoomLineStarted(int index, string line)
    {
        float lineT = Mathf.Clamp01(index / 7f);
        _darkRoomTargetZ = Mathf.Lerp(2.15f, 0.95f, lineT);
        _darkRoomLightTargetIntensity = Mathf.Lerp(1.10f, 1.35f, lineT);
    }

    private IEnumerator AnimateDarkRoomTeddyApproachRoutine(Transform darkTeddy, Light darkLight)
    {
        float elapsed = 0f;
        float currentZ = darkTeddy != null ? darkTeddy.localPosition.z : 2.15f;
        while (_darkRoomApproachActive)
        {
            elapsed += Time.deltaTime;
            currentZ = Mathf.Lerp(currentZ, _darkRoomTargetZ, Time.deltaTime * 1.8f);

            if (darkTeddy != null)
            {
                float yBob = 0.88f + Mathf.Sin(elapsed * 1.5f) * 0.015f;
                float yaw = 180f + Mathf.Sin(elapsed * 0.85f) * 2.0f;
                darkTeddy.localPosition = new Vector3(0f, yBob, currentZ);
                darkTeddy.localEulerAngles = new Vector3(270f, yaw, 0f);
            }

            if (darkLight != null)
            {
                darkLight.intensity = Mathf.Lerp(darkLight.intensity, _darkRoomLightTargetIntensity, Time.deltaTime * 2.2f);
                darkLight.transform.localPosition = new Vector3(0.12f, 1.48f, Mathf.Max(0.15f, currentZ - 0.55f));
            }

            yield return null;
        }
    }

    public IEnumerator TransitionToMoroccanBeachRoutine()
    {
        currentPhase = StoryPhase.MoroccanBeach_Transition;
        if (screenFader != null)
        {
            ScreenFader.TransitionToScene("MoroccanBeach", 2.0f, shouldFadeAudio: true);
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("MoroccanBeach");
        }
        yield break;
    }

    private IEnumerator CameraShakeRoutine(Transform targetTransform, float duration, float magnitude)
    {
        if (targetTransform == null) yield break;
        Vector3 originalPos = targetTransform.localPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float x = UnityEngine.Random.Range(-1f, 1f) * magnitude;
            float y = UnityEngine.Random.Range(-1f, 1f) * magnitude;
            targetTransform.localPosition = originalPos + new Vector3(x, y, 0f);

            elapsed += Time.deltaTime;
            yield return null;
        }

        targetTransform.localPosition = originalPos;
    }

    private IEnumerator FinalTeddyMomentRoutine()
    {
        currentPhase = StoryPhase.FinalTeddyMoment;

        ResetCinematicCameras();

        if (finalTeddyVcam != null)
        {
            finalTeddyVcam.Priority.Value = 120;
        }
        else
        {
            var talkVcam = GameObject.Find("TalkZoomVcam")?.GetComponent<CinemachineCamera>();
            if (talkVcam != null && teddyBearObject != null)
            {
                talkVcam.transform.position = teddyBearObject.transform.position + new Vector3(0, 0.8f, 1.8f);
                talkVcam.transform.rotation = Quaternion.LookRotation(teddyBearObject.transform.position - talkVcam.transform.position);
                talkVcam.Priority.Value = 120;
            }
        }

        yield return new WaitForSeconds(0.6f);

        string[] finalLines = new string[] {
            GetLoc("final_teddy_01"),
            GetLoc("final_teddy_02")
        };

        yield return StartCoroutine(SafeShowDialogue(
            finalLines,
            hasChoice: false,
            dialogueColor: new Color(0.9f, 0.95f, 1f),
            dialogueFont: null
        ));

        currentPhase = StoryPhase.EndOfPrototype;
        Debug.Log("[MetroStory] Sequence complete. Smoothly transitioning to MoroccanBeach...");
        ScreenFader.TransitionToScene("MoroccanBeach", 2.0f, shouldFadeAudio: true);
    }

    public void RestartSequence()
    {
        Debug.Log("[MetroStory] Transitioning to MoroccanBeach.");
        ScreenFader.TransitionToScene("MoroccanBeach", 2.0f);
    }

    [ContextMenu("Debug: Trigger Transition to Moroccan Beach")]
    public void DebugTriggerBeachTransition()
    {
        ScreenFader.TransitionToScene("MoroccanBeach", 2.0f);
    }

    [ContextMenu("Debug: Mark All NPCs Spoken")]
    public void DebugMarkAllNpcsSpoken()
    {
        neighborSpoken = true;
        shopOwnerSpoken = true;
        bullySpoken = true;
        Debug.Log("[MetroStory DEBUG] All NPCs marked spoken.");
    }

    [ContextMenu("Debug: Trigger Teddy Turn Routine")]
    public void DebugTriggerTeddyTurn()
    {
        DebugMarkAllNpcsSpoken();
        StartCoroutine(TeddyTurnRoutine());
    }

    [ContextMenu("Debug: Trigger Behind Door Cinematic")]
    public void DebugTriggerCinematic()
    {
        StartCoroutine(BehindDoorCinematicRoutine());
    }

    [ContextMenu("Debug: Trigger Episode")]
    public void DebugTriggerEpisode()
    {
        StartCoroutine(DarkRoomRoutine());
    }

    [ContextMenu("Debug: Trigger Final Teddy Moment")]
    public void DebugTriggerFinalTeddy()
    {
        StartCoroutine(FinalTeddyMomentRoutine());
    }
}