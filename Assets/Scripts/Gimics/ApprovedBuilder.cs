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
    static Rigidbody2D Button(float x,float y,out SpriteRenderer lamp){return Box("Button",x,y,1.2f,1.2f,"button",Color.white,out lamp);}
    static void Belt(float x,float y,float w,float angle,float speed){var t=Child(parent,"Conveyor",x,y);t.localRotation=Quaternion.Euler(0,0,angle);var c=t.gameObject.AddComponent<BoxCollider2D>();c.size=new Vector2(w,1);Body(t,false);Paint(t,"belt",w,1,Color.white);var m=t.gameObject.AddComponent<ApprovedMotion>();m.kind=ApprovedMotion.Kind.Belt;m.speed=speed;m.beltLength=w;m.markings=new Transform[Mathf.Max(2,Mathf.RoundToInt(w))];for(int i=0;i<m.markings.Length;i++)m.markings[i]=Paint(t,"arrow",.45f,.27f,Color.white).transform;}
    static Rigidbody2D Gear(float x,float y,float d,float speed){var t=Child(parent,"Gear",x,y);int teeth=d<=3?12:d<=6?16:d<=12?24:28;var p=new Vector2[teeth*4];for(int i=0;i<p.Length;i++){float a=(i+.5f)*Mathf.PI*2/p.Length;float r=d*.5f*((i%4==1||i%4==2)?1:.83f);p[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;}t.gameObject.AddComponent<PolygonCollider2D>().points=p;Paint(t,"cog"+teeth,d,d,Color.white);var b=Body(t,true);var m=t.gameObject.AddComponent<ApprovedMotion>();m.kind=ApprovedMotion.Kind.Gear;m.speed=speed;return b;}
    static void Lock(float x,float y,float w,float bottom,float top,Vector2[] buttons,float seconds){var old=parent;parent=Child(old,"Timed Lock",0,0);Rock(x-w/2-1,(bottom+top)/2,2,top-bottom);Rock(x+w/2+1,(bottom+top)/2,2,top-bottom);var l=parent.gameObject.AddComponent<ApprovedLock>();l.buttons=new Rigidbody2D[buttons.Length];l.lamps=new SpriteRenderer[buttons.Length];l.rotating=new bool[buttons.Length];l.buttonAnchors=new Vector2[buttons.Length];for(int i=0;i<buttons.Length;i++)l.buttons[i]=Button(buttons[i].x,buttons[i].y,out l.lamps[i]);if(!entryLock) entryLock=l; l.firstCount=buttons.Length;l.firstDoors=new[]{Door(x-w/4,y,w/2),Door(x+w/4,y,w/2)};l.finalDoors=new Rigidbody2D[0];l.seconds=seconds;l.meter=Paint(Child(parent,"Timer",x,y-1.6f),"solid",w*.7f,.25f,Color.yellow).transform;parent=old;}
    static void Locks(){Rock(45,1,12,2);Lock(45,12,8,2,17,new[]{new Vector2(42,5),new Vector2(48,8)},10);Rock(50,19,7,1,22);Rock(57,24,9,2);Lock(57,30,6,25,34,new[]{new Vector2(56,26)},6);Rock(51.5f,36,7,2);Rock(46.5f,40,7,2);Lock(45,45,8,40,48,new[]{new Vector2(44,42),new Vector2(48,40)},8);Rock(45,48.5f,10,1);}
    static void Belts(){Belt(45.5f,53,7,0,2);Belt(53,58,9,26,2);Belt(58,64.5f,9,90,2);Belt(55.5f,71,9,0,-2);Rock(50,74,8,2);Belt(42.5f,79,7,0,-2);Belt(37,87.5f,7,90,2);Belt(43,94,9,26,2);Belt(51,98,10,0,2);}
    static void Wheels(){Rock(51,102,8,2);Gear(48,105,3,60);Rock(51,109.5f,4,1);Gear(55,112,6,-40);Rock(58,117,4,2);Gear(50,122,12,30);Rock(46,129,4,2);Gear(57,136,16,-24);Rock(45,139,7,2);Gear(53,147,6,40);Rock(63,151,4,2);Gear(58,158,12,-30);Rock(48,160,3,1);Gear(45,169,16,24);Rock(44,177,12,2);}
    static void Summit(){Rock(43,182,8,2);Belt(51,187,9,26,2);Belt(58,194.5f,7,90,2);Gear(45,199,12,30);Rock(53.5f,201,7,2);Rock(47,206,8,2);Rock(41.5f,209,9,2);var old=parent;parent=Child(old,"Final Shared Timer",0,0);Rock(40,230,2,40);Rock(56,230,2,40);Rock(43,212,4,2);Rock(53,221,4,2);Rock(43,227,4,2);Rock(52.5f,237,5,2);var l=parent.gameObject.AddComponent<ApprovedLock>();l.buttons=new Rigidbody2D[3];l.lamps=new SpriteRenderer[3];l.rotating=new[]{false,false,true};l.buttonAnchors=new Vector2[3];l.buttons[0]=Button(43,214,out l.lamps[0]);l.buttons[1]=Button(53,223,out l.lamps[1]);Gear(48,217,6,40);Gear(47,228,3,-60);var g=Gear(53,239,3,-90);l.buttons[2]=g;l.buttonAnchors[2]=new Vector2(-1.65f,0);var c=g.gameObject.AddComponent<CircleCollider2D>();c.offset=l.buttonAnchors[2];c.radius=.32f;l.lamps[2]=Paint(Child(g.transform,"Rotating Button",-1.65f,0),"button",.64f,.64f,Color.white);l.firstDoors=new[]{Door(44.5f,233,7),Door(51.5f,233,7)};l.finalDoors=new[]{Door(44.5f,244,7),Door(51.5f,244,7)};l.firstCount=2;l.prerequisite=entryLock;l.seconds=8;l.meter=Paint(Child(parent,"Shared Timer",48,231),"solid",6,.25f,Color.yellow).transform;parent=old;Rock(48,249.5f,18,1);Rock(43.5f,246,5,1);Child(parent,"GOAL marker - connect existing goal",46,247.2f);}
}
#endif
