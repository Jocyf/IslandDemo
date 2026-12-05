using UnityEngine;
using System.Collections.Generic;
using UnityStandardAssets.Water;

public class PerformanceTweak : MonoBehaviour
{
    public FPSCounter fpsCounter;
	public Water water;
    public Terrain terrain;
    public float messageTime;
    public float scrollTime;

	[Space(10)]
	public bool tweakWater = true;
    public bool tweakTerrain = true;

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
    // removed doneNotes, softVegetationOff and splatmapsOff (only used by the removed GPU detection)
    private float lowFPS;
    private float skipChangesTimeout;
    private int nextTerrainChange;

	private void Start()
	{
		if( !fpsCounter || !water || !terrain ) {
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
	}

	private void Update ()
	{
		if (!fpsCounter || !water || !terrain) { return; }	// Security Sentence

		// removed the startup GPU detection (GeForce 5200/6100, pre-GMA950 Intel, SiS) and ReduceDrawDistance

		DoTweaks();

		UpdateMessages();
	}

	private void OnDisable()
	{
		QualitySettings.softVegetation = true;
	}

	private void DoTweaks()
	{
		if( !fpsCounter.HasFPS() )
			return; // enough time did not pass yet to get decent FPS count		

		Water.WaterMode hwWater = water.FindHardwareWaterSupport();
		float fps  = fpsCounter.GetFPS();
	
		// don't do too many adjustments at time... allow one per
		// FPS update interval
		skipChangesTimeout -= Time.deltaTime;
		if( skipChangesTimeout < 0.0f )
			skipChangesTimeout = 0.0f;
		if( skipChangesTimeout > 0.0f )
			return;

		// water tweaks
		if (tweakWater)
		{
			Water.WaterMode curWater = water.GetWaterMode();
			if (fps > 70.0)
			{
				// frame rate high, use refractions | reflections
				if (hwWater == Water.WaterMode.Refractive && curWater < Water.WaterMode.Refractive)
				{
					water.waterMode = Water.WaterMode.Refractive;
					AddMessage("Framerate high, turning water refractions on");
					return;
				}
				if (hwWater == Water.WaterMode.Reflective && curWater < Water.WaterMode.Reflective)
				{
					water.waterMode = Water.WaterMode.Reflective;
					AddMessage("Framerate high, turning water reflections on");
					return;
				}
			}
			else if (fps > 30.0)
			{
				// frame rate sort of high, can use water reflections
				if (hwWater > Water.WaterMode.Simple && curWater == Water.WaterMode.Simple)
				{
					water.waterMode = Water.WaterMode.Reflective;
					AddMessage("Framerate ok, turning water reflections on");
					return;
				}
				if (hwWater == Water.WaterMode.Refractive && curWater == Water.WaterMode.Refractive)    /**/
				{
					water.waterMode = Water.WaterMode.Reflective;
					AddMessage("Framerate ok, turning water refractions off"); // AI-REVIEW
					return;
				}
			}
			// REVIEW-BEGIN: check the very low frame rate first; it was unreachable after the fps < 25 branch
			else if (fps < 10.0)
			{
				// frame rate very low, turn water to simple
				if (curWater > Water.WaterMode.Simple)
				{
					water.waterMode = Water.WaterMode.Simple;
					AddMessage("Framerate very low, turning water reflections off");
					return;
				}
			}
			else if (fps < 25.0)
			{
				// frame rate sort of low, use reflections only
				if (curWater > Water.WaterMode.Reflective)
				{
					water.waterMode = Water.WaterMode.Reflective;
					AddMessage("Framerate low, turning water refractions off");
					return;
				}
			}
			// REVIEW-END
		}

		// terrain tweaks
		if (tweakTerrain)
		{
			if (fps > 25.0)
			{
				// bump up!
				++nextTerrainChange;
				if (nextTerrainChange >= 4)
					nextTerrainChange = 0;

				if (nextTerrainChange == 0 && terrain.detailObjectDistance < origDetailDist)
				{
					terrain.detailObjectDistance *= 2.0f;
					QualitySettings.softVegetation = true; // REVIEW
					AddMessage("Framerate ok, increasing vegetation detail");
					return;
				}
				if (nextTerrainChange == 1 && terrain.basemapDistance < origSplatDist) // REVIEW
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
			}
			if (fps < lowFPS)
			{
				// lower it
				++nextTerrainChange;
				if (nextTerrainChange >= 4)
				{
					nextTerrainChange = 0;
					lowFPS = 10.0f; // ok, this won't be fast...
				}

				if (nextTerrainChange == 0 && terrain.detailObjectDistance >= origDetailDist / 16.0)
				{
					terrain.detailObjectDistance *= 0.5f;
					QualitySettings.softVegetation = false;
					AddMessage("Framerate low, reducing vegetation detail");
					return;
				}
				if (nextTerrainChange == 1 && terrain.basemapDistance >= origSplatDist / 16.0) // REVIEW
				{
					terrain.basemapDistance *= 0.5f;
					AddMessage("Framerate low, reducing terrain texture detail");
					return;
				}
				if (nextTerrainChange == 2 && terrain.treeDistance >= origTreeDist / 16.0)
				{
					terrain.treeDistance *= 0.5f;
					AddMessage("Framerate low, reducing tree draw distance");
					return;
				}
				if (nextTerrainChange == 3 && terrain.heightmapMaximumLOD < 1)
				{
					++terrain.heightmapMaximumLOD;
					AddMessage("Framerate low, reducing terrain detail");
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
		for(int i = 0; i < times.Count; i++) { times[i] -= dt; }        //foreach (float t in times) { t -= dt; }

		while ( times.Count > 0 && times[0] < 0.0 ) {
			times.RemoveAt(0);      //times.Shift();
			messages.RemoveAt(0);   //messages.Shift();	
		}
		lastTime -= dt;
		if (lastTime < 0.0) { lastTime = 0.0f; }
	}

	private void OnGUI()
	{
		int height = 15;
		int n = messages.Count;
		Rect rc = new Rect( 2, Screen.height - 2 - n * height + (lastTime/scrollTime*height), 600, 20 );
		for( var i = 0; i < n; ++i )
		{
			string text = messages[i];
			float time = times[i];
			var alpha = time / messageTime;

			Color _color = GUI.color;
			if ( alpha < 0.2 )
				_color.a = alpha / 0.2f;
			else if( alpha > 0.9 )
				_color.a = 1.0f - (alpha-0.9f) / (1-0.9f);
			else
				_color.a = 1.0f;

			GUI.color = _color;
			GUI.Label( rc, text );
			rc.y += height;
		}
	}

	private void Init()
    {
        messageTime = 10f;
        scrollTime = 0.7f;
		//this.messages = new List<string>();
		messages.Clear();
		//this.times = new List<float>();
		times.Clear();
		lowFPS = 15f;
        skipChangesTimeout = 1f;
    }

}