using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Turns the raw landscape models in Assets/Models into ready-to-spawn prefabs under
// Assets/Prefabs/Decor, and fills Assets/Decorations/DecorCatalog.asset with them.
//
// Why a tool instead of dragging the models in by hand: an FBX is imported at whatever unit
// its author used, so every model has to be scaled to the size it should have in this game,
// moved so its base sits on the prefab origin (so the spawner can drop it on the ground),
// and given a project material (so the copies can be GPU-instanced). Doing that 13 times by
// hand is slow and easy to get inconsistent - and it has to be redone whenever a model is
// replaced.
//
// Run it from Tools > Arrow Run > Build Decoration Prefabs, then press Play.
public static class DecorationBaker
{
    private const string ModelFolder = "Assets/Models";
    private const string PrefabFolder = "Assets/Prefabs/Decor";
    private const string MaterialFolder = "Assets/Materials";
    private const string CatalogPath = "Assets/Decorations/DecorCatalog.asset";

    private enum Category
    {
        Trees,
        Plants,
        Stones,
        Cacti,
        Fences,
    }

    private readonly struct Recipe
    {
        public readonly string Model;      // file name in Assets/Models, without .fbx
        public readonly string Prefab;     // name of the prefab to create
        public readonly float Height;      // height in metres the prefab should end up
        public readonly Category Category;

        public Recipe(string model, string prefab, float height, Category category)
        {
            Model = model;
            Prefab = prefab;
            Height = height;
            Category = category;
        }
    }

    // Height targets read against the player (1.8 m) and the 10 m wide track: small props
    // hug the track and stream past the camera, trees stand well behind them.
    private static readonly Recipe[] Recipes =
    {
        new Recipe("tree_simple_dark",    "Decor_Tree_Simple",   9.0f, Category.Trees),
        new Recipe("tree_fat_darkh",      "Decor_Tree_Fat",      7.0f, Category.Trees),
        new Recipe("tree_detailed_dark",  "Decor_Tree_Detailed", 8.0f, Category.Trees),

        new Recipe("grass",               "Decor_Grass",         0.7f, Category.Plants),
        new Recipe("flower_purpleA",      "Decor_Flower_Purple", 0.6f, Category.Plants),
        new Recipe("flower_redB",         "Decor_Flower_Red",    0.6f, Category.Plants),
        new Recipe("flower_yellowA",      "Decor_Flower_Yellow", 0.5f, Category.Plants),

        new Recipe("stone_smallA",        "Decor_Stone_Small",   0.45f, Category.Stones),
        new Recipe("stone_largeD",        "Decor_Stone_Large",   1.5f,  Category.Stones),

        new Recipe("cactus_short",        "Decor_Cactus_Short",  1.7f, Category.Cacti),
        new Recipe("cactus_tall",         "Decor_Cactus_Tall",   2.6f, Category.Cacti),

        new Recipe("fence_simple",        "Decor_Fence",         1.2f, Category.Fences),
        new Recipe("fence_simpleCenter",  "Decor_Fence_Center",  1.2f, Category.Fences),
    };

    [MenuItem("Tools/Arrow Run/Build Decoration Prefabs")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
        {
            AssetDatabase.CreateFolder("Assets/Prefabs", "Decor");
        }

        DecorCatalog catalog = AssetDatabase.LoadAssetAtPath<DecorCatalog>(CatalogPath);
        if (catalog == null)
        {
            // The asset can land before this script is compiled, in which case Unity marks
            // it as "missing script". One forced reimport is enough to bind it.
            AssetDatabase.ImportAsset(CatalogPath, ImportAssetOptions.ForceUpdate);
            catalog = AssetDatabase.LoadAssetAtPath<DecorCatalog>(CatalogPath);
        }

        if (catalog == null)
        {
            Debug.LogError($"DecorationBaker: {CatalogPath} is missing or its DecorCatalog script " +
                           "has not been compiled yet. Wait for the import to finish and try again.");
            return;
        }

        List<GameObject> trees = new List<GameObject>();
        List<GameObject> plants = new List<GameObject>();
        List<GameObject> stones = new List<GameObject>();
        List<GameObject> cacti = new List<GameObject>();
        List<GameObject> fences = new List<GameObject>();

        foreach (Recipe recipe in Recipes)
        {
            GameObject prefab = BuildOne(recipe);
            if (prefab == null) continue;

            switch (recipe.Category)
            {
                case Category.Trees: trees.Add(prefab); break;
                case Category.Plants: plants.Add(prefab); break;
                case Category.Stones: stones.Add(prefab); break;
                case Category.Cacti: cacti.Add(prefab); break;
                case Category.Fences: fences.Add(prefab); break;
            }
        }

        SerializedObject serialized = new SerializedObject(catalog);
        WriteList(serialized, "trees", trees);
        WriteList(serialized, "plants", plants);
        WriteList(serialized, "stones", stones);
        WriteList(serialized, "cacti", cacti);
        WriteList(serialized, "fences", fences);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = catalog;

        int total = trees.Count + plants.Count + stones.Count + cacti.Count + fences.Count;
        Debug.Log($"DecorationBaker: built {total} prefabs in {PrefabFolder} and filled {CatalogPath}. " +
                  $"Press Play in the ArrowRun scene.");
    }

