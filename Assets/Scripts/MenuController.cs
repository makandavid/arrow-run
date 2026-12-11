using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// The start screen is its own scene, so the game scene has no pause and no
// "has the game started yet" checks. This builds one text block in front of
// the camera and loads the game when the action button is pressed.
public class MenuController : MonoBehaviour
{
    [SerializeField] private string gameScene = "ArrowRun";
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private float distance = 1.6f; // metres in front of the eye
    [SerializeField] private Color textColor = Color.white;

    private const string Message =
        "<size=120><b>ARROW RUN</b></size>\n\n" +
        "Press the button to start\n\n" +
        "Hold to draw, release to shoot\n" +
        "Stick or A/D to steer\n" +
        "Look down and press to teleport\n" +
        "Double-tap to recenter";

    private void Awake()
    {
        // The menu is the first scene, so it sets the frame rate before the game does.
        Application.targetFrameRate = 60;

        if (font == null) font = TMP_Settings.defaultFontAsset;

        BuildScreen();
    }

    private void Start()
    {
        // Restore the button saved on an earlier run. Steering keys are reserved
        // here too, so pressing A/D on a PC can never be bound as the action button.
        ActionButton.Init();
        if (Keyboard.current != null)
        {
            ActionButton.Reserve(Keyboard.current.aKey);
            ActionButton.Reserve(Keyboard.current.dKey);
        }
    }

    private void Update()
    {
        ActionButton.RegisterActionButton();
        if (!ActionButton.ReadInput()) return;

        SceneManager.LoadScene(gameScene);
    }

    // A world-space Canvas is used because a screen-space one breaks in stereo
    // VR. The canvas is 1600 x 1000 "pixels" and scaled down to 1.6 x 1.0 m,
    // the usual trick for readable world-space UI.
    private void BuildScreen()
    {
        var canvasObject = new GameObject("Menu Canvas", typeof(RectTransform));
        canvasObject.layer = gameObject.layer;
        canvasObject.transform.SetParent(transform, false);
        canvasObject.transform.localPosition = new Vector3(0f, 0f, distance);
        canvasObject.transform.localScale = Vector3.one * 0.001f;

        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;

        var canvasRect = (RectTransform)canvasObject.transform;
        canvasRect.sizeDelta = new Vector2(1600f, 1000f);

        var textObject = new GameObject("Menu Text", typeof(RectTransform));
        textObject.layer = gameObject.layer;
        textObject.transform.SetParent(canvasRect, false);

        var text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = 60f;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.color = textColor;
        text.raycastTarget = false;
        text.text = Message;

        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }
}
