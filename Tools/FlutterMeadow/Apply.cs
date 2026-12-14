// Run with Unity CLI script eval after meadow.py. Review changes before saving the scene.
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.Tilemaps;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

const string art = "Assets/_WingIt/Art/Environment/FlutterMeadow/";
const string ground = "Assets/_WingIt/Data/Tiles/CardboardGarden/Cardboard Terrain.asset";
const string groupName = "Flutter Meadow - Surface";
var scene = SceneManager.GetActiveScene();
if (Application.isPlaying || scene.path != "Assets/_WingIt/Scenes/Stages/Stage 1-1.unity" || scene.isDirty)
    throw new System.InvalidOperationException("Open the saved Stage 1-1 scene in Edit Mode first.");

var map = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Tilemap>())
    .Single(m => m.name == "Tilemap" && m.GetComponent<CompositeCollider2D>());
var tile = AssetDatabase.LoadAssetAtPath<TileBase>(ground);
var renderer = map.GetComponent<TilemapRenderer>();
var rows = File.ReadAllLines("Temp/FlutterMeadow.txt").Select(line => line.Split(' ')).ToList();
int floor = int.Parse(rows[0][1]), cell = int.Parse(rows[0][2]), ppu = int.Parse(rows[0][3]);
if (!tile || map.cellSize != new Vector3(cell/(float)ppu, cell/(float)ppu, 1))
    throw new System.InvalidOperationException("Unexpected terrain tile or grid size.");

var cells = new HashSet<Vector3Int>();
var parts = new Dictionary<string, Vector3>();
foreach (var row in rows.Skip(1))
{
    if (row[0] == "run")
    {
        int left = int.Parse(row[1]), width = int.Parse(row[2]), height = int.Parse(row[3]);
        for (int x = left; x < left + width; x++)
            for (int y = floor; y < floor + height; y++)
                cells.Add(new Vector3Int(x, y, 0));
    }
    else if (row[0] == "art")
        parts.Add(row[1], new Vector3(int.Parse(row[2]), int.Parse(row[3]), 0) / ppu);
}

var changes = new Dictionary<Vector3Int, TileBase>();
foreach (var p in map.cellBounds.allPositionsWithin)
{
    var existing = map.GetTile(p);
    if (!existing) continue;
    if (existing != tile) throw new System.InvalidOperationException("Unexpected tile at " + p);
    if (!cells.Contains(p)) changes.Add(p, null);
}
foreach (var p in cells) if (!map.HasTile(p)) changes.Add(p, tile);
if (cells.Count == 0 || parts.Count == 0) throw new System.IO.InvalidDataException();

var sprites = new Dictionary<string, Sprite>();
foreach (var stem in parts.Keys)
{
    string path = art + stem + ".png";
    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
    var texture = (TextureImporter)AssetImporter.GetAtPath(path);
    texture.textureType = TextureImporterType.Sprite;
    texture.spriteImportMode = SpriteImportMode.Single;
    texture.spritePixelsPerUnit = ppu;
    texture.alphaIsTransparency = true;
    texture.sRGBTexture = true;
    texture.mipmapEnabled = false;
    texture.wrapMode = TextureWrapMode.Clamp;
    texture.filterMode = FilterMode.Bilinear;
    texture.npotScale = TextureImporterNPOTScale.None;
    texture.maxTextureSize = 2048;
    texture.textureCompression = TextureImporterCompression.Uncompressed;
    var opts = new TextureImporterSettings();
    texture.ReadTextureSettings(opts);
    opts.spriteMeshType = SpriteMeshType.FullRect;
    opts.spriteGenerateFallbackPhysicsOutline = false;
    opts.spriteAlignment = (int)SpriteAlignment.BottomLeft;
    opts.spritePivot = Vector2.zero;
    texture.SetTextureSettings(opts);
    texture.SaveAndReimport();
    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
    if (!sprite || sprite.pivot != Vector2.zero || sprite.pixelsPerUnit != ppu)
        throw new System.InvalidOperationException("Unexpected sprite settings for " + stem);
    sprites.Add(stem, sprite);
}

Undo.IncrementCurrentGroup();
int undoGroup = Undo.GetCurrentGroup();
Undo.SetCurrentGroupName("Flutter Meadow terrain");
Undo.RegisterFullObjectHierarchyUndo(map.gameObject, "Update ground");
var root = map.transform.Find(groupName);
if (!root)
{
    root = new GameObject(groupName).transform;
    Undo.RegisterCreatedObjectUndo(root.gameObject, "Add ground art");
    root.SetParent(map.transform, false);
}
foreach (var part in parts)
{
    var obj = root.Find(part.Key);
    if (!obj)
    {
        obj = new GameObject(part.Key, typeof(SpriteRenderer)).transform;
        Undo.RegisterCreatedObjectUndo(obj.gameObject, "Add ground panel");
        obj.SetParent(root, false);
    }
    obj.localPosition = part.Value;
    obj.gameObject.SetActive(true);
    var sr = obj.GetComponent<SpriteRenderer>();
    sr.sprite = sprites[part.Key];
    sr.sharedMaterial = renderer.sharedMaterial;
    sr.sortingLayerID = renderer.sortingLayerID;
    sr.sortingOrder = renderer.sortingOrder;
}
foreach (Transform obj in root)
    if (!parts.ContainsKey(obj.name) && obj.TryGetComponent<SpriteRenderer>(out var old)
        && old.sprite && AssetDatabase.GetAssetPath(old.sprite).StartsWith(art))
        obj.gameObject.SetActive(false);

renderer.enabled = false;
var keys = changes.Keys.ToArray();
if (keys.Length != 0) map.SetTiles(keys, keys.Select(p => changes[p]).ToArray());
map.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
Physics2D.SyncTransforms();
Undo.CollapseUndoOperations(undoGroup);
EditorSceneManager.MarkSceneDirty(scene);
return new { panels = parts.Count, changedCells = keys.Length, tiles = cells.Count,
    outlines = map.GetComponent<CompositeCollider2D>().pathCount };
