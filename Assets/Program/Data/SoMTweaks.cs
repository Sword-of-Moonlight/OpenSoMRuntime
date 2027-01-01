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

    [field: Header("Rendering")]
    [field: Tooltip("Doubles camera Z far, so fog doesn't cut off so sharply. (vanilla: false)")]
    [field: SerializeField] public bool DoDoubleCameraZFar { get; private set; } = false;

    [field: Header("Menu")]
    [field: Tooltip("Set to pause music while the in game menu is open (vanilla: false)")]
    [field: SerializeField] public bool DoPauseMusicInMenu { get; private set; } = false;

    [field: Tooltip("Set to hide the HUD while the in game menu is open (vanilla: true)")]
    [field: SerializeField] public bool DoHideHUDInMenu { get; private set; } = true;
}
