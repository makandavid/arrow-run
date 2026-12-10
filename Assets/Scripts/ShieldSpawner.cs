using UnityEngine;

public class ShieldSpawner : MonoBehaviour
{
    [SerializeField] private Shield shieldPrefab;

    [Header("Layout")]
    [SerializeField] private Vector2 firstSpot = new Vector2(1.8f, 75f);
    [SerializeField] private Vector2 secondSpot = new Vector2(-1.8f, 280f); // x, z
    [SerializeField] private float height = 1.35f;

    private void Start()
    {
        if (shieldPrefab == null)
        {
            Debug.LogError("ShieldSpawner: no shield prefab assigned.");
            return;
        }

        Place(firstSpot, "Shield_1");
        Place(secondSpot, "Shield_2");
    }

    private void Place(Vector2 spot, string name)
    {
        Shield shield = Instantiate(shieldPrefab, new Vector3(spot.x, height, spot.y),
                                    Quaternion.identity, transform);
        shield.name = name;
    }
}
