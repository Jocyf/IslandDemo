using UnityEngine;
using System.Collections;

[System.Serializable]
[UnityEngine.AddComponentMenu("Camera-Control/Mouse Orbit")]
public partial class MouseOrbit : MonoBehaviour
{
    public Transform target;
    public float distance;
    public float xSpeed;
    public float ySpeed;
    public int yMinLimit;
    public int yMaxLimit;
    private float x;
    private float y;
    public virtual void Start()
    {
        Vector3 angles = transform.eulerAngles;
        x = angles.y;
        y = angles.x;
        // Make the rigid body not change rotation
        if (GetComponent<Rigidbody>())
        {
            GetComponent<Rigidbody>().freezeRotation = true;
        }
    }

    public virtual void LateUpdate()
    {
        if (target)
        {
            x = x + ((Input.GetAxis("Mouse X") * xSpeed) * 0.02f);
            y = y - ((Input.GetAxis("Mouse Y") * ySpeed) * 0.02f);
            y = MouseOrbit.ClampAngle(y, yMinLimit, yMaxLimit);
            Quaternion rotation = Quaternion.Euler(y, x, 0);
            Vector3 position = (rotation * new Vector3(0f, 0f, -distance)) + target.position;
            transform.rotation = rotation;
            transform.position = position;
        }
    }

    public static float ClampAngle(float angle, float min, float max)
    {
        if (angle < -360)
        {
            angle = angle + 360;
        }
        if (angle > 360)
        {
            angle = angle - 360;
        }
        return Mathf.Clamp(angle, min, max);
    }

    public MouseOrbit()
    {
        distance = 10f;
        xSpeed = 250f;
        ySpeed = 120f;
        yMinLimit = -20;
        yMaxLimit = 80;
    }

}