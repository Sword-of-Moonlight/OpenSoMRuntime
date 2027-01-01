using DG.Tweening;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Entry point for all game logic
/// </summary>
public class GameManager : MonoBehaviour
{
    [field: Header("References (External)")]
    [field: SerializeField] public SoMProjectData ProjectData { get; private set; }
    [field: SerializeField] public SoMLevelCurve LevelCurve { get; private set; }
    [field: SerializeField] public RenderingStyle RenderStyle { get; private set; }
    [field: SerializeField] public SoMTweaks Tweaks { get; private set; }

    [field: SerializeField] public SomObjectRegistry ObjectRegistry { get; private set; }
    [field: SerializeField] public SomItemRegistery ItemRegistry { get; private set; }

    [field: SerializeField] public InputActionAsset InputActions { get; private set; }
    [field: SerializeField] public MenuManager MenuManager { get; private set; }
    [field: SerializeField] public PlayerController PlayerController { get; private set; }

    [field: SerializeField] public SessionData SessionData { get; private set; }

    [field: Header("Multi Game Configuration")]
    [field: Tooltip("Set to use Multi Game Mode")]
    [field: SerializeField] public bool MultiGameMode { get; private set; } // We should always be using this, really...
    [field: Tooltip("Set to the name of the game to load")]
    [field: SerializeField] public string MultiGameName { get; private set; }

    // Public Data
    public GameStateMachine StateMachine { get; private set; }
    public string ProjectPath { get; private set; }
    public string EditorPath { get; private set; }
    public string DataPath { get; private set; }

    [field: Header("Debugging")]
    [field: SerializeField] public bool StartGameInstantly { get; private set; } = false;
    [field: SerializeField] public int ForceInitialMap { get; private set; } = -1;

    /**
     * Stealing this pause system from here...
     * Many things may want to pause the game at the same time, we don't want them unpausing each other.
     * https://www.reddit.com/r/UnityHelp/comments/1wt055k/question_about_pausing/
    **/
    readonly HashSet<object> pauseTokens = new HashSet<object>();

    /// <summary>Returns <b>TRUE</b> when paused, and <b>FALSE</b> otherwise</summary>
    public bool IsPaused => pauseTokens.Count > 0;

    /// <summary>Singleton Instance</summary>
    public static GameManager Instance { get; private set; }

    /// <summary>
    /// MonoBehaviour Implementation.<br/>
    /// </summary>
    void Awake()
    {
        // Singleton Implementation.
        if (Instance != null)
            throw new DuplicateSingletonException();

        Instance = this;

        // Setup
        SetupRuntimeEnviroment();
        SetupUnityEnviroment();

        // Initialize
        InitializeGameData();
    }

    /// <summary>
    /// MonoBehaviour Implementation.<br/>
    /// Clean up...
    /// </summary>
    void OnApplicationQuit()
    {
        // Shut down the menu manager, freeing all menu related assets
        MenuManager.Shutdown();

        // Free our registry data...
        ObjectRegistry.Free();
        ItemRegistry.Free();

        // CURRENTLY FULL OF MEMORY LEAKS: we need to make purge have a 'forceReleaseAll' mode which clears out all assets.
        ResourceManager.Purge();
        ResourceManager.Dump();
    }

    /// <summary>
    /// MonoBehaviour Implementation.<br/>
    /// </summary>
    void Update()
    {
        StateMachine.Tick();
    }

    /// <summary>
    /// Pause the game with a specific token
    /// </summary>
    public void Pause(object token)
    {
        // If the token is null we can exit early.
        if (token == null)
            return;

        // Apply pause, then store the pause token...
        if (pauseTokens.Count == 0)
        {
            PlayerController.LockInput(token);
            Time.timeScale = 0F;
        }         

        pauseTokens.Add(token);
    }

    /// <summary>
    /// Unpause the game, and release the pause token
    /// </summary>
    public void Resume(object token)
    {
        // If the token is null, or doesn't exist in the pause tokens hash set we can exit early.
        if (token == null || !pauseTokens.Contains(token))
            return;

        // Remove the pause token, then remove pause.
        pauseTokens.Remove(token);

        if (pauseTokens.Count == 0)
        {
            PlayerController.UnlockInput(token);
            Time.timeScale = 1F;
        }
    }

    /// <summary>
    /// Sets up the runtime enviroment.
    /// </summary>
    void SetupRuntimeEnviroment()
    {
        // Testing Grabbing CMD for SOM-DB replacement support
        string[] arguments = Environment.GetCommandLineArgs();
        foreach (string arg in arguments)
            Logger.Info($"CMD ARG = {arg}");

        if (MultiGameMode)
        {
            ProjectPath = Path.Combine(Path.GetFullPath(Application.streamingAssetsPath), $"GameData_{MultiGameName}");
            DataPath = Path.Combine(Path.GetFullPath(Application.persistentDataPath), MultiGameName);
        }
        else
        {
            ProjectPath = Path.GetFullPath(Application.streamingAssetsPath);
            DataPath = Path.GetFullPath(Application.persistentDataPath);
        }

        // TO-DO: Implement this for SOM_DB support. Need to _CHECK_ the arguments before we fucking use them, lol... SOM_DB also takes a map ID, and allows immediate start when it is passed.
        // EditorPath = arguments[2];
        // ProjectPath = arguments[1];

        if (!Directory.Exists(DataPath))
            Directory.CreateDirectory(DataPath);

        // New Session Data
        SessionData = new SessionData();

        // Initialize State Machine
        StateMachine = new GameStateMachine();
    }

    /// <summary>
    /// Sets up the unity enviroment
    /// </summary>
    void SetupUnityEnviroment()
    {
        // Unity Time Settings
        Time.fixedDeltaTime = 1f / 64f;

        // Initialize DO Tween
        DOTween.Init(false, false, LogBehaviour.Default);
        DOTween.SetTweensCapacity(128, 64);
    }

    /// <summary>
    /// Initialize...
    /// </summary>
    void InitializeGameData()
    {
        // Initialize Resource Manager
        ResourceManager.Initialize();
        ResourceManager.AssignResourceRoot(EditorPath);
        ResourceManager.AssignResourceRoot(ProjectPath);

        // Load actual project data...
        ProjectData.LoadLegacyProject(ProjectPath);

        if (ForceInitialMap >= 0)
            ProjectData.initialMap = (byte)(ForceInitialMap & 0x3F);

        // Initialise Menus...
        MenuManager.Initialize();
        MenuManager.HUD.Disable();

        // Initialise Player....
        PlayerController.Initialize(ProjectData);

        // Initialise Game Data...
        LevelCurve.Initialize();

        // Follow this for future SoM data implementations!.. (Remove this comment when refactor is complete)
        ItemRegistry.Load();
        ObjectRegistry.Load();
    }
}
