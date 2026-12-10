using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private TMP_Text hud;
    [SerializeField] private PlayerHealth player;
    [SerializeField] private EnemyAI enemy;

    public bool IsOver { get; private set; }
    private float endTime;

    private void Awake() 
    { 
        Instance = this;
        Application.targetFrameRate = 30;
    }

    private void Update()
    {
        if (IsOver)
        {
            // Register first, in case the game ended before the player ever pressed a button.
            ActionButton.RegisterActionButton();
            if (Time.time - endTime > 1.5f && ActionButton.ReadInput())
            {
                StartCoroutine(ReloadSceneAsync());
            }
            return;
        }
        hud.text = $"Lives: {player.Lives}   Enemy HP: {enemy.Health}";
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
        hud.text = (won ? "YOU WIN" : "GAME OVER") + "\nPress to restart";
    }
}