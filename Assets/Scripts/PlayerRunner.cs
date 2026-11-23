using UnityEngine;

public class PlayerRunner : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private Transform enemy;
    [SerializeField] private float minGap = 15f;
    [SerializeField] private float speedChangeRate = 2.5f;

    private float speedFactor = 1f; // what the player is running at right now
    private float targetSpeedFactor = 1f; // what another system asked for (e.g. the bow at full draw)

    public void SetSpeedFactor(float factor) { targetSpeedFactor = Mathf.Clamp01(factor); }

    private void Update()
    {
        if (GameManager.Instance.IsOver) return;

        speedFactor = Mathf.MoveTowards(speedFactor, targetSpeedFactor, speedChangeRate * Time.deltaTime);

        if (enemy != null && enemy.position.z - transform.position.z < minGap) return;
        transform.position += Vector3.forward * speed * speedFactor * Time.deltaTime;
    }
}
