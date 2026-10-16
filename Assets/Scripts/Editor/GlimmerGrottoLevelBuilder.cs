using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>Editor-only lab drawing. No runtime components or automatic execution.</summary>
public static class GlimmerGrottoLevelBuilder
{
    private const string Menu = "Tools/Glimmer Grotto/";
    private const string RulePath = "Assets/Sprites/GrottoRuleTile.asset";
    private const string PalettePath = "Assets/Tiles/MainPalette.prefab";
    private const string OldPalettePath = "Assets/Tiles/Ma\u0131nPalette.prefab";
    private static readonly string[] Layers = { "Background", "Water", "Platforms" };
    // Keep generation within this rectangle; never clear any tilemap.
    private static readonly BoundsInt TerrainArea = new BoundsInt(0, -5, 0, 40, 18, 1);
    private static readonly BoundsInt BackdropArea = new BoundsInt(0, -5, 0, 40, 18, 1);

    private static T Required<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset) throw new InvalidOperationException("Missing required asset: " + path);
        return asset;
    }

    private static Tile TileAsset(int index) =>
        Required<Tile>("Assets/Tiles/SPA_Rock_Grass_Water_" + index + ".asset");

    private static GameObject Root()
    {
        var roots = SceneManager.GetActiveScene().GetRootGameObjects()
            .Where(go => go.name == "Tilemaps" || go.name == "T\u0131lemaps").ToArray();
        if (roots.Length != 1 || !roots[0].GetComponent<Grid>())
            throw new InvalidOperationException("Expected exactly one Tilemaps Grid in the active scene.");
        return roots[0];
    }

    private static Tilemap Map(GameObject root, string name)
    {
        Transform child = root.transform.Find(name);
        return child ? child.GetComponent<Tilemap>() : null;
    }

    private static void CheckEditMode()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Use the level builder in Edit mode.");
    }

    [MenuItem(Menu + "1. Generate Lab Layout (Preserve Existing Tiles)")]
    public static void Generate()
    {
        CheckEditMode();
        var root = Root();
        var rule = Required<RuleTile>(RulePath);
        if (!rule.m_DefaultSprite || rule.m_TilingRules.Count == 0)
            throw new InvalidOperationException("GrottoRuleTile has no usable sprite/rules.");
        var plans = BuildPlans(rule);
        Required<GameObject>(AssetDatabase.LoadAssetAtPath<GameObject>(PalettePath) ? PalettePath : OldPalettePath);
        var grid = root.GetComponent<Grid>();
        if (grid.cellLayout != GridLayout.CellLayout.Rectangle || grid.cellSize != new Vector3(1, 1, 0))
            throw new InvalidOperationException("Expected the existing rectangular 1-unit Grid.");
        // Preflight every target cell before changing the hierarchy, project settings, or assets.
        for (int i = 0; i < Layers.Length; i++)
        {
            var child = root.transform.Find(Layers[i]);
            var map = Map(root, Layers[i]);
            if (child && (!map || !child.GetComponent<TilemapRenderer>()))
                throw new InvalidOperationException(Layers[i] + " exists without Tilemap/TilemapRenderer.");
            if (child && (child.localPosition != Vector3.zero || child.localRotation != Quaternion.identity || child.localScale != Vector3.one))
                throw new InvalidOperationException(Layers[i] + " has a non-default transform; align it before generation.");
            if (!map) continue;
            foreach (var p in (i == 0 ? BackdropArea : TerrainArea).allPositionsWithin)
            {
                var existing = map.GetTile(p);
                plans[i].TryGetValue(p, out var wanted);
                if (existing && existing != wanted)
                    throw new InvalidOperationException($"Preserved hand painting: {Layers[i]} {p} conflicts with layout. Undo your edits or move them before generating; nothing was changed.");
            }
        }

        // A copy includes the user's unsaved scene state without changing the active scene path.
        Directory.CreateDirectory("Library/GlimmerGrottoLab");
        if (!File.Exists("Library/GlimmerGrottoLab/BeforeGeneration.unity"))
            if (!EditorSceneManager.SaveScene(root.scene, "Library/GlimmerGrottoLab/BeforeGeneration.unity", true))
                throw new IOException("Could not create the pre-generation scene backup.");
        var original = Map(root, "Platforms");
        var preserved = new Dictionary<Vector3Int, TileBase>();
        if (original)
            foreach (var p in original.cellBounds.allPositionsWithin)
                if (!TerrainArea.Contains(p) && original.HasTile(p)) preserved[p] = original.GetTile(p);

        EnsurePaletteName();
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Generate Glimmer Grotto Lab Layout");
        try
        {
            EnsureSortingLayers();
            Undo.RecordObject(root, "Correct Tilemaps name");
            root.name = "Tilemaps";
            for (int i = 0; i < Layers.Length; i++)
            {
                var map = Map(root, Layers[i]);
                if (!map)
                {
                    var go = new GameObject(Layers[i], typeof(Tilemap), typeof(TilemapRenderer));
                    Undo.RegisterCreatedObjectUndo(go, "Create " + Layers[i]);
                    go.transform.SetParent(root.transform, false);
                    map = go.GetComponent<Tilemap>();
                    var sourceRenderer = original ? original.GetComponent<TilemapRenderer>() : null;
                    if (sourceRenderer) go.GetComponent<TilemapRenderer>().sharedMaterial = sourceRenderer.sharedMaterial;
                }
                Undo.RegisterCompleteObjectUndo(map, "Paint " + Layers[i]);
                var renderer = map.GetComponent<TilemapRenderer>();
                Undo.RecordObject(renderer, "Set sorting layer");
                renderer.sortingLayerName = Layers[i];
                renderer.sortingOrder = 0;
                if (i == 0) map.color = new Color(0.55f, 0.62f, 0.78f, 1);
                foreach (var pair in plans[i])
                    if (!map.HasTile(pair.Key)) map.SetTile(pair.Key, pair.Value);
                map.RefreshAllTiles();
            }
            // Include the new layers in existing global 2D lighting, preserving its other settings.
            foreach (var light in root.scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<UnityEngine.Rendering.Universal.Light2D>(true)))
            {
                if (light.lightType != UnityEngine.Rendering.Universal.Light2D.LightType.Global) continue;
                var so = new SerializedObject(light);
                var targets = so.FindProperty("m_ApplyToSortingLayers");
                if (targets == null) continue;
                Undo.RecordObject(light, "Include lab sorting layers in global light");
                foreach (string layer in Layers)
                {
                    int id = SortingLayer.NameToID(layer);
                    bool found = false;
                    for (int j = 0; j < targets.arraySize; j++) found |= targets.GetArrayElementAtIndex(j).intValue == id;
                    if (!found) { int j = targets.arraySize++; targets.GetArrayElementAtIndex(j).intValue = id; }
                }
                so.ApplyModifiedProperties();
            }
            foreach (var pair in preserved)
                if (Map(root, "Platforms").GetTile(pair.Key) != pair.Value)
                    throw new InvalidOperationException("An original tile changed unexpectedly.");
            EditorSceneManager.MarkSceneDirty(root.scene);
            Validate();
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Undo.CollapseUndoOperations(group);
            Debug.Log($"Glimmer Grotto: preserved {preserved.Count} original Platforms cells. Generation is additive and repeatable. Scene is NOT automatically saved. Palette spelling correction is an asset rename, separate from scene Undo.");
            FrameLayout();
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    private static Dictionary<Vector3Int, TileBase>[] BuildPlans(RuleTile rule)
    {
        var background = new Dictionary<Vector3Int, TileBase>();
        var water = new Dictionary<Vector3Int, TileBase>();
        var terrain = new Dictionary<Vector3Int, TileBase>();
        var dark = TileAsset(11);
        var detail = TileAsset(12);
        foreach (var p in BackdropArea.allPositionsWithin)
            background[p] = (p.x * 17 + p.y * 7) % 13 == 0 ? detail : dark;
        // Flat left start, followed by step-up and step-down sections.
        Fill(terrain, rule, 0, -5, 7, -1);
        Fill(terrain, rule, 8, -5, 9, 0);
        Fill(terrain, rule, 10, -5, 11, 1);
        Fill(terrain, rule, 12, -5, 13, 0);
        // Four-cell water basin; its rock bottom is below the two water rows.
        Fill(terrain, rule, 14, -5, 17, -4);
        Fill(water, TileAsset(28), 14, -3, 17, -3);
        Fill(water, TileAsset(29), 14, -2, 17, -2);
        Fill(terrain, rule, 18, -5, 22, -1);
        // x = 23..25 remains an open dry gap, all the way down.
        Fill(terrain, rule, 26, -5, 29, -1);
        Fill(terrain, rule, 30, -5, 32, 0);
        Fill(terrain, rule, 33, -5, 39, -1);
        // Two-cell-thick ledges give the existing Rule Tile useful edge neighbours.
        Fill(terrain, rule, 5, 3, 8, 4);
        Fill(terrain, rule, 15, 2, 18, 3);
        Fill(terrain, rule, 23, 3, 27, 4);
        // A right-hand recess, open from the left, with a roof and back wall.
        Fill(terrain, rule, 33, 3, 39, 4);
        Fill(terrain, rule, 38, 0, 39, 2);
        // Broken cave ceiling; large headroom keeps the route readable.
        Fill(terrain, rule, 0, 11, 11, 12);
        Fill(terrain, rule, 9, 9, 11, 10);
        Fill(terrain, rule, 15, 11, 27, 12);
        Fill(terrain, rule, 31, 10, 39, 12);
        return new[] { background, water, terrain };
    }

    private static void Fill(Dictionary<Vector3Int, TileBase> cells, TileBase tile, int x0, int y0, int x1, int y1)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++) cells[new Vector3Int(x, y, 0)] = tile;
    }

    private static void EnsurePaletteName()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PalettePath)) return;
        string error = AssetDatabase.RenameAsset(OldPalettePath, "MainPalette");
        if (!string.IsNullOrEmpty(error)) throw new IOException(error);
        var prefab = PrefabUtility.LoadPrefabContents(PalettePath);
        try { prefab.name = "MainPalette"; PrefabUtility.SaveAsPrefabAsset(prefab, PalettePath); }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
    }

    private static void EnsureSortingLayers()
    {
        var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
        Undo.RegisterCompleteObjectUndo(settings, "Add lab sorting layers");
        var so = new SerializedObject(settings);
        var layers = so.FindProperty("m_SortingLayers");
        for (int n = 0; n < Layers.Length; n++)
        {
            if (SortingLayer.layers.Any(l => l.name == Layers[n])) continue;
            var used = new HashSet<int>();
            for (int j = 0; j < layers.arraySize; j++) used.Add(layers.GetArrayElementAtIndex(j).FindPropertyRelative("uniqueID").intValue);
            int id = 462001 + n;
            while (used.Contains(id)) id++;
            int index = layers.arraySize++;
            var item = layers.GetArrayElementAtIndex(index);
            item.FindPropertyRelative("name").stringValue = Layers[n];
            item.FindPropertyRelative("uniqueID").intValue = id;
            item.FindPropertyRelative("locked").boolValue = false;
            so.ApplyModifiedProperties();
        }
        if (!(SortingLayer.GetLayerValueFromName("Background") < SortingLayer.GetLayerValueFromName("Water") &&
              SortingLayer.GetLayerValueFromName("Water") < SortingLayer.GetLayerValueFromName("Platforms")))
            throw new InvalidOperationException("Sorting layers must be ordered Background, Water, Platforms in Tags and Layers.");
    }

    [MenuItem(Menu + "2. Validate Lab Layout")]
    public static void Validate()
    {
        var root = Root();
        if (root.name != "Tilemaps") throw new InvalidOperationException("Grid must be named Tilemaps.");
        Required<GameObject>(PalettePath);
        var plans = BuildPlans(Required<RuleTile>(RulePath));
        var sprites = new HashSet<Sprite>();
        for (int i = 0; i < Layers.Length; i++)
        {
            var map = Map(root, Layers[i]);
            if (!map || map.GetComponent<TilemapRenderer>().sortingLayerName != Layers[i])
                throw new InvalidOperationException("Missing tilemap or incorrect sorting layer: " + Layers[i]);
            foreach (var p in (i == 0 ? BackdropArea : TerrainArea).allPositionsWithin)
            {
                plans[i].TryGetValue(p, out var expected);
                if (map.GetTile(p) != expected) throw new InvalidOperationException($"Unexpected tile in {Layers[i]} at {p}.");
                if (expected && !map.GetSprite(p)) throw new InvalidOperationException($"Missing rendered sprite at {Layers[i]} {p}.");
                if (i == 2 && expected) sprites.Add(map.GetSprite(p));
            }
        }
        if (!(SortingLayer.GetLayerValueFromName("Background") < SortingLayer.GetLayerValueFromName("Water") &&
              SortingLayer.GetLayerValueFromName("Water") < SortingLayer.GetLayerValueFromName("Platforms")))
            throw new InvalidOperationException("Incorrect sorting order.");
        if (sprites.Count < 2) throw new InvalidOperationException("Rule Tile is not producing varied terrain sprites.");
        string report = $"Glimmer Grotto validation PASSED: Background={plans[0].Count}, Water={plans[1].Count}, generated Platforms={plans[2].Count}; {sprites.Count} distinct Rule Tile sprites. Dry gap x=23..25, water x=14..17, ledges and cave recess verified. Sorting: Background < Water < Platforms.";
        Directory.CreateDirectory("Library/GlimmerGrottoLab");
        File.WriteAllText("Library/GlimmerGrottoLab/Validation.txt", report);
        Debug.Log(report);
    }

    [MenuItem(Menu + "3. Frame Layout in Scene View")]
    public static void FrameLayout()
    {
        Selection.activeGameObject = Root();
        if (SceneView.lastActiveSceneView)
        {
            SceneView.lastActiveSceneView.in2DMode = true;
            SceneView.lastActiveSceneView.Frame(new Bounds(Root().transform.TransformPoint(new Vector3(20, 4, 0)), new Vector3(42, 20, 1)), false);
        }
    }

    [MenuItem(Menu + "4. Export Layout Preview")]
    public static void ExportPreview()
    {
        CheckEditMode();
        var go = new GameObject("Lab Preview Camera") { hideFlags = HideFlags.HideAndDontSave };
        var texture = new RenderTexture(1536, 640, 24);
        var pixels = new Texture2D(1536, 640, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            var camera = go.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 10.5f;
            camera.transform.position = Root().transform.TransformPoint(new Vector3(20, 4, -10));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.045f, 0.075f);
            camera.targetTexture = texture;
            camera.Render();
            RenderTexture.active = texture;
            pixels.ReadPixels(new Rect(0, 0, 1536, 640), 0, 0);
            pixels.Apply();
            Directory.CreateDirectory("Library/GlimmerGrottoLab");
            File.WriteAllBytes("Library/GlimmerGrottoLab/LayoutPreview.png", pixels.EncodeToPNG());
            Debug.Log("Lab preview: Library/GlimmerGrottoLab/LayoutPreview.png");
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(go);
            texture.Release();
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(pixels);
        }
    }
}
