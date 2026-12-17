using UnityEditor;
using UnityEngine;

public static class HairPrefabBuilder
{
    static Sprite square, disc;
    static string folder;

    [MenuItem("Tools/Hair/Create Gimmick Prefabs")]
    static void Build()
    {
        folder = AssetDatabase.GenerateUniqueAssetPath("Assets/HairPrefabs");
        AssetDatabase.CreateFolder("Assets", folder.Substring(7));
        square = Shape("Square", false);
        disc = Shape("Disc", true);

        CreatePuzzle(1);
        CreatePuzzle(2);

        var belt = new GameObject("Conveyor");
        belt.AddComponent<BoxCollider2D>().size = new Vector2(5,.5f);
        belt.AddComponent<ConveyorBelt>();
        Block(belt,"Surface",0,0,5,.5f,new Color(.15f,.31f,.37f));
        for (int i=-2; i<=2; i++)
            for (int sign=-1; sign<=1; sign+=2)
            {
                var stripe = Block(belt,"Arrow",i,sign*.073f,.23f,.055f,Color.white);
                stripe.transform.localRotation = Quaternion.Euler(0,0,-sign*40);
                stripe.GetComponent<SpriteRenderer>().sortingOrder = 1;
            }
        Save(belt);

        var gear = new GameObject("Gear");
        gear.AddComponent<RotatingGear>();
        var rb = gear.GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var steel = new Color(.42f,.58f,.7f);
        Block(gear,"Wheel",0,0,2,2,steel,true);
        gear.AddComponent<CircleCollider2D>().radius = 1;
        for (int i=0; i<12; i++)
        {
            var tooth = Block(gear,"Tooth",0,1,.26f,.38f,steel);
            tooth.transform.RotateAround(Vector3.zero,Vector3.forward,30*i);
            tooth.AddComponent<BoxCollider2D>();
        }
        Block(gear,"Hub",0,0,.5f,.5f,Color.black,true).GetComponent<SpriteRenderer>().sortingOrder=1;
        Block(gear,"Mark",0,.7f,.18f,.18f,Color.yellow,true).GetComponent<SpriteRenderer>().sortingOrder=1;
        Save(gear);
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder);
        Debug.Log("Prefab 作成先 " + folder);
    }

    static void CreatePuzzle(int count)
    {
        var puzzle = new GameObject("ButtonGate_" + count);
        puzzle.AddComponent<TimedGateController>();
        var door = Block(puzzle, "Door", 3, 0, .55f, 3, new Color(.28f,.39f,.53f));
        door.AddComponent<BoxCollider2D>();
        door.AddComponent<Gate>();
        door.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        for (int i=0; i<count; i++)
        {
            var lamp = Block(puzzle, "Button"+(i+1), -1.5f+1.5f*i, 0, .65f, .65f, new Color(1,.55f,.2f));
            lamp.AddComponent<BoxCollider2D>();
            lamp.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            lamp.AddComponent<HairButton>();
        }
        Save(puzzle);
    }

    static GameObject Block(GameObject parent,string name,float x,float y,float w,float h,Color color,bool round=false)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent.transform,false);
        obj.transform.localPosition = new Vector3(x,y,0);
        obj.transform.localScale = new Vector3(w,h,1);
        var renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = round ? disc : square;
        renderer.color = color;
        return obj;
    }

    static Sprite Shape(string name,bool round)
    {
        var tex = new Texture2D(128,128);
        for (int y=0;y<128;y++)
            for (int x=0;x<128;x++)
                tex.SetPixel(x,y,round && new Vector2(x-63.5f,y-63.5f).sqrMagnitude>4096 ? Color.clear : Color.white);
        string path = folder + "/" + name + ".png";
        System.IO.File.WriteAllBytes(path,tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 128;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void Save(GameObject obj)
    {
        try { PrefabUtility.SaveAsPrefabAsset(obj,folder+"/"+obj.name+".prefab"); }
        finally { Object.DestroyImmediate(obj); }
    }
}
