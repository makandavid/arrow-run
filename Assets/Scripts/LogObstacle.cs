using UnityEngine;

public class LogObstacle : MonoBehaviour
{
    [SerializeField] private Transform intact;
    [SerializeField] private float length = 4f;
    [SerializeField] private float halfLength = 0.45f;
    [SerializeField] private float halfGap = 0.12f;
    [SerializeField] private float removeAfter = 2f;

    private BoxCollider hitbox;

    private void Awake()
    {
        hitbox = GetComponent<BoxCollider>();
        FitToTrack();
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        if (health.Invulnerable || GameManager.Instance.IsOver) return;

        health.Hit();
        Break();
    }

    private void FitToTrack()
    {
        if (intact == null || intact.GetComponentsInChildren<Renderer>().Length == 0) return;

        Bounds bounds = Measure();

        // Standing up: turn it 90 degrees around Z so its long side lies down.
        if (bounds.size.y > bounds.size.x && bounds.size.y > bounds.size.z)
        {
            intact.localRotation = Quaternion.Euler(0f, 0f, 90f);
            bounds = Measure();
        }

        // Running along the track (Z): turn it so the long side runs across it (X).
        if (bounds.size.z > bounds.size.x)
        {
            intact.localRotation = Quaternion.Euler(0f, 90f, 0f) * intact.localRotation;
            bounds = Measure();
        }

        // One uniform scale, so the log keeps its proportions: only the length is prescribed.
        intact.localScale *= length / Mathf.Max(bounds.size.x, 0.0001f);
        bounds = Measure();

        // Centre the log on the prefab origin and put its underside on y 0, where the track is.
        intact.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        bounds = Measure();

        if (hitbox != null)
        {
            hitbox.center = bounds.center;
            hitbox.size = bounds.size;
        }
    }

    private Bounds Measure()
    {
        Bounds bounds = new Bounds();
        bool first = true;

        foreach (Renderer renderer in intact.GetComponentsInChildren<Renderer>())
        {
            Bounds mesh = renderer.localBounds;

            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 offset = new Vector3(
                    (corner & 1) == 0 ? -mesh.extents.x : mesh.extents.x,
                    (corner & 2) == 0 ? -mesh.extents.y : mesh.extents.y,
                    (corner & 4) == 0 ? -mesh.extents.z : mesh.extents.z);

                Vector3 point = transform.InverseTransformPoint(
                    renderer.transform.TransformPoint(mesh.center + offset));

                if (first)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    first = false;
                }
                else
                {
                    bounds.Encapsulate(point);
                }
            }
        }

        return bounds;
    }

    private void Break()
    {
        if (hitbox != null) hitbox.enabled = false;

        if (intact == null)
        {
            Destroy(gameObject, removeAfter);
            return;
        }

        float pieceLength = length * halfLength;
        float offset = pieceLength * 0.5f + halfGap;

        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;

            Transform piece = Instantiate(intact, transform);
            piece.name = $"Broken_{i}";

            Vector3 scale = piece.localScale;
            scale.x *= halfLength;
            piece.localScale = scale;

            Vector3 position = piece.localPosition;
            position.x += side * offset;
            piece.localPosition = position;

            piece.localRotation *= Quaternion.Euler(0f, side * 12f, side * 6f);
        }

        intact.gameObject.SetActive(false);
        Destroy(gameObject, removeAfter);
    }
}
