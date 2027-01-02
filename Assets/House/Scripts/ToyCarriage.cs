using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>Three passengers on the bedroom rug. The same carriage appears in the last shot.</summary>
[DisallowMultipleComponent]
public sealed class ToyCarriage : MonoBehaviour
{
    [System.Serializable]
    public class Passenger
    {
        public Transform toy;
        public Transform seat;
        public Vector3 pickCenter;
        [System.NonSerialized] public bool seated;
    }

    public Passenger[] passengers;
    public Transform viewpoint;
    public float verticalFov = 42f;
    public bool WaitingForSeat { get; private set; }
    public int SeatedCount { get; private set; }
    int selected;
    int queued = -1;
    Camera view;

    // Use the toy silhouettes for picking, without putting extra colliders on the bedroom floor.
    public int PassengerAt(Vector2 pixel)
    {
        int match = -1;
        float nearest = view.pixelHeight * .132f;
        for (int i = 0; i < passengers.Length; i++)
        {
            var p = passengers[i];
            if (p.seated) continue;
            var center = view.WorldToScreenPoint(p.toy.TransformPoint(p.pickCenter));
            float dist = Vector2.Distance(center, pixel);
            if (center.z <= 0 || dist >= nearest) continue;
            nearest = dist;
            match = i;
        }
        return match;
    }

    public bool Seat(int index)
    {
        if (!WaitingForSeat || Time.timeScale <= 0 || queued >= 0 ||
            index < 0 || index >= passengers.Length || passengers[index].seated) return false;
        queued = index;
        return true;
    }

    int Next(int step)
    {
        int i = selected;
        do i = (i + step + passengers.Length) % passengers.Length;
        while (passengers[i].seated && i != selected);
        return i;
    }

    void ReadInput()
    {
        if (Time.timeScale <= 0 || DialogueTypewriterUtility.IsPointerOverPauseButton()) return;
        if (Input.touchCount > 0)
        {
            var touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began) Seat(PassengerAt(touch.position));
            return;
        }

        int pointed = PassengerAt(Input.mousePosition);
        if (Input.GetMouseButtonDown(0)) Seat(pointed);
        if (pointed >= 0 && (Input.GetAxisRaw("Mouse X") != 0 || Input.GetAxisRaw("Mouse Y") != 0))
            selected = pointed;
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) selected = Next(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) selected = Next(1);
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            Seat(selected);
    }

    public IEnumerator Play(Camera playerView, TMP_Text objective, AudioSource sound, AudioClip rustle)
    {
        view = playerView;
        var standing = new Pose(view.transform.position, view.transform.rotation);
        var startFov = view.fieldOfView;
        var playPose = new Pose(viewpoint.position, viewpoint.rotation);
        float fov = Mathf.Max(verticalFov, Camera.HorizontalToVerticalFieldOfView(61, view.aspect));
        yield return Look(standing, playPose, startFov, fov);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = !Application.isMobilePlatform;
        if (objective)
        {
            LocalizationManager.ApplyText(objective, LocalizationManager.Resolve("toy_seat", "Seat the toys."), preserveAlignment: true);
            objective.gameObject.SetActive(true);
        }

        var resting = new Vector3[passengers.Length];
        for (int i = 0; i < passengers.Length; i++) resting[i] = passengers[i].toy.localPosition;
        while (SeatedCount < passengers.Length)
        {
            WaitingForSeat = true;
            while (queued < 0)
            {
                yield return null;
                ReadInput();
                for (int i = 0; i < passengers.Length; i++)
                {
                    if (passengers[i].seated) continue;
                    var toy = passengers[i].toy;
                    float lift = i == selected && !Story.MobileUIAdapter.IsMobile ? .012f : 0;
                    toy.localPosition = Vector3.MoveTowards(toy.localPosition, resting[i] + Vector3.up * lift, Time.deltaTime * .12f);
                }
            }
            WaitingForSeat = false;
            var next = passengers[queued];
            queued = -1;
            if (sound && rustle) sound.PlayOneShot(rustle, .28f);
            yield return Settle(next);
            next.seated = true;
            SeatedCount++;
            if (passengers[selected].seated) selected = Next(1);
        }

        if (objective) objective.gameObject.SetActive(false);
        var dialogue = NpcDialogueManager.Instance;
        if (dialogue)
            yield return dialogue.ShowInteractableMessage(LocalizationManager.Resolve("toy_window",
                "By the window, {TEDDY_NAME}. Don't tell the others you're my favorite."), 1.9f);
        else
            yield return new WaitForSeconds(1.4f);
        yield return Look(playPose, standing, fov, startFov);
    }

    IEnumerator Look(Pose from, Pose to, float f0, float f1)
    {
        const float duration = 1.05f;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            var w = Mathf.SmoothStep(0, 1, t / duration);
            view.transform.SetPositionAndRotation(Vector3.Lerp(from.position, to.position, w),
                Quaternion.Slerp(from.rotation, to.rotation, w));
            view.fieldOfView = Mathf.Lerp(f0, f1, w);
            yield return null;
        }
        view.transform.SetPositionAndRotation(to.position, to.rotation);
        view.fieldOfView = f1;
    }

    static IEnumerator Settle(Passenger p)
    {
        var start = new Pose(p.toy.position, p.toy.rotation);
        // Lift high enough to clear the wooden lip before lowering onto the cushion.
        for (float t = 0; t < 1f; t += Time.deltaTime / .62f)
        {
            float lift = Mathf.Sin(t * Mathf.PI);
            float w = Mathf.SmoothStep(0, 1, t);
            Vector3 pos = Vector3.Lerp(start.position, p.seat.position, w) + Vector3.up * (.205f * lift);
            var rot = Quaternion.Slerp(start.rotation, p.seat.rotation, w) * Quaternion.Euler(-9f * lift, 0, 5f * lift);
            p.toy.SetPositionAndRotation(pos, rot);
            yield return null;
        }
        p.toy.SetPositionAndRotation(p.seat.position, p.seat.rotation);
    }
}
