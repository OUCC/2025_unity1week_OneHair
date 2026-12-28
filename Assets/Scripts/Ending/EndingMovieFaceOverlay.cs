using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>保存した顔を表情付きで本編映像に合成する。座標は映像左上基準。</summary>
public sealed class EndingMovieFaceOverlay : MonoBehaviour
{
    [System.Serializable]
    private struct Mark
    {
        public float time, x, y, width, height, opacity;
        // End1Movie の 640 x 360 フレーム上で測った顔の矩形。原点は左上。
        public Mark(float time, float x, float y, float width, float height, float opacity = 1)
        {
            this.time = time; this.x = x / 640f; this.y = y / 360f;
            this.width = width / 640f; this.height = height / 360f; this.opacity = opacity;
        }
    }

    private static readonly Mark[] Marks = {
        new Mark(0,    356, 227, 43, 58),
        new Mark(1,    350, 229, 44, 60),
        new Mark(1.5f, 327, 232, 47, 61),
        new Mark(2,    285, 244, 56, 70),
        new Mark(2.5f, 241, 255, 64, 80),
        new Mark(3.5f, 233, 255, 77, 94),
        new Mark(4,    260, 262, 88, 105),
        new Mark(4.5f, 263, 248, 96, 133),
        new Mark(4.85f, 290, 247, 76, 98),
        new Mark(5,    317, 244, 65, 82),
        new Mark(5.5f, 317, 251, 47, 61),
        new Mark(6,    318, 299, 33, 44),
        new Mark(6.2f, 318, 325, 25, 33, 0)
    };

    [SerializeField, Range(.7f, 1.3f)] private float faceSize = 1f;
    [SerializeField] private Vector2 positionOffset;
    private VideoPlayer player;
    private RawImage overlay;
    private FaceEmotionController controller;
    private Texture2D photo, maskTexture;
    private Sprite photoSprite, maskSprite;
    private Material material;
    private RenderTexture faceTarget;
    private GameObject stage;
    private bool surprised;

    public void Initialize(VideoPlayer video, RawImage movie)
    {
        if (FaceSaveData.Mode != FaceMode.CustomFace || video == null || movie == null || stage != null) return;
        photo = FaceSaveData.LoadPhoto();
        var template = Resources.Load<Material>("EndingFaceMaterial");
        if (photo == null || template == null)
        {
            if (photo != null) Destroy(photo);
            return;
        }
        player = video;

        // 専用カメラで SpriteRenderer と SpriteMask を透明なテクスチャへ描画する。
        const int faceLayer = 31;
        stage = new GameObject("Ending face render stage");
        stage.transform.position = new Vector3(10000, 10000, 10000);
        var cameraObject = new GameObject("Face camera", typeof(Camera));
        cameraObject.transform.SetParent(stage.transform, false);
        cameraObject.transform.localPosition = new Vector3(0, 0, -10);
        var cam = cameraObject.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = .5f;
        cam.aspect = 1f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.clear;
        cam.cullingMask = 1 << faceLayer;
        cam.depth = -100;
        cam.allowHDR = false;
        cam.allowMSAA = false;
        faceTarget = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32);
        faceTarget.name = "Ending face";
        faceTarget.Create();
        cam.targetTexture = faceTarget;

        var faceObject = new GameObject("Face", typeof(SpriteRenderer));
        faceObject.SetActive(false);
        faceObject.layer = faceLayer;
        faceObject.transform.SetParent(stage.transform, false);
        var renderer = faceObject.GetComponent<SpriteRenderer>();
        int side = Mathf.Min(photo.width, photo.height);
        photoSprite = Sprite.Create(photo, new Rect((photo.width-side)/2, (photo.height-side)/2, side, side),
            new Vector2(.5f, .5f), side);
        renderer.sprite = photoSprite;
        material = new Material(template);
        material.SetFloat("_WarpPower", 1.25f);
        renderer.sharedMaterial = material;
        renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

