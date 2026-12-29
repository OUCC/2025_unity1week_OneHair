using System;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.TextCore.LowLevel;

public class TitlePhotoUploader : MonoBehaviour
{
    private enum Page { Closed, Mode, Crop, Camera }
    [SerializeField] private Button cameraButton;
    [SerializeField] private TMP_Text cropHeading, cropDescription;
    [SerializeField] private GameObject zoomLabel;
    private WebCamTexture preview;
    private WebCamDevice[] devices = Array.Empty<WebCamDevice>();
    private int deviceIndex;
    private float frameDeadline;
    [SerializeField] private GameObject modePage, cropPage;
    [SerializeField] private RectTransform cropRect, photoRect;
    [SerializeField] private RawImage photoImage;
    [SerializeField] private Slider zoomSlider;
    [SerializeField] private Button deleteButton, defaultButton, customButton, modeBackButton, cropBackButton, pickButton, confirmButton;
    [SerializeField] private TMP_Text modeStatus, cropStatus;
    [SerializeField] private Font selectionFontSource;
    private TMP_FontAsset selectionSdfFont;
    private Page page;
    private SceneLoader loader;
    private string destination, message;
    private Texture2D photo;
    private float zoom = 1f, previousPinch;
    private Vector2 pan, lastMouse, lastTouch;
    private bool picking, mouseDragging;
    private float deleteUntil;
    private int touchId = -1;

    private void Awake()
    {
        ConfigureSelectionTypography();
        deleteButton.onClick.AddListener(DeleteSavedPhoto);
        defaultButton.onClick.AddListener(StartDefault);
        customButton.onClick.AddListener(ShowPhotoPanel);
        cameraButton.onClick.AddListener(ToggleCamera);
        modeBackButton.onClick.AddListener(Close);
        cropBackButton.onClick.AddListener(() =>
        {
            if (page == Page.Camera) ExitCamera();
            else if (!picking) ShowMode();
        });
        pickButton.onClick.AddListener(Pick);
        confirmButton.onClick.AddListener(Confirm);
        zoomSlider.onValueChanged.AddListener(OnZoomChanged);
    }

    private void ConfigureSelectionTypography()
    {
        if (selectionFontSource == null) return;

        selectionSdfFont = TMP_FontAsset.CreateFontAsset(selectionFontSource, 90, 9,
            GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
        if (selectionSdfFont == null)
        {
            Debug.LogWarning("顔選択用の SDF フォントを生成できませんでした。", this);
            return;
        }

        var labels = GetComponentsInChildren<TMP_Text>(true);
        var characters = new System.Text.StringBuilder();
        foreach (var label in labels) characters.Append(label.text);
        selectionSdfFont.TryAddCharacters(characters.ToString(), out string missing);
        if (!string.IsNullOrEmpty(missing))
            Debug.LogWarning("顔選択フォントに存在しない文字 " + missing, this);

        foreach (var label in labels)
        {
            label.font = selectionSdfFont;
            label.fontSharedMaterial = selectionSdfFont.material;
            label.SetAllDirty();
        }
    }

    public void Open(SceneLoader sceneLoader, string sceneName)
    {
        loader = sceneLoader;
        destination = sceneName;
        gameObject.SetActive(true);
        ShowMode();
    }

    private void ShowMode()
    {
        ReleasePhoto();
        deleteUntil = 0;
        page = Page.Mode;
        message = "";
        modePage.SetActive(true);
        cropPage.SetActive(false);
        mouseDragging = false;
    }

    private void ShowPhotoPanel()
    {
        page = Page.Crop;
        message = "";
        touchId = -1;
        previousPinch = 0;
        mouseDragging = false;
        modePage.SetActive(false);
        cropPage.SetActive(true);
        photoImage.texture = photo;
        photoImage.enabled = photo != null;
        photoImage.uvRect = new Rect(0, 0, 1, 1);
        photoRect.localRotation = Quaternion.identity;
        SetControls();
        RefreshPhoto();
    }

    private void SetControls()
    {
        bool live = page == Page.Camera;
        bool editing = !live && photo != null;
        cropHeading.text = live ? "顔はめ  /  撮影" : editing ? "顔はめ  /  位置調整" : "顔はめ  /  写真の選択";
        cropDescription.text = live || editing ? "目と口をガイドに合わせてください" : "画像を選ぶか、カメラで撮影してください";
        zoomLabel.SetActive(editing);
        zoomSlider.gameObject.SetActive(editing);
        pickButton.GetComponentInChildren<TMP_Text>().text = live ? "カメラ切替" : "画像を選ぶ";
        pickButton.interactable = !live || devices.Length > 1;
        cameraButton.GetComponentInChildren<TMP_Text>().text = live ? "キャンセル" : "カメラ";
        confirmButton.GetComponentInChildren<TMP_Text>().text = live ? "撮影" : "確定";
        confirmButton.interactable = editing;
    }

    private void ToggleCamera()
    {
        if (picking) return;
        if (page == Page.Camera) { ExitCamera(); return; }
        page = Page.Camera;
        devices = Array.Empty<WebCamDevice>();
        photoImage.enabled = false;
        SetControls();
        message = "カメラを起動中…";
        StartCoroutine(AuthorizeCamera());
    }

    private System.Collections.IEnumerator AuthorizeCamera()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            bool completed = false;
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => completed = true;
            callbacks.PermissionDenied += _ => completed = true;
            callbacks.PermissionRequestDismissed += _ => completed = true;
            Permission.RequestUserPermission(Permission.Camera, callbacks);
            yield return new WaitUntil(() => completed);
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                ExitCamera("設定でカメラを許可してください。");
                yield break;
            }
        }
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX || UNITY_IOS
        yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
        if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
        {
            ExitCamera("設定でカメラを許可してください。");
            yield break;
        }
