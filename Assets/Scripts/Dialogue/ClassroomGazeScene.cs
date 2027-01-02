using System.Collections;
using Story;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>The empty chair at school, followed by the walk to the staff room.</summary>
public sealed class ClassroomGazeScene : MonoBehaviour
{
    public enum Phase { Lecture, Turning, Choosing, Reply, Corridor, Crossing }
    public static ClassroomGazeScene Instance { get; private set; }
    public static bool MadeRoom { get; private set; }
    public Phase CurrentPhase { get; private set; }

    [Header("The next chair")]
    public Camera seatedCamera;
    public Transform bag;
    public Transform bagOnFloor;
    public GameObject standingClassmate;
    public Transform classmate;
    public Transform seatedClassmate;
    public Transform otherDesk;
    public Transform teacher;
    public Button moveBagButton;
    public Button keepSeatButton;
    public Image curtain;

    [Header("The chalk errand")]
    public FirstPersonController player;
    public Transform classroomDoor;
    public Transform handle;
    public Transform[] hallLights;
    public AudioSource effects;
    public AudioSource railway;
    public AudioSource clock;
    public AudioClip bagSound;
    public AudioClip latchSound;
    public AudioClip relaySound;

    ClassroomLifeIsStrangeUI ui;
    ClassroomDeskInteractable deskItem;
    Vector2 look, targetLook, lookVelocity;
    Quaternion teacherRest, classmateRest;
    bool atHandle;
    int finger = -1;
    Vector2 dragStart;
    float lastInspect;
    bool dragging;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetSeat() => MadeRoom = false;

