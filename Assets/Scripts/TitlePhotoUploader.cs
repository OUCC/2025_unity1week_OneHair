using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.TextCore.LowLevel;

public class TitlePhotoUploader : MonoBehaviour
{
    private enum Page { Closed, Mode, Crop }
    [SerializeField] private GameObject modePage, cropPage;
    [SerializeField] private RectTransform cropRect, photoRect;
    [SerializeField] private RawImage photoImage;
    [SerializeField] private Slider zoomSlider;
    [SerializeField] private Button defaultButton, customButton, modeBackButton, cropBackButton, pickButton, confirmButton;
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
    private int touchId = -1;

    private void Awake()
    {
        ConfigureSelectionTypography();
        defaultButton.onClick.AddListener(StartDefault);
        customButton.onClick.AddListener(Pick);
        modeBackButton.onClick.AddListener(Close);
        cropBackButton.onClick.AddListener(ShowMode);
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
        page = Page.Mode;
        message = "";
        modePage.SetActive(true);
        cropPage.SetActive(false);
        mouseDragging = false;
    }

    private void ShowCrop()
    {
        page = Page.Crop;
        message = "";
        touchId = -1;
        previousPinch = 0;
        mouseDragging = false;
        modePage.SetActive(false);
        cropPage.SetActive(true);
        photoImage.texture = photo;
        RefreshPhoto();
    }

    private void StartDefault()
    {
        if (loader == null) return;
        FaceSaveData.SaveDefault();
        var target = loader;
        string scene = destination;
        Close();
        target.BeginNewGame(scene);
    }

    private void Close()
    {
        page = Page.Closed;
        mouseDragging = false;
        if (photoImage != null) photoImage.texture = null;
        if (photo != null) Destroy(photo);
        photo = null;
        gameObject.SetActive(false);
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

    private float ScreenCropWidth()
    {
        var corners = new Vector3[4];
        cropRect.GetWorldCorners(corners);
        return Mathf.Max(1f, Vector2.Distance(RectTransformUtility.WorldToScreenPoint(null, corners[0]),
            RectTransformUtility.WorldToScreenPoint(null, corners[3])));
    }

    private void Pick()
    {
        if (picking) return;
        message = "";
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_EDITOR
        picking = true;
        try
        {
            SFB.StandaloneFileBrowser.OpenFilePanelAsync("画像を選択", "", new[] {
                new SFB.ExtensionFilter("Images", "png", "jpg", "jpeg") }, false, paths =>
            {
                picking = false;
                if (this == null || page == Page.Closed || paths == null || paths.Length == 0 ||
                    string.IsNullOrEmpty(paths[0])) return;
                try { ReceiveBytes(File.ReadAllBytes(paths[0])); }
                catch (Exception e) { message = "画像を読み込めませんでした。 " + e.Message; }
            });
        }
        catch (Exception e) { picking = false; message = e.Message; }
#elif UNITY_IOS || UNITY_ANDROID
        picking = true;
        try
        {
            NativeGallery.GetImageFromGallery(path =>
            {
                picking = false;
                if (this == null || page == Page.Closed || string.IsNullOrEmpty(path)) return;
                try
                {
                    var texture = NativeGallery.LoadImageAtPath(path, 2048, markTextureNonReadable: false,
                        generateMipmaps: false);
                    if (texture == null) { message = "画像を読み込めませんでした。"; return; }
                    AcceptPhoto(texture);
                }
                catch (Exception e) { message = "画像を読み込めませんでした。 " + e.Message; }
            }, "画像を選択", "image/*");
        }
        catch (Exception e) { picking = false; message = e.Message; }
#else
        message = "このプラットフォームでは画像選択を利用できません。";
#endif
    }

    private void ReceiveBytes(byte[] bytes)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(bytes, markNonReadable: false))
        {
            Destroy(texture);
            message = "画像を読み込めませんでした。";
            return;
        }
        AcceptPhoto(texture);
    }

    private void AcceptPhoto(Texture2D texture)
    {
        if (!texture.isReadable)
        {
            Destroy(texture);
            message = "画像の Read/Write が無効です。";
            return;
        }
        if (photo != null) Destroy(photo);
        photo = texture;
        zoom = 1f;
        pan = Vector2.zero;
        previousPinch = 0f;
        ShowCrop();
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

    private void Update()
    {
        if (modeStatus != null) modeStatus.text = message ?? "";
        if (cropStatus != null) cropStatus.text = message ?? "";
        if (page != Page.Crop) return;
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
        try
        {
            Graphics.Blit(photo, rt, scale, offset);
            RenderTexture.active = rt;
            var result = new Texture2D(512, 512, TextureFormat.RGBA32, false);
            result.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
            result.Apply();
            return result;
        }
        finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(rt); }
    }

    private void Confirm()
    {
        if (photo == null || loader == null) return;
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
        catch (Exception e) { message = e.Message; }
        finally { if (result != null) Destroy(result); }
    }

}
