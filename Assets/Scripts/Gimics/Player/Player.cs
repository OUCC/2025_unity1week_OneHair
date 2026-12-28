using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Player : MonoBehaviour
{
	public event System.Action<Player> Jumped;
	[Header("Hair Specs")]
	public float minLength = 0.5f;
	public float maxLength = 2.0f;
	public float extendDuration = 0.1f;
	public float rootOffset = 0.5f;

	[Header("Kick")]
	public KickTrigger kickTrigger;
	public float kickRange = 1.2f;
	public int segmentCount = 5;
	public float segmentWaviness = 0.3f;
	public float kickForce = 20f;
	public float kickUpperForce = 10f;
	public float kickCooldown = 1.0f;
	public float kickFlashTime = 0.1f;

	[Header("HP Settings")]
	public Slider hpSlider;
	[SerializeField] private GameObject[] hpDecorations;
	public float maxHP = 100f;
	public float currentHP = 100f;

	[Header("Grapple")]
	public float swingForce = 20f;

	[Header("Hair Color")]
	[SerializeField] private Color currentHairColor = Color.black;

	[Header("References")]
	public LineRenderer hairRenderer;
	public Animator faceAnimator;
	[Tooltip("キャラクター本体のSpriteRenderer（未設定時は自動取得）")]
	public SpriteRenderer characterSprite;

	[Header("Face Settings (Random Range)")]
	public int strainFaceMin = 1;
	public int strainFaceMax = 3;
	public int kickFaceMin = 3;
	public int kickFaceMax = 4;

	[Header("Face Mode")]
	[SerializeField] private FaceEmotionController customFace;
	// Index matches the existing Animator Face integer. -1 represents Normal.
	[SerializeField]
	private FaceEmotion[] customEmotionByIndex = {
		FaceEmotion.Angry, FaceEmotion.Surprised, FaceEmotion.Crying, FaceEmotion.PaleFear,
		FaceEmotion.Angry, FaceEmotion.Surprised, FaceEmotion.Crying, FaceEmotion.PaleFear
	};
	private FaceMode faceMode;
	private Texture2D loadedFacePhoto;
	private FaceEmotion? lastCustomEmotion;

	[Header("Effects")]
	[SerializeField] private GameObject jumpEffectPrefab;
	[SerializeField] private GameObject extendEffectPrefab;
	[SerializeField] private GameObject grappleHitEffectPrefab;
	[Header("Hair Feedback")]
	[SerializeField] private AudioClip grappleClickClip;
	[SerializeField, Range(0f, 1f)] private float grappleClickVolume = 0.65f;
	[SerializeField] private AudioClip blockedHairClip;
	[SerializeField, Range(0f, 1f)] private float blockedHairVolume = 0.45f;
	private Collider2D blockedHairCollider;
	private Vector2 blockedHairPoint;
	private float blockedHairTime;
	[SerializeField, Min(0.01f)] private float releaseSettleTime = 0.16f;
	[SerializeField, Min(0f)] private float speedBend = 0.055f;
	[Header("Kick Feedback")]
	[SerializeField, Range(0f, 2f)] private float kickImpactStrength = 1f;
	[SerializeField] private AudioClip kickThumpClip;
	[SerializeField, Range(0f, 1f)] private float kickThumpVolume = 0.5f;
	private float attachVisualTime;
	private float releaseVisualTime;
	private Vector2 releaseOffset;
	private Vector2 extensionTip;

	// =====================
	// 内部
	// =====================
	private Rigidbody2D rb;
	private Camera mainCam;
	private Vector2 mousePos;
	private bool hasAimPosition;

	private float currentLength;
	private bool isExtending;
	private bool isMaxExtended;
	private bool isGrappling;

	private bool extendOnce = false;
	private float kickCooldownTimer;
	private float kickFlashTimer;
	private bool isKickFlashing;

	private Vector2 grapplePoint;
	private Transform grappleTarget;
	private Vector3 grappleLocalPoint;
	private BreakableDamageObject grappledBreakable;

	enum DifficultyLevel { Easy, Normal, Hard }
	float DamageMultiplier()
	{
		switch (currentDifficulty)
		{
			case DifficultyLevel.Easy:
				return 0f;
			case DifficultyLevel.Normal:
				return 0.5f;
			case DifficultyLevel.Hard:
				return 0.8f;
			default:
				return 0f;
		}
	}
	private DistanceJoint2D joint;

	private int currentStrainFaceIndex = -1;
	private int currentKickFaceIndex = -1;
	[Header("Difficulty Settings")]
	[SerializeField] private DifficultyLevel currentDifficulty;
	[Header("Audio")]
	public AudioSource sfxSource;              // 1発系
	public AudioSource grappleLoopSource;      // 掴んでる間ループ
	public AudioClip kickClip;
	public AudioClip grappleLoopClip;
	[SerializeField] private bool enableLegacyGrappleVoice = false;
	[SerializeField, Range(0f, 1f)] private float kickVolume = 0.7f;
	[SerializeField, Range(0f, 1f)] private float grappleVolume = 1f;
	[SerializeField, Range(0f, 4f)] private float grappleBoost = 2f;
	public AudioClip hairPopClip;              // 髪が「スポッ」と抜ける音
	[Header("Air Whoosh")]
	[SerializeField, Min(0.1f)] private float airWhooshDelay = 1.5f;
	[SerializeField, Range(0f, 1f)] private float airWhooshVolume = 0.2f;
	private AudioClip airWhooshClip;
	private float airborneTime;
	private AudioSource airWhooshSource;
	private AudioSource pullingVoiceSource;
	private AudioClip[] pullingVoices;
	[Tooltip("StageAudioLibrary の音声順に対応する Face 番号。0=怒り、1=驚き、2=泣き、3=青ざめ")]
	[SerializeField] private int[] pullingVoiceFaceIndices = { 1, 2, 0, 3 };
	private int pullingVoiceFace = -1;
	private AudioClip healPickupClip;
	private int lastPullingVoice = -1;
	private float nextPullingVoiceTime;
	private readonly ContactPoint2D[] groundContacts = new ContactPoint2D[32];

	[Header("Damage Settings")]
	[SerializeField] private float GrappleDamageAmount = 2.0f;
	[SerializeField] private float GrappleDamageInterval = 0.5f;
	[SerializeField] private float kickDamageAmount = 5f;

	private float GrappleDamageCount = 0f;

	[Header("Hair Fall & Death Animation Settings")]
	[SerializeField] private float hairFallSpeed = 1.5f;
	[SerializeField] private float faceAnimSlowMultiplier = 2.25f; // Faceアニメーションの長さを2.25倍にする
	[SerializeField] private float deathShakeIntensity = 0.12f;
	[SerializeField] private int deathSpinCount = 1;                 // スピン回数（1回で0°に合わせる）
	[SerializeField] private float deathCameraZoomRatio = 0.5f;    // カメラを近づける倍率（小さいほど寄る）
	[SerializeField, Min(0.1f)] private float deathDuration = 1f;
	[SerializeField, Min(0.1f)] private float repeatDeathDuration = 0.4f;
	private static Vector2 lastDeathCheckpoint;
	private static bool hasDeathAtCheckpoint;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	public static void ResetDeathHistory()
	{
		hasDeathAtCheckpoint = false;
		lastDeathCheckpoint = Vector2.zero;
	}

	private bool _isDead = false;
	public bool isDead
	{
		get => _isDead;
		set
		{
			if (value && !_isDead)
			{
				Die();
			}
			else if (!value)
			{
				_isDead = false;
			}
		}
	}

	private Sprite hairDepletedFace;
	private bool showingDepletedSprite;
	private bool isDeathAnimating = false;
	private bool hasHairPopped = false;
	private Vector2 hairFallRoot;
	private Vector2 hairFallTip;
	private Vector2 hairPopVelocity;
	private Vector3 initialSpawnPos;
	private Coroutine deathCoroutine;

	[Header("Physics Limits")]
	[SerializeField] private float maxLinearSpeed = 15f;

	private void Awake()
	{
		if (customFace == null) customFace = GetComponentInChildren<FaceEmotionController>(true);
		faceMode = FaceSaveData.Mode;
		if (faceMode == FaceMode.CustomFace && customFace != null)
		{
			loadedFacePhoto = FaceSaveData.LoadPhoto();
			if (loadedFacePhoto == null)
			{
				Debug.LogWarning("保存済みの顔画像が見つからないため、デフォルトの顔を使用します。");
				faceMode = FaceMode.Default;
			}
		}
		else faceMode = FaceMode.Default;

		if (customFace != null) customFace.gameObject.SetActive(faceMode == FaceMode.CustomFace);
		if (faceAnimator != null)
		{
			faceAnimator.enabled = faceMode == FaceMode.Default;
			if (faceAnimator.gameObject != gameObject)
				faceAnimator.gameObject.SetActive(faceMode == FaceMode.Default);
		}
		if (faceMode == FaceMode.CustomFace)
		{
			customFace.SetPhoto(loadedFacePhoto);
			SetCustomFace(-1);
		}
	}

	private void OnDestroy()
	{
		if (loadedFacePhoto != null) Destroy(loadedFacePhoto);
		headEffects?.Dispose();
		if (hairMaterial != null) Destroy(hairMaterial);
	}

	private void OnDisable()
	{
		ResetAirWhoosh();
		if (pullingVoiceSource != null) pullingVoiceSource.Stop();
		ResetHeadFeedback();
		if (hairRenderer != null) ApplyHairColor();
	}

	private void SetCustomFace(int index)
	{
		if (faceMode != FaceMode.CustomFace || customFace == null) return;
		FaceEmotion emotion = index >= 0 && index < customEmotionByIndex.Length
			? customEmotionByIndex[index] : FaceEmotion.Normal;
		if (lastCustomEmotion == emotion) return;
		customFace.SetEmotion(emotion);
		lastCustomEmotion = emotion;
	}

	void Start()
	{
		MarkArrival();
		airWhooshClip = Resources.Load<AudioClip>("FeelAudio/WindBlow1");
		healPickupClip = Resources.Load<AudioClip>("FeelAudio/HealPickup");
		if (hairRenderer != null)
		{
			var shader = Shader.Find("Sprites/Default");
			if (shader != null)
			{
				hairMaterial = new Material(shader);
				hairRenderer.material = hairMaterial;
			}
		}
		if (sfxSource == null)
		{
			sfxSource = gameObject.AddComponent<AudioSource>();
			sfxSource.playOnAwake = false;
			sfxSource.spatialBlend = 0f;
		}
		if (grappleClickClip == null)
			grappleClickClip = Resources.Load<AudioClip>("FeelAudio/GrappleClick");
		if (blockedHairClip == null)
			blockedHairClip = Resources.Load<AudioClip>("FeelAudio/HairTap");
		if (kickThumpClip == null)
			kickThumpClip = Resources.Load<AudioClip>("FeelAudio/KickThump");
		GameAudioSettings.Register(sfxSource, GameAudioChannel.Effects);
		var audioLibrary = Resources.Load<StageAudioLibrary>("StageAudioLibrary");
		if (audioLibrary != null)
		{
			pullingVoices = audioLibrary.pullingVoices;
			pullingVoiceSource = gameObject.AddComponent<AudioSource>();
			pullingVoiceSource.playOnAwake = false;
			pullingVoiceSource.spatialBlend = 0f;
			GameAudioSettings.Register(pullingVoiceSource, GameAudioChannel.Effects, audioLibrary.pullingVoiceVolume);
		}
		airWhooshSource = gameObject.AddComponent<AudioSource>();
		airWhooshSource.playOnAwake = false;
		airWhooshSource.spatialBlend = 0f;
		airWhooshSource.loop = true;
		airWhooshSource.clip = airWhooshClip;
		GameAudioSettings.Register(airWhooshSource, GameAudioChannel.Effects, airWhooshVolume);
		GameAudioSettings.Register(grappleLoopSource, GameAudioChannel.Effects);
		GameAudioSettings.SetSourceGain(grappleLoopSource, grappleVolume * grappleBoost);
		if (!enableLegacyGrappleVoice && grappleLoopSource != null)
		{
			grappleLoopSource.playOnAwake = false;
			grappleLoopSource.Stop();
		}
		switch (PlayerPrefs.GetInt("Difficulty", 2))
		{
			case 1:
				currentDifficulty = DifficultyLevel.Easy;
				break;
			case 2:
				currentDifficulty = DifficultyLevel.Normal;
				break;
			case 3:
				currentDifficulty = DifficultyLevel.Hard;
				break;
		}
		SetHealthDisplayVisible(currentDifficulty != DifficultyLevel.Easy);

		rb = GetComponent<Rigidbody2D>();
		mainCam = Camera.main;
		initialSpawnPos = transform.position;

		hairRenderer.positionCount = 2;
		hairRenderer.useWorldSpace = true;

		if (characterSprite == null)
		{
			characterSprite = GetComponent<SpriteRenderer>();
			if (characterSprite == null)
				characterSprite = GetComponentInChildren<SpriteRenderer>();
		}

		if (characterSprite != null && hairRenderer != null)
		{
			hairRenderer.sortingLayerID = characterSprite.sortingLayerID;
			hairRenderer.sortingOrder = characterSprite.sortingOrder;
		}

		if (faceMode == FaceMode.Default)
			hairDepletedFace = Resources.Load<Sprite>("HairDepletedFace");
		goal = FindFirstObjectByType<Goal>();
		headEffects = new HeadEffects(transform, hairRenderer);
		currentLength = minLength;
		UpdateHP();
		ApplyHairColor();
	}

	void Update()
	{
		if (Time.timeScale <= 0f)
		{
			ResetAirWhoosh();
			return;
		}
		bool isPlaying = GameManager.Instance == null || GameManager.Instance.IsPlaying();
		if (!isPlaying || isDead) ResetAirWhoosh();

		if (isPlaying && !isDead)
		{
			bool touch = MobilePlayerControls.Active != null;
			if (!touch && (Mouse.current == null || Keyboard.current == null)) return;

			if (kickCooldownTimer > 0)
				kickCooldownTimer -= Time.deltaTime;

			if (touch)
			{
				MobilePlayerControls.Active.SetInitialAim(transform.up);
				Vector2 aim = MobilePlayerControls.Active.Aim;
				if (aim.sqrMagnitude > 0.01f)
				{
					mousePos = (Vector2)transform.position + aim * 5f;
					hasAimPosition = true;
				}
			}
			else if (mainCam != null)
			{
				mousePos = mainCam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
				hasAimPosition = true;
			}
			if (touch) HandleTouchInput();
			else HandleInput();
		}
		else if (!isPlaying && !isDead)
		{
			ForceStop();
		}


		if (isDead && hasHairPopped)
		{
			UpdateHairFall();
		}
	}

	void LateUpdate()
	{
		if (Time.timeScale <= 0f) return;
		UpdateVisuals();
		UpdateHeadFeedback();
		UpdateAngrySmoke();
	}

	void FixedUpdate()
	{
		if (isDead || (GameManager.Instance != null && !GameManager.Instance.IsPlaying()))
		{
			ResetAirWhoosh();
			return;
		}
		UpdateAirWhoosh();
		ReleaseDistantArrivalItems();
		if (hasAimPosition)
			HandleRotation();

		if (isGrappling)
			HandleSwing();

		ClampLinearSpeed();
	}

	private void UpdateAirWhoosh()
	{
		if (rb == null || isGrappling)
		{
			ResetAirWhoosh();
			return;
		}
		int count = rb.GetContacts(groundContacts);
		for (int i = 0; i < count; i++)
		{
			if (groundContacts[i].normal.y > 0.55f)
			{
				ResetAirWhoosh();
				return;
			}
		}
		airborneTime += Time.fixedDeltaTime;
		if (airborneTime >= airWhooshDelay && airWhooshSource != null &&
			airWhooshClip != null && !airWhooshSource.isPlaying)
			airWhooshSource.Play();
	}

	private void ResetAirWhoosh()
	{
		airborneTime = 0f;
		if (airWhooshSource != null && airWhooshSource.isPlaying)
			airWhooshSource.Stop();
	}

	void OnTriggerEnter2D(Collider2D collision)
	{
		if (isDead) return;
		if (!HasArrivalInitialized || ignoredArrivalItems.Contains(collision)) return;
		IItem item = collision.GetComponent<IItem>();
		if (item != null)
		{
			item.OnPickup(gameObject);
		}
	}

	private void OnTriggerExit2D(Collider2D collision) => ignoredArrivalItems.Remove(collision);
	public bool IsArrivalItemIgnored(Collider2D item) => item != null && ignoredArrivalItems.Contains(item);

	// =====================
	// 入力
	// =====================
	void HandleInput()
	{
		if (Keyboard.current.spaceKey.wasPressedThisFrame)
		{
			TryKick();
		}

		if (Keyboard.current.fKey.wasPressedThisFrame || Mouse.current.leftButton.wasPressedThisFrame)
		{
			currentStrainFaceIndex = Random.Range(strainFaceMin, strainFaceMax + 1);
		}

		if (Keyboard.current.fKey.isPressed || Mouse.current.leftButton.isPressed)
		{
			if (kickCooldownTimer > 0) return;
			if (!isGrappling) ProcessGrappleExtension();
		}
		else if (Keyboard.current.fKey.wasReleasedThisFrame || Mouse.current.leftButton.wasReleasedThisFrame)
		{
			if (isExtending || isGrappling) ResetGrapple();
		}
	}

	// =====================
	// キック（ジャンプ）
	// =====================
	void TryKick()
	{
		Vector2 root = GetRootPos();
		Vector2 dir = transform.up;

		if (!kickTrigger.HasTarget)
			return;

		if (isGrappling || isExtending)
			ResetGrapple();
		if (pullingVoiceSource != null) pullingVoiceSource.Stop();

		GameObject target = kickTrigger.GetAnyTarget();
		if (target != null)
			target.GetComponentInParent<BreakableDamageObject>()?.TakeJumpDamage(this);

		Damage(kickDamageAmount);

		Jumped?.Invoke(this);
		rb.linearVelocity = Vector2.zero;
		rb.AddForce(-dir * kickForce + Vector2.up * kickUpperForce, ForceMode2D.Impulse);
		if (sfxSource != null && kickClip != null)
		{
			sfxSource.PlayOneShot(kickClip, kickVolume);
		}
		if (sfxSource != null && kickThumpClip != null)
			sfxSource.PlayOneShot(kickThumpClip, kickThumpVolume * Mathf.Clamp01(kickImpactStrength));

		SpawnJumpEffect(root, -dir);
		Vector2 impactPoint = root;
		if (target != null && target.TryGetComponent<Collider2D>(out var targetCollider))
			impactPoint = targetCollider.ClosestPoint(root);
		KickImpact.Spawn(impactPoint, -dir, kickImpactStrength);

		currentKickFaceIndex = Random.Range(kickFaceMin, kickFaceMax + 1);
		isKickFlashing = true;
		kickFlashTimer = kickFlashTime;
		kickCooldownTimer = kickCooldown;
	}

	void HandleTouchInput()
	{
		var controls = MobilePlayerControls.Active;
		if (controls.ConsumeJump()) TryKick();
		if (controls.ConsumeHairPress())
			currentStrainFaceIndex = Random.Range(strainFaceMin, strainFaceMax + 1);
		if (controls.HairHeld)
		{
			if (kickCooldownTimer <= 0f && !isGrappling) ProcessGrappleExtension();
		}
		else if (isExtending || isGrappling) ResetGrapple();
	}

	void SpawnJumpEffect(Vector2 position, Vector2 direction)
	{
		if (jumpEffectPrefab == null) return;
		float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
		angle -= 90f;
		Instantiate(jumpEffectPrefab, position, Quaternion.Euler(0, 0, angle));
	}

	// =====================
	// グラップル
	// =====================
	void ProcessGrappleExtension()
	{
		releaseVisualTime = 0f;
		isExtending = true;

		if (!isMaxExtended)
		{
			float speed = (maxLength - minLength) / Mathf.Max(extendDuration, 0.001f);
			currentLength += speed * Time.deltaTime;

			if (currentLength >= maxLength)
			{
				currentLength = maxLength;
				isMaxExtended = true;
			}
		}

		if (!extendOnce)
		{
			float speed = (maxLength - minLength) / Mathf.Max(extendDuration, 0.001f);
			currentLength += speed * Time.deltaTime;

			if (currentLength >= maxLength)
			{
				currentLength = maxLength;
				isMaxExtended = true;
			}
		}

		Vector2 root = GetRootPos();
		Vector2 dir = transform.up;

		extensionTip = root + dir * currentLength;
		RaycastHit2D[] hits = Physics2D.RaycastAll(root, dir, currentLength);
		if (hits.Length == 0)
		{
			blockedHairCollider = null;
			return;
		}

		System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

		RaycastHit2D? validHit = null;
		float firstHitDistance = -1f;

		foreach (var h in hits)
		{
			if (h.collider == null || h.collider.gameObject == gameObject)
				continue;

			bool isUnGrappleable = h.collider.CompareTag("UnGrappleable");

			if (h.collider.isTrigger && !isUnGrappleable)
				continue;

			if (firstHitDistance < 0f)
			{
				firstHitDistance = h.distance;
			}

			if (h.distance > firstHitDistance + 0.05f)
				break;

			if (isUnGrappleable)
			{
				blockedHairPoint = h.point;
				if (blockedHairCollider != h.collider)
				{
					blockedHairCollider = h.collider;
					blockedHairTime = 0.12f;
					if (sfxSource != null && blockedHairClip != null)
						sfxSource.PlayOneShot(blockedHairClip, blockedHairVolume);
					HairContactPulse.Spawn(h.point, h.normal, true);
				}
				return;
			}

			if (!validHit.HasValue)
			{
				validHit = h;
			}
		}

		blockedHairCollider = null;
		if (!validHit.HasValue)
			return;

		extensionTip = validHit.Value.point;
		if (isMaxExtended && !isGrappling)
			StartGrapple(validHit.Value.point, validHit.Value.collider.gameObject);
	}

	void StartGrapple(Vector2 point, GameObject hitObject)
	{
		isGrappling = true;
		RunSummary.RecordGrapple();
		isExtending = false;
		UpdatePullingVoice(true);
		grapplePoint = point;
		attachVisualTime = 0f;
		releaseVisualTime = 0f;
		if (sfxSource != null && grappleClickClip != null)
			sfxSource.PlayOneShot(grappleClickClip, grappleClickVolume);
		HairContactPulse.Spawn(point, (point - GetRootPos()).normalized);
		grappleTarget = hitObject.transform;
		grappleLocalPoint = grappleTarget.InverseTransformPoint(point);
		grappledBreakable = hitObject.GetComponentInParent<BreakableDamageObject>();
		grappledBreakable?.SetHairStuck(this, true);

		SpawnGrappleHitEffect(point);

		joint = gameObject.AddComponent<DistanceJoint2D>();
		joint.autoConfigureConnectedAnchor = false;

		Rigidbody2D hitRb = hitObject.GetComponent<Rigidbody2D>();
		if (hitRb != null)
		{
			joint.connectedBody = hitRb;
			joint.connectedAnchor = grappleLocalPoint;
		}
		else
		{
			joint.connectedAnchor = point;
		}

		joint.anchor = Vector2.zero;
		joint.maxDistanceOnly = true;
		joint.distance = Vector2.Distance(GetRootPos(), point);
		joint.enableCollision = true;

		if (enableLegacyGrappleVoice && grappleLoopSource != null && grappleLoopClip != null)
		{
			if (grappleLoopSource.clip != grappleLoopClip)
				grappleLoopSource.clip = grappleLoopClip;
			if (!grappleLoopSource.isPlaying)
			{
				float[] pitches = { 0.93f, 1f, 1.06f };
				grappleLoopSource.pitch = pitches[Random.Range(0, pitches.Length)];
				grappleLoopSource.Play();
			}
		}
	}

	void SpawnGrappleHitEffect(Vector2 position)
	{
		if (grappleHitEffectPrefab == null) return;
		Instantiate(grappleHitEffectPrefab, position, Quaternion.identity);
	}

	void HandleSwing()
	{
		if (grappleTarget == null)
		{
			ResetGrapple();
			return;
		}

		UpdatePullingVoice();

		if (joint != null && joint.connectedBody == null)
		{
			joint.connectedAnchor = grappleTarget.TransformPoint(grappleLocalPoint);
		}

		if (joint != null && joint.distance < maxLength)
		{
			joint.distance = Mathf.Min(joint.distance + (maxLength - joint.distance) * 5f * Time.deltaTime, maxLength);
		}
		if (GrappleDamageCount > GrappleDamageInterval)
		{
			GrappleDamageCount -= GrappleDamageInterval;
			Damage(GrappleDamageAmount);
		}
		GrappleDamageCount += Time.deltaTime;

		Vector2 dir = (mousePos - (Vector2)transform.position).normalized;
		rb.AddForce(dir * swingForce);
	}

	private void UpdatePullingVoice(bool newGrapple = false)
	{
		if (pullingVoiceSource == null || pullingVoices == null || pullingVoices.Length == 0) return;
		if (!newGrapple && (pullingVoiceSource.isPlaying || Time.time < nextPullingVoiceTime)) return;

		// 有効な音声から選び、直前の音声の連続再生を避ける。
		int selected = -1;
		int count = 0;
		for (int i = 0; i < pullingVoices.Length; i++)
		{
			if (i == lastPullingVoice || pullingVoices[i] == null) continue;
			if (Random.Range(0, ++count) == 0) selected = i;
		}
		if (selected < 0 && lastPullingVoice >= 0 && lastPullingVoice < pullingVoices.Length)
			selected = lastPullingVoice;
		if (selected < 0 || pullingVoices[selected] == null) return;

		lastPullingVoice = selected;
		pullingVoiceFace = pullingVoiceFaceIndices != null && selected < pullingVoiceFaceIndices.Length
			? pullingVoiceFaceIndices[selected] : currentStrainFaceIndex;
		currentStrainFaceIndex = pullingVoiceFace;
		pullingVoiceSource.Stop();
		pullingVoiceSource.clip = pullingVoices[selected];
		pullingVoiceSource.Play();
		nextPullingVoiceTime = Time.time + Random.Range(2f, 3f);
	}

	void ResetGrapple()
	{
		blockedHairCollider = null;
		blockedHairTime = 0f;
		if (isGrappling && !isDead && grappleTarget != null)
		{
			Vector2 tip = grappleTarget.TransformPoint(grappleLocalPoint);
			Vector2 restTip = GetRootPos() + (Vector2)transform.up * minLength;
			releaseOffset = Vector2.ClampMagnitude(tip - restTip, maxLength);
			releaseVisualTime = releaseSettleTime;
		}
		grappledBreakable?.SetHairStuck(this, false);
		grappledBreakable = null;
		if (grappleLoopSource != null && grappleLoopSource.isPlaying)
			grappleLoopSource.Stop();
		isExtending = false;
		extendOnce = false;
		isMaxExtended = false;
		currentLength = minLength;

		foreach (var j in GetComponents<DistanceJoint2D>())
		{
			// Destroy はフレーム末まで遅延するため、移動前に拘束を外す。
			j.enabled = false;
			Destroy(j);
		}
		joint = null;

		isGrappling = false;
		hangTime = 0f;
		grappleTarget = null;
		GrappleDamageCount = 0f;
	}

	public void NotifyGrappleTargetBroken(BreakableDamageObject target)
	{
		if (grappledBreakable == target)
			ResetGrapple();
	}

	public void PrepareForFastTravel()
	{
		ForceStop();
		ResetAirWhoosh();
		if (rb != null) rb.angularVelocity = 0f;
	}

	void ForceStop()
	{
		ResetGrapple();
		releaseVisualTime = 0f;
		if (grappleLoopSource != null && grappleLoopSource.isPlaying)
		{
			grappleLoopSource.Stop();
		}
		isKickFlashing = false;
		currentStrainFaceIndex = -1;
		currentKickFaceIndex = -1;
		if (rb != null)
			rb.linearVelocity = Vector2.zero;
	}

	// =====================
	// 補助
	// =====================
	void HandleRotation()
	{
		Vector2 direction = mousePos - rb.position;
		if (direction.sqrMagnitude < 0.000001f) return;
		float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
		rb.MoveRotation(angle);
	}

	Vector2 GetRootPos()
	{
		return (Vector2)transform.position + (Vector2)transform.up * rootOffset;
	}

	int fallStage;

	void UpdateActionFace(int action)
	{
		float speed = airborneTime > 0f && !isGrappling && !isExtending && !isKickFlashing
			? -rb.linearVelocity.y : 0f;
		int stage = speed >= 12f ? 3 : speed >= 8f ? 2 : speed >= 4f ? 1 : 0;
		if (stage > 0)
		{
			if (stage == fallStage) return;
			fallStage = stage;
			if (faceMode == FaceMode.CustomFace)
				SetCustomFace(stage == 1 ? 1 : stage == 2 ? 2 : 3);
			else if (faceAnimator != null)
			{
				// Face 3 の焦り、蒼白、絶望のコマを落下速度で選ぶ。
				faceAnimator.SetInteger("Face", 3);
				faceAnimator.speed = 0f;
				faceAnimator.Play("Base Layer.Face 3", 0, stage == 1 ? 0.2f : stage == 2 ? 0.55f : 0.85f);
				faceAnimator.Update(0f);
			}
			return;
		}

		if (fallStage != 0) SnapToNeutralFace();
		if (faceMode == FaceMode.CustomFace) SetCustomFace(action);
		else if (faceAnimator != null) faceAnimator.SetInteger("Face", action);
	}

	void SnapToNeutralFace()
	{
		fallStage = 0;
		if (showingDepletedSprite)
		{
			showingDepletedSprite = false;
			faceAnimator.enabled = true;
		}
		if (faceMode == FaceMode.CustomFace)
		{
			customFace.SnapToEmotion(FaceEmotion.Normal);
			lastCustomEmotion = FaceEmotion.Normal;
		}
		else if (faceAnimator != null && faceAnimator.isActiveAndEnabled)
		{
			faceAnimator.speed = 1f;
			faceAnimator.SetInteger("Face", -1);
			faceAnimator.Play("Base Layer.normal", 0, 0f);
			faceAnimator.Update(0f);
		}
	}

	void UpdateVisuals()
	{
		if (!isDead)
		{
			int targetFace = -1;
			if (isKickFlashing)
				targetFace = currentKickFaceIndex;
			else if (pullingVoiceSource != null && pullingVoiceSource.isPlaying)
				targetFace = pullingVoiceFace;
			else if (isExtending || isGrappling)
				targetFace = currentStrainFaceIndex;

			UpdateActionFace(targetFace);
		}

		if (isKickFlashing)
		{
			kickFlashTimer -= Time.deltaTime;
			if (kickFlashTimer <= 0)
				isKickFlashing = false;
		}

		// 死亡アニメーション中の描画はコルーチン側で制御する
		if (isDead && isDeathAnimating)
		{
			return;
		}

		Vector2 root = isDead ? hairFallRoot : GetRootPos();
		Vector2 defaultTip = root + (Vector2)transform.up * currentLength;

		if (isGrappling && !isDead)
		{
			if (grappleTarget == null)
			{
				ResetGrapple();
			}
			else
			{
				grapplePoint = grappleTarget.TransformPoint(grappleLocalPoint);
				// 接触直後は直線を張り、残りのたわみだけを減衰させる。
				attachVisualTime += Time.deltaTime;
				float taut = Mathf.Clamp01(attachVisualTime / 0.075f);
				float slack = (1f - taut) * (1f - taut) * 0.09f;
				Vector2 axis = grapplePoint - root;
				Vector2 normal = Vector2.Perpendicular(axis.normalized);
				float snap = Mathf.Sin(taut * Mathf.PI * 2f) * (1f - taut) * 0.08f;
				float tremor = HairTremor() * taut;
				DrawHairCurve(root, grapplePoint, Vector2.down * slack + normal * (snap + tremor));
				return;
			}
		}

		// 死亡後に髪が抜けた後は落下中の根本/先端をそのまま描画
		if (isDead && hasHairPopped)
		{
			hairRenderer.positionCount = 2;
			hairRenderer.SetPosition(0, hairFallRoot);
			hairRenderer.SetPosition(1, hairFallTip);
			return;
		}

		if (!isDead && isExtending && blockedHairCollider != null)
		{
			float t = 1f - Mathf.Clamp01(blockedHairTime / 0.12f);
			Vector2 tip = blockedHairPoint - (Vector2)transform.up * (Mathf.Sin(t * Mathf.PI) * 0.18f);
			DrawHairCurve(root, tip, Vector2.zero);
			blockedHairTime = Mathf.Max(0f, blockedHairTime - Time.deltaTime);
			return;
		}

		// 伸長中は速度や直前の反動を加えず、判定した位置に先端を合わせる。
		if (isExtending)
		{
			DrawHairCurve(root, extensionTip, Vector2.zero);
			return;
		}

		if (kickTrigger != null && kickTrigger.HasTarget)
		{
			releaseVisualTime = 0f;
			float shortenedLength = currentLength * 0.3f;
			DrawWavyHair(root, transform.up, shortenedLength);
		}
		else
		{
			Vector2 tip = defaultTip;
			float release = Mathf.Clamp01(releaseVisualTime / Mathf.Max(0.01f, releaseSettleTime));
			if (!isDead && release > 0f)
			{
				tip += releaseOffset * (release * release);
				releaseVisualTime = Mathf.Max(0f, releaseVisualTime - Time.deltaTime);
			}
			Vector2 bend = Vector2.zero;
			if (!isDead && rb != null)
			{
				Vector2 velocity = rb.linearVelocity;
				// 先端自体を進行方向の後ろへ流し、根元は頭に固定する。
				Vector2 tipDrift = Vector2.ClampMagnitude(-velocity * speedBend * 2f, 0.7f);
				tipDrift *= 1f - release;
				tip += tipDrift + (Vector2)transform.right * HairTremor();
				bend = -tipDrift * 0.2f;
			}
			DrawHairCurve(root, tip, bend);
		}
	}

	// 毛根が残り25%を切ると、短い震えを断続的に見せる。
	float HairTremor()
	{
		if (maxHP <= 0f || currentHP >= maxHP * 0.25f || currentDifficulty == DifficultyLevel.Easy)
			return 0f;

		float danger = 1f - Mathf.Clamp01(currentHP / (maxHP * 0.25f));
		float phase = Mathf.Repeat(Time.time, 0.65f) / 0.24f;
		if (phase >= 1f) return 0f;
		return 0.055f * danger * Mathf.Sin(phase * Mathf.PI) * Mathf.Sin(phase * Mathf.PI * 4f);
	}

	// 描画だけを曲げる。ジョイントの接続点と物理判定は変更しない。
	void DrawHairCurve(Vector2 root, Vector2 tip, Vector2 bend)
	{
		const int points = 9;
		hairRenderer.positionCount = points;
		for (int i = 0; i < points; i++)
		{
			float t = i / (float)(points - 1);
			Vector2 p = Vector2.Lerp(root, tip, t) + bend * (4f * t * (1f - t));
			hairRenderer.SetPosition(i, p);
		}
	}

	void DrawWavyHair(Vector2 root, Vector2 direction, float length)
	{
		int positionCount = segmentCount * 2 + 1;
		hairRenderer.positionCount = positionCount;

		Vector2 secondaryAngle = new Vector2(-direction.y, direction.x);
		Vector2 currentPos = root + secondaryAngle * -0.2f;
		float segmentLength = length * 2 / segmentCount;

		hairRenderer.SetPosition(0, currentPos);

		for (int i = 0; i < segmentCount; i++)
		{
			float waveOffset = i % 2 == 0 ? segmentWaviness : -segmentWaviness;
			Vector2 perpendicular = new Vector2(-direction.y, direction.x);
			Vector2 wavePos = currentPos + direction * segmentLength + perpendicular * waveOffset;

			hairRenderer.SetPosition(i * 2 + 1, wavePos);
			currentPos = wavePos;

			Vector2 nextPos = currentPos + direction * segmentLength * 0.1f;
			hairRenderer.SetPosition(i * 2 + 2, nextPos);
			currentPos = nextPos;
		}
	}

	void UpdateHairFall()
	{
		float dt = Time.deltaTime;

		// 抜けた直後の上向き初速を減衰させつつ重力落下へ移行
		hairPopVelocity.y -= 9.8f * dt;
		hairFallRoot += hairPopVelocity * dt;
		hairFallTip += hairPopVelocity * dt;

		hairFallRoot.y -= hairFallSpeed * dt;
		hairFallTip.y -= hairFallSpeed * dt;
	}

	void ClampLinearSpeed()
	{
		float max = Mathf.Max(0f, maxLinearSpeed);
		if (max <= 0f) return;
		Vector2 v = rb.linearVelocity;
		if (v.sqrMagnitude > max * max)
		{
			rb.linearVelocity = v.normalized * max;
		}
	}

	[Header("Angry Smoke")]
	[SerializeField] private Sprite smokeLeft;
	[SerializeField] private Sprite smokeRight;
	private float customAngryTime;
	[SerializeField, Min(0.1f)] private float angrySmokeInterval = 0.5f;
	private float nextAngrySmokeTime;

	private void UpdateAngrySmoke()
	{
		SpriteRenderer face;
		if (faceMode == FaceMode.CustomFace)
		{
			if (lastCustomEmotion != FaceEmotion.Angry)
			{
				customAngryTime = 0f;
				nextAngrySmokeTime = 0f;
				return;
			}
			customAngryTime += Time.deltaTime;
			if (customAngryTime < 0.68f) return;
			face = customFace != null ? customFace.GetComponentInChildren<SpriteRenderer>() : null;
		}
		else
		{
			if (faceAnimator == null || !faceAnimator.isActiveAndEnabled)
			{
				nextAngrySmokeTime = 0f;
				return;
			}
			var state = faceAnimator.GetCurrentAnimatorStateInfo(0);
			if (!state.IsName("Face") || faceAnimator.IsInTransition(0))
			{
				nextAngrySmokeTime = 0f;
				return;
			}
			if (state.normalizedTime < 0.96f) return;
			face = faceAnimator.GetComponent<SpriteRenderer>();
		}
		if (Time.time < nextAngrySmokeTime) return;
		EmitAngrySmoke(face);
		nextAngrySmokeTime = Time.time + angrySmokeInterval;
	}

	private void EmitAngrySmoke(SpriteRenderer face)
	{
		if (face == null) face = characterSprite;
		if (face == null) return;
		float width = face.sprite != null
			? face.sprite.bounds.extents.x * Mathf.Abs(face.transform.lossyScale.x)
			: face.bounds.extents.x;
		float height = face.sprite != null
			? face.sprite.bounds.extents.y * Mathf.Abs(face.transform.lossyScale.y)
			: face.bounds.extents.y;
		Vector3 right = face.transform.right;
		Vector3 up = face.transform.up;
		StartCoroutine(SmokePuff(smokeLeft, -1f, face.bounds.center, right, up, width, height));
		StartCoroutine(SmokePuff(smokeRight, 1f, face.bounds.center, right, up, width, height));
	}

	private System.Collections.IEnumerator SmokePuff(Sprite sprite, float side, Vector3 center,
		Vector3 right, Vector3 up, float headWidth, float headHeight)
	{
		if (sprite == null) yield break;
		var puff = new GameObject("Angry ear smoke");
		var renderer = puff.AddComponent<SpriteRenderer>();
		renderer.sprite = sprite;
		renderer.sortingLayerID = characterSprite != null ? characterSprite.sortingLayerID : 0;
		renderer.sortingOrder = 12;
		float width = Mathf.Max(0.1f, headWidth);
		Vector3 direction = right * side;
		Vector3 origin = center + direction * width * 0.85f + up * headHeight * 0.08f + Vector3.back * 0.1f;
		puff.transform.rotation = Quaternion.FromToRotation(Vector3.right, right);
		float elapsed = 0f;
		const float duration = 0.6f;
		while (elapsed < duration && puff != null)
		{
			float t = elapsed / duration;
			float spread = 1f - (1f - t) * (1f - t);
			puff.transform.position = origin + direction * width * 1.5f * spread + up * width * 0.12f * t;
			float scale = 0.6f * width * Mathf.Lerp(0.35f, 1.45f, spread) / Mathf.Max(0.01f, sprite.bounds.size.x);
			puff.transform.localScale = Vector3.one * scale;
			renderer.color = new Color(1f, 1f, 1f, 1f - t * t);
			elapsed += Time.deltaTime;
			yield return null;
		}
		if (puff != null) Destroy(puff);
	}

	private Material hairMaterial;
	private LineRenderer hairGlow;
	private HeadEffects headEffects;
	private Goal goal;
	private float healUntil, growthUntil, hangTime, shineClock;
	[SerializeField, Min(0.1f)] private float sweatDelay = 2f;
	[SerializeField, Min(0.1f)] private float goalGlowDistance = 6f;

	public void FlashHairGreen()
	{
		if (!isDead) healUntil = Time.time + 0.45f;
	}

	void ResetHeadFeedback()
	{
		healUntil = growthUntil = hangTime = shineClock = 0f;
		headEffects?.Hide();
		if (hairGlow != null) hairGlow.enabled = false;
		if (fallStage != 0) SnapToNeutralFace();
	}

	void UpdateHeadFeedback()
	{
		if (isDead) return;
		hangTime = isGrappling && grapplePoint.y > transform.position.y ? hangTime + Time.deltaTime : 0f;
		shineClock = Mathf.Repeat(shineClock + Time.deltaTime, 4.5f);
		float proximity = goal != null && goal.isActiveAndEnabled
			? Mathf.InverseLerp(goalGlowDistance, Mathf.Min(1f, goalGlowDistance * 0.5f), Vector2.Distance(transform.position, goal.transform.position)) : 0f;
		float heal = Mathf.Clamp01((healUntil - Time.time) / 0.45f);
		ApplyHairColor(proximity, heal);
		headEffects.Draw(growthUntil - Time.time, hangTime - sweatDelay, shineClock, proximity, currentHairColor);
	}

	void ApplyHairColor(float proximity = 0f, float heal = 0f)
	{
		float white = currentDifficulty == DifficultyLevel.Easy || maxHP <= 0f ? 0f :
			Mathf.InverseLerp(0.60f, 0.25f, currentHP / maxHP);
		Color strand = Color.Lerp(currentHairColor, Color.white, white);
		Color gold = new Color(1f, 0.76f, 0.16f);
		Color green = new Color(0.25f, 1f, 0.12f);
		strand = Color.Lerp(strand, new Color(1f, 0.95f, 0.63f), proximity);
		hairRenderer.startColor = hairRenderer.endColor = Color.Lerp(strand, green, heal);
		if (heal <= 0f && proximity <= 0f)
		{
			if (hairGlow != null) hairGlow.enabled = false;
			return;
		}
		if (hairGlow == null)
		{
			var glow = new GameObject("Hair glow");
			glow.transform.SetParent(transform, false);
			hairGlow = glow.AddComponent<LineRenderer>();
			hairGlow.useWorldSpace = hairRenderer.useWorldSpace;
			hairGlow.sharedMaterial = hairRenderer.sharedMaterial;
			hairGlow.widthCurve = hairRenderer.widthCurve;
			hairGlow.sortingLayerID = hairRenderer.sortingLayerID;
			hairGlow.sortingOrder = hairRenderer.sortingOrder - 1;
			hairGlow.numCapVertices = 4;
		}
		hairGlow.enabled = true;
		hairGlow.positionCount = hairRenderer.positionCount;
		for (int i = 0; i < hairRenderer.positionCount; i++)
			hairGlow.SetPosition(i, hairRenderer.GetPosition(i));
		hairGlow.widthMultiplier = hairRenderer.widthMultiplier * (3f + proximity * (1f + Mathf.Sin(Time.time * 6f)));
		Color halo = Color.Lerp(gold, green, heal);
		halo.a = Mathf.Max(0.45f * proximity, 0.35f * heal);
		hairGlow.startColor = hairGlow.endColor = halo;
	}

	void UpdateHP()
	{
		if (hpSlider != null)
		{
			hpSlider.maxValue = maxHP;
			hpSlider.value = currentHP;
		}

		if (currentHP <= 0 && !isDead)
		{
			Die();
		}
	}

	private void SetHealthDisplayVisible(bool visible)
	{
		if (hpSlider != null)
		{
			hpSlider.gameObject.SetActive(visible);
			var icon = hpSlider.transform.parent != null ? hpSlider.transform.parent.Find("Hair HP label") : null;
			if (icon != null) icon.gameObject.SetActive(visible);
		}
		if (hpDecorations != null)
			foreach (var decoration in hpDecorations)
				if (decoration != null) decoration.SetActive(visible);
	}

	public void Damage(float amount)
	{
		if (amount <= 0 || isDead) return;
		amount *= DamageMultiplier();
		currentHP = Mathf.Max(0, currentHP - amount);
		UpdateHP();
	}

	public void Die()
	{
		if (_isDead) return;
		_isDead = true;
		RunSummary.RecordHairLoss();
		ResetHeadFeedback();
		if (pullingVoiceSource != null) pullingVoiceSource.Stop();

		currentHP = 0f;
		ApplyHairColor();
		if (hpSlider != null)
		{
			hpSlider.value = 0f;
		}

		ForceStop();

		if (deathCoroutine != null)
			StopCoroutine(deathCoroutine);

		Vector2 checkpoint = GameManager.Instance != null ? GameManager.Instance.CheckPointPos : (Vector2)initialSpawnPos;
		bool repeat = hasDeathAtCheckpoint && (checkpoint - lastDeathCheckpoint).sqrMagnitude < 0.01f;
		lastDeathCheckpoint = checkpoint;
		hasDeathAtCheckpoint = true;
		deathCoroutine = StartCoroutine(DeathAnimationRoutine(repeat ? repeatDeathDuration : deathDuration));
	}

	IEnumerator DeathAnimationRoutine(float duration)
	{
		duration = Mathf.Max(0.1f, duration);
		float windupDuration = duration * 0.45f;
		float holdDuration = duration * 0.25f;
		float popDuration = duration * 0.30f;
		isDeathAnimating = true;
		hasHairPopped = false;

		if (rb != null)
		{
			rb.linearVelocity = Vector2.zero;
			rb.angularVelocity = 0f;
			rb.simulated = false;
		}

		if (faceMode == FaceMode.CustomFace)
		{
			SetCustomFace(Random.Range(strainFaceMin, strainFaceMax + 1));
		}
		else if (faceAnimator != null)
		{
			faceAnimator.speed = 1f / Mathf.Max(faceAnimSlowMultiplier, 0.01f);
			faceAnimator.SetInteger("Face", Random.Range(strainFaceMin, strainFaceMax + 1));
		}

		// カメラズーム開始（死亡アニメーションと同じ 1.0s で接近）
		CameraFollow camFollow = mainCam != null ? mainCam.GetComponent<CameraFollow>() : null;
		if (camFollow != null)
		{
			camFollow.StartDeathZoom(duration * 0.7f, deathCameraZoomRatio);
		}

		// 髪の長さは通常の髪伸ばしと同じ（minLength -> maxLength）
		float startLength = minLength;
		float targetLength = maxLength;
		float spinDir = Random.value > 0.5f ? 1f : -1f;

		Vector3 basePos = transform.position;

		// 現在の回転角（0〜360）から、1スピン（deathSpinCount回）して最終的に 0°(360°の倍数) になる目標角度を計算
		float startRotZ = Mathf.Repeat(transform.eulerAngles.z, 360f);
		int spins = Mathf.Max(1, deathSpinCount);
		float targetRotZ = (spinDir > 0f)
			? 360f * spins
			: -360f * (spins - 1);

		// フェーズ1: 死亡アニメーション 1.0s（倍にしない）
		// 震えながら通常の髪の長さまで伸ばしきり、1回転して角度を0(360の倍数)に合わせる
		float animTimer = 0f;
		while (animTimer < windupDuration)
		{
			animTimer += Time.deltaTime;
			float t = Mathf.Clamp01(animTimer / windupDuration);
			float easeOut = 1f - Mathf.Pow(1f - t, 3f);

			// 震え（Z座標はbasePos.zのまま維持）
			float shakePower = deathShakeIntensity * (0.3f + 0.7f * t);
			Vector2 shakeOffset = Random.insideUnitCircle * shakePower;
			transform.position = new Vector3(basePos.x + shakeOffset.x, basePos.y + shakeOffset.y, basePos.z);

			// 1スピンして 0°（360の倍数）に合わせる
			float currentRotZ = Mathf.Lerp(startRotZ, targetRotZ, easeOut);
			transform.rotation = Quaternion.Euler(0f, 0f, currentRotZ);

			// 通常の髪の長さまで真っ直ぐ伸ばす
			currentLength = Mathf.Lerp(startLength, targetLength, easeOut);
			Vector2 root = GetRootPos();

			hairRenderer.positionCount = 2;
			hairRenderer.SetPosition(0, root);
			hairRenderer.SetPosition(1, root + (Vector2)transform.up * currentLength);

			yield return null;
		}

		// 震えと回転角を 0° に確定
		transform.position = basePos;
		transform.rotation = Quaternion.identity;

		// 頭を止め、一本だけがしなってから直立したまま一拍置く。
		Vector2 heldRoot = GetRootPos();
		float waitTimer = 0f;
		while (waitTimer < holdDuration)
		{
			waitTimer += Time.deltaTime;
			float t = Mathf.Clamp01(waitTimer / (holdDuration * 0.6f));
			float flex = Mathf.Sin(t * Mathf.PI * 2f) * (1f - t) * currentLength;
			DrawHairCurve(heldRoot, heldRoot + Vector2.up * currentLength + Vector2.right * (flex * 0.18f),
				Vector2.left * (flex * 0.12f));
			yield return null;
		}

		// 「スポッ」という音と共に髪の毛が抜ける
		if (sfxSource != null && hairPopClip != null)
		{
			sfxSource.PlayOneShot(hairPopClip);
		}

		Vector2 finalHairDir = transform.up; // 回転角0°なので真上 (0, 1)
		Vector2 popRoot = GetRootPos();
		hairFallRoot = popRoot;
		hairFallTip = popRoot + finalHairDir * currentLength;

		// 抜けた瞬間に真上方向へスポッと飛び出す初速を与える
		hairPopVelocity = finalHairDir.normalized * 4.5f + Vector2.up * 2.0f;

		ShowHairDepletedFace();
		hasHairPopped = true;
		isDeathAnimating = false;

		// ハゲ顔を見せてからリトライ画面を表示する。
		yield return new WaitForSeconds(popDuration);
		if (GameManager.Instance != null)
		{
			GameManager.Instance.CompleteGameOver();
		}
	}

	void ShowHairDepletedFace()
	{
		if (faceMode == FaceMode.CustomFace && customFace != null)
		{
			lastCustomEmotion = FaceEmotion.HairDepleted;
			customFace.SnapToEmotion(FaceEmotion.HairDepleted);
		}
		else if (hairDepletedFace != null && faceAnimator != null && characterSprite != null)
		{
			showingDepletedSprite = true;
			faceAnimator.enabled = false;
			characterSprite.sprite = hairDepletedFace;
		}
	}

	public void PlayHairPickupFeedback()
	{
		if (isDead) return;
		growthUntil = Time.time + 0.55f;
		PlayHealPickupSound();
	}

	public void PlayHealPickupSound()
	{
		if (sfxSource != null && healPickupClip != null)
			sfxSource.PlayOneShot(healPickupClip, 0.65f);
	}

	public void Heal(float amount)
	{
		if (amount <= 0 || isDead) return;
		currentHP = Mathf.Min(maxHP, currentHP + amount);
		UpdateHP();
		FlashHairGreen();
	}

	// シーン開始・転送・リスポーン時の重なりを取得扱いにしない。
	public bool HasArrivalInitialized { get; private set; }
	private readonly System.Collections.Generic.HashSet<Collider2D> ignoredArrivalItems =
		new System.Collections.Generic.HashSet<Collider2D>();
	private readonly System.Collections.Generic.List<(PlayerHealPickup pickup, Collider2D collider)> arrivalMarks =
		new System.Collections.Generic.List<(PlayerHealPickup, Collider2D)>();

	private void ReleaseDistantArrivalItems()
	{
		if (ignoredArrivalItems.Count == 0) return;
		var bodyCollider = GetComponent<Collider2D>();
		if (bodyCollider == null) return;
		ignoredArrivalItems.RemoveWhere(item => item == null ||
			!item.enabled || bodyCollider.Distance(item).distance > 0.55f);
	}

	public int ArrivalVersion { get; private set; }

	public void MarkArrival()
	{
		ArrivalVersion++;
		ResetHeadFeedback();
		foreach (var mark in arrivalMarks)
			if (mark.pickup != null) mark.pickup.ForgetArrivalContact(mark.collider);
		arrivalMarks.Clear();
		ignoredArrivalItems.Clear();
		HasArrivalInitialized = true;
		Physics2D.SyncTransforms();
		var filter = new ContactFilter2D { useTriggers = true };
		var overlaps = new System.Collections.Generic.List<Collider2D>();
		// 接地時に初めて触れる育毛剤も、開始位置の近傍として登録する。
		var bodyCollider = GetComponent<Collider2D>();
		if (bodyCollider != null && bodyCollider.enabled)
		{
			Bounds bounds = bodyCollider.bounds;
			var nearby = Physics2D.OverlapBoxAll(bounds.center,
				(Vector2)bounds.size + Vector2.one * 0.8f, 0f);
			foreach (var hit in nearby)
				if (hit.GetComponentInParent<Ikumozai>() != null) ignoredArrivalItems.Add(hit);
		}
		foreach (var own in GetComponentsInChildren<Collider2D>())
		{
			if (!own.enabled) continue;
			overlaps.Clear();
			own.Overlap(filter, overlaps);
			foreach (var hit in overlaps)
			{
				if (hit.GetComponentInParent<Ikumozai>() != null)
					ignoredArrivalItems.Add(hit);
				var pickup = hit.GetComponentInParent<PlayerHealPickup>();
				if (pickup != null)
				{
					pickup.IgnoreArrivalContact(own);
					arrivalMarks.Add((pickup, own));
				}
			}
		}
	}

	public void Respawn()
	{
		ResetAirWhoosh();
		releaseVisualTime = 0f;
		if (deathCoroutine != null)
		{
			StopCoroutine(deathCoroutine);
			deathCoroutine = null;
		}

		_isDead = false;
		isDeathAnimating = false;
		hasHairPopped = false;
		currentHP = maxHP;
		ResetGrapple();
		BreakableDamageObject.ResetAll();
		ApprovedLock.ResetAll();
		UpdateHP();

		SnapToNeutralFace();
		ApplyHairColor();

		CameraFollow camFollow = mainCam != null ? mainCam.GetComponent<CameraFollow>() : null;
		if (camFollow != null)
		{
			camFollow.ResetZoom();
		}

		Vector3 pos = initialSpawnPos;

		if (GameManager.Instance != null)
		{
			pos = GameManager.Instance.CheckPointPos;
			// ステージ入場処理を通すと、保存地点が開始位置に変わる場合がある。
			if (CheckpointData.Load(out _, out _))
			{
				var stage = StageStartPoint.Find(CheckpointData.SavedStageId);
				if (stage != null)
				{
					CheckpointData.SetActiveStage(stage.StageId);
					StageEnvironmentController.Apply(stage);
				}
			}
		}

		if (rb != null)
		{
			rb.simulated = true;
			rb.linearVelocity = Vector2.zero;
			rb.angularVelocity = 0f;
			rb.position = pos;
			transform.position = pos;
		}
		else
		{
			transform.position = pos;
		}
		MarkArrival();
		if (GameManager.Instance != null) GameManager.Instance.QueuePlayerReadySound();
	}
}
