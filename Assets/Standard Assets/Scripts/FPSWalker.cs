using UnityEngine;
using System.Collections;

[System.Serializable]
// We are grounded, so recalculate movedirection directly from axes
// Apply gravity
// Move the controller
[UnityEngine.RequireComponent(typeof(CharacterController))]
public partial class FPSWalker : MonoBehaviour
{
    public float speed;
    public float jumpSpeed;
    public float gravity;
    private Vector3 moveDirection;
    private bool grounded;
    public virtual void FixedUpdate()
    {
        if (grounded)
        {
            moveDirection = new Vector3(Input.GetAxis("Horizontal"), 0, Input.GetAxis("Vertical"));
            moveDirection = transform.TransformDirection(moveDirection);
            moveDirection = moveDirection * speed;
            if (Input.GetButton("Jump"))
            {
                moveDirection.y = jumpSpeed;
            }
        }
        moveDirection.y = moveDirection.y - (gravity * Time.deltaTime);
        CharacterController controller = (CharacterController) GetComponent(typeof(CharacterController));
        CollisionFlags flags = controller.Move(moveDirection * Time.deltaTime);
        grounded = (flags & CollisionFlags.CollidedBelow) != (CollisionFlags) 0;
    }

    public FPSWalker()
    {
        speed = 6f;
        jumpSpeed = 8f;
        gravity = 20f;
        moveDirection = Vector3.zero;
    }

}