using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int lives = 3;
    [SerializeField] private float hitGraceTime = 1f;

    [Header("Feedback")]
    [SerializeField] private Vignette vignette;

    private int maxLives;
    private float invulnUntil;

    public int Lives => lives;
    public float Fraction => maxLives > 0 ? Mathf.Clamp01(lives / (float)maxLives) : 0f;
    public bool Invulnerable => Time.time < invulnUntil;

    private void Awake()
    {
        maxLives = Mathf.Max(1, lives);
    }

    public void GrantInvulnerability(float seconds)
    {
        invulnUntil = Mathf.Max(invulnUntil, Time.time + seconds);
    }

    public void Hit()
    {
        if (Invulnerable || GameManager.Instance.IsOver) return;
        lives--;
        GameAudio.PlayPlayerHit();
        if (vignette != null) vignette.HitFlash();
        GrantInvulnerability(hitGraceTime);
        if (lives <= 0) GameManager.Instance.EndGame(false);
    }
}