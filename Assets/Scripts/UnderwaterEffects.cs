using UnityEngine;
using System.Collections;
using UnityStandardAssets.Water;
using UnityEngine.Rendering.PostProcessing;

[System.Serializable]
public partial class UnderwaterEffects : MonoBehaviour
{
    public Water water;
    public float waterLevel;
    public AudioClip uAudio;
    public AudioClip aAudio;
    public Color uColor;
    public float uDensity;
    public Color aColor;
    public float aDensity;
    public Renderer waterSurface;
    public Renderer underwaterSurface;
    private bool below;

    private PostProcessVolume _volume;
    private Bloom bloom;
    private DepthOfField dof;

    //private var glow : GlowEffectIsland;
    //private var blur : BlurEffectIsland;
    public virtual void Awake()
    {
        if(!water)
	    {
		    water = FindAnyObjectByType<Water>(); // AI-REVIEW
		    if(water) waterLevel = water.transform.position.y;
         
	    }
        waterLevel = water.transform.position.y;
        aColor = RenderSettings.fogColor;
        aDensity = RenderSettings.fogDensity;

        _volume = FindAnyObjectByType<PostProcessVolume>(); // AI-REVIEW
        _volume.profile.TryGetSettings(out bloom);
        _volume.profile.TryGetSettings(out dof);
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

    public virtual void Update()
    {
        if ((waterLevel < transform.position.y) && below)
        {
            GetComponent<AudioSource>().clip = aAudio;
            GetComponent<AudioSource>().Play();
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
            GetComponent<AudioSource>().clip = uAudio;
            GetComponent<AudioSource>().Play();
            RenderSettings.fogDensity = uDensity;
            RenderSettings.fogColor = uColor;
            below = true;
            bloom.active = true;
            dof.active = true;
            waterSurface.enabled = false;
            underwaterSurface.enabled = true;
        }
    }

    public UnderwaterEffects()
    {
        uColor = new Color(1, 1, 1, 1);
        uDensity = 0.05f;
        aColor = new Color(1, 1, 1, 1);
        aDensity = 0.008f;
    }

}