using UnityEngine;

public class AnimationSpeed : MonoBehaviour
{
    public string statename = "defaulto";
    public float speed = 0.5f;
    public Animation _animation;

    public void Start()
    {
        if (!_animation) { _animation = GetComponent<Animation>(); }
        if (!_animation)
        {
            Debug.LogWarning("AnimationSpeed: no Animation assigned or found on " + name, this);
            enabled = false;
            return;
        }
        AnimationState state = _animation[statename];
        if (state == null)
        {
            Debug.LogWarning("AnimationSpeed: state '" + statename + "' not found on " + name, this);
            return;
        }
        state.speed = speed;
    }
}