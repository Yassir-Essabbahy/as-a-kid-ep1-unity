using System.Collections;
using AsAKid.Conversation;
using UnityEngine;

/// <summary>The same platform on three visits. Each return changes what is left on the seat.</summary>
[DisallowMultipleComponent]
public sealed class WaitingPlatformLoopController : MonoBehaviour
{
    public enum Step { SaveSeat, Breaker, ReadTicket, MeetFriend, TakeCamera, FindBrother, Departure, Office }
    public static WaitingPlatformLoopController Instance { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    public Step CurrentPhase { get; private set; }
    public int Visit => CurrentPhase <= Step.Breaker ? 1 : CurrentPhase == Step.ReadTicket ? 2 : 3;
    public bool IsFuseBoxTaskUnlocked => CurrentPhase == Step.Breaker && !busy;
    public bool IsTrainSuppressed => busy || CurrentPhase == Step.Breaker || Visit == 3;
    public bool BlocksInteraction => busy || Time.timeScale <= 0f || (story && story.IsTrainSuppressed) ||
        (FallCutscene.Instance && FallCutscene.Instance.IsCinematicActive);
    public bool DidTriggerBeachTransition { get; private set; }
    public bool SkipSceneLoadForTesting { get; set; }
    public void NotifyBeachTransitionTriggered() => DidTriggerBeachTransition = true;

    [Header("Platform")]
    public FirstPersonController player;
    public MetroStorySequenceController story;
    public ScreenFader fader;
    public MetroFuseBoxPuzzle breaker;
    public StationLighting lighting;
    public NpcQuestionSet[] passengers;
    public NpcQuestionSet friend;
    public GameObject upstairsMeetingRoom;
    public Transform bag, reservedPlace;
    public GameObject ticket, pocketCamera;
    public StationInteraction bagReach, ticketReach, cameraReach;

    [Header("Through the viewfinder")]
    public MetroPolaroidCameraController viewfinder;
    public Transform train, leftDoor, rightDoor;
    public NpcQuestionSet brother;
    public float doorTravel = .79f;

    [Header("Field recordings")]
    public AudioSource effects, carriage;
    public AudioClip paper, oceanWavesClip, electricShortClip, trainDoor, rolling, paChimeClip;

    bool busy;
    Vector3 start;
    float startYaw;

    void Awake()
    {
        // Unwired scene studies are kept outside the episode build.
        if (!player || !story || !bagReach)
        {
            enabled = false;
            return;
        }
        Instance = this;
        start = player.transform.position;
        startYaw = player.transform.eulerAngles.y;
        train.gameObject.SetActive(false);
        friend.gameObject.SetActive(false);
        SetSeat(Step.SaveSeat);
    }

    void Start()
    {
        breaker.OnPowerRestoredSolved += RestoreLights;
        breaker.OnPostSolveInspectionClosed += LeaveLanding;
        NpcQuestionSet.OnAnyConversationStarted += ConversationStarted;
        NpcQuestionSet.OnAnyConversationEnded += ConversationEnded;
        SetPassengers(false);
        friend.ConfigureSingleLineMode("seat_friend", "seat_friend_done");
        var questions = new NpcQuestionSet.QuestionEntry[NpcQuestionSet.QuestionCount];
        for (int i = 0; i < questions.Length; ++i)
        {
            questions[i].questionKey = $"npc_brother_ghost_q{i + 1}";
            questions[i].answerKey = $"npc_brother_ghost_a{i + 1}";
        }
        brother.ApplyQuestionSet("npc_brother_ghost_greeting", "npc_brother_ghost_done", questions, revealThird: false);
        if (FallCutscene.Instance && FallCutscene.Instance.isActiveAndEnabled && story.objectiveText)
            story.objectiveText.gameObject.SetActive(false);
        else RefreshObjective();
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        if (breaker)
        {
            breaker.OnPowerRestoredSolved -= RestoreLights;
            breaker.OnPostSolveInspectionClosed -= LeaveLanding;
        }
        NpcQuestionSet.OnAnyConversationStarted -= ConversationStarted;
        NpcQuestionSet.OnAnyConversationEnded -= ConversationEnded;
    }

    void SetSeat(Step step)
    {
        CurrentPhase = step;
        bagReach.gameObject.SetActive(step == Step.SaveSeat);
        bag.gameObject.SetActive(Visit < 3);
        ticket.SetActive(step == Step.ReadTicket);
        ticketReach.gameObject.SetActive(step == Step.ReadTicket);
        pocketCamera.SetActive(step == Step.MeetFriend || step == Step.TakeCamera);
        cameraReach.gameObject.SetActive(step == Step.TakeCamera);
    }

    void SetPassengers(bool secondVisit)
    {
        foreach (var npc in passengers)
        {
            string line = $"seat_{npc.NpcId}_{(secondVisit ? 2 : 1)}";
            npc.ConfigureSingleLineMode(line, line);
            if (npc.TryGetComponent<NpcLookAt>(out var look))
            {
                look.enabled = true;
                look.IKActive = secondVisit;
            }
        }
    }

    public bool ShouldPlatformNpcsKeepStaring(NpcLookAt look) => look && CurrentPhase == Step.ReadTicket;

    public void RefreshObjective()
    {
        if (busy || CurrentPhase == Step.Departure || ConversationUI.IsAnyActive ||
            (FallCutscene.Instance && FallCutscene.Instance.IsCinematicActive)) return;
        switch (CurrentPhase)
        {
            case Step.SaveSeat: story.SetObjective("seat_obj_first", "Save him a seat."); break;
            case Step.Breaker: story.SetObjective("seat_obj_breaker", "Check the breaker on the landing."); break;
            case Step.ReadTicket: story.SetObjective("seat_obj_second", "Look beside my bag."); break;
            case Step.MeetFriend: story.SetObjective("seat_obj_friend", "Talk to the boy by the bench."); break;
            case Step.TakeCamera: story.SetObjective("seat_obj_camera", "Pick up the camera."); break;
            case Step.FindBrother:
                if (MetroPolaroidCameraController.IsViewfinderOpen)
                    story.SetObjective("seat_obj_train", "Look at the train door.");
                else if (Story.MobileUIAdapter.IsMobile)
                    story.SetObjective("seat_obj_touch", "Tap CAM and look across the tracks.");
                else story.SetObjective("seat_obj_raise", "Look across the tracks. Right-click or F to raise the camera.");
                break;
            case Step.Office: story.SetObjective("seat_obj_office", "The office light is on."); break;
        }
    }

    public bool CanUse(StationInteraction target) =>
        isActiveAndEnabled && !BlocksInteraction && !ConversationUI.IsAnyActive &&
        (!NpcDialogueManager.Instance || !NpcDialogueManager.Instance.IsDialogueRunning) &&
        ((target == bagReach && CurrentPhase == Step.SaveSeat) ||
         (target == ticketReach && CurrentPhase == Step.ReadTicket) ||
         (target == cameraReach && CurrentPhase == Step.TakeCamera));

    public void Use(StationInteraction target)
    {
        if (!CanUse(target)) return;
        BeginTransition();
        if (target == bagReach) StartCoroutine(ReserveSeat());
        else if (target == ticketReach) StartCoroutine(ReadTicket());
        else
        {
            SetSeat(Step.FindBrother);
            viewfinder.EquipCamera(player, pocketCamera, train.gameObject);
            ReturnControl();
        }
    }

    void BeginTransition()
    {
        busy = true;
        NpcInteractionText.Instance?.ClearPrompt();
        if (story.objectiveText) story.objectiveText.gameObject.SetActive(false);
        player.SetControlLocked(true);
        player.SetCrosshairVisible(false);
    }

    void ReturnControl()
    {
        busy = false;
        player.SetControlLocked(false);
        player.SetCrosshairVisible(true);
        RefreshObjective();
    }

    IEnumerator Say(string key)
    {
        yield return NpcDialogueManager.Instance.ShowDialogue(new[] { LocalizationManager.Resolve(key) },
            false, NpcDialogueManager.GetSpeakerColor("child"), NpcDialogueManager.DefaultDialogueFont);
    }

    IEnumerator ReserveSeat()
    {
        bagReach.gameObject.SetActive(false);
        Vector3 from = bag.position;
        for (float t = 0; t < 1; t += Time.deltaTime / .64f)
        {
            float u = Mathf.SmoothStep(0, 1, t);
            bag.position = Vector3.Lerp(from, reservedPlace.position, u) + Vector3.up * (.38f * Mathf.Sin(Mathf.PI * u));
            yield return null;
        }
        bag.position = reservedPlace.position;
        yield return Say("seat_wait");
        yield return new WaitForSeconds(.35f);
        effects.PlayOneShot(electricShortClip, .32f);
        breaker.PrepareForNextLoopBlackout();
        SetSeat(Step.Breaker);
        lighting.SetBlackout(true);
        yield return new WaitForSeconds(.65f);
        ReturnControl();
    }

    void RestoreLights()
    {
        if (CurrentPhase != Step.Breaker) return;
        lighting.SetBlackout(false);
    }

    void LeaveLanding()
    {
        if (CurrentPhase != Step.Breaker || busy) return;
        BeginTransition();
        StartCoroutine(ReturnToPlatform(Step.ReadTicket));
    }

    IEnumerator ReadTicket()
    {
        ticketReach.gameObject.SetActive(false);
        effects.PlayOneShot(paper, .8f);
        yield return new WaitForSeconds(.45f);
        yield return Say("seat_two");
        effects.clip = oceanWavesClip;
        effects.volume = .42f;
        effects.Play();
        yield return new WaitForSeconds(1.65f);
        yield return ReturnToPlatform(Step.MeetFriend);
    }

    IEnumerator ReturnToPlatform(Step next)
    {
        fader.FadeToBlack(.55f);
        yield return new WaitForSeconds(.65f);
        var body = player.ControllerRigidbody;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.position = player.transform.position = start;
        player.SetViewAngles(startYaw, 0);
        body.rotation = player.transform.rotation;
        SetSeat(next);
        if (Visit == 2)
        {
            SetPassengers(true);
        }
        else
        {
            effects.Stop();
            effects.volume = 1f;
            foreach (var npc in passengers) npc.gameObject.SetActive(false);
            friend.gameObject.SetActive(true);
            var sound = MetroSoundSystem.Instance;
            if (sound && sound.ambianceSource) sound.ambianceSource.volume *= .22f;
        }
        Physics.SyncTransforms();
        yield return new WaitForSeconds(.36f);
        fader.FadeFromBlack(.72f);
        yield return new WaitForSeconds(.75f);
        ReturnControl();
    }

    void ConversationStarted(string npcId)
    {
        if (story.objectiveText) story.objectiveText.gameObject.SetActive(false);
    }

    void ConversationEnded(string npcId)
    {
        if (busy) return;
        if (CurrentPhase == Step.MeetFriend && npcId == friend.NpcId && friend.AreAllAsked)
        {
            SetSeat(Step.TakeCamera);
        }
        else if (CurrentPhase == Step.FindBrother && npcId == brother.NpcId && brother.AreAllAsked)
        {
            BeginTransition();
            StartCoroutine(Depart());
            return;
        }
        RefreshObjective();
    }

    IEnumerator Depart()
    {
        CurrentPhase = Step.Departure;
        viewfinder.Locked = true;
        yield return new WaitForSeconds(.7f);

        // Keep the open lens and its live image through the last moments at the doors.
        Vector3 left = leftDoor.position, right = rightDoor.position;
        carriage.PlayOneShot(trainDoor, .85f);
        for (float t = 0; t < 1; t += Time.deltaTime / 1.4f)
        {
            float u = Mathf.SmoothStep(0, 1, t);
            leftDoor.position = left + Vector3.forward * (doorTravel * u);
            rightDoor.position = right - Vector3.forward * (doorTravel * u);
            yield return null;
        }
        leftDoor.position = left + Vector3.forward * doorTravel;
        rightDoor.position = right - Vector3.forward * doorTravel;
        brother.gameObject.SetActive(false);
        yield return new WaitForSeconds(.48f);

        Vector3 origin = train.position;
        carriage.clip = rolling;
        carriage.loop = true;
        carriage.Play();
        const float duration = 5.6f;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            float u = t / duration;
            train.position = origin - Vector3.forward * (42f * u * u);
            carriage.volume = .65f * Mathf.Clamp01((1f - u) * 3f);
            yield return null;
        }
        carriage.Stop();
        viewfinder.UnequipCamera();
        lighting.LightOffice();
        effects.PlayOneShot(paChimeClip, .33f);
        story.PrepareDoorWaiting(story.doorObject, story.doorTrigger);
        CurrentPhase = Step.Office;
        ReturnControl();
    }
}
