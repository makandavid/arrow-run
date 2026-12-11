using UnityEngine;
using UnityEngine.UI;

// Health and charge bars for the HUD. A screen-space Canvas breaks in stereo VR,
// so this is a world-space Canvas in front of the camera. Every bar is an Image;
// each frame the only thing that changes is its fillAmount.
public class HudBars : MonoBehaviour
{
    [Header("Sources")]
    [SerializeField] private PlayerHealth player;
    [SerializeField] private EnemyAI enemy;
    [SerializeField] private BowController bow;

    [Header("Placement")]
    // Close to the eye so the bars stay above the ground when the player looks down;
    // the vignette (0.3 m) is still in front of it.
    [SerializeField] private float distance = 0.5f;    // metres in front of the eye
    [SerializeField] private float edgeInset = 0.06f;  // part of the view kept clear at the sides
    [SerializeField] private float topInset = 0.08f;   // part of the view kept clear at the top

    [Header("Size (part of the view)")]
    [SerializeField] private float healthWidth = 0.30f;
    [SerializeField] private float healthHeight = 0.035f;
    [SerializeField] private float chargeLength = 0.40f; // fraction of the view height

    [Header("Colours")]
    [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.55f);
    [SerializeField] private Color playerColor = new Color(0.20f, 0.85f, 0.30f, 1f);
    [SerializeField] private Color enemyColor = new Color(0.95f, 0.20f, 0.15f, 1f);
    [SerializeField] private Color chargeColor = new Color(1f, 0.85f, 0.25f, 1f);

    private Camera cam;
    private Canvas canvas;
    private RectTransform canvasRect;
    private Sprite square;

    private Image playerFill, enemyFill, chargeFill;
    private RectTransform playerBox, enemyBox, chargeBox;

    private float lastWidth = -1f, lastHeight = -1f;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam == null) cam = GetComponentInParent<Camera>();

        // One 1 x 1 white sprite for every bar; each Image tints it.
        square = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f),
                               new Vector2(0.5f, 0.5f), 1f);

        var canvasObject = new GameObject("HUD Canvas", typeof(RectTransform));
        canvasObject.layer = gameObject.layer;
        canvasObject.transform.SetParent(transform, false);
        canvasObject.transform.localPosition = new Vector3(0f, 0f, distance);

        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 10; // above the vignette and the bow, like the old sprites
        canvas.enabled = false;
        canvasRect = (RectTransform)canvasObject.transform;

        playerFill = CreateBar("Player Health", playerColor,
                               Image.FillMethod.Horizontal, (int)Image.OriginHorizontal.Left,
                               out playerBox);
        enemyFill = CreateBar("Enemy Health", enemyColor,
                              Image.FillMethod.Horizontal, (int)Image.OriginHorizontal.Right,
                              out enemyBox);
        chargeFill = CreateBar("Bow Charge", chargeColor,
                               Image.FillMethod.Vertical, (int)Image.OriginVertical.Bottom,
                               out chargeBox);
    }

    private void OnDestroy()
    {
        if (square != null) Destroy(square);
    }

    private void LateUpdate()
    {
        if (cam == null) return;

        // Hidden after the game ends, where the big message takes over.
        bool visible = player != null && enemy != null && bow != null
                       && GameManager.Instance != null && !GameManager.Instance.IsOver;
        if (canvas.enabled != visible) canvas.enabled = visible;
        if (!visible) return;

        // The visible plane at the bars' distance. Cardboard sets the field of
        // view per phone, so the canvas is resized instead of baked into the scene.
        float halfHeight = distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float height = halfHeight * 2f;
        float width = height * cam.aspect;

        if (!Mathf.Approximately(width, lastWidth) || !Mathf.Approximately(height, lastHeight))
        {
            lastWidth = width;
            lastHeight = height;
            Layout(width, height);
        }

        playerFill.fillAmount = player.Fraction;
        enemyFill.fillAmount = enemy.HealthFraction;
        chargeFill.fillAmount = bow.Charge;
    }

    // The canvas is exactly the visible plane, so anchors are easy to read:
    // (0, 1) is the top-left corner, (1, 1) the top-right, (1, 0.5) the right edge.
    private void Layout(float width, float height)
    {
        canvasRect.sizeDelta = new Vector2(width, height);

        float barWidth = width * healthWidth;
        float barHeight = height * healthHeight;
        float insetX = width * edgeInset;
        float insetY = height * topInset;

        Place(playerBox, new Vector2(0f, 1f), new Vector2(insetX, -insetY),
              new Vector2(0f, 1f), barWidth, barHeight);
        Place(enemyBox, new Vector2(1f, 1f), new Vector2(-insetX, -insetY),
              new Vector2(1f, 1f), barWidth, barHeight);
        Place(chargeBox, new Vector2(1f, 0.5f), new Vector2(-insetX, 0f),
              new Vector2(1f, 0.5f), barHeight, height * chargeLength);
    }

    private Image CreateBar(string barName, Color color, Image.FillMethod method, int origin,
                            out RectTransform box)
    {
        var boxObject = new GameObject(barName, typeof(RectTransform));
        boxObject.layer = gameObject.layer;
        boxObject.transform.SetParent(canvasRect, false);
        box = (RectTransform)boxObject.transform;

        var background = boxObject.AddComponent<Image>();
        background.sprite = square;
        background.color = backgroundColor;
        background.raycastTarget = false;

        var fillObject = new GameObject("Fill", typeof(RectTransform));
        fillObject.layer = gameObject.layer;
        fillObject.transform.SetParent(box, false);

        var fill = fillObject.AddComponent<Image>();
        fill.sprite = square;
        fill.color = color;
        fill.raycastTarget = false;
        fill.type = Image.Type.Filled;
        fill.fillMethod = method;
        fill.fillOrigin = origin;

        // The fill stretches over the background; fillAmount clips it from the
        // chosen origin, so no position or size maths is needed.
        var fillRect = (RectTransform)fillObject.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        return fill;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 position,
                              Vector2 pivot, float width, float height)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(width, height);
    }
}