    private static GameObject BuildOne(Recipe recipe)
    {
        string modelPath = $"{ModelFolder}/{recipe.Model}.fbx";
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model == null)
        {
            Debug.LogWarning($"DecorationBaker: {modelPath} not found, skipped.");
            return null;
        }

        // A wrapper root is what makes the prefab's pivot the ground contact point: the
        // model itself is a child that can be scaled and shifted without moving the pivot.
        GameObject root = new GameObject(recipe.Prefab);
        GameObject child = (GameObject)PrefabUtility.InstantiatePrefab(model);
        child.transform.SetParent(root.transform, false);
        child.transform.localPosition = Vector3.zero;
        child.transform.localRotation = Quaternion.identity;
        child.transform.localScale = Vector3.one;

        UseProjectMaterials(child);

        Bounds bounds = MeasureBounds(child);
        if (bounds.size.y < 0.001f)
        {
            Debug.LogWarning($"DecorationBaker: {modelPath} has no measurable height, skipped.");
            Object.DestroyImmediate(root);
            return null;
        }

        // Normalise the height: the FBX unit is whatever the artist used, metres are what
        // the game is built in.
        float scale = recipe.Height / bounds.size.y;
        child.transform.localScale = new Vector3(scale, scale, scale);

        // Re-measure after scaling, then move the model so its lowest point is y = 0 and its
        // footprint is centred on the pivot.
        bounds = MeasureBounds(child);
        child.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{recipe.Prefab}.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    // Replaces the materials that live inside the FBX with project materials that have
    // GPU instancing on. Hundreds of copies of the same tree then cost one draw call
    // instead of one each, which is the difference between a full landscape and a slideshow
    // on a phone driving two VR eyes.
    private static void UseProjectMaterials(GameObject instance)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null)
        {
            Debug.LogWarning("DecorationBaker: URP Lit shader not found, keeping the imported materials.");
            return;
        }

        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
        {
            Material[] materials = renderer.sharedMaterials;

            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null)
                {
                    materials[i] = GetOrCreateMaterial(materials[i], lit);
                }
            }

            renderer.sharedMaterials = materials;

            // Decor is scenery: it must never cast shadows. 360 shadow-casting trees would
            // destroy the frame rate on a phone, and Cardboard renders every frame twice.
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }

    private static Material GetOrCreateMaterial(Material source, Shader lit)
    {
        // Materials are shared by name across models on purpose (all trees use leafsDark,
        // all stones use stone), which keeps the number of batches down.
        string name = "Decor_" + source.name.TrimStart('_');
        string path = $"{MaterialFolder}/{name}.mat";

        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Color color = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color;

        Material material = new Material(lit);
        material.name = name;
        material.SetColor("_BaseColor", color);
        material.SetColor("_Color", color);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", 0.15f);   // vegetation and rock are not polished
        material.enableInstancing = true;

        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Bounds MeasureBounds(GameObject instance)
    {
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(instance.transform.position, Vector3.zero);

        // The instance sits at the world origin with no rotation, so world bounds are the
        // same as the bounds relative to the prefab root.
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return bounds;
    }

    private static void WriteList(SerializedObject serialized, string field, List<GameObject> prefabs)
    {
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null)
        {
            Debug.LogError($"DecorationBaker: DecorCatalog has no serialized field '{field}'.");
            return;
        }

        property.arraySize = prefabs.Count;
        for (int i = 0; i < prefabs.Count; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
        }
    }
}
