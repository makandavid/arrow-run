using UnityEngine;

public class PickupSpawner : MonoBehaviour
{
    [SerializeField] private Pickup pickupPrefab;

    [Header("Layout")]
    [SerializeField] private int count = 8;
    [SerializeField] private float firstZ = 30f;
    [SerializeField] private float spacing = 30f;
    [SerializeField] private Vector2 sideOffset = new Vector2(3.5f, 4.3f);
    [SerializeField] private Vector2 heightRange = new Vector2(2.6f, 3f);

    private void Start()
    {
        if (pickupPrefab == null)
        {
            Debug.LogError("PickupSpawner: no pickup prefab assigned.");
            return;
        }

        for (int i = 0; i < count; i++)
        {
            float side = (i % 2 == 0) ? -1f : 1f;
            float x = side * Random.Range(sideOffset.x, sideOffset.y);
            float y = Random.Range(heightRange.x, heightRange.y);

            Vector3 position = new Vector3(x, y, firstZ + i * spacing);

            Pickup pickup = Instantiate(pickupPrefab, transform);
            pickup.transform.position = position;
            pickup.name = $"Pickup_{i + 1}";

            pickup.SetPhase((float)i / count);
        }
    }
}
