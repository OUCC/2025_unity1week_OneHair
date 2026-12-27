using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public class TitlePhotoUploader : MonoBehaviour
{
    private enum Page { Closed, Mode, Crop }
    private Page page;
    private SceneLoader loader;
    private string destination, message;
    private Texture2D photo, guide;
    private float zoom = 1f, previousPinch;
    // Crop-relative offset, measured in crop widths.
    private Vector2 pan;
    private bool picking;
    private const float CropSize = 330f;
    private float uiScale;
    private GameObject blocker;
    private Font uiFont;
    private int touchId = -1;
    private Vector2 lastTouch;

    private RectTransform panel, panelShadow, cropRect, photoRect;
    private Slider zoomSlider;
    private Text status;
    private Vector2 lastMouse;
    private bool mouseDragging;
    private Sprite panelSprite, shadowSprite, cardSprite;
    private Texture2D cardTexture, defaultIcon, customIcon;
    private Sprite defaultIconSprite, customIconSprite;
    private static readonly Color Gold = new Color(.82f, .70f, .48f, 1f);
    private static readonly Color Cream = new Color(1f, .91f, .73f, 1f);


    private void BlockTitleInput()
    {
        if (blocker != null) return;
        // Reuse the title scene's existing panel artwork.
        foreach (var sceneImage in FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (sceneImage.name == "PanelSurface" && sceneImage.sprite != null) panelSprite = sceneImage.sprite;
            if (sceneImage.name == "PanelShadow" && sceneImage.sprite != null) shadowSprite = sceneImage.sprite;
        }
        EnsureArtwork();
        blocker = new GameObject("FaceSelection", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var canvas = blocker.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var backdrop = MakeRect("Backdrop", blocker.transform, Vector2.zero, Vector2.one, Vector2.zero);
        backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
        var image = backdrop.gameObject.AddComponent<Image>();
        image.color = new Color(.035f, .05f, .045f, .58f);
        panel = MakeRect("Panel", backdrop, Vector2.one * .5f, Vector2.one * .5f, new Vector2(480, 540));
        var shadow = MakeRect("PanelShadow", backdrop, Vector2.one * .5f, Vector2.one * .5f, new Vector2(500, 560));
        panelShadow = shadow;
        shadow.anchoredPosition = new Vector2(0, -7);
        var shadowImage = shadow.gameObject.AddComponent<Image>();
        shadowImage.sprite = shadowSprite != null ? shadowSprite : cardSprite;
        shadowImage.color = new Color(0, 0, 0, .75f);
        shadowImage.raycastTarget = false;
        shadow.SetSiblingIndex(panel.GetSiblingIndex());
        var surface = panel.gameObject.AddComponent<Image>();
        surface.sprite = panelSprite != null ? panelSprite : cardSprite;
        surface.color = Color.white;
        surface.raycastTarget = true;
        if (EventSystem.current == null)
        {
            var events = new GameObject("FaceSelectionEvents", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(blocker.transform, false);
        }
        ResizePanel();
    }

    private static RectTransform MakeRect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min; rect.anchorMax = max;
        rect.sizeDelta = size; rect.anchoredPosition = Vector2.zero;
        return rect;
    }

    private void ResizePanel()
    {
        if (panel == null) return;
        Vector2 size = page == Page.Mode ? new Vector2(640, 470) : new Vector2(480, 540);
        panel.sizeDelta = size;
        if (panelShadow != null) panelShadow.sizeDelta = size + new Vector2(20, 20);
        uiScale = .95f * Mathf.Min(Screen.width / size.x, Screen.height / size.y);
        panel.localScale = Vector3.one * uiScale;
        if (panelShadow != null) panelShadow.localScale = Vector3.one * uiScale;
    }

    private RectTransform Place(string name, float x, float y, float w, float h, Transform parent = null)
    {
        var rect = MakeRect(name, parent != null ? parent : panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(w, h));
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        return rect;
    }

    private Text Label(string value, float x, float y, float w, float h, Transform parent = null)
    {
        var rect = Place("Label", x, y, w, h, parent);
        var label = rect.gameObject.AddComponent<Text>();
        label.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 18; label.color = Cream;
        label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
        label.text = value;
        return label;
    }

    private void ButtonAt(string value, float x, float y, float w, float h, UnityEngine.Events.UnityAction action)
    {
        var rect = Place("Button", x, y, w, h);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = cardSprite;
        image.type = Image.Type.Sliced;
        image.color = Color.white;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        Label(value, 0, 0, w, h, rect);
    }

    private void Rule(float x, float y, float width)
    {
        var rect = Place("GoldRule", x, y, width, 1);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = Gold; image.raycastTarget = false;
    }

    private void ModeCard(string title, string description, float x, Sprite icon,
        UnityEngine.Events.UnityAction action)
    {
        var rect = Place("ModeCard", x, 161, 282, 176);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = cardSprite; image.type = Image.Type.Sliced;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        rect.gameObject.AddComponent<MenuButtonMotion>();
        var iconRect = Place("FaceIcon", 114, 10, 54, 54, rect);
        var iconImage = iconRect.gameObject.AddComponent<Image>();
        iconImage.sprite = icon; iconImage.raycastTarget = false;
        var main = Label(title, 8, 68, 266, 32, rect);
        main.fontSize = 21;
        var sub = Label(description, 8, 101, 266, 27, rect);
        sub.fontSize = 14; sub.color = Gold;
        var select = Label("選択する  ›", 8, 136, 266, 25, rect);
        select.fontSize = 13; select.color = Gold;
    }

    private void EnsureArtwork()
    {
        if (cardSprite != null) return;
        const int w = 96, h = 64, radius = 12;
        cardTexture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float dx = Mathf.Max(Mathf.Abs(x + .5f - w * .5f) - (w * .5f - radius), 0);
            float dy = Mathf.Max(Mathf.Abs(y + .5f - h * .5f) - (h * .5f - radius), 0);
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            Color c = d > radius ? Color.clear : d > radius - 2 ? Gold :
                Color.Lerp(new Color(.12f, .19f, .16f), new Color(.22f, .30f, .24f), (float)y / h);
            cardTexture.SetPixel(x, y, c);
        }
        cardTexture.Apply();
        cardSprite = Sprite.Create(cardTexture, new Rect(0, 0, w, h), Vector2.one * .5f, 100,
            0, SpriteMeshType.FullRect, new Vector4(14, 14, 14, 14));
        defaultIcon = MakeFaceIcon(false);
        customIcon = MakeFaceIcon(true);
        defaultIconSprite = Sprite.Create(defaultIcon, new Rect(0, 0, 64, 64), Vector2.one * .5f);
        customIconSprite = Sprite.Create(customIcon, new Rect(0, 0, 64, 64), Vector2.one * .5f);
    }

    private static Texture2D MakeFaceIcon(bool custom)
    {
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
        for (int x = 0; x < 64; x++)
        {
            float u = (x - 31.5f) / 22f, v = (y - 32f) / 27f;
            float r = Mathf.Sqrt(u * u + v * v);
            bool border = Mathf.Abs(r - 1f) < .055f;
            bool eyes = !custom && y > 35 && y < 39 && (Mathf.Abs(x - 24) < 3 || Mathf.Abs(x - 39) < 3);
            bool mouth = !custom && y > 20 && y < 23 && x > 26 && x < 38;
            bool corners = custom && ((x < 11 || x > 52) && (y < 12 || y > 51)) &&
                (x < 7 || x > 56 || y < 8 || y > 55);
            tex.SetPixel(x, y, border || eyes || mouth || corners ? Gold : Color.clear);
        }
        tex.Apply(); return tex;
    }

    private void Rebuild()
    {
        if (panel == null) return;
        for (int i = panel.childCount - 1; i >= 0; i--)
        {
            var child = panel.GetChild(i).gameObject;
            child.SetActive(false); Destroy(child);
        }
        cropRect = photoRect = null; zoomSlider = null;
        if (page == Page.Mode)
        {
            var eyebrow = Label("NEW GAME  /  FACE SELECT", 40, 24, 560, 22);
            eyebrow.fontSize = 12; eyebrow.color = Gold;
            var title = Label("顔の選択", 40, 46, 560, 44);
            title.fontSize = 28;
            Rule(55, 99, 530);
            var intro = Label("プレイする顔を選んでください", 40, 111, 560, 30);
            intro.fontSize = 15;
            ModeCard("デフォルトの顔", "いつもの顔で冒険を開始", 28, defaultIconSprite, () =>
            {
                FaceSaveData.SaveDefault();
                var target = loader; string scene = destination;
                Close(); target.BeginNewGame(scene);
            });
            ModeCard("顔はめモード", "画像を選んで顔の位置を調整", 330, customIconSprite, Pick);
            var hint = Label("画像はこの端末に保存されます", 40, 350, 560, 26);
            hint.fontSize = 13; hint.color = Gold;
        }
        else if (page == Page.Crop)
        {
            var heading = Label("顔はめ  /  位置調整", 20, 5, 440, 26);
            heading.fontSize = 19;
            var instruction = Label("目と口をガイドに合わせてください", 20, 29, 440, 23);
            instruction.fontSize = 13; instruction.color = Gold;
            cropRect = Place("Crop", 75, 55, CropSize, CropSize);
            cropRect.gameObject.AddComponent<RectMask2D>();
            photoRect = MakeRect("Photo", cropRect, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero);
            var raw = photoRect.gameObject.AddComponent<RawImage>();
            raw.texture = photo; raw.raycastTarget = false;
            var guideRect = MakeRect("Guide", cropRect, Vector2.zero, Vector2.one, Vector2.zero);
            guideRect.offsetMin = guideRect.offsetMax = Vector2.zero;
            var guideImage = guideRect.gameObject.AddComponent<RawImage>();
            if (guide == null) guide = MakeGuide();
            guideImage.texture = guide; guideImage.raycastTarget = false;
            Label("ズーム", 40, 392, 80, 30);
            var sliderRect = Place("Zoom", 130, 398, 305, 22);
            var track = MakeRect("Track", sliderRect, Vector2.zero, Vector2.one, Vector2.zero);
            track.offsetMin = new Vector2(0, 8); track.offsetMax = new Vector2(0, -8);
            track.gameObject.AddComponent<Image>().color = Color.gray;
            var handle = MakeRect("Handle", sliderRect, Vector2.one * .5f, Vector2.one * .5f, new Vector2(20, 26));
            var handleImage = handle.gameObject.AddComponent<Image>();
            zoomSlider = sliderRect.gameObject.AddComponent<Slider>();
            zoomSlider.handleRect = handle; zoomSlider.targetGraphic = handleImage;
            zoomSlider.minValue = 1; zoomSlider.maxValue = 5; zoomSlider.value = zoom;
            zoomSlider.onValueChanged.AddListener(v => { zoom = v; ClampPan(); });
            ButtonAt("画像を選び直す", 40, 435, 170, 40, Pick);
            ButtonAt("確定", 280, 435, 160, 40, Confirm);
            RefreshPhoto();
        }
        ButtonAt("戻る", 40, page == Page.Mode ? 394 : 490, 100, 35, () =>
        {
            if (page == Page.Crop) { page = Page.Mode; message = ""; ResizePanel(); Rebuild(); }
            else Close();
        });
        status = Label(message ?? "", 145, page == Page.Mode ? 387 : 480,
            page == Page.Mode ? 455 : 325, 55);
        status.fontSize = 13;
        ResizePanel();
    }

    private void RefreshPhoto()
    {
        if (photoRect == null) return;
        photoRect.sizeDelta = ImageSize * CropSize;
        photoRect.anchoredPosition = new Vector2(pan.x, -pan.y) * CropSize;
        if (zoomSlider != null) zoomSlider.SetValueWithoutNotify(zoom);
    }

    public void Open(SceneLoader sceneLoader, string sceneName)
    {
        loader = sceneLoader;
        destination = sceneName;
        message = "";
        page = Page.Mode;
        if (uiFont == null) uiFont = Resources.Load<Font>("FaceSelectionFont");
        BlockTitleInput();
        mouseDragging = false;
        Rebuild();
    }

    private void OnDestroy()
    {
        if (photo != null) Destroy(photo);
        if (guide != null) Destroy(guide);
        if (blocker != null) Destroy(blocker);
        if (defaultIconSprite != null) Destroy(defaultIconSprite);
        if (customIconSprite != null) Destroy(customIconSprite);
        if (cardSprite != null) Destroy(cardSprite);
        if (defaultIcon != null) Destroy(defaultIcon);
        if (customIcon != null) Destroy(customIcon);
        if (cardTexture != null) Destroy(cardTexture);
    }

    private void Close()
    {
        page = Page.Closed;
        if (blocker != null) Destroy(blocker);
        blocker = null;
        mouseDragging = false;
        if (photo != null) Destroy(photo);
        photo = null;
    }

    private void Pick()
    {
        if (picking) return;
        message = "";
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_EDITOR) && STANDALONE_FILE_BROWSER
        try
        {
            var paths = SFB.StandaloneFileBrowser.OpenFilePanel("画像を選択", "", new[] {
                new SFB.ExtensionFilter("Images", "png", "jpg", "jpeg") }, false);
            if (paths.Length > 0 && !string.IsNullOrEmpty(paths[0]))
                ReceiveBytes(File.ReadAllBytes(paths[0]));
        }
        catch (Exception e) { message = e.Message; }
#elif (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR && NATIVE_GALLERY
        picking = true;
        try
        {
            NativeGallery.GetImageFromGallery(texture =>
            {
                picking = false;
                if (texture != null) AcceptPhoto(texture);
            }, "画像を選択", "image/*", 2048, markTextureNonReadable: false);
        }
        catch (Exception e) { picking = false; message = e.Message; }
#elif UNITY_EDITOR
        string path = UnityEditor.EditorUtility.OpenFilePanel("画像を選択", "", "");
        if (!string.IsNullOrEmpty(path))
        {
            try { ReceiveBytes(File.ReadAllBytes(path)); }
            catch (Exception e) { message = e.Message; }
        }
#else
        message = "画像選択プラグインを導入してください。";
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
        page = Page.Crop;
        message = "";
        touchId = -1;
        Rebuild();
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
        if (blocker == null) return;
        ResizePanel();
        if (status != null && status.text != (message ?? "")) status.text = message ?? "";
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
                    pan += new Vector2(delta.x, -delta.y) / (CropSize * uiScale);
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
                        pan += new Vector2(delta.x, -delta.y) / (CropSize * uiScale);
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

    private static Texture2D MakeGuide()
    {
        const int n = 256;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
            float ellipse = Mathf.Sqrt(Mathf.Pow((u - 0.5f) / 0.43f, 2) + Mathf.Pow((v - 0.5f) / 0.48f, 2));
            bool outline = Mathf.Abs(ellipse - 1f) < 0.012f;
            bool eyes = Vector2.Distance(new Vector2(u, v), new Vector2(.35f, .6f)) < .035f ||
                        Vector2.Distance(new Vector2(u, v), new Vector2(.65f, .6f)) < .035f;
            bool mouth = Mathf.Pow((u - .5f) / .075f, 2) + Mathf.Pow((v - .3f) / .022f, 2) < 1;
            pixels[y * n + x] = outline || eyes || mouth ? new Color32(80, 220, 255, 150) :
                new Color32(0, 0, 0, (byte)(ellipse > 1f ? 100 : 0));
        }
        tex.SetPixels32(pixels); tex.Apply(); return tex;
    }
}
