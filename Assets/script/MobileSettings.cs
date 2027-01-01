using UnityEngine;

// Add to one object in your first scene
public class MobileSettings : MonoBehaviour
{
    [SerializeField] private int frameRate = 60;

    private void Awake()
    {
        Application.targetFrameRate = frameRate;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
    }
}