    void Awake()
    {
        // The return to class uses its own clock and dialogue, even on a direct scene launch.
        if (gameObject.scene.name != "Start")
        {
            enabled = false;
            return;
        }

        Instance = this;
        ResetSeat();
        curtain.raycastTarget = false;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    IEnumerator Start()
    {
        ui = ClassroomLifeIsStrangeUI.Instance;
        teacherRest = teacher.localRotation;
        classmateRest = classmate.localRotation;
        moveBagButton.onClick.AddListener(() => Answer(true));
        keepSeatButton.onClick.AddListener(() => Answer(false));
        SetCursor(false);
        CurrentPhase = Phase.Turning;
        yield return null;
        ui.SetReticle(true);
        CurrentPhase = Phase.Lecture;
        yield return Fade(0, .7f);
        yield return Line("Teacher", "classroom_intro_01", "Good morning. Get your notebooks out, please.");
        yield return Line("Teacher", "classroom_intro_02", "Work in pairs today.");
        yield return Line("Teacher", "classroom_intro_03", "Draw the way you get to school.");

        CurrentPhase = Phase.Turning;
        ui.HidePrompt();
        ui.SetReticle(false);
        effects.PlayOneShot(bagSound, .35f);
        yield return TurnTo(new Vector3(-.30f, 2.007f, -1.858f), .92f);
        string friend = LocalizationManager.Resolve("school_classmate", "Classmate");
        yield return Line(friend, "school_ask", "Can I sit here?");
        yield return Line("Teacher", "school_bag", "Could you move your bag for him, please?");

        ui.ClearDialogue();
        ui.SetSeatedFrame(false);
        SetCursor(true);
        Offer(moveBagButton, "school_move", "Move my bag", 1);
        Offer(keepSeatButton, "school_keep", "I'm saving it.", 2);
        CurrentPhase = Phase.Choosing;
        while (CurrentPhase == Phase.Choosing) yield return null;

        ui.SetSeatedFrame(true);
        if (MadeRoom)
        {
            effects.PlayOneShot(bagSound, .6f);
            yield return MoveBag();
            yield return Line("Child", "school_sure", "Here. You can sit by the window.");
            yield return Line(friend, "school_thanks", "Thanks. I'll do the streets.");
        }
        else
        {
            yield return Line("Child", "school_saved", "Someone's coming. I promised.");
        }

        yield return TurnTo(teacher.position, .8f);
        yield return Line("Teacher", "school_chalk", "That's my last piece of chalk. Could you get some from the staff room?");
        yield return Fade(1, .32f);
        ui.ClearDialogue();
        ui.SetSeatedFrame(false);

        // A blink covers getting out of the desk. Keep the chosen chair visible on the way out.
        standingClassmate.SetActive(false);
        if (!MadeRoom) seatedClassmate.SetPositionAndRotation(otherDesk.position, otherDesk.rotation);
        seatedClassmate.gameObject.SetActive(true);
        classroomDoor.Rotate(0, 101, 0, Space.World);
        seatedCamera.gameObject.SetActive(false);
        player.gameObject.SetActive(true);
        player.SetControlLocked(true);
        yield return null;
        player.SetViewAngles(player.transform.eulerAngles.y, 2);
        yield return Fade(0, .5f);
        ui.SetReticle(true);
        player.SetControlLocked(false);
        CurrentPhase = Phase.Corridor;
        ui.ShowThought(LocalizationManager.Resolve("school_get_chalk", "Get the chalk from the staff room."), 4.2f);
    }

    static void SetCursor(bool choosing)
    {
        bool free = choosing || MobileUIAdapter.IsMobile;
        Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = free && !Application.isMobilePlatform;
    }

    void Offer(Button button, string key, string fallback, int shortcut)
    {
        var label = button.GetComponentInChildren<TMP_Text>(true);
        string text = LocalizationManager.Resolve(key, fallback);
        if (!MobileUIAdapter.IsMobile && (!LocalizationManager.Instance || !LocalizationManager.Instance.IsCurrentLanguageRTL))
            text = $"[{shortcut}]  {text}";
        LocalizationManager.ApplyText(label, text, preserveAlignment: true);
        button.gameObject.SetActive(true);
    }

    void Answer(bool makeRoom)
    {
        if (CurrentPhase != Phase.Choosing || Time.timeScale <= 0) return;
        MadeRoom = makeRoom;
        CurrentPhase = Phase.Reply;
        keepSeatButton.gameObject.SetActive(false);
        moveBagButton.gameObject.SetActive(false);
        SetCursor(false);
    }

    IEnumerator Line(string speaker, string key, string fallback)
    {
        string line = LocalizationManager.Resolve(key, fallback);
        float length = Mathf.Clamp(1.22f + line.Length / 18f, 2.3f, 6.4f);
        ui.ShowDialogueLine(speaker, line, length);
        yield return new WaitForSeconds(length + .14f);
    }

    void Update()
    {
        if (Time.timeScale <= 0 || !ui) return;
        if (CurrentPhase == Phase.Choosing)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) Answer(true);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) Answer(false);
            return;
        }

        if (CurrentPhase == Phase.Lecture)
        {
            LookAround();
            ClassroomDeskInteractable pointed = null;
            var t = seatedCamera.transform;
            if (Physics.Raycast(t.position, t.forward, out var hit, 2.2f) &&
                hit.collider.TryGetComponent(out ClassroomDeskInteractable item) && item.isInteractable)
                pointed = item;
            if (pointed != deskItem)
            {
                deskItem = pointed;
                if (deskItem) ui.ShowPrompt("E", "Look");
                else ui.HidePrompt();
            }
        }
        else if (CurrentPhase == Phase.Corridor)
        {
            Transform eye = player.playerCamera.transform;
            Vector3 toHandle = handle.position - eye.position;
            // At arm's length the handle slips below the camera when looking straight ahead.
            bool facingDoor = Vector3.Dot(eye.forward, toHandle.normalized) > .72f ||
                              (toHandle.sqrMagnitude < 3f && Vector3.Dot(eye.forward, handle.parent.right) > .7f);
            bool near = toHandle.sqrMagnitude <= 3.25f * 3.25f && facingDoor;
            if (near != atHandle)
            {
                atHandle = near;
                if (near)
                {
                    string action = LocalizationManager.Resolve("school_handle", "Try the handle");
                    ui.ShowAction(MobileUIAdapter.IsMobile || (LocalizationManager.Instance && LocalizationManager.Instance.IsCurrentLanguageRTL)
                        ? action : "[E]  " + action);
                }
                else ui.HidePrompt();
            }
            float approach = Mathf.InverseLerp(7, handle.position.x - 1, eye.position.x);
            railway.volume = approach * approach * .18f;
            if (clock) clock.volume = Mathf.Lerp(.21f, .015f, approach);
        }
        else return;

        if (Input.GetKeyDown(KeyCode.E) ||
            (!MobileUIAdapter.IsMobile && Input.GetMouseButtonDown(0) && !DialogueTypewriterUtility.IsPointerOverPauseButton()))
            TriggerCurrentHoverInteraction();
    }

    // Both the mobile prompt and keyboard use the same gates, including the transition lock.
    public void TriggerCurrentHoverInteraction()
    {
        if (Time.timeScale <= 0) return;
        if (CurrentPhase == Phase.Lecture && deskItem && Time.time - lastInspect > .6f)
        {
            lastInspect = Time.time;
            deskItem.Interact();
            ui.ShowThought(deskItem.GetNextThought(), 2.1f);
        }
        else if (CurrentPhase == Phase.Corridor && atHandle)
        {
            CurrentPhase = Phase.Crossing;
            StartCoroutine(TryStaffRoom());
        }
    }

    void LookAround()
    {
        var settings = GameSettingsManager.Instance;
        Vector2 delta = Vector2.zero;
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began && finger < 0 && !DialogueTypewriterUtility.IsScreenPointOverUI(touch.position))
                    finger = touch.fingerId;
                if (finger != touch.fingerId) continue;
                if (touch.phase == TouchPhase.Moved) delta = touch.deltaPosition;
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) finger = -1;
            }
        }
        else if (MobileUIAdapter.IsMobile)
        {
            if (Input.GetMouseButtonDown(0))
            {
                dragStart = Input.mousePosition;
                dragging = !DialogueTypewriterUtility.IsScreenPointOverUI(dragStart);
            }
            if (dragging && Input.GetMouseButton(0))
            {
                delta = (Vector2)Input.mousePosition - dragStart;
                dragStart = Input.mousePosition;
            }
        }
        else
        {
            delta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * (settings ? settings.MouseSensitivity : 2f);
        }
        if (MobileUIAdapter.IsMobile || Input.touchCount > 0)
            delta.Scale(new Vector2(settings ? settings.MobileLookSensitivityX : .18f, settings ? settings.MobileLookSensitivityY : .14f));

        targetLook.x = Mathf.Clamp(targetLook.x - delta.y, -27f, 62f);
        targetLook.y = Mathf.Clamp(targetLook.y + delta.x, -84f, 116f);
        look = Vector2.SmoothDamp(look, targetLook, ref lookVelocity, .07f);
        seatedCamera.transform.rotation = Quaternion.Euler(look.x + .11f * Mathf.Sin(Time.time * 1.6f), look.y, 0);
    }

    void LateUpdate()
    {
        if (!ui || !seatedCamera.gameObject.activeSelf) return;
        float nod = Mathf.Sin(Time.time * 1.6f);
        teacher.localRotation = teacherRest * Quaternion.Euler(nod * 1.4f, 3f * Mathf.Sin(Time.time * .8f), 0);
        float glance = CurrentPhase == Phase.Reply ? (MadeRoom ? 9f : 16f) : 0;
        classmate.localRotation = Quaternion.Slerp(classmate.localRotation,
            classmateRest * Quaternion.Euler(1.6f * nod, glance, 0), 3.4f * Time.deltaTime);
    }

    IEnumerator TurnTo(Vector3 target, float length)
    {
        Transform eye = seatedCamera.transform;
        Quaternion start = eye.rotation;
        Quaternion end = Quaternion.LookRotation(target - eye.position);
        for (float t = 0; t < 1; t += Time.deltaTime / length)
        {
            eye.rotation = Quaternion.Slerp(start, end, Mathf.SmoothStep(0, 1, t));
            yield return null;
        }
        eye.rotation = end;
    }

    IEnumerator MoveBag()
    {
        var start = bag.position;
        var rotation = bag.rotation;
        for (float t = 0; t < 1; t += Time.deltaTime / .96f)
        {
            float w = Mathf.SmoothStep(0, 1, t);
            Vector3 pos = Vector3.Lerp(start, bagOnFloor.position, w);
            pos.y += Mathf.Sin(w * Mathf.PI) * .98f;
            bag.SetPositionAndRotation(pos, Quaternion.Slerp(rotation, bagOnFloor.rotation, w));
            yield return null;
        }
        bag.SetPositionAndRotation(bagOnFloor.position, bagOnFloor.rotation);
    }

    IEnumerator TryStaffRoom()
    {
        player.SetControlLocked(true);
        ui.HidePrompt();
        ui.SetReticle(false);
        effects.PlayOneShot(latchSound, .46f);
        var start = handle.localRotation;
        for (float t = 0; t < 1; t += Time.deltaTime / .54f)
        {
            handle.localRotation = start * Quaternion.Euler(-23 * Mathf.Sin(t * Mathf.PI), 0, 0);
            yield return null;
        }
        handle.localRotation = start;
        ui.ShowThought(LocalizationManager.Resolve("school_locked", "It's locked."), 1.45f);
        yield return new WaitForSeconds(1.25f);

        if (clock) clock.Stop();
        foreach (var fixture in hallLights)
        {
            fixture.gameObject.SetActive(false);
            effects.PlayOneShot(relaySound, .17f);
            railway.volume += .10f;
            yield return new WaitForSeconds(.3f);
        }
        yield return Fade(1, .75f);
        var loading = SceneManager.LoadSceneAsync("Story");
        yield return loading;
    }

    IEnumerator Fade(float end, float duration)
    {
        curtain.transform.SetAsLastSibling();
        float start = curtain.color.a;
        for (float t = 0; t < 1; t += Time.deltaTime / duration)
        {
            curtain.color = new Color(0, 0, 0, Mathf.SmoothStep(start, end, t));
            yield return null;
        }
        curtain.color = new Color(0, 0, 0, end);
    }
}
