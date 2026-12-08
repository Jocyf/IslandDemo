using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering; // AI-REVIEW
using UnityEngine.Rendering.Universal; // AI-REVIEW

public class PerformanceTweak : MonoBehaviour
{
    public FPSCounter fpsCounter;
    public Terrain terrain;
    [Min(0.1f)] public float messageTime = 5f;
    [Min(0.1f)] public float scrollTime = 0.7f;

	[Space(10)]
    public bool tweakTerrain = true;
	[Tooltip("Seconds without terrain increases after a terrain reduction, so it does not bounce up and down")]
	public float terrainUpCooldown = 20f;
	private float terrainUpBlockedUntil;

	//  platform target frame rate and FPS thresholds
	[Space(10)]
	public bool setTargetFrameRate = true;
	public int desktopTargetFrameRate = 60;
	public int mobileTargetFrameRate = 30;

	// mobile start settings and resolution scale
	[Space(10)]
	[Tooltip("Use the mobile settings in the Editor too, to test them")]
	public bool forceMobileSettings = false;
	[Range(0.5f, 1.0f)] public float mobileResolutionScale = 0.75f;
	public float mobileHeightmapPixelError = 10f;
	[Range(0.1f, 1.0f)] public float mobileDetailDensity = 0.5f;
	[Tooltip("How many times the terrain draw distances are halved at start; the tweaks raise them back if the frame rate allows it")]
	[Range(0, 3)] public int mobileStartHalvings = 1;

	private bool isMobile;
	private static bool resolutionScaled;
	private static bool IsWeb => Application.platform == RuntimePlatform.WebGLPlayer;

	// FPS thresholds as a fraction of the target frame rate
	private const float TerrainUpRatio = 0.9f;          // 60 -> 54,  30 -> 27
	private const float TerrainDownRatio = 0.8f;        // 60 -> 48,  30 -> 24
	private const float TerrainDownLastRatio = 0.6f;    // 60 -> 36,  30 -> 18

	// Absolute FPS thresholds, computed once in Awake
	private float terrainUpFps;
	private float terrainDownFps;
	private float terrainDownLastFps;

    [Space(10)]
	[SerializeField]
    private List<string> messages = new List<string>();
	[SerializeField]
	private List<float> times = new List<float>();
    private float lastTime;
    private float origDetailDist;
    private float origSplatDist;
    private float origTreeDist;
    private int origMaxLOD;
    private float lowFPS;
    private float skipChangesTimeout;
    private int nextTerrainChange;
	private UniversalRenderPipelineAsset urpAsset; // AI-REVIEW
	// add more terrain steps
	private const int TerrainSteps = 7;
	private float origPixelError;
	private float origDetailDensity;
	private float origShadowDistance;

	// platform target frame rate and FPS thresholds
	private void Awake()
	{
		// AI-REVIEW-BEGIN: URP reads the shadow distance from the pipeline asset, not from QualitySettings
		urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
		if (urpAsset) { origShadowDistance = urpAsset.shadowDistance; }
		// AI-REVIEW-END
		isMobile = Application.isMobilePlatform || forceMobileSettings;
		if (isMobile && !IsWeb) { ApplyResolutionScale(); }
		float targetFps = ApplyTargetFrameRate();

		terrainUpFps = targetFps * TerrainUpRatio;
		terrainDownFps = targetFps * TerrainDownRatio;
		terrainDownLastFps = targetFps * TerrainDownLastRatio;
	}

	private float ApplyTargetFrameRate()
	{
		bool mobile = isMobile;
		int target = mobile ? mobileTargetFrameRate : desktopTargetFrameRate;
		if (setTargetFrameRate && !IsWeb) { Application.targetFrameRate = target; }

		// On desktop, VSync overrides targetFrameRate: the real cap is the monitor refresh rate
		if (!mobile && QualitySettings.vSyncCount > 0)
		{
			double refresh = Screen.currentResolution.refreshRateRatio.value;
			if (refresh > 0.0) { target = Mathf.RoundToInt((float)(refresh / QualitySettings.vSyncCount)); }
		}
		return target;
	}

	// mobile resolution scale
	private void ApplyResolutionScale()
	{
		// Static flag: Screen.width is already scaled after a scene reload, do not scale it twice
		if (resolutionScaled || mobileResolutionScale >= 1.0f) { return; }
		resolutionScaled = true;

		int width = Mathf.RoundToInt(Screen.width * mobileResolutionScale);
		int height = Mathf.RoundToInt(Screen.height * mobileResolutionScale);
		Screen.SetResolution(width, height, Screen.fullScreenMode);
	}

