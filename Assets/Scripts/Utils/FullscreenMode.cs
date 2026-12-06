using UnityEngine;

public class FullscreenMode : MonoBehaviour
{
    // query real fullscreen state instead of a cached field
    public bool IsFullscreen
    {
        get => Screen.fullScreen;
        set
        {
            Screen.fullScreen = value;
            CursorManager.Instance.ShowCursor(false);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F)) { IsFullscreen = !IsFullscreen; } // AI-REVIEW
    }

}