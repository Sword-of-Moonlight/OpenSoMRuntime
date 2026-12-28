using UnityEngine;

/// <summary>
/// Provides additional runtime configuration options to Open SoM Runtime behaviour.
/// </summary>
[CreateAssetMenu(fileName = "SoMTweaks", menuName = "OpenSoM/SoM Tweaks")]
public class SoMTweaks : ScriptableObject
{
    [field: Header("Player Movement")]
    [field: Tooltip("Set to use falling acceleration (vanilla: false)")]
    [field: SerializeField] public bool DoFallAcceleration { get; private set; } = false;

    [field: Tooltip("Set for smooth step effect when raising elevation (vanilla: false)")]
    [field: SerializeField] public bool DoSmoothStepping { get; private set; } = false;

    [field: Tooltip("Set to use sliding for steep slopes instead of blocking (vanilla: false)")]
    [field: SerializeField] public bool DoSlidingSlopes { get; private set; } = false;
}
