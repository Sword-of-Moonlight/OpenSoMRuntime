using UnityEngine;
using UnityEngine.InputSystem;

public class GameStateMenuInGame : BaseState<GameState>
{
    public override string Name => "MenuInGame";

    public override void OnEnter()
    {
        // Pause the game.
        GameManager.Instance.Pause(this);

        // Binding the menu action...
        InputAction menuAction = GameManager.Instance.InputActions.FindAction("UI/Menu");
        menuAction.performed  += OnMenuAction;
        menuAction.Enable();

        // Tweak for pausing music when inside menus...
        if (GameManager.Instance.Tweaks.DoPauseMusicInMenu)
            MusicManager.Instance.Pause();

        // Tweak for _not_ hinding the HUD when inside menus.
        if (GameManager.Instance.Tweaks.DoHideHUDInMenu)
            GameManager.Instance.MenuManager.HUD.Disable();
    }

    public override void OnExit()
    {     
        // Re-enable the HUD if we're hiding the hud behind menus
        if (GameManager.Instance.Tweaks.DoHideHUDInMenu)
            GameManager.Instance.MenuManager.HUD.Enable();

        // Unpause the music if we mute it inside menus...
        if (GameManager.Instance.Tweaks.DoPauseMusicInMenu)
            MusicManager.Instance.Pause();

        // Unbind our menu action...
        InputAction menuAction = GameManager.Instance.InputActions.FindAction("UI/Menu");
        menuAction.performed  -= OnMenuAction;
        menuAction.Disable();

        // Unpause the game...
        GameManager.Instance.Resume(this);
    }

    /// <summary>
    /// Input Event.<br/>
    /// Called when performing the "Menu" action.
    /// </summary>
    void OnMenuAction(InputAction.CallbackContext obj)
    {
        if (!GameManager.Instance.MenuManager.CloseMenu())
            StateMachine.SwitchState(GameState.Play);          
    }
}