#else
        yield return null;
#endif
        try
        {
            devices = WebCamTexture.devices;
            if (devices.Length == 0) { ExitCamera("カメラが見つかりません。"); yield break; }
            int front = Array.FindIndex(devices, device => device.isFrontFacing);
            StartPreview(Mathf.Max(0, front));
        }
        catch (Exception) { ExitCamera("カメラを利用できません。"); }
    }

    private void StartPreview(int index)
    {
        StopPreview();
        deviceIndex = index;
        SetControls();
        message = "カメラを起動中…";
        try
        {
            preview = new WebCamTexture(devices[index].name, 1280, 720, 30);
            preview.Play();
            frameDeadline = Time.realtimeSinceStartup + 10f;
        }
        catch (Exception) { ExitCamera("カメラを起動できません。"); }
    }

    private void UpdatePreview()
    {
        if (preview == null) return;
        if (!preview.didUpdateThisFrame || preview.width <= 16 || preview.height <= 16)
        {
            if (Time.realtimeSinceStartup > frameDeadline) ExitCamera("映像を取得できません。");
            return;
        }
        frameDeadline = Time.realtimeSinceStartup + 10f;
        message = "";
        photoRect.sizeDelta = new Vector2(preview.width, preview.height) *
            (cropRect.rect.width / Mathf.Min(preview.width, preview.height));
        photoRect.anchoredPosition = Vector2.zero;
        photoRect.localRotation = Quaternion.Euler(0, 0, -preview.videoRotationAngle);
        photoImage.uvRect = preview.videoVerticallyMirrored ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1);
        photoImage.texture = preview;
        photoImage.enabled = true;
        confirmButton.interactable = true;
    }

    private void Capture()
    {
        if (preview == null || !confirmButton.interactable) return;
        Texture2D frame = null;
        try
        {
            int w = preview.width, h = preview.height;
            if ((long)w * h > 25000000) throw new InvalidDataException();
            // Match the preview's vertical UV flip followed by clockwise rotation.
            bool flip = preview.videoVerticallyMirrored;
            int orientation = preview.videoRotationAngle switch
            {
                90 => flip ? 5 : 6,
                180 => flip ? 2 : 3,
                270 => flip ? 7 : 8,
                _ => flip ? 4 : 1
            };
            frame = new Texture2D(w, h, TextureFormat.RGBA32, false);
            frame.SetPixels32(preview.GetPixels32());
            frame.Apply(false);
            ResizeAndOrient(ref frame, orientation);
            frame.wrapMode = TextureWrapMode.Clamp;
            StopPreview();
            AcceptPhoto(frame);
            frame = null;
        }
        catch (Exception) { ExitCamera("撮影できませんでした。"); }
        finally { if (frame != null) Destroy(frame); }
    }

    private void StopPreview()
    {
        photoImage.enabled = false;
        photoImage.texture = null;
        if (preview == null) return;
        preview.Stop();
        Destroy(preview);
        preview = null;
    }

    private void ExitCamera(string status = "")
    {
        StopAllCoroutines();
        StopPreview();
        ShowPhotoPanel();
        message = status;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && preview != null) ExitCamera();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (preview != null) StopPreview();
    }

    private void StartDefault()
    {
        if (picking || loader == null) return;
        if (!FaceSaveData.SaveDefault()) { message = "写真を消せませんでした。もう一度お試しください。"; return; }
        var target = loader;
        string scene = destination;
        Close();
        target.BeginNewGame(scene);
    }

    private void Close()
    {
        page = Page.Closed;
        mouseDragging = false;
        ReleasePhoto();
        gameObject.SetActive(false);
    }

    private void DeleteSavedPhoto()
    {
        if (picking || page != Page.Mode) return;
        if (deleteUntil <= Time.unscaledTime)
        {
            deleteUntil = Time.unscaledTime + 5f;
            message = "もう一度押すとゲーム内の写真だけを消します。";
            return;
        }
        deleteUntil = 0;
        message = FaceSaveData.ClearSavedData() ? "ゲーム内の写真を消しました。" : "消せませんでした。もう一度お試しください。";
    }

    private void ReleasePhoto()
    {
        if (photoImage != null) photoImage.texture = null;
        if (photo != null) Destroy(photo);
        photo = null;
    }

    private void OnDestroy()
    {
        if (photo != null) Destroy(photo);
        if (selectionSdfFont != null)
        {
            if (selectionSdfFont.material != null) Destroy(selectionSdfFont.material);
            foreach (var atlas in selectionSdfFont.atlasTextures)
                if (atlas != null) Destroy(atlas);
            Destroy(selectionSdfFont);
        }
    }

    private void OnZoomChanged(float value)
    {
        zoom = Mathf.Clamp(value, 1f, 5f);
        ClampPan();
        RefreshPhoto();
    }

    private void RefreshPhoto()
    {
        if (photoRect == null || cropRect == null) return;
        float width = cropRect.rect.width;
        photoRect.sizeDelta = ImageSize * width;
        photoRect.anchoredPosition = new Vector2(pan.x, -pan.y) * width;
        zoomSlider.SetValueWithoutNotify(zoom);
    }

    private readonly Vector3[] corners = new Vector3[4];

    private float ScreenCropWidth()
    {
        cropRect.GetWorldCorners(corners);
        return Mathf.Max(1f, Vector2.Distance(RectTransformUtility.WorldToScreenPoint(null, corners[0]),
            RectTransformUtility.WorldToScreenPoint(null, corners[3])));
    }

    private void Pick()
    {
        if (picking) return;
        if (page == Page.Camera)
        {
            if (devices.Length > 1) StartPreview((deviceIndex + 1) % devices.Length);
            return;
        }
        deleteUntil = 0;
        message = "";
        picking = true;
        try
        {
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_EDITOR
            SFB.StandaloneFileBrowser.OpenFilePanelAsync("写真を選ぶ", "", new[] {
                new SFB.ExtensionFilter("Images", "png", "jpg", "jpeg") }, false,
                paths => ReceivePath(paths != null && paths.Length > 0 ? paths[0] : null));
#elif UNITY_IOS || UNITY_ANDROID
#if UNITY_ANDROID
            using (var gallery = new AndroidJavaClass("com.yasirkula.unity.NativeGallery"))
                gallery.SetStatic("PermissionFreeMode", true);
#endif
            NativeGallery.GetImageFromGallery(ReceivePath, "写真を選ぶ", "image/*");
#else
            picking = false;
            message = "この端末では写真を選べません。";
#endif
        }
        catch (Exception) { picking = false; message = "写真を選べませんでした。"; }
    }

    private void ReceivePath(string path)
    {
        picking = false;
        Texture2D texture = null;
        try
        {
            if (this == null || !isActiveAndEnabled || page == Page.Closed) return;
            if (string.IsNullOrEmpty(path)) { message = "写真は選ばれていません。"; return; }
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            if (new FileInfo(path).Length > PhotoInput.MaxBytes) throw new InvalidDataException();
            var size = NativeGallery.GetImageProperties(path);
            if (size.width <= 0 || size.height <= 0 || (long)size.width * size.height > 50000000 ||
                size.width > 16384 || size.height > 16384) throw new InvalidDataException();
            texture = NativeGallery.LoadImageAtPath(path, 2048, markTextureNonReadable: false, generateMipmaps: false);
#else
            byte[] bytes = PhotoInput.Read(path, false, out int orientation);
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(bytes)) throw new InvalidDataException();
            ResizeAndOrient(ref texture, orientation);
#endif
            if (texture == null || !texture.isReadable) throw new InvalidDataException();
            texture.wrapMode = TextureWrapMode.Clamp;
            AcceptPhoto(texture);
            texture = null;
        }
        catch (Exception) { message = "小さめのJPEGかPNGを選んでください。"; }
        finally
        {
            if (texture != null) Destroy(texture);
            if (!FaceSaveData.ClearPickerCache()) message = "一時画像を消せませんでした。";
        }
    }

    private static void ResizeAndOrient(ref Texture2D source, int orientation)
    {
        float factor = Mathf.Min(1f, 2048f / Mathf.Max(source.width, source.height));
        if (factor == 1f && orientation == 1) return;
        int w = Mathf.Max(1, Mathf.RoundToInt(source.width * factor));
        int h = Mathf.Max(1, Mathf.RoundToInt(source.height * factor));
        var previous = RenderTexture.active;
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
        Texture2D resized = null, upright = null;
        try
        {
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;
            resized = new Texture2D(w, h, TextureFormat.RGBA32, false);
            resized.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            if (orientation != 1)
            {
                upright = new Texture2D(orientation >= 5 ? h : w, orientation >= 5 ? w : h, TextureFormat.RGBA32, false);
                var src = resized.GetPixelData<Color32>(0);
                var dst = upright.GetPixelData<Color32>(0);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        dst[PhotoInput.Destination(x, y, w, h, orientation)] = src[y * w + x];
                Destroy(resized);
                resized = upright;
                upright = null;
            }
            resized.Apply(false);
            Destroy(source);
            source = resized;
            resized = null;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            if (resized != null) Destroy(resized);
            if (upright != null) Destroy(upright);
        }
    }

    private void AcceptPhoto(Texture2D texture)
    {
        if (photo != null) Destroy(photo);
        photo = texture;
        zoom = 1f;
        pan = Vector2.zero;
        previousPinch = 0f;
        ShowPhotoPanel();
    }

    private Vector2 ImageSize => photo == null ? Vector2.one :
        new Vector2(photo.width, photo.height) / Mathf.Min(photo.width, photo.height) * zoom;

    private void ClampPan()
    {
        Vector2 extent = (ImageSize - Vector2.one) * 0.5f;
        pan.x = Mathf.Clamp(pan.x, -extent.x, extent.x);
        pan.y = Mathf.Clamp(pan.y, -extent.y, extent.y);
    }

    private bool InsideCrop(Vector2 position)
    {
        return cropRect != null && RectTransformUtility.RectangleContainsScreenPoint(cropRect, position);
    }

    private void FitPanel(RectTransform panel)
    {
        Rect safe = Screen.safeArea;
        var parent = (RectTransform)transform;
        if (safe.width <= 0 || safe.height <= 0) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.min, null, out var min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.max, null, out var max);
        panel.anchoredPosition = (min + max) * .5f - parent.rect.center;
        panel.localScale = Vector3.one * Mathf.Min(1f, Mathf.Min((max.x - min.x) / (panel.rect.width + 24),
            (max.y - min.y) / (panel.rect.height + 24)));
    }

    private void Update()
    {
        if (deleteUntil > 0 && Time.unscaledTime >= deleteUntil) { deleteUntil = 0; message = ""; }
        if (page != Page.Closed) FitPanel((RectTransform)(page == Page.Mode ? modePage : cropPage).transform);
        if (page == Page.Camera) UpdatePreview();
        if (modeStatus != null) modeStatus.text = message ?? "";
        if (cropStatus != null) cropStatus.text = message ?? "";
        if (page != Page.Crop || photo == null || picking) return;
        if (Mouse.current != null)
        {
            Vector2 mouse = Mouse.current.position.ReadValue();
            if (Mouse.current.leftButton.wasPressedThisFrame) mouseDragging = InsideCrop(mouse);
            if (!Mouse.current.leftButton.isPressed) mouseDragging = false;
            if (mouseDragging && (Touchscreen.current == null || !Touchscreen.current.primaryTouch.press.isPressed))
            {
                Vector2 delta = mouse - lastMouse;
                if (!Mouse.current.leftButton.wasPressedThisFrame)
                    pan += new Vector2(delta.x, -delta.y) / ScreenCropWidth();
                ClampPan();
            }
            lastMouse = mouse;
            float wheel = Mouse.current.scroll.ReadValue().y;
            if (wheel != 0 && InsideCrop(mouse))
            { zoom = Mathf.Clamp(zoom * Mathf.Exp(wheel * .001f), 1, 5); ClampPan(); }
        }
        if (Touchscreen.current != null)
        {
            Vector2 first = Vector2.zero, second = Vector2.zero;
            int count = 0;
            foreach (var touch in Touchscreen.current.touches)
            {
                if (!touch.press.isPressed) continue;
                Vector2 pos = touch.position.ReadValue();
                if (!InsideCrop(pos)) continue;
                if (count == 0)
                {
                    first = pos;
                    int id = touch.touchId.ReadValue();
                    if (touchId == id)
                    {
                        Vector2 delta = pos - lastTouch;
                        pan += new Vector2(delta.x, -delta.y) / ScreenCropWidth();
                        ClampPan();
                    }
                    touchId = id; lastTouch = pos;
                }
                else second = pos;
                if (++count == 2) break;
            }
            if (count == 2)
            {
                float distance = Vector2.Distance(first, second);
                if (previousPinch > 1)
                { zoom = Mathf.Clamp(zoom * distance / previousPinch, 1, 5); ClampPan(); }
                previousPinch = distance; touchId = -1; mouseDragging = false;
            }
            else { previousPinch = 0; if (count == 0) touchId = -1; }
        }
        RefreshPhoto();
    }

    private Texture2D Bake()
    {
        Vector2 size = ImageSize;
        // Texture coordinates have their origin at the bottom left.
        Vector2 scale = new Vector2(1f / size.x, 1f / size.y);
        Vector2 offset = new Vector2(0.5f - scale.x * (0.5f + pan.x),
                                     0.5f - scale.y * (0.5f - pan.y));
        var rt = RenderTexture.GetTemporary(512, 512, 0, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        Texture2D result = null;
        try
        {
            Graphics.Blit(photo, rt, scale, offset);
            RenderTexture.active = rt;
            result = new Texture2D(512, 512, TextureFormat.RGBA32, false);
            result.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
            result.Apply();
            return result;
        }
        catch { if (result != null) Destroy(result); throw; }
        finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(rt); }
    }

    private void Confirm()
    {
        if (page == Page.Camera) { Capture(); return; }
        if (picking || photo == null || loader == null) return;
        Texture2D result = null;
        try
        {
            result = Bake();
            if (!FaceSaveData.SaveCustom(result, out message)) return;
            var target = loader;
            string scene = destination;
            Close();
            target.BeginNewGame(scene);
        }
        catch (Exception) { message = "決定できませんでした。"; }
        finally { if (result != null) Destroy(result); }
    }

}
