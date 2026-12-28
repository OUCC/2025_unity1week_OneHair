using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class GoldenHairTools
{
    const string PrefabPath = "Assets/Prefabs/GoldenHair.prefab";
    static bool scheduled;

    static GoldenHairTools()
    {
        EditorApplication.hierarchyChanged += ScheduleIds;
        EditorSceneManager.sceneOpened += (_, _) => ScheduleMigration();
        EditorApplication.delayCall += ScheduleMigration;
        ScheduleIds();
    }

    static void ScheduleMigration()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "GameScene" || !scene.isLoaded || scene.isDirty) return;
        if (Object.FindFirstObjectByType<GoldenHairPlacement>(FindObjectsInactive.Include)) return;
        if (!Object.FindFirstObjectByType<GoldenHairChallenge>(FindObjectsInactive.Include)) return;
        MigrateScene(false);
    }

    static void ScheduleIds()
    {
        if (scheduled || EditorApplication.isPlayingOrWillChangePlaymode) return;
        scheduled = true;
        EditorApplication.delayCall += RepairIds;
    }

    static void RepairIds()
    {
        scheduled = false;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var ids = new HashSet<string>();
        foreach (var hair in Object.FindObjectsByType<GoldenHairPlacement>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
        {
            if (EditorUtility.IsPersistent(hair) || !hair.gameObject.scene.IsValid()) continue;
            if (!string.IsNullOrEmpty(hair.Id) && ids.Add(hair.Id)) continue;
            Undo.RecordObject(hair, "GoldenHair ID");
            hair.RegenerateId();
            PrefabUtility.RecordPrefabInstancePropertyModifications(hair);
            EditorUtility.SetDirty(hair);
            EditorSceneManager.MarkSceneDirty(hair.gameObject.scene);
            ids.Add(hair.Id);
        }
    }

    [MenuItem("GameObject/GoldenHair", false, 20)]
    static void Create()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (!prefab) return;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        GameObjectUtility.SetParentAndAlign(go, Selection.activeGameObject);
        Undo.RegisterCreatedObjectUndo(go, "Create GoldenHair");
        Selection.activeGameObject = go;
        ScheduleIds();
    }

    // 旧自動配置を編集可能なシーンオブジェクトに移行する。
    static readonly (string id, float x, float y)[] spots =
    {
        ("intro", 4.2f, 1.2f), ("sign2", 36.6f, 1.6f), ("sign3", 52.2f, 2.1f),
        ("stage_1_cp_01", 1.4f, 1.1f), ("stage_1_cp_02", 1, 1.6f),
        ("stage_1_cp_03", 1.6f, 1), ("stage_1_cp_04", -1.4f, 1.4f),
        ("stage_1_cp_05", -1.7f, 1), ("stage_1_cp_06", -1.5f, 1.2f),
        ("stage_2_cp_01", -1.7f, 1), ("stage_2_cp_02", -1.2f, 1.6f),
        ("stage_2_cp_03", -1.8f, .9f), ("stage_2_cp_04", -1.6f, 1.1f),
        ("stage_3_cp_01", 1.4f, 1.2f), ("stage_3_cp_02", -1.5f, 1.2f),
        ("stage_3_cp_03", 1.2f, 1.5f), ("stage_3_cp_04", -.9f, 1.8f),
        ("stage_3_cp_05", -1.4f, 1.3f), ("stage_3_cp_06", 1.3f, 1.4f),
        ("stage_3_cp_07", -1.5f, 1), ("stage_3_cp_08", 1.1f, 1.6f),
        ("stage_3_cp_09", 1.5f, 1.2f),
        ("stage_4_cp_02", 1.7f, .9f), ("stage_4_cp_03", .8f, 1.8f),
        ("stage_4_cp_04", 1.3f, 1.4f), ("stage_4_cp_05", -1.6f, .9f),
        ("stage_4_cp_06", -1.4f, 1.3f), ("stage_4_cp_07", -1.7f, 1),
        ("stage_4_cp_08", 1.6f, 1.1f), ("stage_4_cp_09", -1, 1.6f),
        ("stage_4_cp_10", .9f, 1.7f), ("summit", -92.2f, 704.2f)
    };

    [MenuItem("Tools/GoldenHair/旧配置をシーンに移行")]
    public static void Migrate() => MigrateScene(true);

    static void MigrateScene(bool save)
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "GameScene") throw new System.InvalidOperationException("Open GameScene first.");
        if (Object.FindObjectsByType<GoldenHairPlacement>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length != 0)
            throw new System.InvalidOperationException("GoldenHair already exists.");
        var manager = Object.FindFirstObjectByType<GoldenHairChallenge>(FindObjectsInactive.Include);
        if (!manager || !manager.Strand) throw new System.InvalidOperationException("GoldenHairChallenge or sprite missing.");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (!prefab)
        {
            var template = new GameObject("GoldenHair");
            template.AddComponent<SpriteRenderer>().sprite = manager.Strand;
            template.GetComponent<SpriteRenderer>().sortingOrder = 8;
            template.AddComponent<GoldenHairPlacement>();
            template.transform.localScale = Vector3.one * (.94f / manager.Strand.bounds.size.y);
            prefab = PrefabUtility.SaveAsPrefabAsset(template, PrefabPath);
            Object.DestroyImmediate(template);
        }
        var anchors = new Dictionary<string, Vector2>();
        foreach (var cp in Object.FindObjectsByType<CheckPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            anchors[cp.PointId] = cp.transform.position;
        foreach (var spot in spots)
            if (spot.id.StartsWith("stage_") && !anchors.ContainsKey(spot.id))
                throw new System.InvalidOperationException("Missing checkpoint: " + spot.id);
        var root = new GameObject("GoldenHair");
        foreach (var spot in spots)
        {
            Vector2 center = new Vector2(spot.x, spot.y);
            if (spot.id.StartsWith("stage_"))
            {
                if (!anchors.TryGetValue(spot.id, out var origin))
                    throw new System.InvalidOperationException("Missing checkpoint: " + spot.id);
                center = OpenSpot(origin, center);
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            go.transform.SetParent(root.transform, false);
            go.name = spot.id;
            var sprite = go.GetComponent<SpriteRenderer>().sprite;
            go.transform.position = (Vector3)center - go.transform.TransformVector(sprite.bounds.center);
            go.GetComponent<GoldenHairPlacement>().SetLegacyId(spot.id);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.GetComponent<GoldenHairPlacement>());
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (save) EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    static Vector2 OpenSpot(Vector2 origin, Vector2 offset)
    {
        var filter = new ContactFilter2D { useTriggers = false };
        var hits = new RaycastHit2D[8];
        foreach (var delta in new[] { offset, new Vector2(-offset.x, offset.y), Vector2.up * 1.8f })
        {
            int count = Physics2D.CircleCast(origin, .3f, delta.normalized, filter, hits, delta.magnitude);
            bool blocked = false;
            for (int i = 0; i < count; i++)
                if (!hits[i].collider.GetComponentInParent<Player>()) blocked = true;
            if (!blocked) return origin + delta;
        }
        return origin + Vector2.up * 1.25f;
    }
}
