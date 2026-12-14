using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class VrUi : MonoBehaviour
{
    [Header("Placement (metres)")]
    [SerializeField] private float pauseDistance = 0.6f;
    [SerializeField] private float pauseHeight = 0.28f;
    [SerializeField] private float hintHeight = -0.22f;
    [SerializeField] private float hudDistance = 0.5f;
    [SerializeField] private float menuDistance = 1.2f;

    [Header("Gaze")]
    [SerializeField] private float gazeAngle = 4f;
    [SerializeField] private float pauseArmTime = 0.15f;

    [Header("Colours")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color highlightColor = new Color(1f, 0.85f, 0.25f);

    private Camera cam;
    private Vignette vignette;
    private Transform reticle;
    private Vector3 reticleScale;

    private TextMeshPro pauseButton;
    private TextMeshPro hint;
    private GameObject menuRoot;
    private TextMeshPro[] options;

    private int highlightedOption = -1;
    private float pauseGazeTime;
    private bool paused;
    private bool pauseHighlighted;
    private bool selection;
    private string lastHint = string.Empty;
    private Vector3 flatForward = Vector3.forward;

    public bool IsPaused => paused;

    public bool PauseButtonGazed => pauseGazeTime >= pauseArmTime;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        vignette = GetComponentInChildren<Vignette>(true);

        reticle = transform.Find("Reticle");
        if (reticle != null) reticleScale = reticle.localScale;

        pauseButton = MakeText("Pause Button", transform, Vector3.zero, 0.2f);
        pauseButton.text = "PAUSE";

        hint = MakeText("Hint", transform,
            new Vector3(0f, hintHeight, hudDistance), 0.1f);
        hint.text = string.Empty;

        menuRoot = new GameObject("Pause Menu", typeof(RectTransform));
        menuRoot.layer = gameObject.layer;
        menuRoot.transform.SetParent(transform, false);
        menuRoot.transform.localPosition = new Vector3(0f, 0f, menuDistance);

        TextMeshPro title = MakeText("Title", menuRoot.transform,
            new Vector3(0f, 0.26f, 0f), 0.5f);
        title.text = "PAUSED";

        string[] labels = { "RESUME", "RESTART", "QUIT" };
        options = new TextMeshPro[labels.Length];

        for (int i = 0; i < labels.Length; i++)
        {
            options[i] = MakeText(labels[i], menuRoot.transform,
                new Vector3(0f, -i * 0.13f, 0f), 0.5f);
            options[i].text = labels[i];
        }

        menuRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    private void LateUpdate()
    {
        if (cam == null) return;

        bool playable = GameManager.Instance != null && !GameManager.Instance.IsOver;

        pauseButton.gameObject.SetActive(playable && !paused);
        hint.gameObject.SetActive(playable && !paused);

        if (paused)
        {
            ApplyHighlight(GazedOption());
            return;
        }

        PlacePauseButton();

        bool looking = AngleTo(pauseButton.transform) <= gazeAngle;
        pauseGazeTime = looking ? pauseGazeTime + Time.unscaledDeltaTime : 0f;

        if (pauseHighlighted != looking)
        {
            pauseHighlighted = looking;
            pauseButton.color = looking ? highlightColor : normalColor;
        }
    }

    public void Pause()
    {
        if (paused) return;

        paused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        if (vignette != null) vignette.Clear();

        PlacePauseMenu();

        pauseButton.gameObject.SetActive(false);
        hint.gameObject.SetActive(false);
        menuRoot.SetActive(true);
    }

    public void Resume()
    {
        if (!paused) return;

        paused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        menuRoot.SetActive(false);
    }

    public void HandlePausedInput()
    {
        int option = GazedOption();
        ApplyHighlight(option);

        if (!ActionButton.ReadInput()) return;

        if (option == 0) Resume();
        else if (option == 1) Restart();
        else if (option == 2) Quit();
    }

    public void SetHint(string text)
    {
        string value = text ?? string.Empty;
        if (hint == null || lastHint == value) return;

        lastHint = value;
        hint.text = value;
    }

    public void SetSelection(bool selected)
    {
        if (reticle == null || selection == selected) return;

        selection = selected;
        reticle.localScale = selected ? reticleScale * 1.5f : reticleScale;
    }

    private void Restart()
    {
        Resume();
        StartCoroutine(ReloadSceneAsync());
    }

    private IEnumerator ReloadSceneAsync()
    {
        var op = SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
        op.allowSceneActivation = true;
        yield return op;
    }

    private void Quit()
    {
        Resume();
        Application.Quit();
    }

    private void PlacePauseButton()
    {
        Vector3 eye = cam.transform.position;

        Vector3 flat = cam.transform.forward;
        flat.y = 0f;

        if (flat.sqrMagnitude > 0.04f) flatForward = flat.normalized;

        Vector3 position = eye + flatForward * pauseDistance + Vector3.up * pauseHeight;

        pauseButton.transform.position = position;

        pauseButton.transform.rotation = Quaternion.LookRotation(position - eye);
    }

    private void PlacePauseMenu()
    {
        Vector3 eye = cam.transform.position;
        Vector3 direction = cam.transform.forward;

        if (Mathf.Abs(direction.y) > 0.95f) direction = flatForward;

        Vector3 position = eye + direction * menuDistance;

        menuRoot.transform.SetParent(null, true);
        menuRoot.transform.position = position;
        menuRoot.transform.rotation = Quaternion.LookRotation(position - eye);
    }

    private int GazedOption()
    {
        int best = -1;
        float bestAngle = gazeAngle;

        for (int i = 0; i < options.Length; i++)
        {
            float angle = AngleTo(options[i].transform);
            if (angle <= bestAngle)
            {
                bestAngle = angle;
                best = i;
            }
        }

        return best;
    }

    private void ApplyHighlight(int option)
    {
        if (highlightedOption == option) return;

        highlightedOption = option;

        for (int i = 0; i < options.Length; i++)
            options[i].color = i == option ? highlightColor : normalColor;
    }

    private float AngleTo(Transform target)
    {
        Vector3 to = target.position - cam.transform.position;
        return to.sqrMagnitude < 0.0001f ? 0f : Vector3.Angle(cam.transform.forward, to);
    }

    private TextMeshPro MakeText(string name, Transform parent, Vector3 localPosition, float size)
    {
        var textObject = new GameObject(name, typeof(RectTransform));
        textObject.layer = gameObject.layer;
        textObject.transform.SetParent(parent, false);
        textObject.transform.localPosition = localPosition;

        var text = textObject.AddComponent<TextMeshPro>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.rectTransform.sizeDelta = new Vector2(0.6f, size * 2f);
        text.color = normalColor;
        text.text = string.Empty;

        return text;
    }
}