	// mobile start settings
	private void ApplyMobileStartSettings()
	{
		// Mobile caps: the tweaks never go above these
		terrain.heightmapPixelError = Mathf.Max(terrain.heightmapPixelError, mobileHeightmapPixelError);
		terrain.detailObjectDensity = Mathf.Min(terrain.detailObjectDensity, mobileDetailDensity);

		// Starting points: the terrain tweaks double them back up to the original values
		float scale = 1.0f / (1 << mobileStartHalvings);
		terrain.detailObjectDistance = origDetailDist * scale;
		terrain.basemapDistance = origSplatDist * scale;
		terrain.treeDistance = origTreeDist * scale;
	}

	private void Start()
	{
		if( !fpsCounter || !terrain ) { // AI-REVIEW
			Debug.LogWarning("Some of performance objects are not set up");
			enabled = false;
			return;
		}
	
		origDetailDist = terrain.detailObjectDistance;
		origSplatDist = terrain.basemapDistance;
		origTreeDist = terrain.treeDistance;
		origMaxLOD = terrain.heightmapMaximumLOD;
		skipChangesTimeout = 0.0f;

		Init();
		if (isMobile) { ApplyMobileStartSettings(); }
		// captured after the mobile settings, so on mobile these are the caps
		origPixelError = terrain.heightmapPixelError;
		origDetailDensity = terrain.detailObjectDensity;
	}

	private void Update ()
	{
		if (!fpsCounter || !terrain) { return; }	// Security Sentence // AI-REVIEW

		DoTweaks();

		UpdateMessages();
	}

	private void OnDisable()
	{
		// AI-REVIEW-BEGIN: restore the pipeline asset, runtime changes to it persist in the Editor
		if (urpAsset) { urpAsset.shadowDistance = origShadowDistance; }
		// AI-REVIEW-END
	}

	private void DoTweaks()
	{
		if( !fpsCounter.HasFPS() )
			return; // enough time did not pass yet to get decent FPS count		

		float fps  = fpsCounter.GetFPS();
	
		// don't do too many adjustments at time... allow one per
		// FPS update interval
		skipChangesTimeout -= Time.deltaTime;
		if( skipChangesTimeout < 0.0f )
			skipChangesTimeout = 0.0f;
		if( skipChangesTimeout > 0.0f )
			return;

		// terrain tweaks
		if (tweakTerrain)
		{
			if (fps > terrainUpFps && Time.time >= terrainUpBlockedUntil)
			{
				// bump up!
				++nextTerrainChange;
				if (nextTerrainChange >= TerrainSteps)
					nextTerrainChange = 0;

				if (nextTerrainChange == 0 && terrain.detailObjectDistance < origDetailDist)
				{
					terrain.detailObjectDistance *= 2.0f; // AI-REVIEW
					AddMessage("Framerate ok, increasing vegetation detail");
					return;
				}
				if (nextTerrainChange == 1 && terrain.basemapDistance < origSplatDist)
				{
					terrain.basemapDistance *= 2.0f;
					AddMessage("Framerate ok, increasing terrain texture detail");
					return;
				}
				if (nextTerrainChange == 2 && terrain.treeDistance < origTreeDist)
				{
					terrain.treeDistance *= 2.0f;
					AddMessage("Framerate ok, increasing tree draw distance");
					return;
				}
				if (nextTerrainChange == 3 && terrain.heightmapMaximumLOD > origMaxLOD)
				{
					--terrain.heightmapMaximumLOD;
					AddMessage("Framerate ok, increasing terrain detail");
					return;
				}
				//  more terrain increase steps
				if (nextTerrainChange == 4 && terrain.heightmapPixelError > origPixelError)
				{
					terrain.heightmapPixelError *= 0.5f;
					AddMessage("Framerate ok, increasing terrain mesh precision");
					return;
				}
				if (nextTerrainChange == 5 && terrain.detailObjectDensity < origDetailDensity)
				{
					terrain.detailObjectDensity *= 2.0f;
					AddMessage("Framerate ok, increasing vegetation density");
					return;
				}
				if (nextTerrainChange == 6 && urpAsset && urpAsset.shadowDistance < origShadowDistance) // AI-REVIEW
				{
					urpAsset.shadowDistance *= 2.0f; // AI-REVIEW
					AddMessage("Framerate ok, increasing shadow distance");
					return;
				}
			}
			if (fps < lowFPS)
			{
				// lower it
				terrainUpBlockedUntil = Time.time + terrainUpCooldown;
				++nextTerrainChange;
				if (nextTerrainChange >= TerrainSteps)
				{
					nextTerrainChange = 0;
					lowFPS = terrainDownLastFps; // ok, this won't be fast... 
				}

				if (nextTerrainChange == 0 && terrain.detailObjectDistance > origDetailDist / 16.0)
				{
					terrain.detailObjectDistance *= 0.5f; // AI-REVIEW
					AddMessage("Framerate low, reducing vegetation detail");
					return;
				}
				if (nextTerrainChange == 1 && terrain.basemapDistance > origSplatDist / 16.0)
				{
					terrain.basemapDistance *= 0.5f;
					AddMessage("Framerate low, reducing terrain texture detail");
					return;
				}
				if (nextTerrainChange == 2 && terrain.treeDistance > origTreeDist / 16.0)
				{
					terrain.treeDistance *= 0.5f;
					AddMessage("Framerate low, reducing tree draw distance");
					return;
				}
				if (nextTerrainChange == 3 && terrain.heightmapMaximumLOD < origMaxLOD + 1)
				{
					++terrain.heightmapMaximumLOD;
					AddMessage("Framerate low, reducing terrain detail");
					return;
				}
				// more terrain reduction steps
				if (nextTerrainChange == 4 && terrain.heightmapPixelError < origPixelError * 4.0f)
				{
					terrain.heightmapPixelError = Mathf.Min(terrain.heightmapPixelError * 2.0f, 200.0f);
					AddMessage("Framerate low, reducing terrain mesh precision");
					return;
				}
				if (nextTerrainChange == 5 && terrain.detailObjectDensity > origDetailDensity / 4.0f)
				{
					terrain.detailObjectDensity *= 0.5f;
					AddMessage("Framerate low, reducing vegetation density");
					return;
				}
				if (nextTerrainChange == 6 && urpAsset && urpAsset.shadowDistance > origShadowDistance / 4.0f) // AI-REVIEW
				{
					urpAsset.shadowDistance *= 0.5f; // AI-REVIEW
					AddMessage("Framerate low, reducing shadow distance");
					return;
				}
			}
		}
	}

