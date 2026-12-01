using UnityEngine;

// Named lists of decoration prefabs, so the spawner can ask for "a tree" or "a stone"
// instead of hard-coding asset paths. The lists are filled by
// Tools > Arrow Run > Build Decoration Prefabs, which turns the models in Assets/Models
// into the prefabs this asset points at.
[CreateAssetMenu(menuName = "Arrow Run/Decor Catalog", fileName = "DecorCatalog")]
public class DecorCatalog : ScriptableObject
{
    [Header("Tall: placed behind everything else")]
    [SerializeField] private GameObject[] trees;

    [Header("Small: grass tufts and flowers, close to the track")]
    [SerializeField] private GameObject[] plants;

    [Header("Rocks of both sizes")]
    [SerializeField] private GameObject[] stones;

    [Header("Medium height, mid distance")]
    [SerializeField] private GameObject[] cacti;

    [Header("Placed in short runs parallel to the track")]
    [SerializeField] private GameObject[] fences;

    public GameObject[] Trees => trees;
    public GameObject[] Plants => plants;
    public GameObject[] Stones => stones;
    public GameObject[] Cacti => cacti;
    public GameObject[] Fences => fences;

    // True until the baker has run: the spawner uses it to explain what is missing
    // instead of silently placing nothing.
    public bool IsEmpty =>
        Count(trees) + Count(plants) + Count(stones) + Count(cacti) + Count(fences) == 0;

    private static int Count(GameObject[] list) => list == null ? 0 : list.Length;
}