        var maskObject = new GameObject("Face mask", typeof(SpriteMask));
        maskObject.layer = faceLayer;
        maskObject.transform.SetParent(stage.transform, false);
        const int n = 128;
        maskTexture = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float v = (y + .5f) / n;
            // 下顎側を細くして背景や首へのはみ出しを抑える。
            float taper = Mathf.Lerp(.76f, 1f, Mathf.SmoothStep(0, .55f, v));
            float dx = (x + .5f - n * .5f) / (n * .48f * taper);
            float dy = (v - .5f) / .49f;
            pixels[y*n+x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01((1 - dx*dx - dy*dy) * 16)));
        }
        maskTexture.SetPixels32(pixels);
        maskTexture.Apply();
        maskSprite = Sprite.Create(maskTexture, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
        maskObject.GetComponent<SpriteMask>().sprite = maskSprite;
        // FaceChangeTest の驚き用の眉・目などを同じ配置で使用する。
        var surpriseTemplate = Resources.Load<GameObject>("EndingSurprisedOverlay");
        GameObject surpriseOverlay = null;
        if (surpriseTemplate != null)
        {
            surpriseOverlay = Instantiate(surpriseTemplate, stage.transform, false);
            foreach (var child in surpriseOverlay.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = faceLayer;
            foreach (var sprite in surpriseOverlay.GetComponentsInChildren<SpriteRenderer>(true))
                sprite.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            surpriseOverlay.SetActive(false);
        }
        controller = faceObject.AddComponent<FaceEmotionController>();
        ConfigureController(controller, renderer, faceObject.transform, surpriseOverlay);
        faceObject.SetActive(true);
        controller.SetPhoto(photo);
        // シェーダー側にも同じ輪郭を指定して境界の透過を保持する。
        renderer.material.SetTexture("_MaskTex", maskTexture);
        controller.SetEmotion(FaceEmotion.Normal);

        var go = new GameObject("Custom face on movie", typeof(RectTransform), typeof(RawImage));
        var rect = (RectTransform)go.transform;
        rect.SetParent(movie.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        overlay = go.GetComponent<RawImage>();
        overlay.texture = faceTarget;
        overlay.raycastTarget = false;
        overlay.enabled = false;
    }

    // 既存の表情コンポーネントの Inspector 設定を生成時に指定する。
    private static void ConfigureController(FaceEmotionController face, SpriteRenderer renderer, Transform motion,
        GameObject surpriseOverlay)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var type = typeof(FaceEmotionController);
        type.GetField("faceRenderer", flags).SetValue(face, renderer);
        type.GetField("faceTransform", flags).SetValue(face, motion);
        type.GetField("surprisedOverlay", flags).SetValue(face, surpriseOverlay);
        type.GetField("enableDebugKeys", flags).SetValue(face, false);
    }

    private void LateUpdate()
    {
        if (overlay == null || player == null) return;
        // 描画中の動画フレームを基準にして、再生クロックとの差を吸収する。
        float t = player.frame >= 0 && player.frameRate > 0
            ? (float)(player.frame / player.frameRate) : (float)player.time;
        bool visible = player.isPlaying && t >= 0 && t < 6.2f;
        overlay.enabled = visible;
        if (!visible) return;
        int i = 0;
        while (i < Marks.Length - 2 && t > Marks[i + 1].time) i++;
        Mark a = Marks[i], b = Marks[i + 1];
        float f = Mathf.InverseLerp(a.time, b.time, t);
        // 移動中は映像の動きに合わせて線形補間する。
        float x = Mathf.Lerp(a.x, b.x, f), y = Mathf.Lerp(a.y, b.y, f);
        var rect = overlay.rectTransform;
        Vector2 size = ((RectTransform)rect.parent).rect.size;
        rect.anchoredPosition = new Vector2((x - .5f) * size.x, (.5f - y) * size.y) + positionOffset;
        // マスクの透明な余白を補い、元映像の目と口が露出しない幅にする。
        const float maskWidthCompensation = 1.35f;
        rect.sizeDelta = new Vector2(Mathf.Lerp(a.width, b.width, f) * size.x * maskWidthCompensation,
            Mathf.Lerp(a.height, b.height, f) * size.y) * faceSize;
        rect.localRotation = Quaternion.identity;
        overlay.color = new Color(1, 1, 1, Mathf.Lerp(a.opacity, b.opacity, f));
        bool nextSurprised = t >= 1.5f && t < 6.2f;
        if (nextSurprised != surprised)
        {
            surprised = nextSurprised;
            controller.SetEmotion(surprised ? FaceEmotion.Surprised : FaceEmotion.Normal);
        }
    }

    private void OnDestroy()
    {
        if (stage != null) Destroy(stage);
        if (faceTarget != null) { faceTarget.Release(); Destroy(faceTarget); }
        if (material != null) Destroy(material);
        if (photoSprite != null) Destroy(photoSprite);
        if (maskSprite != null) Destroy(maskSprite);
        if (maskTexture != null) Destroy(maskTexture);
        if (photo != null) Destroy(photo);
    }
}
