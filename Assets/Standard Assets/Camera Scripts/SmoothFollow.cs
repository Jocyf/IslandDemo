using UnityEngine;
using System.Collections;

/*
This camera smoothes out rotation around the y-axis and height.
Horizontal Distance to the target is always fixed.

There are many different ways to smooth the rotation but doing it this way gives you a lot of control over how the camera behaves.

For every of those smoothed values we calculate the wanted value and the current value.
Then we smooth it using the Lerp function.
Then we apply the smoothed values to the transform's position.
*/
// The target we are following
// The distance in the x-z plane to the target
// the height we want the camera to be above the target
// How much we 
// Place the script in the Camera-Control group in the component menu
[System.Serializable]
[UnityEngine.AddComponentMenu("Camera-Control/Smooth Follow")]
public partial class SmoothFollow : MonoBehaviour
{
    public Transform target;
    public float distance;
    public float height;
    public float heightDamping;
    public float rotationDamping;
    private float wantedRotationAngle;
    private float wantedHeight;
    private float currentRotationAngle;
    private float currentHeight;
    private Quaternion currentRotation;
    public virtual void LateUpdate()
    {
        // Early out if we don't have a target
        if (!target)
        {
            return;
        }
        // Calculate the current rotation angles
        wantedRotationAngle = target.eulerAngles.y;
        wantedHeight = target.position.y + height;
        currentRotationAngle = transform.eulerAngles.y;
        currentHeight = transform.position.y;
        // Damp the rotation around the y-axis
        currentRotationAngle = Mathf.LerpAngle(currentRotationAngle, wantedRotationAngle, rotationDamping * Time.deltaTime);
        // Damp the height
        currentHeight = Mathf.Lerp(currentHeight, wantedHeight, heightDamping * Time.deltaTime);
        // Convert the angle into a rotation
        // The quaternion interface uses radians not degrees so we need to convert from degrees to radians
        currentRotation = Quaternion.Euler(0, currentRotationAngle, 0);
        // Set the position of the camera on the x-z plane to:
        // distance meters behind the target
        transform.position = target.position;
        transform.position = transform.position - ((currentRotation * Vector3.forward) * distance);

        {
            float _17 = // Set the height of the camera
            currentHeight;
            Vector3 _18 = transform.position;
            _18.y = _17;
            transform.position = _18;
        }
        // Always look at the target
        transform.LookAt(target);
    }

    public SmoothFollow()
    {
        distance = 10f;
        height = 5f;
        heightDamping = 2f;
        rotationDamping = 3f;
    }

}