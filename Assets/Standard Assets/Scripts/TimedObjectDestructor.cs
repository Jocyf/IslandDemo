using UnityEngine;
using System.Collections;

[System.Serializable]
public partial class TimedObjectDestructor : MonoBehaviour
{
    public float timeOut;
    public bool detachChildren;
    public virtual void Awake()
    {
        Invoke("DestroyNow", timeOut);
    }

    public virtual void DestroyNow()
    {
        if (detachChildren)
        {
            transform.DetachChildren();
        }
        Destroy(gameObject);
    }

    public TimedObjectDestructor()
    {
        timeOut = 1f;
    }

}