using UnityEngine;
using UnityEngine.UI;

public class FPSCounter : MonoBehaviour
{
    // Attach this to a UI.Text to make a frames/second indicator.
    //
    // It calculates frames/second over each updateInterval,
    // so the display does not keep changing wildly.
    //
    // AI-REVIEW-BEGIN: frames divided by elapsed time; averaging per-frame FPS overestimated it when frame times vary
    // The FPS is the number of frames divided by the real time they took,
    // so long frames (stutters) weigh as much as they really cost.
    public float updateInterval = 1f;
    private double elapsed; // Time accumulated over the interval
    // AI-REVIEW-END
    private int frames; // Frames drawn over the interval
    private float timeleft; // Left time for current interval
    private float fps = 15; // Current FPS
    private double lastSample;
    private int gotIntervals;
    private Text myText;

    public void Awake()
    {
        myText = GetComponent<Text>();
        if (!myText)
        {
            Debug.LogError("FPSCounter needs a UI.Text on the same GameObject");
            enabled = false;
        }
    }

    public void Start()
    {
        timeleft = updateInterval;
        lastSample = Time.realtimeSinceStartup;
    }

    public float GetFPS() { return fps; }

    public bool HasFPS() { return gotIntervals > 2; }

    public void Update()
    {
        float newSample = Time.realtimeSinceStartup;
        double deltaTime = newSample - lastSample;
        lastSample = newSample;
        // skip the sample if the float clock did not advance (1 / 0 = infinity)
        if (deltaTime <= 0) { return; }
        ++frames;
        
        timeleft = (float) (timeleft - deltaTime);
        elapsed += deltaTime;
        // Interval ended - update UI.Text and start new interval
        if (timeleft <= 0f)
        {
             // whole number of frames per second (rounded down)
            fps = Mathf.FloorToInt((float)(frames / elapsed));
            myText.text = fps.ToString();
            timeleft = updateInterval;
            elapsed = 0.0;
            frames = 0;
            ++gotIntervals;
        }
    }

}