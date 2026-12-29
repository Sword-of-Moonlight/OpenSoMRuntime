using UnityEngine;

public class PlayerStateAirborne : BaseState<PlayerState>
{
    public override string Name => "Airborne";

    float verticalVelocity = 0F;

    public override void OnEnter()
    {
        verticalVelocity = GameManager.Instance.Tweaks.DoFallAcceleration ? 0F : -(StateMachine as PlayerStateMachine).Context.MaxFallSpeedFixed;

        base.OnEnter();
    }

    public override void OnTick()
    {
        // Grab the player controller from the state machine context
        PlayerController controller = (StateMachine as PlayerStateMachine).Context;

        /**
         * Looking
        **/
        controller.Turn(controller.ReadLookInput());

        /**
         * Moving
        **/
        Vector3 position = 
            controller.SlideMove(controller.transform.position, controller.CalculateHorizontalDisplacement(controller.ReadMoveInput(), controller.WalkSpeed), false);

        /**
         * Falling
        **/
        if (GameManager.Instance.Tweaks.DoFallAcceleration)
            verticalVelocity = Mathf.Max(verticalVelocity - (controller.Gravity * Time.deltaTime), -controller.MaxFallSpeed);
        else
            verticalVelocity = -controller.MaxFallSpeedFixed;

        controller.IsGrounded = controller.VerticalMove(ref position, ref verticalVelocity);
        controller.transform.position = position;

        if (controller.IsGrounded)
            StateMachine.SwitchState(PlayerState.Grounded);

        base.OnTick();
    }
}
