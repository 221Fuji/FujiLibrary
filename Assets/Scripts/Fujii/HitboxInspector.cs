using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(HitboxOBB))]
public class HitboxInspector : Editor
{
    private HitboxOBB _hitbox;

    private void OnEnable()
    {
        _hitbox = (HitboxOBB)target;
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Nearby Hitbox");
        var neighbors = GridSpaceManager.Instance.GetNearby(_hitbox);
        foreach (var neighbor in neighbors) 
        {
            using (new EditorGUILayout.VerticalScope("box"))
            {
                EditorGUILayout.LabelField(neighbor.gameObject.name);
                if(_hitbox.CollidingHitboxes.Contains(neighbor))
                {
                    EditorGUILayout.LabelField("è’ìÀíÜ");
                }
                if (GUILayout.Button("Ping", GUILayout.Width(50)))
                {
                    EditorGUIUtility.PingObject(neighbor.gameObject);
                    Selection.activeObject = neighbor.gameObject;
                }
            }
        }
    }
}
