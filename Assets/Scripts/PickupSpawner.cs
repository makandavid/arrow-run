using UnityEngine;

// Fills the track with pickups at runtime instead of placing them in the scene: the
// prefab is the single source of truth for what one pickup is, and this script decides
// where the copies go on this particular run.
public class PickupSpawner : MonoBehaviour
{
    [SerializeField] private Pickup pickupPrefab;

    [Header("Layout")]
    [SerializeField] private int count = 8;
    [SerializeField] private float firstZ = 30f;   // z of the first pickup
    [SerializeField] private float spacing = 30f;  // z distance between neighbours
    [SerializeField] private Vector2 sideOffset = new Vector2(3.5f, 4.3f); // min/max |x|: near the track edge
    [SerializeField] private Vector2 heightRange = new Vector2(2.6f, 3f);  // min/max y of the bob centre

    private void Start()
    {
        if (pickupPrefab == null)
        {
            Debug.LogError("PickupSpawner: no pickup prefab assigned.");
            return;
        }

        for (int i = 0; i < count; i++)
        {
            // Alternate sides so both arms get used, but randomise how far off the centre
            // line and how high the pickup hangs, so two runs do not look identical.
            float side = (i % 2 == 0) ? -1f : 1f;
            float x = side * Random.Range(sideOffset.x, sideOffset.y);
            float y = Random.Range(heightRange.x, heightRange.y);

            Vector3 position = new Vector3(x, y, firstZ + i * spacing);

            // Instantiate under the spawner so the hierarchy stays tidy, then place it in
            // world space (the prefab itself sits at 0,0,0).
            Pickup pickup = Instantiate(pickupPrefab, transform);
            pickup.transform.position = position;
            pickup.name = $"Pickup_{i + 1}";

            // Pickup captures its bob centre in Start, which runs after this method, so the
            // phase can still be set here. Spreading it evenly over one cycle keeps the
            // pickups out of step instead of bobbing like a chorus line.
            pickup.SetPhase((float)i / count);
        }
    }
}
