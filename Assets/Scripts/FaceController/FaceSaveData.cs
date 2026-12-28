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

    private static bool Owns(string name) =>
        name.Length == 41 && name.StartsWith("face_", StringComparison.Ordinal) &&
        name.EndsWith(".png", StringComparison.Ordinal) && Guid.TryParseExact(name.Substring(5, 32), "N", out _);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Cleanup()
    {
        RemovePhotosExcept(Mode == FaceMode.CustomFace ? ImageName : "");
        ClearPickerCache();
    }

    internal static bool ClearPickerCache()
    {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        try
        {
            string cache = Application.temporaryCachePath;
            if (string.IsNullOrEmpty(cache)) return false;
            if (!Directory.Exists(cache)) return true;
            // NativeGallery's single selection scratch names. Never delete the returned source path.
            foreach (var path in Directory.EnumerateFiles(cache, "pickedMedia*"))
            {
                string name = Path.GetFileName(path);
                if (name == "pickedMedia" || Path.GetFileNameWithoutExtension(name) == "pickedMedia")
                    File.Delete(path);
            }
            File.Delete(Path.Combine(cache, "tmpImg"));
        }
        catch (Exception) { return false; }
#endif
        return true;
    }

    private static bool RemovePhotosExcept(string keep)
    {
        bool ok = true;
        try
        {
            string folder = Application.persistentDataPath;
            if (string.IsNullOrEmpty(folder)) return false;
            if (!Directory.Exists(folder)) return true;
            foreach (string path in Directory.EnumerateFiles(folder, "face_*.png"))
            {
                string name = Path.GetFileName(path);
                if (!Owns(name) || name == keep) continue;
                try { File.Delete(path); }
                catch (Exception) { ok = false; }
            }
        }
        catch (Exception) { return false; }
        return ok;
    }

    public static bool SaveDefault() => ClearSavedData();

    public static bool SaveCustom(Texture2D texture, out string error)
    {
        error = null;
        string path = null;
        string oldName = ImageName;
        FaceMode oldMode = Mode;
        try
        {
            if (texture == null || !texture.isReadable || texture.width != 512 || texture.height != 512)
                throw new InvalidDataException();
            byte[] png = texture.EncodeToPNG();
            PhotoInput.Inspect(png, true, out _);
            string name = "face_" + Guid.NewGuid().ToString("N") + ".png";
            Directory.CreateDirectory(Application.persistentDataPath);
            path = Path.Combine(Application.persistentDataPath, name);
            File.WriteAllBytes(path, png);
#if UNITY_IOS && !UNITY_EDITOR
            UnityEngine.iOS.Device.SetNoBackupFlag(path);
#endif
            PlayerPrefs.SetString(PathKey, name);
            PlayerPrefs.SetInt(ModeKey, (int)FaceMode.CustomFace);
            PlayerPrefs.Save();
            if (RemovePhotosExcept(name)) return true;
            error = "前の写真が残っています。戻って削除してください。";
            return false;
        }
        catch (Exception)
        {
            if (path != null)
            {
                try { File.Delete(path); } catch (Exception) { }
                PlayerPrefs.SetString(PathKey, oldName);
                PlayerPrefs.SetInt(ModeKey, (int)oldMode);
            }
            error = "保存できません。空き容量を確認してください。";
            return false;
        }
    }

    public static bool ClearSavedData()
    {
        bool removed = RemovePhotosExcept("");
        bool cacheRemoved = ClearPickerCache();
        PlayerPrefs.DeleteKey(ModeKey);
        PlayerPrefs.DeleteKey(PathKey);
        PlayerPrefs.Save();
        return removed && cacheRemoved;
    }

    public static Texture2D LoadPhoto()
    {
        if (Mode != FaceMode.CustomFace || !Owns(ImageName)) return null;
        Texture2D texture = null;
        try
        {
            var bytes = PhotoInput.Read(Path.Combine(Application.persistentDataPath, ImageName), true, out _);
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (texture.LoadImage(bytes, markNonReadable: false) && texture.isReadable) return texture;
        }
        catch (Exception) { Debug.LogWarning("顔画像を読み込めませんでした。"); }
        if (texture != null) UnityEngine.Object.Destroy(texture);
        return null;
    }
}
