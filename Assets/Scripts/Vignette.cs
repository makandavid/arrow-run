using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class Vignette : MonoBehaviour
{
    [Header("Placement")]
    [SerializeField] private float distance = 0.3f;
    [SerializeField] private float margin = 1.35f; 

    [Header("Shape")]
    [Tooltip("Distance from the centre where the tint starts, as a fraction of the sprite's half size (0.5 = edge).")]
    [SerializeField] private float innerRadius = 0.18f;
    [Tooltip("Distance from the centre where the tint is fully opaque. Must be larger than innerRadius.")]
    [SerializeField] private float outerRadius = 0.48f;
    [SerializeField] private int textureSize = 128;

    [Header("Hit")]
    [SerializeField] private Color hitColor = new Color(0.75f, 0.02f, 0.02f);
    [SerializeField] private float hitAlpha = 0.8f;
    [SerializeField] private float hitDuration = 0.55f;

    [Header("Teleport")]
    [SerializeField] private Color teleportColor = Color.black;
    [SerializeField] private float teleportAlpha = 0.95f;
    [SerializeField] private float teleportDuration = 0.5f;

    [Header("Charge")]
    [SerializeField] private Color chargeColor = Color.white;
    [SerializeField] private float chargeAlpha = 0.45f;

    private Camera cam;
    private SpriteRenderer quad;
    private Material overlay;
    private Texture2D gradient;

    private float flashStart, flashDuration, flashAlpha;
    private Color flashColor;
    private float charge;

    private void Awake()
    {
        cam = GetComponentInParent<Camera>();
        quad = GetComponent<SpriteRenderer>();
        overlay = quad.material;

        gradient = BuildGradient();
        quad.sprite = Sprite.Create(gradient, new Rect(0f, 0f, gradient.width, gradient.height),
                                    new Vector2(0.5f, 0.5f), gradient.width);

        Apply(Color.white, 0f);
    }

    private void OnDestroy()
    {
        if (quad != null && quad.sprite != null) Destroy(quad.sprite);
        if (gradient != null) Destroy(gradient);
        if (overlay != null) Destroy(overlay);
    }

    private void LateUpdate()
    {
        FitToView();

        float flash = 0f;
        if (Time.time < flashStart + flashDuration)
        {
            float remaining = 1f - (Time.time - flashStart) / flashDuration;
            flash = flashAlpha * remaining * remaining;
        }

        float drawn = charge * chargeAlpha;

        if (drawn >= flash) Apply(chargeColor, drawn);
        else Apply(flashColor, flash);
    }

    public void SetCharge(float value)
    {
        charge = Mathf.Clamp01(value);
    }

    public void HitFlash()
    {
        Flash(hitColor, hitAlpha, hitDuration);
    }

    public void TeleportFlash()
    {
        Flash(teleportColor, teleportAlpha, teleportDuration);
    }

    public void Clear()
    {
        flashStart = -1f;
        flashDuration = 0f;
        charge = 0f;
        Apply(Color.white, 0f);
    }

    private void Flash(Color color, float alpha, float duration)
    {
        flashColor = color;
        flashAlpha = alpha;
        flashDuration = Mathf.Max(0.01f, duration);
        flashStart = Time.time;
    }

    private void Apply(Color color, float alpha)
    {
        if (overlay == null) return;

        color.a = alpha;
        overlay.SetColor("_Color", color);
    }

    private Texture2D BuildGradient()
    {
        int size = Mathf.Max(4, textureSize);
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size - 0.5f;
                float dy = (y + 0.5f) / size - 0.5f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);

                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(innerRadius, outerRadius, distance));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private void FitToView()
    {
        if (cam == null) return;

        float halfHeight = distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * margin;
        float halfWidth = halfHeight * cam.aspect;

        transform.localPosition = new Vector3(0f, 0f, distance);
        transform.localScale = new Vector3(halfWidth * 2f, halfHeight * 2f, 1f);
    }
}
