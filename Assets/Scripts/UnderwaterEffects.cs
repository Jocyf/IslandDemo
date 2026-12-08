using UnityEngine;
// AI-REVIEW-BEGIN: URP volume framework replaces Post Processing Stack v2
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
// AI-REVIEW-END

public class UnderwaterEffects : MonoBehaviour
{
    public float waterLevel;
    public AudioClip uAudio;
    public AudioClip aAudio;
    // constructor defaults moved to field initializers
    public Color uColor = new Color(1, 1, 1, 1);
    public float uDensity = 0.05f;
    public Color aColor = new Color(1, 1, 1, 1);
    public float aDensity = 0.008f;
    public Renderer waterSurface;
    public Renderer underwaterSurface;
    private bool below;

    private Volume _volume; // AI-REVIEW
    private Bloom bloom;
    private DepthOfField dof;
    private AudioSource _audioSource;

    //private var glow : GlowEffectIsland;
    //private var blur : BlurEffectIsland;
    public void Awake()
    {
        // guard missing Volume / AudioSource before using them  // AI-REVIEW
        _volume = FindAnyObjectByType<Volume>(); // AI-REVIEW
        _audioSource = GetComponent<AudioSource>();
        if (!_volume || !_audioSource) // AI-REVIEW
        {
            Debug.LogError("UnderwaterEffects: missing Volume or AudioSource", this); // AI-REVIEW
            enabled = false;
            return;
        }
        aColor = RenderSettings.fogColor;
        aDensity = RenderSettings.fogDensity;

        // AI-REVIEW-BEGIN: VolumeProfile API
        _volume.profile.TryGet(out bloom);
        _volume.profile.TryGet(out dof);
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
        // AI-REVIEW-BEGIN: the water height comes from the surface renderer, the old Water component is gone
        if (waterSurface) { waterLevel = waterSurface.transform.position.y; }
        // AI-REVIEW-END
        if (underwaterSurface != null)
        {
            underwaterSurface.enabled = false; // initially underwater is disabled
        }
    }

    public void Update()
    {
        if ((waterLevel < transform.position.y) && below)
        {
            _audioSource.clip = aAudio;
            _audioSource.Play();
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
            _audioSource.clip = uAudio;
            _audioSource.Play();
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