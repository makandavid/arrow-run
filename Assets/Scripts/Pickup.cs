using UnityEngine;

public class Pickup : MonoBehaviour
{
    [SerializeField] private float duration = 8f;

    [Header("Bobbing")]
    [SerializeField] private float bobAmplitude = 0.6f;
    [SerializeField] private float bobFrequency = 0.45f;
    [SerializeField] private float bobPhase = 0f;

    private float baseY;

    private void Start()
    {
        baseY = transform.position.y;
    }

    // Called by the spawner right after Instantiate (before Start) so neighbouring
    // pickups do not bob in step.
    public void SetPhase(float phase) { bobPhase = Mathf.Repeat(phase, 1f); }

    private void Update()
    {
        if (GameManager.Instance.IsOver) return;

        Vector3 p = transform.position;
        p.y = baseY + Mathf.Sin((Time.time * bobFrequency + bobPhase) * Mathf.PI * 2f) * bobAmplitude;
        transform.position = p;
    }

    public void Collect()
    {
        FindAnyObjectByType<BowController>().GrantTripleShot(duration);
        GameAudio.PlayTripleShotPickup(transform.position);
        Destroy(gameObject);
    }
}
