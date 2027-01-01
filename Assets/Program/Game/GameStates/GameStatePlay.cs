using UnityEngine;
using UnityEngine.InputSystem;

public class GameStatePlay : BaseState<GameState>
{
    public override string Name => "Play";

    public override void OnEnter()
    {
        // Enable HUD
        GameManager.Instance.MenuManager.HUD.Enable();

        // Binding the menu action...
        InputAction menuAction = GameManager.Instance.InputActions.FindAction("UI/Menu");
        menuAction.performed  += OnMenuAction;
        menuAction.Enable();

        base.OnEnter();
    }

    public override void OnExit()
    {
        // We use the exit override to unbind our events
        InputAction menuAction = GameManager.Instance.InputActions.FindAction("UI/Menu");
        menuAction.performed  -= OnMenuAction;
        menuAction = null;

        base.OnExit();
    }

    /// <summary>
    /// Input Event.<br/>
    /// Called when performing the "Menu" action.
    /// </summary>
    void OnMenuAction(InputAction.CallbackContext obj)
    {
        // Open up the in game menu...
        GameManager.Instance.MenuManager.OpenMenu("InGame");
    }
}
