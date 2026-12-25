#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using UnityEngine.Rendering;

public static class WindTowerBuilder
{
    const string Folder="Assets/Scripts/Gimics/WindTower";
    [System.Serializable] class Plan { public Part[] items; }
    [System.Serializable] class Part
    {
        public string kind, art, color;
        public int row, order;
        public float x,y,w,h,angle,value;
    }
    static readonly Dictionary<string,Sprite> icons = new Dictionary<string,Sprite>();
    static Material unlit;
    static int layer, sorting, order;
    static Transform[] levels;
    static GameObject[] puzzles;
    static WindTowerLanding finalPad;
    static SpriteRenderer finishSign;
    static PhysicsMaterial2D grip;

    [MenuItem("Tools/Gimics/Build Vertical Tower")]
    static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var layout=AssetDatabase.LoadAssetAtPath<TextAsset>(Folder+"/Tower.json");
        if (!layout) { Debug.LogError("Assets/Scripts/Gimics/WindTower/Tower.json が必要です。"); return; }
        var plan=JsonUtility.FromJson<Plan>(layout.text);
        if (plan==null || plan.items==null || plan.items.Length==0) return;
        var player=Object.FindFirstObjectByType<Player>();
        var chosen=Selection.activeGameObject;
        Renderer reference=chosen && chosen.scene.IsValid() ? chosen.GetComponent<Renderer>() : null;
        if (!(reference is SpriteRenderer) && !(reference is UnityEngine.Tilemaps.TilemapRenderer))
            reference=player ? player.GetComponentInChildren<SpriteRenderer>() : null;
        var group=reference ? reference.GetComponentInParent<SortingGroup>() : null;
        sorting=group && group.enabled ? group.sortingLayerID : reference ? reference.sortingLayerID : 0;
        order=group && group.enabled ? group.sortingOrder : reference ? reference.sortingOrder : 0;
        order=Mathf.Clamp(order,-32750,32750);
        layer=reference ? reference.gameObject.layer : 0;
        Vector3 origin=Vector3.zero;
        if (player)
        {
            var feet=player.transform.position.y-.5f;
            foreach (var c in player.GetComponentsInChildren<Collider2D>())
                if (c.enabled && !c.isTrigger && c.attachedRigidbody==player.GetComponent<Rigidbody2D>())
                { feet=c.bounds.min.y; break; }
            origin=new Vector3(player.transform.position.x-50,feet-.85f,player.transform.position.z);
        }
        var shader=GraphicsSettings.currentRenderPipeline!=null ?
            Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") : null;
        if (!shader || !shader.isSupported) shader=Shader.Find("Sprites/Default");
        if (!shader || !shader.isSupported) { Debug.LogError("Sprite 用 Shader が見つかりません。"); return; }
        icons.Clear();
        foreach (var p in plan.items)
            if (!icons.ContainsKey(p.art)) icons.Add(p.art,Import(p.art));
        string outDir=AssetDatabase.GenerateUniqueAssetPath(Folder+"/Built");
        AssetDatabase.CreateFolder(Folder,System.IO.Path.GetFileName(outDir));
        unlit=new Material(shader);
        AssetDatabase.CreateAsset(unlit,outDir+"/Tower.mat");
        grip=new PhysicsMaterial2D("Belt") {friction=.02f,bounciness=0};
        AssetDatabase.CreateAsset(grip,outDir+"/Belt.physicsMaterial2D");
        var root=new GameObject("Vertical Tower");
        try
        {
            root.AddComponent<WindTowerStage>();
            levels=new Transform[26];
            puzzles=new GameObject[26];
            finalPad=null; finishSign=null;
            for (int i=1;i<=25;i++)
            {
                levels[i]=Child(root.transform,"Flight "+i.ToString("00")).transform;
                levels[i].localPosition=new Vector3(0,.8f+(i-1)*9.9f,0);
            }
            foreach (var p in plan.items) Make(p);
            if (!finalPad || !finishSign) throw new System.Exception("ゴール情報がありません。");
            finalPad.flag=finishSign;
            var result=PrefabUtility.SaveAsPrefabAsset(root,outDir+"/VerticalTower.prefab",out bool ok);
            if (!ok || !result) throw new System.Exception("Prefab 保存失敗");
            Verify(result,plan.items.Length);
            AssetDatabase.SaveAssets();
            if (!Object.FindFirstObjectByType<WindTowerStage>())
            {
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(result);
                instance.transform.position=origin;
                Undo.RegisterCreatedObjectUndo(instance,"Place Wind Tower");
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                Selection.activeGameObject=instance;
                Debug.Log("風巻きの塔を配置しました。開始足場はローカル (50, 0.8)。シーンを保存してください。",instance);
            }
            else Debug.Log("既存の塔を維持しました。生成先 "+outDir,result);
        }
        finally { Object.DestroyImmediate(root); }
    }

    static Sprite Import(string key)
    {
        string path=Folder+"/Art/"+key+".png";
        var imp=AssetImporter.GetAtPath(path) as TextureImporter;
        if (!imp) throw new System.Exception("Missing "+path);
        imp.textureType=TextureImporterType.Sprite;
        imp.spriteImportMode=SpriteImportMode.Single;
        imp.spritePixelsPerUnit=64;
        imp.alphaIsTransparency=true;
        imp.mipmapEnabled=false;
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        imp.wrapMode=TextureWrapMode.Clamp;
        var settings=new TextureImporterSettings();
        imp.ReadTextureSettings(settings);
        settings.spriteMeshType=SpriteMeshType.FullRect;
        settings.spriteAlignment=(int)SpriteAlignment.Center;
        imp.SetTextureSettings(settings);
        imp.SaveAndReimport();
        foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            if (asset is Sprite s && s.bounds.size.x>0 && s.bounds.size.y>0) return s;
        throw new System.Exception("Sprite を読み込めません "+path);
    }

    static GameObject Child(Transform parent,string name)
    {
        var obj=new GameObject(name);
        obj.transform.SetParent(parent,false);
        return obj;
    }

    static void Set(Object target,string field,object value)
    {
        var so=new SerializedObject(target);
        var p=so.FindProperty(field);
        if (p==null) throw new System.Exception(target.GetType().Name+"."+field+" がありません。V2 版を確認してください。");
        if (value is float number) p.floatValue=number;
        else if (value is bool toggle) p.boolValue=toggle;
        else if (value is Vector2 offset) p.vector2Value=offset;
        else if (value is int option) p.enumValueIndex=option;
        else throw new System.Exception("Invalid property "+field);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Make(Part p)
    {
        Transform parent=levels[p.row];
        if (p.kind=="gate")
        {
            var puzzle=Child(parent,"Hatch puzzle");
            puzzles[p.row]=puzzle;
            var control=puzzle.AddComponent<TimedGateController>();
            Set(control,"timeLimit",p.value);
            Set(control,"activation",0);
        }
        if (p.kind=="button" || p.kind=="gate") parent=puzzles[p.row].transform;
        var part=Child(parent,p.kind+" "+parent.childCount.ToString("00"));
        part.transform.position=new Vector3(p.x,p.y,0);
        var visual=p.kind=="art" ? part : Child(part.transform,"Visual");
        visual.layer=layer;
        var sr=visual.AddComponent<SpriteRenderer>();
        sr.sprite=icons[p.art];
        sr.sharedMaterial=unlit;
        sr.sortingLayerID=sorting;
        sr.sortingOrder=order+p.order;
        if (ColorUtility.TryParseHtmlString("#"+p.color,out var tint)) sr.color=tint;
        Vector3 size=sr.sprite.bounds.size;
        visual.transform.localScale=new Vector3(p.w/size.x,p.h/size.y,1);
        visual.transform.localRotation=Quaternion.Euler(0,0,p.angle);
        if (p.art=="summit") finishSign=sr;
        if (p.kind=="art") return;
        if (p.kind=="timer")
        {
            var puzzle=puzzles[p.row];
            var buttons=puzzle.GetComponentsInChildren<HairButton>();
            var timer=puzzle.AddComponent<WindTowerTimer>();
            timer.first=buttons[0].GetComponentInChildren<SpriteRenderer>();
            timer.second=buttons[1].GetComponentInChildren<SpriteRenderer>();
            timer.fill=sr;
            timer.seconds=p.value;
            return;
        }
        if (p.kind=="gear")
        {
            // 保持点が親 Rigidbody2D に接続されるよう当たり判定も親に置く。
            var body=part.AddComponent<Rigidbody2D>();
            body.bodyType=RigidbodyType2D.Kinematic;
            body.interpolation=RigidbodyInterpolation2D.Interpolate;
            var poly=part.AddComponent<PolygonCollider2D>();
            var points=new Vector2[48];
            for (int i=0;i<48;i++)
            {
                float t=(i/4)*Mathf.PI/6 + new float[]{-.15f,-.09f,.09f,.15f}[i%4];
                float radius=p.w*((i%4==1 || i%4==2) ? .483f : .395f);
                points[i]=new Vector2(Mathf.Cos(t),Mathf.Sin(t))*radius;
            }
            poly.points=points;
            var rot=part.AddComponent<RotatingGear>();
            Set(rot,"rotationSpeed",Mathf.Abs(p.value));
            Set(rot,"clockwise",p.value<0);
            return;
        }
        var box=part.AddComponent<BoxCollider2D>();
        box.size=new Vector2(p.w,p.h);
        switch (p.kind)
        {
            case "step": case "landing": case "finish": case "belt":
                var platform=part.AddComponent<PlatformEffector2D>();
                platform.useOneWay=true;
                platform.useOneWayGrouping=true;
                platform.surfaceArc=160;
                platform.useSideFriction=false;
                box.usedByEffector=true;
                if (p.kind=="landing" || p.kind=="finish")
                {
                    var pad=part.AddComponent<WindTowerLanding>();
                    if (p.kind=="finish") { finalPad=pad; pad.summit=true; }
                }
                if (p.kind=="belt")
                {
                    box.sharedMaterial=grip;
                    var belt=part.AddComponent<ConveyorBelt>();
                    Set(belt,"speed",p.value);
                    Set(belt,"acceleration",32f);
                }
                break;
            case "button":
                part.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Static;
                part.AddComponent<HairButton>();
                break;
            case "gate":
                part.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Kinematic;
                var door=part.AddComponent<Gate>();
                Set(door,"speed",8f);
                Set(door,"openOffset",new Vector2(p.x>50 ? -8.2f : 8.2f,0));
                break;
        }
    }

    static void Verify(GameObject prefab,int count)
    {
        var all=prefab.GetComponentsInChildren<SpriteRenderer>(true);
        if (all.Length!=count || prefab.GetComponentsInChildren<WindTowerTimer>().Length!=12 || prefab.GetComponentsInChildren<WindTowerLanding>().Length!=25 ||
            prefab.GetComponentsInChildren<Gate>().Length!=21 ||
            prefab.GetComponentsInChildren<HairButton>().Length!=33 ||
            prefab.GetComponentsInChildren<RotatingGear>().Length!=34 ||
            prefab.GetComponentsInChildren<ConveyorBelt>().Length!=24)
            throw new System.Exception("部品数が一致しません。");
        foreach(var r in all)
            if (!r.sprite || !r.sharedMaterial) throw new System.Exception("描画データ不足 "+r.name);
    }
}
#endif
