using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Events;

/// <summary>
/// OBBのヒットボックス
/// グリッド登録は 8頂点(回転考慮)で複数セルに分配
/// 衝突判定はSAT
/// </summary>
public class HitboxOBB : MonoBehaviour
{
    [Header("ローカル空間でのサイズ(中心原点)")]
    [SerializeField] private Vector3 size = Vector3.one;
    [SerializeField] private UnityEvent<List<HitboxOBB>> _onHit;

    /// <summary>
    /// 衝突しているか
    /// </summary>
    public bool IsHitting { get; private set; }

    /// <summary>
    /// 衝突している他のHitbox
    /// </summary>
    public List<HitboxOBB> CollidingHitboxes { get; private set; } = new ();

    /// <summary> 現在占有しているセル群（8頂点から算出） </summary>
    public Vector3Int CurrentCell { get; private set; }

    // SAT用の小さな閾値
    private const float EPS = 1e-6f;


    private void Start()
    {
        if(GridSpaceManager.Instance == null)
        {
            GameObject gsm = new GameObject("--GridSpaceManager--");
            gsm.AddComponent<GridSpaceManager>();
        }
        UpdateGridCell();
    }

    private void OnDestroy()
    {
        UnregisterAllCell();
    }

    private void Update()
    {
        // 位置/回転/スケール変化に応じてセル再登録
        UpdateGridCell();

        //衝突状況を更新
        UpdateCollisionStatus();
    }

    //衝突状況の更新
    private void UpdateCollisionStatus()
    {
        //衝突状況をリセット
        CollidingHitboxes.Clear();
        bool isHitting = false;

        // 近傍のみ衝突チェック
        var neighbors = GridSpaceManager.Instance.GetNearby(this);
        foreach (var other in neighbors)
        {
            if (IntersectsOBB_SAT(this, other))
            {
                isHitting = true;
                CollidingHitboxes.Add(other);
            }
        }

        // 衝突時のコールバック
        if (isHitting)
        {
            _onHit?.Invoke(CollidingHitboxes);
        }

        IsHitting = isHitting;
    }

    // グリッド登録（8頂点→セル）
    private void UpdateGridCell()
    {
        UnregisterAllCell();

        Vector3Int newCell = GridSpaceManager.Instance.WorldToCell(transform.position);
        GridSpaceManager.Instance.RegisterToCell(newCell, this);

        CurrentCell = newCell;
    }

    private void UnregisterAllCell()
    {
        GridSpaceManager.Instance.UnregisterFromCell(CurrentCell, this);
    }

    /// <summary>
    /// SATによる衝突判定
    /// </summary>
    public static bool IntersectsOBB_SAT(HitboxOBB A, HitboxOBB B)
    {
        // 中心
        Vector3 cA = A.transform.position;
        Vector3 cB = B.transform.position;

        // A,Bの基底ベクトル（ワールド）
        Vector3[] a = GetAxes(A.transform); // right, up, forward（正規化）
        Vector3[] b = GetAxes(B.transform);

        // A,Bの半径（ワールド）※非一様スケール対応
        Vector3 eA = 0.5f * AbsVec3(Vector3.Scale(A.size, A.transform.lossyScale));
        Vector3 eB = 0.5f * AbsVec3(Vector3.Scale(B.size, B.transform.lossyScale));

        // 2中心ベクトル
        Vector3 t = cB - cA;

        // Aの3軸
        if (SeparatedOnAxis(t, a, b, eA, eB, a[0])) return false;
        if (SeparatedOnAxis(t, a, b, eA, eB, a[1])) return false;
        if (SeparatedOnAxis(t, a, b, eA, eB, a[2])) return false;

        // Bの3軸
        if (SeparatedOnAxis(t, a, b, eA, eB, b[0])) return false;
        if (SeparatedOnAxis(t, a, b, eA, eB, b[1])) return false;
        if (SeparatedOnAxis(t, a, b, eA, eB, b[2])) return false;

        // 外積9軸
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                Vector3 axis = Vector3.Cross(a[i], b[j]);
                float len2 = axis.sqrMagnitude;
                if (len2 < EPS) continue; // 平行に近い→分離軸として無効
                axis /= Mathf.Sqrt(len2); // 正規化
                if (SeparatedOnAxis(t, a, b, eA, eB, axis)) return false;
            }
        }

        // 全て重なっている場合衝突
        return true;
    }

    private static bool SeparatedOnAxis(
        Vector3 t, Vector3[] a, Vector3[] b, Vector3 eA, Vector3 eB, Vector3 axis)
    {
        // Aの投影半径
        float ra =
              eA.x * Mathf.Abs(Vector3.Dot(axis, a[0]))
            + eA.y * Mathf.Abs(Vector3.Dot(axis, a[1]))
            + eA.z * Mathf.Abs(Vector3.Dot(axis, a[2]));

        // Bの投影半径
        float rb =
              eB.x * Mathf.Abs(Vector3.Dot(axis, b[0]))
            + eB.y * Mathf.Abs(Vector3.Dot(axis, b[1]))
            + eB.z * Mathf.Abs(Vector3.Dot(axis, b[2]));

        // 中心差の投影
        float dist = Mathf.Abs(Vector3.Dot(t, axis));

        // 分離していたら true（= 非衝突）
        return dist > (ra + rb) + 1e-6f; // わずかに余裕
    }

    // 直方体の面に対しての法線ベクトル
    private static Vector3[] GetAxes(Transform tr)
    {
        Vector3 x = tr.right; x.Normalize();
        Vector3 y = tr.up; y.Normalize();
        Vector3 z = tr.forward; z.Normalize();
        return new[] { x, y, z };
    }

    private static Vector3 AbsVec3(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    // デバッグ描画
    private void OnDrawGizmos()
    {
        if(IsHitting)
        {
            Gizmos.color = Color.red;
        }
        else
        {
            Gizmos.color = Color.cyan;
        }

        var mat = Matrix4x4.TRS(transform.position, transform.rotation, transform.lossyScale);
        var old = Gizmos.matrix;
        Gizmos.matrix = mat;
        Gizmos.DrawWireCube(Vector3.zero, size);
        Gizmos.matrix = old;
    }
}
