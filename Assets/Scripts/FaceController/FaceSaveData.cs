using System;
using System.IO;
using UnityEngine;

public enum FaceMode { Default, CustomFace }

public static class FaceSaveData
{
    private const string ModeKey = "Face.Mode";
    private const string PathKey = "Face.Image";
    public static FaceMode Mode => PlayerPrefs.GetInt(ModeKey, 0) == 1 ? FaceMode.CustomFace : FaceMode.Default;
    public static string ImageName => PlayerPrefs.GetString(PathKey, "");

    public static void SaveDefault()
    {
        PlayerPrefs.SetInt(ModeKey, (int)FaceMode.Default);
        PlayerPrefs.DeleteKey(PathKey);
        PlayerPrefs.Save();
    }

    public static bool SaveCustom(Texture2D texture, out string error)
    {
        error = null;
        try
        {
            if (texture == null || !texture.isReadable) throw new ArgumentException("画像を読み取れません。");
            string name = "face_" + Guid.NewGuid().ToString("N") + ".png";
            string path = Path.Combine(Application.persistentDataPath, name);
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            PlayerPrefs.SetString(PathKey, name);
            PlayerPrefs.SetInt(ModeKey, (int)FaceMode.CustomFace);
            PlayerPrefs.Save();
            return true;
        }
        catch (Exception e) { error = e.Message; return false; }
    }

    public static void ClearSavedData()
    {
        PlayerPrefs.DeleteKey(ModeKey);
        PlayerPrefs.DeleteKey(PathKey);
        try
        {
            foreach (string path in Directory.GetFiles(Application.persistentDataPath, "face_*.png"))
            {
                string id = Path.GetFileNameWithoutExtension(path).Substring(5);
                if (Guid.TryParseExact(id, "N", out _)) File.Delete(path);
            }
        }
        catch (Exception e) { Debug.LogWarning("顔画像の削除に失敗しました: " + e.Message); }
    }

    public static Texture2D LoadPhoto()
    {
        if (Mode != FaceMode.CustomFace || string.IsNullOrEmpty(ImageName)) return null;
        Texture2D texture = null;
        try
        {
            string name = ImageName;
            if (Path.GetFileName(name) != name) return null;
            string path = Path.Combine(Application.persistentDataPath, name);
            if (!File.Exists(path)) return null;
            byte[] bytes = File.ReadAllBytes(path);
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (texture.LoadImage(bytes, markNonReadable: false) && texture.isReadable) return texture;
        }
        catch (Exception e) { Debug.LogWarning("顔画像の復元に失敗しました: " + e.Message); }
        if (texture != null) UnityEngine.Object.Destroy(texture);
        return null;
    }
}
