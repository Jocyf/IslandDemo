using UnityEngine;
using System.Collections;

[System.Serializable]
// We are grounded, so recalculate movedirection directly from axes
// Apply gravity
// Move the controller
[UnityEngine.RequireComponent(typeof(CharacterController))]
//myWalker.grounded=true;
[UnityEngine.RequireComponent(typeof(FPSWalker))]
public partial class FPFlyer : MonoBehaviour
{
    public float speed;
    public float jumpSpeed;
    public float gravity;
    private Vector3 moveDirection;
    private bool grounded;
    public virtual void FixedUpdate()
    {
        float my = moveDirection.y;
        moveDirection = new Vector3(Input.GetAxis("Horizontal"), 0, Input.GetAxis("Vertical"));
        moveDirection = transform.TransformDirection(moveDirection);
        if (grounded)
        {
            moveDirection = moveDirection * speed;
        }
        else
        {
            moveDirection = moveDirection * (speed + (transform.position.y / 5));
            moveDirection.y = my;
        }
        if (Input.GetButton("Jump"))
        {
            moveDirection.y = jumpSpeed;
        }
        moveDirection.y = moveDirection.y - (gravity * Time.deltaTime);
        CharacterController controller = (CharacterController) GetComponent(typeof(CharacterController));
        CollisionFlags flags = controller.Move(moveDirection * Time.deltaTime);
        grounded = (flags & CollisionFlags.CollidedBelow) != (CollisionFlags) 0;
    }

    private FPSWalker myWalker;
    public float maxHeight;
    public virtual void Start()
    {
        myWalker = (FPSWalker) gameObject.GetComponent(typeof(FPSWalker));
    }

    public virtual void Update()
    {
        if (Input.GetKey("left shift"))
        {
            myWalker.gravity = -20;
        }
        else
        {
            myWalker.gravity = 10;
        }
        if (transform.position.y > maxHeight)
        {
            myWalker.gravity = 20;
        }
    }

    public FPFlyer()
    {
        speed = 6f;
        jumpSpeed = 8f;
        gravity = 20f;
        moveDirection = Vector3.zero;
        maxHeight = 250;
    }

}