using UnityEngine;

/// <summary>A scene-authored reach volume for a single step at the bench.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
public sealed class StationInteraction : MonoBehaviour, IInteractable
{
    public enum Action { SaveSeat, ReadTicket, TakeCamera }
    public Action action;
    public WaitingPlatformLoopController station;

    public string PromptMessage => station != null && station.CanUse(this) ? action switch
    {
        Action.SaveSeat => LocalizationManager.Resolve("seat_save", "Put my bag on the seat"),
        Action.ReadTicket => LocalizationManager.Resolve("seat_ticket", "Read the ticket"),
        Action.TakeCamera => LocalizationManager.Resolve("prompt_pickup_camera", "Pick up camera"),
        _ => null
    } : null;

    public void Interact()
    {
        if (station) station.Use(this);
    }
}
