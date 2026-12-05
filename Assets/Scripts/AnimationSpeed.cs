using UnityEngine;
using System.Collections;

[System.Serializable]
public partial class AnimationSpeed : MonoBehaviour
{
    public string statename;
    public float speed;
    public Animation _animation;
    public virtual void Start()
    {
        _animation.GetComponent(typeof(Animation));
        _animation[statename].speed = speed;
    }

    public AnimationSpeed()
    {
        statename = "defaulto";
        speed = 0.5f;
    }

}