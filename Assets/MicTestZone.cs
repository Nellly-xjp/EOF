using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MicTestZone : MonoBehaviour
{
    [Header("Тестовий герой всередині рамки (UI Image)")]
    public Image heroImage;
    public RectTransform heroRect;

    [Header("Спрайти персонажа (перетягни ті самі, що в PlayerLook)")]
    public Sprite[] rightIdle;
    public Sprite[] rightWalk;
    public Sprite[] rightRun;
    public Sprite[] rightJump;

    [Header("Швидкість анімацій")]
    public float idleAnimSpeed = 4f;
    public float walkAnimSpeed = 8f;
    public float runAnimSpeed = 12f;

    [Header("Рух в межах рамки (за мишкою)")]
    public float minX = -150f;          // Ліва межа рамки
    public float maxX = 150f;           // Права межа рамки
    public float stopDistance = 15f;    // Щоб герой не тремтів біля курсора
    public float walkMoveSpeed = 70f;
    public float runMoveSpeed = 180f;
    public float jumpForce = 320f;
    public float gravity = 800f;

    [Header("UI: Статус і шкала гучності")]
    public Image liveInputBar;              // Шкала гучності (Image Type: Filled)
    public TextMeshProUGUI volumeText;      // "VOLUME: 0.024"
    public TextMeshProUGUI stateText;       // "CURRENT STATE: WALKING"
    public TextMeshProUGUI testButtonText;  // Текст на кнопці TEST / STOP

    [Header("Слайдери налаштувань (збережуться для PlayerLook)")]
    public Slider thresholdSlider;
    public Slider sharpDeltaSlider;
    public Slider runThresholdSlider;
    public Slider jumpThresholdSlider;
    public Slider maxJumpVolumeSlider;

    [Header("Поточні пороги")]
    public float minVolumeThreshold = 0.012f;
    public float sharpSoundDelta = 0.004f;
    public float runVolumeThreshold = 0.055f;
    public float jumpVolumeThreshold = 0.16f;
    public float maxJumpVolume = 0.55f;

    [Header("Перевірка в Inspector")]
    public float currentLoudness;
    public bool isTesting = false;

    private AudioClip micClip;
    private string micDevice;
    private const int SampleWindow = 128;

    private float smoothedNoiseFloor;
    private float sharpBurstTimer;
    private const float SharpWalkBurstTime = 0.35f;

    private float baseY;
    private float verticalVelocity;
    private bool isGrounded = true;
    private int direction = 1; // 1 = вправо, -1 = вліво

    private int currentAnimState = -1;
    private float animTimer;
    private int currentFrame;

    void Start()
    {
        if (heroRect != null)
            baseY = heroRect.anchoredPosition.y;

        LoadVoiceSettings();
        SyncSlidersFromValues();
        InitMicrophone();
        UpdateTestButtonText();
    }

    void InitMicrophone()
    {
        if (Microphone.devices.Length > 0)
        {
            micDevice = Microphone.devices[0];
            micClip = Microphone.Start(micDevice, true, 10, 44100);
        }
    }

    float GetMicLoudness()
    {
        if (micClip == null) return 0f;

        int micPosition = Microphone.GetPosition(micDevice) - (SampleWindow + 1);
        if (micPosition < 0) return 0f;

        float[] waveData = new float[SampleWindow];
        micClip.GetData(waveData, micPosition);

        float sum = 0f;
        for (int i = 0; i < SampleWindow; i++)
            sum += waveData[i] * waveData[i];

        return Mathf.Sqrt(sum / SampleWindow);
    }

    void Update()
    {
        // 1. Мікрофон і шкала гучності працюють завжди
        currentLoudness = GetMicLoudness();
        if (smoothedNoiseFloor == 0f) smoothedNoiseFloor = currentLoudness;

        float volumeSpike = currentLoudness - smoothedNoiseFloor;
        smoothedNoiseFloor = Mathf.Lerp(smoothedNoiseFloor, currentLoudness, Time.deltaTime * 5f);

        if (volumeSpike >= sharpSoundDelta && currentLoudness < runVolumeThreshold)
            sharpBurstTimer = SharpWalkBurstTime;

        if (sharpBurstTimer > 0f)
            sharpBurstTimer -= Time.deltaTime;

        if (liveInputBar != null)
            liveInputBar.fillAmount = Mathf.Clamp01(currentLoudness / Mathf.Max(0.01f, maxJumpVolume));

        if (volumeText != null)
            volumeText.text = $"VOLUME: {currentLoudness:F3}";

        // 2. Якщо тест не запущено — герой просто дихає (Idle)
        if (!isTesting)
        {
            if (stateText != null) stateText.text = "CURRENT STATE: IDLE";
            UpdateAnimation(0, false);
            return;
        }

        // 3. Визначаємо стан від голосу (як у PlayerLook)
        int moveState = 0;
        float speed = 0f;

        if (currentLoudness >= runVolumeThreshold)
        {
            moveState = 2;
            speed = runMoveSpeed;
        }
        else if (currentLoudness > minVolumeThreshold || sharpBurstTimer > 0f)
        {
            moveState = 1;
            speed = walkMoveSpeed;
        }

        // 4. Стрибок від гучного звуку
        if (isGrounded && currentLoudness >= jumpVolumeThreshold)
        {
            verticalVelocity = jumpForce;
            isGrounded = false;
        }

        // 5. Напрямок і рух за мишкою в межах рамки
        if (heroRect != null)
        {
            Vector2 pos = heroRect.anchoredPosition;

            // Переводимо позицію мишки в локальні координати TestingZonePanel
            RectTransform panelRect = heroRect.parent as RectTransform;
            Canvas parentCanvas = heroRect.GetComponentInParent<Canvas>();
            Camera uiCamera = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? parentCanvas.worldCamera
                : null;

            Vector2 localMousePos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                panelRect,
                Input.mousePosition,
                uiCamera,
                out localMousePos
            );

            float diffX = localMousePos.x - pos.x;

            // Повертаємо героя в бік курсора
            if (Mathf.Abs(diffX) > 5f)
            {
                direction = diffX > 0 ? 1 : -1;
                heroRect.localScale = new Vector3(direction, 1, 1);
            }

            // Йдемо за мишкою, тільки якщо вона не впритул до героя
            if (moveState > 0 && Mathf.Abs(diffX) > stopDistance)
            {
                pos.x += direction * speed * Time.deltaTime;
                pos.x = Mathf.Clamp(pos.x, minX, maxX); // Не випускаємо за межі рамки
            }
            else if (Mathf.Abs(diffX) <= stopDistance)
            {
                moveState = 0; // Зупиняємось, коли дійшли до курсора
            }

            // Стрибок і гравітація
            if (!isGrounded)
            {
                verticalVelocity -= gravity * Time.deltaTime;
                pos.y += verticalVelocity * Time.deltaTime;

                if (pos.y <= baseY && verticalVelocity <= 0f)
                {
                    pos.y = baseY;
                    verticalVelocity = 0f;
                    isGrounded = true;
                }
            }

            heroRect.anchoredPosition = pos;
        }

        // 6. Оновлюємо напис стану та анімацію
        if (stateText != null)
        {
            if (!isGrounded) stateText.text = "CURRENT STATE: JUMP";
            else if (moveState == 2) stateText.text = "CURRENT STATE: RUNNING";
            else if (moveState == 1) stateText.text = "CURRENT STATE: WALKING";
            else stateText.text = "CURRENT STATE: IDLE";
        }

        UpdateAnimation(moveState, !isGrounded);
    }

    void UpdateAnimation(int targetState, bool inAir)
    {
        if (heroImage == null) return;

        if (inAir && rightJump != null && rightJump.Length > 0)
        {
            int frame = verticalVelocity > 0 ? 0 : Mathf.Clamp(rightJump.Length - 1, 0, rightJump.Length - 1);
            heroImage.sprite = rightJump[frame];
            currentAnimState = -1;
            return;
        }

        Sprite[] activeAnim = rightIdle;
        float speed = idleAnimSpeed;

        if (targetState == 2 && rightRun != null && rightRun.Length > 0)
        {
            activeAnim = rightRun;
            speed = runAnimSpeed;
        }
        else if (targetState == 1 && rightWalk != null && rightWalk.Length > 0)
        {
            activeAnim = rightWalk;
            speed = walkAnimSpeed;
        }

        if (activeAnim == null || activeAnim.Length == 0) return;

        if (targetState != currentAnimState)
        {
            currentFrame = 0;
            animTimer = 0f;
            currentAnimState = targetState;
        }

        animTimer += Time.deltaTime * speed;
        if (animTimer >= 1f)
        {
            animTimer -= 1f;
            currentFrame = (currentFrame + 1) % activeAnim.Length;
        }
        heroImage.sprite = activeAnim[currentFrame];
    }

    // Прив'яжи до кнопки TEST (On Click)
    public void ToggleTest()
    {
        isTesting = !isTesting;
        UpdateTestButtonText();
    }

    void UpdateTestButtonText()
    {
        if (testButtonText != null)
            testButtonText.text = isTesting ? "STOP" : "TEST";
    }

    // Методи для слайдерів (On Value Changed -> Dynamic float)
    public void SetThreshold(float value)
    {
        minVolumeThreshold = value;
        PlayerPrefs.SetFloat("VoiceThreshold", value);
    }

    public void SetSharpSoundDelta(float value)
    {
        sharpSoundDelta = value;
        PlayerPrefs.SetFloat("VoiceSharpDelta", value);
    }

    public void SetRunThreshold(float value)
    {
        runVolumeThreshold = value;
        PlayerPrefs.SetFloat("VoiceRunThreshold", value);
    }

    public void SetJumpThreshold(float value)
    {
        jumpVolumeThreshold = value;
        PlayerPrefs.SetFloat("VoiceJumpThreshold", value);
    }

    public void SetMaxJumpVolume(float value)
    {
        maxJumpVolume = value;
        PlayerPrefs.SetFloat("VoiceMaxJumpVolume", value);
    }

    public void SaveSettings()
    {
        PlayerPrefs.Save();
    }

    public void LoadVoiceSettings()
    {
        if (PlayerPrefs.HasKey("VoiceThreshold"))
            minVolumeThreshold = PlayerPrefs.GetFloat("VoiceThreshold");

        if (PlayerPrefs.HasKey("VoiceSharpDelta"))
            sharpSoundDelta = PlayerPrefs.GetFloat("VoiceSharpDelta");

        if (PlayerPrefs.HasKey("VoiceRunThreshold"))
            runVolumeThreshold = PlayerPrefs.GetFloat("VoiceRunThreshold");

        if (PlayerPrefs.HasKey("VoiceJumpThreshold"))
            jumpVolumeThreshold = PlayerPrefs.GetFloat("VoiceJumpThreshold");

        if (PlayerPrefs.HasKey("VoiceMaxJumpVolume"))
            maxJumpVolume = PlayerPrefs.GetFloat("VoiceMaxJumpVolume");
    }

    void SyncSlidersFromValues()
    {
        if (thresholdSlider != null) thresholdSlider.value = minVolumeThreshold;
        if (sharpDeltaSlider != null) sharpDeltaSlider.value = sharpSoundDelta;
        if (runThresholdSlider != null) runThresholdSlider.value = runVolumeThreshold;
        if (jumpThresholdSlider != null) jumpThresholdSlider.value = jumpVolumeThreshold;
        if (maxJumpVolumeSlider != null) maxJumpVolumeSlider.value = maxJumpVolume;
    }

    void OnDestroy()
    {
        if (micDevice != null && Microphone.IsRecording(micDevice))
            Microphone.End(micDevice);
    }
}