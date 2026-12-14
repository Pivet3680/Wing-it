using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

[CustomGridBrush(hideAssetInstances: false, hideDefaultInstance: true,
    defaultBrush: false, defaultName: "Grass Cardboard Brush")]
public sealed class CardboardGardenBrush : GridBrush
{
    [SerializeField] private TileBase _terrain;
    [SerializeField] private TileBase[] _flowers;
    [SerializeField] private TileBase[] _leaves;
    [SerializeField] private int _seed = 4723;

    public override void Paint(GridLayout grid, GameObject target, Vector3Int position)
    {
        if (!TryPaint(target, new BoundsInt(position, Vector3Int.one), _terrain))
            base.Paint(grid, target, position);
    }

    public override void Erase(GridLayout grid, GameObject target, Vector3Int position)
    {
        if (!TryPaint(target, new BoundsInt(position, Vector3Int.one), null))
            base.Erase(grid, target, position);
    }

    public override void BoxFill(GridLayout grid, GameObject target, BoundsInt bounds)
    {
        if (!TryPaint(target, bounds, _terrain))
            base.BoxFill(grid, target, bounds);
    }

    public override void BoxErase(GridLayout grid, GameObject target, BoundsInt bounds)
    {
        if (!TryPaint(target, bounds, null))
            base.BoxErase(grid, target, bounds);
    }

    private bool TryPaint(GameObject target, BoundsInt bounds, TileBase paint)
    {
        if (_terrain == null || target == null || target.name != "Terrain" ||
            !target.TryGetComponent(out Tilemap terrain) || target.transform.parent == null)
            return false;

        var detailLayer = target.transform.parent.Find("Generated Details");
        if (detailLayer == null || !detailLayer.TryGetComponent(out Tilemap details))
            return false;

        Undo.RegisterCompleteObjectUndo(new Object[] { terrain, details }, "Paint Grass Cardboard");
        foreach (var position in bounds.allPositionsWithin)
            terrain.SetTile(position, paint);

        RefreshDecorations(terrain, details);
        EditorUtility.SetDirty(terrain);
        EditorUtility.SetDirty(details);
        return true;
    }

    public void RefreshDecorations(Tilemap terrain, Tilemap details)
    {
        details.ClearAllTiles();
        terrain.CompressBounds();
        foreach (var cell in terrain.cellBounds.allPositionsWithin)
        {
            if (!IsTop(terrain, cell) || IsTop(terrain, cell + Vector3Int.left))
                continue;

            int length = 1;
            while (IsTop(terrain, cell + Vector3Int.right * length))
                length++;

            for (int i = 1; i < length - 1; i++)
            {
                var position = cell + Vector3Int.right * i;
                uint score = Hash(position, 0);
                if (IsFlower(position, i, length))
                {
                    SetDetail(details, position, _flowers, score);
                    continue;
                }

                if (score % 100 < 20 && !IsFlower(position + Vector3Int.left, i - 1, length) &&
                    !IsFlower(position + Vector3Int.right, i + 1, length))
                    SetDetail(details, position, _leaves, score);
            }
        }
    }

    private bool IsTop(Tilemap terrain, Vector3Int cell) =>
        terrain.GetTile(cell) == _terrain && !terrain.HasTile(cell + Vector3Int.up);

    private bool IsFlower(Vector3Int position, int index, int runLength)
    {
        if (runLength < 6 || index < 2 || index >= runLength - 2)
            return false;

        uint priority = Hash(position, 1);
        if (priority % 100 >= 28)
            return false;

        // Compare nearby candidates by cell so extending a ledge only changes its ends.
        for (int offset = -3; offset <= 3; offset++)
        {
            if (offset == 0 || index + offset < 2 || index + offset >= runLength - 2)
                continue;

            uint other = Hash(position + Vector3Int.right * offset, 1);
            if (other % 100 < 28 && (other < priority || (other == priority && offset < 0)))
                return false;
        }

        return true;
    }

    private void SetDetail(Tilemap details, Vector3Int ground, TileBase[] variants, uint score)
    {
        if (variants == null || variants.Length == 0)
            return;

        var position = ground + Vector3Int.up;
        var tile = variants[score % (uint)variants.Length];
        float x = ((Hash(ground, 2) % 101) / 100f - 0.5f) * 0.24f;
        float scale = 0.78f + Hash(ground, 3) % 31 / 100f;
        float flip = (score & 1) == 0 ? 1f : -1f;
        var transform = Matrix4x4.TRS(new Vector3(x, -0.085f, 0f),
            Quaternion.identity, new Vector3(scale * flip, scale, 1f));
        details.SetTile(new TileChangeData(position, tile, Color.white, transform), true);
    }

    private uint Hash(Vector3Int position, uint salt)
    {
        unchecked
        {
            uint value = (uint)position.x * 0x9E3779B1u ^ (uint)position.y * 0x85EBCA77u ^
                (uint)_seed ^ salt * 0xC2B2AE3Du;
            value = (value ^ (value >> 16)) * 0x7FEB352Du;
            value = (value ^ (value >> 15)) * 0x846CA68Bu;
            return value ^ (value >> 16);
        }
    }
}