	private void AddMessage( string _msg )
	{
		messages.Add(_msg);
		times.Add( messageTime );
		lastTime = scrollTime;
		skipChangesTimeout = fpsCounter.updateInterval * 3.0f;
	}

	private void UpdateMessages()
	{
		float dt = Time.deltaTime;
		for(int i = 0; i < times.Count; i++) { times[i] -= dt; }

		while ( times.Count > 0 && times[0] < 0.0 ) 
		{
			times.RemoveAt(0);
			messages.RemoveAt(0);
		}
		lastTime -= dt;
		if (lastTime < 0.0) { lastTime = 0.0f; }
	}

	private GUIStyle messageStyle;

	private void OnGUI()
	{
		// skip when idle, scale for high-DPI screens, restore GUI.color
		int n = messages.Count;
		if (n == 0) { return; }

		// AI-REVIEW-BEGIN: scale with the screen height, bottom margin and drop shadow so the messages are readable
		// 720 px high is the reference size; smaller screens keep scale 1
		float scale = Mathf.Max(1.0f, Screen.height / 720.0f);
		if (messageStyle == null) { messageStyle = new GUIStyle(GUI.skin.label); }
		messageStyle.fontSize = Mathf.RoundToInt(16 * scale);
		messageStyle.normal.textColor = Color.white;
		float height = 20 * scale;
		float margin = 10 * scale;
		Vector2 shadowOffset = Vector2.one * Mathf.Max(1.0f, Mathf.Round(scale));
		Color oldColor = GUI.color;
		Rect rc = new Rect( margin, Screen.height - margin - n * height + (lastTime/scrollTime*height), 800 * scale, height );

		for( var i = 0; i < n; ++i )
		{
			string text = messages[i];
			float time = times[i];
			var alpha = time / messageTime;

			Color _color = oldColor;
			if ( alpha < 0.2 )
				_color.a = alpha / 0.2f;
			else if( alpha > 0.9 )
				_color.a = 1.0f - (alpha-0.9f) / (1-0.9f);
			else
				_color.a = 1.0f;

			// shadow first, then the text on top
			GUI.color = new Color(0.0f, 0.0f, 0.0f, _color.a * 0.8f);
			GUI.Label( new Rect(rc.position + shadowOffset, rc.size), text, messageStyle );
			GUI.color = _color;
			GUI.Label( rc, text, messageStyle );
			rc.y += height;
		}
		// AI-REVIEW-END
		GUI.color = oldColor;
	}

	private void Init()
    {
		messages.Clear();
		times.Clear();
		lowFPS = terrainDownFps;
        skipChangesTimeout = 1f;
    }

}