using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private TMP_Text hud;

    public bool IsOver { get; private set; }
    private float endTime;

    private void Awake() 
    { 
        Instance = this;
        Application.targetFrameRate = 60;
        if (hud != null) hud.text = string.Empty;
    }

    private void Update()
    {
        if (!IsOver) return;

        ActionButton.RegisterActionButton();
        if (Time.time - endTime > 1.5f && ActionButton.ReadInput())
        {
            StartCoroutine(ReloadSceneAsync());
        }
    }

    // Reload the scene asynchronously so Input System has time to re-enumerate devices
    // cleanly on Android. A double-tap cannot queue two reloads because IsOver stays true.
    private IEnumerator ReloadSceneAsync()
    {
        var op = SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
        op.allowSceneActivation = true;
        yield return op;
    }

    public void EndGame(bool won)
    {
        if (IsOver) return;
        IsOver = true;
        endTime = Time.time;

        if (won) GameAudio.PlayWin();
        else GameAudio.PlayLose();

        if (hud == null) return;

        hud.textWrappingMode = TextWrappingModes.NoWrap;
        hud.fontStyle = FontStyles.Bold;
        hud.fontSize = 9f;
        hud.alignment = TextAlignmentOptions.Center;
        hud.text = (won ? "YOU WIN" : "GAME OVER") + "\nPress to restart";

        Camera cam = Camera.main;
        if (cam == null) return;

        const float distance = 1.2f;
        float viewHeight = 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);

        hud.rectTransform.localPosition = new Vector3(0f, 0f, distance);
        hud.transform.localScale = Vector3.one;
        hud.ForceMeshUpdate();

        float blockHeight = hud.GetRenderedValues().y;
        if (blockHeight > 0.001f)
        {
            float scale = viewHeight * 0.35f / blockHeight; // message block = 35% of the view
            hud.transform.localScale = Vector3.one * scale;
        }
    }
}