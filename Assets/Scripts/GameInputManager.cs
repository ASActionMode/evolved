using UnityEngine;
using UnityEngine.InputSystem;
using Granny3OSP.Input;

public class GameInputManager : MonoBehaviour
{
    public bool TouchedScreen;
    public static GameInputManager Instance;

    public InputAssetManager AssetManager => InputAssetManager.Instance;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;

        InputAssetManager.EnsureInstance();
    }

    private void Update()
    {
        var touchscreen = Touchscreen.current;
        if (touchscreen != null)
        {
            var touches = touchscreen.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                if (touches[i].press.isPressed)
                {
                    TouchedScreen = true;
                    return;
                }
            }
        }

        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        bool keyOrMousePressed =
            (keyboard != null && keyboard.anyKey.wasPressedThisFrame) ||
            (mouse != null && (mouse.leftButton.wasPressedThisFrame ||
                               mouse.rightButton.wasPressedThisFrame ||
                               mouse.middleButton.wasPressedThisFrame));

        if (keyOrMousePressed)
            TouchedScreen = false;
    }

    private void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }
}
