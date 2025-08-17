using UnityEngine;
using System.Collections.Generic;

public class GridSpaceManager : MonoBehaviour
{
    public static GridSpaceManager Instance;
    private float _cellSize = 10f;

    // 各セルに含まれる OBB ヒットボックスの集合
    private readonly Dictionary<Vector3Int, List<HitboxOBB>> _grid = new();

    /// <summary>
    /// 各グリッド内の当たり判定を要素とする
    /// </summary>
    public Dictionary<Vector3Int, List<HitboxOBB>> Grid { get => _grid; }

    private void Awake()
    {
        Instance = this;
    }

    public Vector3Int WorldToCell(Vector3 worldPos)
    {
        return new Vector3Int(
            Mathf.FloorToInt(worldPos.x / _cellSize),
            Mathf.FloorToInt(worldPos.y / _cellSize),
            Mathf.FloorToInt(worldPos.z / _cellSize)
        );
    }

    public void RegisterToCell(Vector3Int cell, HitboxOBB hb)
    {
        if (!_grid.TryGetValue(cell, out var set))
        {
            set = new List<HitboxOBB>();
            _grid[cell] = set;
        }
        set.Add(hb);
    }

    public void UnregisterFromCell(Vector3Int cell, HitboxOBB hb)
    {
        if (_grid.TryGetValue(cell, out var set))
        {
            set.Remove(hb);
            if (set.Count == 0) _grid.Remove(cell);
        }
    }

    /// <summary>
    /// 対象が占有するすべてのセルとその近傍(±1)から候補を収集
    /// </summary>
    public List<HitboxOBB> GetNearby(HitboxOBB target)
    {
        var result = new List<HitboxOBB>();
        Vector3Int targetCell = target.CurrentCell;

        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    var cell = new Vector3Int(targetCell.x + dx, targetCell.y + dy, targetCell.z + dz);
                    if (_grid.TryGetValue(cell, out var set))
                    {
                        foreach (var hb in set)
                        {
                            if (hb != target) result.Add(hb);
                        }
                    }
                }
        return new List<HitboxOBB>(result);
    }

    private void OnDrawGizmos()
    {
        foreach (var kvp in _grid)
        {
            Vector3Int cell = kvp.Key;
            Vector3 center = new Vector3(
                (cell.x + 0.5f) * _cellSize,
                (cell.y + 0.5f) * _cellSize,
                (cell.z + 0.5f) * _cellSize
            );

            // セルの枠
            Gizmos.color = new Color(0f, 1f, 0f, 0.2f);
            Gizmos.DrawWireCube(center, Vector3.one * _cellSize);

            //周辺セル(衝突検出範囲)の枠
            Gizmos.color = new Color(1f, 0f, 1f, 0.2f);
            Gizmos.DrawWireCube(center, Vector3.one * _cellSize * 3);
        }
    }
}
