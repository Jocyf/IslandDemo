using UnityEngine;
using UnityStandardAssets.Water;
using UnityEngine.Rendering.PostProcessing;

public class UnderwaterEffects : MonoBehaviour // AI-REVIEW
{
    public Water water;
    public float waterLevel;
    public AudioClip uAudio;
    public AudioClip aAudio;
    // AI-REVIEW-BEGIN: constructor defaults moved to field initializers
    public Color uColor = new Color(1, 1, 1, 1);
    public float uDensity = 0.05f;
    public Color aColor = new Color(1, 1, 1, 1);
    public float aDensity = 0.008f;
    // AI-REVIEW-END
    public Renderer waterSurface;
    public Renderer underwaterSurface;
    private bool below;

    private PostProcessVolume _volume;
    private Bloom bloom;
    private DepthOfField dof;
    private AudioSource _audioSource; // AI-REVIEW

    //private var glow : GlowEffectIsland;
    //private var blur : BlurEffectIsland;
    public void Awake() // AI-REVIEW
    {
        // AI-REVIEW-BEGIN: guard missing Water / PostProcessVolume / AudioSource before using them
        if (!water) { water = FindAnyObjectByType<Water>(); }
        _volume = FindAnyObjectByType<PostProcessVolume>();
        _audioSource = GetComponent<AudioSource>();
        if (!water || !_volume || !_audioSource)
        {
            Debug.LogError("UnderwaterEffects: missing Water, PostProcessVolume or AudioSource", this);
            enabled = false;
            return;
        }
        waterLevel = water.transform.position.y;
        aColor = RenderSettings.fogColor;
        aDensity = RenderSettings.fogDensity;

        _volume.profile.TryGetSettings(out bloom);
        _volume.profile.TryGetSettings(out dof);
        // AI-REVIEW-END
	    if( !bloom || !dof)
	    {
		    Debug.LogError("no right Glow/Blur assigned to camera!");
		    enabled = false;
	    }
        if (!waterSurface || !underwaterSurface)
        {
            Debug.LogError("assign water & underwater surfaces");
            enabled = false;
        }
        if (underwaterSurface != null)
        {
            underwaterSurface.enabled = false; // initially underwater is disabled
        }
    }

    public void Update() // AI-REVIEW
    {
        if ((waterLevel < transform.position.y) && below)
        {
            _audioSource.clip = aAudio; // AI-REVIEW
            _audioSource.Play(); // AI-REVIEW
            RenderSettings.fogDensity = aDensity;
            RenderSettings.fogColor = aColor;
            below = false;
            bloom.active = false;
            dof.active = false;
            waterSurface.enabled = true;
            underwaterSurface.enabled = false;
        }
        if ((waterLevel > transform.position.y) && !below)
        {
            _audioSource.clip = uAudio; // AI-REVIEW
            _audioSource.Play(); // AI-REVIEW
            RenderSettings.fogDensity = uDensity;
            RenderSettings.fogColor = uColor;
            below = true;
            bloom.active = true;
            dof.active = true;
            waterSurface.enabled = false;
            underwaterSurface.enabled = true;
        }
    }

}