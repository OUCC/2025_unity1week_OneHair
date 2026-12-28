#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using UnityEngine.U2D;
public static class ApprovedBuilder
{
    const string Folder="Assets/Scripts/Gimics";
    static Transform root, parent; static ApprovedLock entryLock; static Material mat; static SpriteShape profile; static int sorting, order, layer;
    static Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
    [MenuItem("Tools/Gimics/Build Approved Tower")]
    static void Build(){
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        if(Object.FindFirstObjectByType<ApprovedRoute>()){Debug.LogWarning("Approved Tower already exists. Remove it manually before rebuilding.");return;}
        var player=Object.FindFirstObjectByType<Player>();
        var reference=player?player.GetComponentInChildren<SpriteRenderer>():null;
        sorting=reference?reference.sortingLayerID:0; order=reference?reference.sortingOrder:0; layer=reference?reference.gameObject.layer:0;
        var shader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"); if(!shader) shader=Shader.Find("Sprites/Default");
        if(!shader){Debug.LogError("Sprite shader missing");return;}
        var dir=AssetDatabase.GenerateUniqueAssetPath(Folder+"/Built"); AssetDatabase.CreateFolder(Folder,System.IO.Path.GetFileName(dir));
        mat=new Material(shader); AssetDatabase.CreateAsset(mat,dir+"/Tower.mat");
        sprites.Clear(); foreach(var key in new[]{"solid","button","shutter","belt","arrow","cog12","cog16","cog24","cog28"}) Import(key);
        profile=ScriptableObject.CreateInstance<SpriteShape>(); profile.fillTexture=sprites["solid"].texture; AssetDatabase.CreateAsset(profile,dir+"/Terrain.asset");
        root=new GameObject("Approved Tower").transform; root.gameObject.AddComponent<ApprovedRoute>();
        try{
            entryLock=null; parent=Child(root,"02 Gates",0,0); Locks();
            parent=Child(root,"03 Conveyors",0,0); Belts();
            parent=Child(root,"04 Gears",0,0); Wheels();
            parent=Child(root,"05 Summit",0,0); Summit();
            parent=Child(root,"RecoveryItemPoints",0,0);
            float[,] points={{60,25.8f},{45,49.8f},{50,75.8f},{51,99.8f},{45,140.8f},{44,178.8f},{42,210.8f}};
            for(int i=0;i<7;i++) Child(parent,"H0"+(i+1),points[i,0],points[i,1]).gameObject.AddComponent<RecoveryPoint>();
            var prefab=PrefabUtility.SaveAsPrefabAsset(root.gameObject,dir+"/ApprovedTower.prefab"); if(!prefab) throw new System.Exception("Prefab save failed");
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab); Undo.RegisterCreatedObjectUndo(instance,"Place Approved Tower"); Selection.activeGameObject=instance;
            AssetDatabase.SaveAssets(); Debug.Log("Approved Tower created at world origin. Start near (45,2). Save scene after checking placement.",instance);
        }finally{Object.DestroyImmediate(root.gameObject);}
    }
    static void Import(string key){var path=Folder+"/Art/"+key+".png"; var t=(TextureImporter)AssetImporter.GetAtPath(path); t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=64;t.mipmapEnabled=false;t.SaveAndReimport();foreach(var a in AssetDatabase.LoadAllAssetsAtPath(path)) if(a is Sprite sp){sprites[key]=sp;return;}throw new System.Exception("Sprite import failed: "+path);}
    static Transform Child(Transform p,string n,float x,float y){var g=new GameObject(n);g.layer=layer;g.transform.SetParent(p,false);g.transform.localPosition=new Vector3(x,y,0);return g.transform;}
    static SpriteRenderer Paint(Transform p,string key,float w,float h,Color color){var a=Child(p,"Art",0,0);var r=a.gameObject.AddComponent<SpriteRenderer>();r.sprite=sprites[key];r.sharedMaterial=mat;r.sortingLayerID=sorting;r.sortingOrder=order;r.color=color;var s=r.sprite.bounds.size;a.localScale=new Vector3(w/s.x,h/s.y,1);return r;}
    static Transform Rock(float x,float y,float w,float h,float angle=0){var t=Child(parent,"Terrain",x,y);t.localRotation=Quaternion.Euler(0,0,angle);var c=t.gameObject.AddComponent<SpriteShapeController>();c.spriteShape=profile;var s=c.spline;s.Clear();var pts=new Vector2[]{new Vector2(-w/2,-h/2),new Vector2(-w/2,h/2),new Vector2(w/2,h/2),new Vector2(w/2,-h/2)};for(int i=0;i<4;i++)s.InsertPointAt(i,pts[i]);s.isOpenEnded=false;var poly=t.gameObject.AddComponent<PolygonCollider2D>();poly.points=pts;c.autoUpdateCollider=false;var r=t.GetComponent<SpriteShapeRenderer>();r.enabled=false;Paint(t,"solid",w,h,new Color(.48f,.55f,.61f));return t;}
    static Rigidbody2D Body(Transform t,bool moving){var b=t.gameObject.AddComponent<Rigidbody2D>();b.bodyType=moving?RigidbodyType2D.Kinematic:RigidbodyType2D.Static;if(moving)b.interpolation=RigidbodyInterpolation2D.Interpolate;return b;}
    static Rigidbody2D Box(string n,float x,float y,float w,float h,string art,Color color,out SpriteRenderer lamp){var t=Child(parent,n,x,y);var c=t.gameObject.AddComponent<BoxCollider2D>();c.size=new Vector2(w,h);lamp=Paint(t,art,w,h,color);return Body(t,false);}
    static Rigidbody2D Door(float x,float y,float w){return Box("Gate",x,y,w,1.3f,"shutter",new Color(1,.75f,.4f),out _);}
    static Rigidbody2D Button(float x,float y,out SpriteRenderer lamp){
        var t=Child(parent,"Button",x,y);
        t.gameObject.AddComponent<CircleCollider2D>().radius=.6f;
        lamp=Paint(t,"button",1.2f,1.2f,Color.white);
        return Body(t,false);
    }
    static void Belt(float x,float y,float w,float angle,float speed){var t=Child(parent,"Conveyor",x,y);t.localRotation=Quaternion.Euler(0,0,angle);var c=t.gameObject.AddComponent<BoxCollider2D>();c.size=new Vector2(w,1);Body(t,false);Paint(t,"belt",w,1,Color.white);var m=t.gameObject.AddComponent<ApprovedMotion>();m.kind=ApprovedMotion.Kind.Belt;m.speed=speed;m.beltLength=w;m.markings=new Transform[Mathf.Max(2,Mathf.RoundToInt(w))];for(int i=0;i<m.markings.Length;i++)m.markings[i]=Paint(t,"arrow",.45f,.27f,Color.white).transform;}
    static Rigidbody2D Gear(float x,float y,float d,float speed)
    {
        var t=Child(parent,"Gear",x,y);
        int teeth=d<=3?12:d<=6?16:d<=12?24:28;
        var art=Paint(t,"cog"+teeth,d,d,Color.white);
        var poly=t.gameObject.AddComponent<PolygonCollider2D>();
        if (!FitGear(poly,art,false)) throw new System.Exception("歯車の画像を確認してください。");
        var body=Body(t,true);
        var motion=t.gameObject.AddComponent<ApprovedMotion>();
        motion.kind=ApprovedMotion.Kind.Gear;
        motion.speed=speed;
        return body;
    }

    [MenuItem("Tools/Gimics/Fit Selected Gear Colliders")]
    static void FitSelectedGearColliders()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("再生を停止してから実行してください。");
            return;
        }
        var targets=new HashSet<ApprovedMotion>();
        foreach(var obj in Selection.gameObjects)
        {
            if (!obj.scene.IsValid() || EditorUtility.IsPersistent(obj)) continue;
            foreach(var motion in obj.GetComponentsInChildren<ApprovedMotion>(true))
                if(motion.kind==ApprovedMotion.Kind.Gear) targets.Add(motion);
            var owner=obj.GetComponentInParent<ApprovedMotion>();
            if(owner && owner.kind==ApprovedMotion.Kind.Gear) targets.Add(owner);
        }
        if(targets.Count==0)
        {
            Debug.LogWarning("Hierarchyで Approved Tower、Gear またはその Art を選択してください。");
            return;
        }
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Fit Gear Colliders");
        int count=0;
        foreach(var gear in targets)
        {
            var art=gear.transform.Find("Art");
            var sr=art ? art.GetComponent<SpriteRenderer>() : null;
            var poly=gear.GetComponent<PolygonCollider2D>();
            if (FitGear(poly,sr,true)) count++;
            else Debug.LogWarning("対応する歯車画像、Art、PolygonCollider2D を確認してください。",gear);
        }
        Undo.CollapseUndoOperations(group);
        Debug.Log($"歯車の輪郭を更新しました。{count} / {targets.Count} 件。確認後に保存してください。");
    }

    // Original 1024 px PNG silhouettes, traced at alpha >= 128, simplified to 1.42 px.
    // Local transformation includes the Art child's rotation, translation and scale.
    static bool FitGear(PolygonCollider2D poly, SpriteRenderer sr, bool record)
    {
        if(!poly || !sr || !sr.sprite || sr.transform.parent!=poly.transform ||
           sr.drawMode!=SpriteDrawMode.Simple) return false;
        var sprite=sr.sprite;
        var key=System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(sprite));
        var data=ProfilePixels(key);
        if(data==null) return false;
        var points=new Vector2[data.Length/2];
        var local=Matrix4x4.TRS(sr.transform.localPosition,sr.transform.localRotation,sr.transform.localScale);
        for(int i=0;i<points.Length;i++)
        {
            var pixel=new Vector2(data[i*2]*sprite.rect.width/1024f,data[i*2+1]*sprite.rect.height/1024f);
            Vector2 v=(pixel-sprite.pivot)/sprite.pixelsPerUnit;
            if(sr.flipX) v.x=-v.x;
            if(sr.flipY) v.y=-v.y;
            points[i]=(Vector2)local.MultiplyPoint3x4(v);
        }
        if(record) Undo.RecordObject(poly,"Fit Gear Collider");
        poly.offset=Vector2.zero;
        poly.pathCount=1;
        poly.SetPath(0,points);
        if(record && PrefabUtility.IsPartOfPrefabInstance(poly))
            PrefabUtility.RecordPrefabInstancePropertyModifications(poly);
        return true;
    }

    static int[] ProfilePixels(string key)
    {
        switch(key)
        {
            case "cog12": return new int[] {
                5,447,79,432,80,430,96,365,40,313,103,204,105,203,178,226,
                226,178,203,104,313,40,365,96,431,80,447,5,577,5,593,80,
                659,96,711,40,821,104,798,178,846,226,919,203,921,204,984,313,
                928,365,944,430,945,432,1019,447,1019,577,945,592,944,594,928,659,
                984,711,921,820,919,821,846,798,798,846,821,920,711,984,659,928,
                593,944,577,1019,447,1019,431,944,365,928,313,984,203,920,226,846,
                178,798,105,821,103,820,40,711,96,659,80,594,79,592,5,577,
            };
            case "cog16": return new int[] {
                3,463,75,452,85,400,29,366,23,360,60,272,133,289,160,246,
                118,186,186,118,238,155,248,160,289,133,272,60,362,23,400,85,
                426,81,451,76,463,3,561,3,573,76,624,85,663,23,752,60,
                735,133,778,160,838,118,906,186,864,247,891,289,963,272,966,276,
                1001,362,939,400,944,429,949,452,1021,463,1021,561,949,572,939,624,
                995,658,1001,664,964,752,891,735,864,778,906,838,838,906,786,869,
                776,864,735,891,752,964,662,1001,624,939,598,943,573,948,561,1021,
                463,1021,451,948,400,939,361,1001,272,964,289,891,246,864,186,906,
                118,838,160,777,133,735,61,752,58,748,23,662,85,624,80,595,
                75,572,3,561,
            };
            case "cog24": return new int[] {
                2,479,73,472,78,437,11,412,26,351,28,349,92,359,99,358,
                112,327,54,284,86,229,151,257,154,256,168,238,173,230,128,174,
                174,128,231,173,256,154,257,151,229,86,282,55,286,55,327,112,
                329,112,359,99,349,27,412,11,436,75,438,78,444,78,471,74,
                479,2,545,2,553,74,580,78,587,77,612,11,675,27,665,99,
                697,112,740,54,795,86,767,151,768,154,791,172,794,173,797,171,
                850,128,896,174,851,231,870,256,873,257,938,229,967,278,970,284,
                969,286,913,326,912,329,926,359,997,349,1013,412,946,437,946,441,
                951,472,1022,479,1022,545,951,552,946,587,1013,612,998,673,996,675,
                932,665,925,666,912,697,970,740,938,795,873,767,870,768,856,786,
                851,794,896,850,850,896,793,851,768,870,767,873,795,938,742,969,
                738,969,697,912,695,912,665,925,675,997,612,1013,588,949,586,946,
                580,946,553,950,545,1022,479,1022,471,950,444,946,437,947,412,1013,
                349,997,359,925,327,912,284,970,229,938,257,873,256,870,233,852,
                230,851,227,853,174,896,128,850,173,793,154,768,151,767,86,795,
                57,746,54,740,55,738,111,698,112,695,98,665,27,675,11,612,
                78,587,78,583,73,552,2,545,
            };
            case "cog28": return new int[] {
                1,484,73,478,76,448,8,426,19,374,21,371,84,380,92,379,
                101,352,43,318,40,314,64,265,129,290,132,290,143,273,147,265,
                95,216,130,172,189,211,211,191,173,133,172,130,174,128,216,95,
                253,135,267,147,290,132,290,130,265,64,316,40,352,101,358,100,
                380,92,371,20,426,8,448,75,477,74,484,1,540,1,547,74,
                576,75,598,8,653,20,644,92,672,101,709,40,759,64,734,130,
                734,132,757,147,771,135,808,95,852,130,813,190,833,211,891,173,
                894,172,896,174,929,216,877,266,892,290,895,290,960,265,984,316,
                923,352,925,360,933,380,1004,371,1016,426,948,448,951,478,1023,484,
                1023,540,951,546,948,576,1016,598,1005,650,1003,653,940,644,932,645,
                923,672,981,706,984,710,960,759,895,734,892,734,881,751,877,759,
                929,808,894,852,835,813,813,833,851,891,852,894,850,896,808,929,
                771,889,757,877,734,892,734,894,759,960,708,984,672,923,666,924,
                644,932,653,1004,598,1016,576,949,547,950,540,1023,484,1023,477,950,
                448,949,426,1016,371,1004,380,932,352,923,315,984,265,960,290,894,
                290,892,267,877,253,889,216,929,172,894,211,834,191,813,133,851,
                130,852,128,850,95,808,147,758,132,734,129,734,64,759,40,708,
                101,672,99,664,91,644,20,653,8,598,76,576,73,546,1,540,
            };
            default: return null;
        }
    }
    static void Lock(float x,float y,float w,float bottom,float top,Vector2[] buttons,float seconds){var old=parent;parent=Child(old,"Timed Lock",0,0);Rock(x-w/2-1,(bottom+top)/2,2,top-bottom);Rock(x+w/2+1,(bottom+top)/2,2,top-bottom);var l=parent.gameObject.AddComponent<ApprovedLock>();l.buttons=new Rigidbody2D[buttons.Length];l.lamps=new SpriteRenderer[buttons.Length];l.rotating=new bool[buttons.Length];l.buttonAnchors=new Vector2[buttons.Length];for(int i=0;i<buttons.Length;i++)l.buttons[i]=Button(buttons[i].x,buttons[i].y,out l.lamps[i]);if(!entryLock) entryLock=l; l.firstCount=buttons.Length;l.firstDoors=new[]{Door(x-w/4,y,w/2),Door(x+w/4,y,w/2)};l.finalDoors=new Rigidbody2D[0];l.seconds=seconds;l.meter=Paint(Child(parent,"Timer",x,y-1.6f),"solid",w*.7f,.25f,Color.yellow).transform;parent=old;}
    static void Locks(){Rock(45,1,12,2);Lock(45,12,8,2,17,new[]{new Vector2(42,5),new Vector2(48,8)},10);Rock(50,19,7,1,22);Rock(57,24,9,2);Lock(57,30,6,25,34,new[]{new Vector2(56,26)},6);Rock(51.5f,36,7,2);Rock(46.5f,40,7,2);Lock(45,45,8,40,48,new[]{new Vector2(44,42),new Vector2(48,40)},8);Rock(45,48.5f,10,1);}
    static void Belts(){Belt(45.5f,53,7,0,2);Belt(53,58,9,26,2);Belt(58,64.5f,9,90,2);Belt(55.5f,71,9,0,-2);Rock(50,74,8,2);Belt(42.5f,79,7,0,-2);Belt(37,87.5f,7,90,2);Belt(43,94,9,26,2);Belt(51,98,10,0,2);}
    static void Wheels(){Rock(51,102,8,2);Gear(48,105,3,60);Rock(51,109.5f,4,1);Gear(55,112,6,-40);Rock(58,117,4,2);Gear(50,122,12,30);Rock(46,129,4,2);Gear(57,136,16,-24);Rock(45,139,7,2);Gear(53,147,6,40);Rock(63,151,4,2);Gear(58,158,12,-30);Rock(48,160,3,1);Gear(45,169,16,24);Rock(44,177,12,2);}
    static void Summit(){Rock(43,182,8,2);Belt(51,187,9,26,2);Belt(58,194.5f,7,90,2);Gear(45,199,12,30);Rock(53.5f,201,7,2);Rock(47,206,8,2);Rock(41.5f,209,9,2);var old=parent;parent=Child(old,"Final Shared Timer",0,0);Rock(40,230,2,40);Rock(56,230,2,40);Rock(43,212,4,2);Rock(53,221,4,2);Rock(43,227,4,2);Rock(52.5f,237,5,2);var l=parent.gameObject.AddComponent<ApprovedLock>();l.buttons=new Rigidbody2D[3];l.lamps=new SpriteRenderer[3];l.rotating=new[]{false,false,true};l.buttonAnchors=new Vector2[3];l.buttons[0]=Button(43,214,out l.lamps[0]);l.buttons[1]=Button(53,223,out l.lamps[1]);Gear(48,217,6,40);Gear(47,228,3,-60);var g=Gear(53,239,3,-90);l.buttons[2]=g;l.buttonAnchors[2]=new Vector2(-1.65f,0);var c=g.gameObject.AddComponent<CircleCollider2D>();c.offset=l.buttonAnchors[2];c.radius=.32f;l.lamps[2]=Paint(Child(g.transform,"Rotating Button",-1.65f,0),"button",.64f,.64f,Color.white);l.firstDoors=new[]{Door(44.5f,233,7),Door(51.5f,233,7)};l.finalDoors=new[]{Door(44.5f,244,7),Door(51.5f,244,7)};l.firstCount=2;l.prerequisite=entryLock;l.seconds=8;l.meter=Paint(Child(parent,"Shared Timer",48,231),"solid",6,.25f,Color.yellow).transform;parent=old;Rock(48,249.5f,18,1);Rock(43.5f,246,5,1);Child(parent,"GOAL marker - connect existing goal",46,247.2f);}
}
#endif
