using TMPro;
using UnityEngine;

/// <summary>The same timetable faces both ends of the platform. Its clock follows the train.</summary>
public sealed class StationArrivalDisplay : MonoBehaviour
{
    public TrainArrivalSequence service;
    public WaitingPlatformLoopController station;
    public TextMeshPro[] faces;

    const int Dark = -1, Passing = -2, Waiting = -3, AtPlatform = -4, Leaving = -5;
    int last = int.MinValue;

    void LateUpdate()
    {
        int next = ReadBoard();
        if (last == next) return;
        last = next;

        string message = next switch
        {
            Dark => string.Empty,
            Passing => "PASSAGE",
            Waiting => "L'OCÉAN    --:--",
            AtPlatform => "À QUAI",
            Leaving => "DÉPART",
            _ => $"L'OCÉAN    {next / 60:00}:{next % 60:00}"
        };
        foreach (var face in faces) face.text = message;
    }

    int ReadBoard()
    {
        if (station.lighting.IsDark || station.CurrentPhase == WaitingPlatformLoopController.Step.Office)
            return Dark;
        if (station.CurrentPhase == WaitingPlatformLoopController.Step.Departure)
            return Leaving;
        if (station.Visit == 3)
            return MetroPolaroidCameraController.IsViewfinderOpen ? AtPlatform : Waiting;
        return service.IsMoving ? Passing : Mathf.CeilToInt(service.TimeUntilNextPass);
    }
}
