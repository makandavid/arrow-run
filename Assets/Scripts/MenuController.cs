using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MenuController : MonoBehaviour
{
    [SerializeField] private string gameScene = "ArrowRun";
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private float distance = 1.6f;
    [SerializeField] private Color textColor = Color.white;

    private const string Message =
        "<size=110><b>ARROW RUN</b></size>\n\n" +
        "<size=46>Goal: hit the archer 8 times.\n" +
        "He fires volleys; you have 3 lives.\n" +
        "Shields block arrows; pickups give triple shot.</size>\n\n" +
        "<size=46>Hold = draw, release = shoot. Stick / A-D = steer.\n" +
        "Look down + press = teleport. Double-tap = recenter.\n" +
        "In game: tilt your head up to PAUSE, then press.</size>\n\n" +
        "<size=38>Safety: clear 2 x 2 m around you.\n" +
        "Play seated if new to VR. Take a break every 15 min.\n" +
        "Remove the headset if you feel dizzy or unwell.</size>\n\n" +
        "<size=52>Press the button to start</size>";

    private void Awake()
    {
        Application.targetFrameRate = 60;

        if (font == null) font = TMP_Settings.defaultFontAsset;

        BuildScreen();
    }

    private void Start()
    {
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
