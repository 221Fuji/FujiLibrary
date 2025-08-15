using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using Unity.VisualScripting;

public class GridSpaceObserver : EditorWindow
{
    [MenuItem("Tools/GridSpaceObserver")]
    public static void Open() => GetWindow<GridSpaceObserver>();

    private Vector2 _scroll;

    private void OnEnable()
    {
        // リアルタイム更新
        EditorApplication.update += Repaint;
    }

    private void OnDisable()
    {
        EditorApplication.update -= Repaint;
    }

    private void OnGUI()
    {
        if (GridSpaceManager.Instance == null)
        {
            EditorGUILayout.HelpBox("シーンに GridSpaceManager が見つかりません", MessageType.Warning);
            return;
        }

        var grid = GridSpaceManager.Instance.Grid;
        if (grid == null || grid.Count == 0)
        {
            EditorGUILayout.LabelField("セルは空です");
            return;
        }

        EditorGUILayout.LabelField($"セル数: {grid.Count}");
        EditorGUILayout.Space();

        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        foreach (var kvp in grid)
        {
            var cellPos = kvp.Key;
            var set = kvp.Value;

            using (new EditorGUILayout.VerticalScope("box"))
            {
                EditorGUILayout.LabelField($"Cell: {cellPos}  ({set.Count} objects)");

                foreach (var hb in set)
                {
                    if (hb == null) continue;

                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField($" - {hb.name}");
                    if (GUILayout.Button("Ping", GUILayout.Width(50)))
                    {
                        EditorGUIUtility.PingObject(hb.gameObject);
                        Selection.activeObject = hb.gameObject;
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }

        }
        EditorGUILayout.EndScrollView();
    }
}
