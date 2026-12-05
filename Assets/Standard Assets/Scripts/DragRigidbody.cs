using UnityEngine;
using System.Collections;

[System.Serializable]
public partial class DragRigidbody : MonoBehaviour
{
    public float spring;
    public float damper;
    public float drag;
    public float angularDrag;
    public float distance;
    public bool attachToCenterOfMass;
    private SpringJoint springJoint;
    public virtual void Update()
    {
        RaycastHit hit = default(RaycastHit);
         // Make sure the user pressed the mouse down
        if (!Input.GetMouseButtonDown(0))
        {
            return;
        }
        Camera mainCamera = FindCamera();
        // We need to actually hit an object
        if (!Physics.Raycast(mainCamera.ScreenPointToRay(Input.mousePosition), out hit, 100))
        {
            return;
        }
        // We need to hit a rigidbody that is not kinematic
        if (!hit.rigidbody || hit.rigidbody.isKinematic)
        {
            return;
        }
        if (!springJoint)
        {
            GameObject go = new GameObject("Rigidbody dragger");
            Rigidbody body = go.AddComponent<Rigidbody>();
            springJoint = go.AddComponent<SpringJoint>();
            body.isKinematic = true;
        }
        springJoint.transform.position = hit.point;
        if (attachToCenterOfMass)
        {
            Vector3 anchor = transform.TransformDirection(hit.rigidbody.centerOfMass) + hit.rigidbody.transform.position;
            anchor = springJoint.transform.InverseTransformPoint(anchor);
            springJoint.anchor = anchor;
        }
        else
        {
            springJoint.anchor = Vector3.zero;
        }
        springJoint.spring = spring;
        springJoint.damper = damper;
        springJoint.maxDistance = distance;
        springJoint.connectedBody = hit.rigidbody;
        StartCoroutine("DragObject", hit.distance);
    }

    public virtual IEnumerator DragObject(float distance)
    {
        float oldDrag = springJoint.connectedBody.linearDamping;
        float oldAngularDrag = springJoint.connectedBody.angularDamping;
        springJoint.connectedBody.linearDamping = drag;
        springJoint.connectedBody.angularDamping = angularDrag;
        Camera mainCamera = FindCamera();
        while (Input.GetMouseButton(0))
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            springJoint.transform.position = ray.GetPoint(distance);
            yield return null;
        }
        if (springJoint.connectedBody)
        {
            springJoint.connectedBody.linearDamping = oldDrag;
            springJoint.connectedBody.angularDamping = oldAngularDrag;
            springJoint.connectedBody = null;
        }
    }

    public virtual Camera FindCamera()
    {
        if (GetComponent<Camera>())
        {
            return GetComponent<Camera>();
        }
        else
        {
            return Camera.main;
        }
    }

    public DragRigidbody()
    {
        spring = 50f;
        damper = 5f;
        drag = 10f;
        angularDrag = 5f;
        distance = 0.2f;
    }

}