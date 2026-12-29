using UnityEngine;

public class PlayerStateGrounded : BaseState<PlayerState>
{
    public override string Name => "Grounded";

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
        Vector2 input = controller.ReadMoveInput();
        float speed   = controller.ReadDashInput() ? controller.DashSpeed : controller.WalkSpeed;

        Vector3 position     = controller.transform.position;
        Vector3 displacement = controller.CalculateHorizontalDisplacement(input, speed);

        if (controller.IsGrounded && controller.IsWalkable(controller.GroundNormal))
            displacement = Vector3.ProjectOnPlane(displacement, controller.GroundNormal).normalized * displacement.magnitude;

        position = controller.SlideMove(position, displacement, true);

        controller.IsGrounded = controller.SnapToGround(ref position);
        controller.transform.position = position;

        if (!controller.IsGrounded)
            StateMachine.SwitchState(PlayerState.Airborne);

        base.OnTick();
    }
}
