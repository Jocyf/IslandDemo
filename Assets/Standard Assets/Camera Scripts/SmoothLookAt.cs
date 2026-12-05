using UnityEngine;
using System.Collections;

[System.Serializable]
[UnityEngine.AddComponentMenu("Camera-Control/Smooth Look At")]
public partial class SmoothLookAt : MonoBehaviour
{
    public Transform target;
    public float damping;
    public bool smooth;
    public virtual void LateUpdate()
    {
        if (target)
        {
            if (smooth)
            {
                 // Look at and dampen the rotation
                Quaternion rotation = Quaternion.LookRotation(target.position - transform.position);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotation, Time.deltaTime * damping);
            }
            else
            {
                 // Just lookat
                transform.LookAt(target);
            }
        }
    }

    public virtual void Start()
    {
        // Make the rigid body not change rotation
        if (GetComponent<Rigidbody>())
        {
            GetComponent<Rigidbody>().freezeRotation = true;
        }
    }

    public SmoothLookAt()
    {
        damping = 6f;
        smooth = true;
    }

}