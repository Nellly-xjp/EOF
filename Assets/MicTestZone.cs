using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;

public class MicTestZone : MonoBehaviour
{
    [Header("Спрайти кнопки TEST / STOP")]
    public Image testButtonImage;
    public Sprite testButtonSprite;
    public Sprite stopButtonSprite;

    [Header("Звукова хвиля (смужки)")]
    public RectTransform[] waveBars;
    public float minBarHeight = 8f;
    public float maxBarHeight = 60f;
    public float waveSmoothSpeed = 14f;

    [Header("Тестовий герой всередині рамки (UI Image)")]
    public Image heroImage;
    public RectTransform heroRect;

    [Header("Спрайти персонажа")]
    public Sprite[] rightIdle;
    public Sprite[] rightWalk;
    public Sprite[] rightRun;
    public Sprite[] rightJump;

    [Header("Швидкість анімацій")]
    public float idleAnimSpeed = 4f;
    public float walkAnimSpeed = 8f;
    public float runAnimSpeed = 12f;

    [Header("Рух в межах рамки (за мишкою)")]
    public float minX = -150f;
    public float maxX = 150f;
    public float stopDistance = 15f;
    public float walkMoveSpeed = 70f;
    public float runMoveSpeed = 180f;
    public float jumpForce = 320f;
    public float gravity = 800f;

    [Header("UI: Статус, шкала гучності та вибір мікрофона")]
    public Image liveInputBar;
    public TMP_Dropdown micDropdown;         // Нове: вибір мікрофона
    public TextMeshProUGUI volumeText;
    public TextMeshProUGUI stateText;
    public TextMeshProUGUI testButtonText;

    [Header("Візуальні маркери на шкалі LiveInputBar (необов'язково)")]
    public RectTransform noiseGateMarker;    // Тонка рисочка для Noise Gate
    public RectTransform walkMarker;         // Для Walk
    public RectTransform runMarker;          // Для Run
    public RectTransform jumpMarker;         // Для Jump

    [Header("Навігація (кнопка BACK)")]
    public string menuSceneName = "MainMenu";
    public GameObject panelToClose;          // Якщо панель просто ховається в тій самій сцені

    [Header("Слайдери налаштувань (автоматично зберігаються)")]
    public Slider noiseGateSlider;
    public Slider thresholdSlider;
    public Slider sharpDeltaSlider;
    public Slider runThresholdSlider;
    public Slider jumpThresholdSlider;
    public Slider sensitivitySlider;

    [Header("UI: Цифри біля слайдерів (ValueText)")]
    public TextMeshProUGUI noiseGateValueText;
    public TextMeshProUGUI thresholdValueText;
    public TextMeshProUGUI sharpDeltaValueText;
    public TextMeshProUGUI runValueText;
    public TextMeshProUGUI jumpValueText;
    public TextMeshProUGUI sensitivityValueText;

    [Header("Поточні пороги (завантажуються автоматично)")]
    public float noiseGate = 0.008f;
    public float minVolumeThreshold = 0.012f;
    public float sharpSoundDelta = 0.004f;
    public float runVolumeThreshold = 0.055f;
    public float jumpVolumeThreshold = 0.16f;
    public float micSensitivity = 25f;
    public float maxJumpVolume = 0.55f;

    [Header("Перевірка в Inspector")]
    public float currentLoudness;
    public bool isTesting = false;

    private AudioClip micClip;
    private string micDevice;
    private bool hasMicrophone = false;
    private const int SampleWindow = 128;

    private float smoothedNoiseFloor;
    private float sharpBurstTimer;
    private const float SharpWalkBurstTime = 0.35f;

    private float baseY;
    private float verticalVelocity;
    private bool isGrounded = true;
    private int direction = 1;

    private int currentAnimState = -1;
    private float animTimer;
    private int currentFrame;
    private Color defaultStateTextColor = Color.white;

    void Start()
    {
        if (heroRect != null)
            baseY = heroRect.anchoredPosition.y;

        if (stateText != null)
            defaultStateTextColor = stateText.color;

        LoadVoiceSettings();
        SetupSlidersAndTexts();
        SetupMicDropdown();
        UpdateMarkers();
        UpdateTestButtonText();
    }

    // --- 1. ВИБІР ТА ПЕРЕВІРКА МІКРОФОНА ---
    void SetupMicDropdown()
    {
        string[] devices = Microphone.devices;

        if (devices.Length == 0)
        {
            hasMicrophone = false;
            if (micDropdown != null)
            {
                micDropdown.ClearOptions();
                micDropdown.AddOptions(new List<string> { "NO MICROPHONE" });
                micDropdown.interactable = false;
            }
            ShowNoMicError();
            return;
        }

        hasMicrophone = true;
        string savedMic = PlayerPrefs.GetString("SelectedMic", devices[0]);
        int selectedIndex = 0;

        List<string> options = new List<string>();
        for (int i = 0; i < devices.Length; i++)
        {
            options.Add(devices[i]);
            if (devices[i] == savedMic)
                selectedIndex = i;
        }

        if (micDropdown != null)
        {
            micDropdown.onValueChanged.RemoveAllListeners();
            micDropdown.ClearOptions();
            micDropdown.AddOptions(options);
            micDropdown.value = selectedIndex;
            micDropdown.interactable = true;
            micDropdown.onValueChanged.AddListener(OnMicSelected);
        }

        StartMicrophone(devices[selectedIndex]);
    }

    public void OnMicSelected(int index)
    {
        string[] devices = Microphone.devices;
        if (index < 0 || index >= devices.Length) return;

        string chosenMic = devices[index];
        PlayerPrefs.SetString("SelectedMic", chosenMic);
        PlayerPrefs.Save();
        StartMicrophone(chosenMic);
    }

    void StartMicrophone(string deviceName)
    {
        if (!string.IsNullOrEmpty(micDevice) && Microphone.IsRecording(micDevice))
            Microphone.End(micDevice);

        micDevice = deviceName;
        micClip = Microphone.Start(micDevice, true, 10, 44100);
        hasMicrophone = (micClip != null);

        if (hasMicrophone && stateText != null)
            stateText.color = defaultStateTextColor;
    }

    void ShowNoMicError()
    {
        if (stateText != null)
        {
            stateText.text = "NO MICROPHONE DETECTED";
            stateText.color = new Color(1f, 0.35f, 0.35f); // Червоний
        }
        if (volumeText != null)
            volumeText.text = "VOLUME: ---";
    }

    float GetMicLoudness()
    {
        if (!hasMicrophone || micClip == null) return 0f;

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
        if (!hasMicrophone)
        {
            ShowNoMicError();
            UpdateAnimation(0, false);
            UpdateWaveBars(0f);
            return;
        }

        // 1. Отримуємо гучність, множимо на чутливість і відсікаємо шум (Noise Gate)
        float rawLoudness = GetMicLoudness() * (micSensitivity / 25f);
        currentLoudness = rawLoudness < noiseGate ? 0f : rawLoudness;

        if (smoothedNoiseFloor == 0f) smoothedNoiseFloor = currentLoudness;

        float volumeSpike = currentLoudness - smoothedNoiseFloor;
        smoothedNoiseFloor = Mathf.Lerp(smoothedNoiseFloor, currentLoudness, Time.deltaTime * 5f);

        if (volumeSpike >= sharpSoundDelta && currentLoudness < runVolumeThreshold)
            sharpBurstTimer = SharpWalkBurstTime;

        if (sharpBurstTimer > 0f)
            sharpBurstTimer -= Time.deltaTime;

        // Оновлюємо шкалу гучності з плавною зміною кольору
        if (liveInputBar != null)
        {
            float targetFill = Mathf.Clamp01(currentLoudness / Mathf.Max(0.01f, maxJumpVolume));
            liveInputBar.fillAmount = Mathf.Lerp(liveInputBar.fillAmount, targetFill, Time.deltaTime * 15f);

            Color targetColor;
            if (currentLoudness >= jumpVolumeThreshold)
                targetColor = new Color(1f, 0.25f, 0.55f);       // Неоново-малиновий (Jump)
            else if (currentLoudness >= runVolumeThreshold)
                targetColor = new Color(0.65f, 0.35f, 1f);       // Фіолетовий (Run — під колір героя)
            else if (currentLoudness > minVolumeThreshold || sharpBurstTimer > 0f)
                targetColor = new Color(0.2f, 0.85f, 1f);        // Яскраво-блакитний (Walk)
            else
                targetColor = new Color(0.15f, 0.65f, 0.7f);     // Спокійний бірюзовий (Idle)

            liveInputBar.color = Color.Lerp(liveInputBar.color, targetColor, Time.deltaTime * 10f);
        }

        if (volumeText != null)
            volumeText.text = $"VOLUME: {currentLoudness:F3}";

        // 2. Якщо тест не запущено — герой просто дихає (Idle)
        if (!isTesting)
        {
            if (stateText != null)
            {
                stateText.text = "CURRENT STATE: IDLE";
                stateText.color = defaultStateTextColor;
            }
            UpdateAnimation(0, false);
            UpdateWaveBars(0f);
            return;
        }

        // 3. Визначаємо стан від голосу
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

            if (Mathf.Abs(diffX) > 5f)
            {
                direction = diffX > 0 ? 1 : -1;
                heroRect.localScale = new Vector3(direction, 1, 1);
            }

            if (moveState > 0 && Mathf.Abs(diffX) > stopDistance)
            {
                pos.x += direction * speed * Time.deltaTime;
                pos.x = Mathf.Clamp(pos.x, minX, maxX);
            }
            else if (Mathf.Abs(diffX) <= stopDistance)
            {
                moveState = 0;
            }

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
            stateText.color = defaultStateTextColor;
            if (!isGrounded) stateText.text = "CURRENT STATE: JUMP";
            else if (moveState == 2) stateText.text = "CURRENT STATE: RUNNING";
            else if (moveState == 1) stateText.text = "CURRENT STATE: WALKING";
            else stateText.text = "CURRENT STATE: IDLE";
        }

        UpdateAnimation(moveState, !isGrounded);
        UpdateWaveBars(currentLoudness);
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

    // --- 2. ВІЗУАЛЬНІ МАРКЕРИ НА ШКАЛІ ---
    void UpdateMarkers()
    {
        if (liveInputBar == null) return;
        float barWidth = liveInputBar.rectTransform.rect.width;
        float maxVol = Mathf.Max(0.01f, maxJumpVolume);

        PositionMarker(noiseGateMarker, noiseGate / maxVol, barWidth);
        PositionMarker(walkMarker, minVolumeThreshold / maxVol, barWidth);
        PositionMarker(runMarker, runVolumeThreshold / maxVol, barWidth);
        PositionMarker(jumpMarker, jumpVolumeThreshold / maxVol, barWidth);
    }

    void PositionMarker(RectTransform marker, float normalizedPos, float barWidth)
    {
        if (marker == null) return;
        float clamped = Mathf.Clamp01(normalizedPos);
        Vector2 pos = marker.anchoredPosition;
        // Припускаємо, що pivot LiveInputBar = (0.5, 0.5)
        pos.x = (clamped - 0.5f) * barWidth;
        marker.anchoredPosition = pos;
    }

    // --- 3. КНОПКИ ---
    public void ToggleTest()
    {
        isTesting = !isTesting;
        UpdateTestButtonText();
    }

    // Прив'яжи до кнопки RESET (On Click)
    public void ResetToDefaults()
    {
        noiseGate = 0.008f;
        minVolumeThreshold = 0.012f;
        sharpSoundDelta = 0.004f;
        runVolumeThreshold = 0.055f;
        jumpVolumeThreshold = 0.16f;
        micSensitivity = 25f;

        SaveSettings();
        SetupSlidersAndTexts();
        UpdateMarkers();
    }

    // Прив'яжи до кнопки BACK / APPLY (On Click)
    public void BackToMenu()
    {
        SaveSettings();
        if (panelToClose != null)
            panelToClose.SetActive(false);
        else if (!string.IsNullOrEmpty(menuSceneName))
            SceneManager.LoadScene(menuSceneName);
    }

    void UpdateTestButtonText()
    {
        if (testButtonImage != null)
        {
            testButtonImage.sprite = isTesting ? stopButtonSprite : testButtonSprite;
            testButtonImage.color = Color.white;
        }
        if (testButtonText != null)
            testButtonText.text = "";
    }

    // --- 4. СЛАЙДЕРИ ТА ЗБЕРЕЖЕННЯ ---
    void SetupSlidersAndTexts()
    {
        if (noiseGateSlider != null)
        {
            noiseGateSlider.onValueChanged.RemoveAllListeners();
            noiseGateSlider.value = noiseGate;
            noiseGateSlider.onValueChanged.AddListener(SetNoiseGate);
        }
        if (thresholdSlider != null)
        {
            thresholdSlider.onValueChanged.RemoveAllListeners();
            thresholdSlider.value = minVolumeThreshold;
            thresholdSlider.onValueChanged.AddListener(SetThreshold);
        }
        if (sharpDeltaSlider != null)
        {
            sharpDeltaSlider.onValueChanged.RemoveAllListeners();
            sharpDeltaSlider.value = sharpSoundDelta;
            sharpDeltaSlider.onValueChanged.AddListener(SetSharpSoundDelta);
        }
        if (runThresholdSlider != null)
        {
            runThresholdSlider.onValueChanged.RemoveAllListeners();
            runThresholdSlider.value = runVolumeThreshold;
            runThresholdSlider.onValueChanged.AddListener(SetRunThreshold);
        }
        if (jumpThresholdSlider != null)
        {
            jumpThresholdSlider.onValueChanged.RemoveAllListeners();
            jumpThresholdSlider.value = jumpVolumeThreshold;
            jumpThresholdSlider.onValueChanged.AddListener(SetJumpThreshold);
        }
        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.RemoveAllListeners();
            sensitivitySlider.value = micSensitivity;
            sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
        }

        UpdateValueTexts();
    }

    void UpdateValueTexts()
    {
        if (noiseGateValueText != null) noiseGateValueText.text = noiseGate.ToString("F3");
        if (thresholdValueText != null) thresholdValueText.text = minVolumeThreshold.ToString("F3");
        if (sharpDeltaValueText != null) sharpDeltaValueText.text = sharpSoundDelta.ToString("F3");
        if (runValueText != null) runValueText.text = runVolumeThreshold.ToString("F3");
        if (jumpValueText != null) jumpValueText.text = jumpVolumeThreshold.ToString("F3");
        if (sensitivityValueText != null) sensitivityValueText.text = micSensitivity.ToString("F1");
    }

    public void SetNoiseGate(float value)
    {
        noiseGate = value;
        PlayerPrefs.SetFloat("VoiceNoiseGate", value);
        PlayerPrefs.Save();
        UpdateValueTexts();
        UpdateMarkers();
    }

    public void SetThreshold(float value)
    {
        minVolumeThreshold = value;
        PlayerPrefs.SetFloat("VoiceThreshold", value);
        PlayerPrefs.Save();
        UpdateValueTexts();
        UpdateMarkers();
    }

    public void SetSharpSoundDelta(float value)
    {
        sharpSoundDelta = value;
        PlayerPrefs.SetFloat("VoiceSharpDelta", value);
        PlayerPrefs.Save();
        UpdateValueTexts();
    }

    public void SetRunThreshold(float value)
    {
        runVolumeThreshold = value;
        PlayerPrefs.SetFloat("VoiceRunThreshold", value);
        PlayerPrefs.Save();
        UpdateValueTexts();
        UpdateMarkers();
    }

    public void SetJumpThreshold(float value)
    {
        jumpVolumeThreshold = value;
        PlayerPrefs.SetFloat("VoiceJumpThreshold", value);
        PlayerPrefs.Save();
        UpdateValueTexts();
        UpdateMarkers();
    }

    public void SetSensitivity(float value)
    {
        micSensitivity = value;
        PlayerPrefs.SetFloat("VoiceSensitivity", value);
        PlayerPrefs.Save();
        UpdateValueTexts();
    }

    public void SaveSettings()
    {
        PlayerPrefs.SetFloat("VoiceNoiseGate", noiseGate);
        PlayerPrefs.SetFloat("VoiceThreshold", minVolumeThreshold);
        PlayerPrefs.SetFloat("VoiceSharpDelta", sharpSoundDelta);
        PlayerPrefs.SetFloat("VoiceRunThreshold", runVolumeThreshold);
        PlayerPrefs.SetFloat("VoiceJumpThreshold", jumpVolumeThreshold);
        PlayerPrefs.SetFloat("VoiceSensitivity", micSensitivity);
        PlayerPrefs.Save();
    }

    public void LoadVoiceSettings()
    {
        noiseGate = PlayerPrefs.GetFloat("VoiceNoiseGate", noiseGate);
        minVolumeThreshold = PlayerPrefs.GetFloat("VoiceThreshold", minVolumeThreshold);
        sharpSoundDelta = PlayerPrefs.GetFloat("VoiceSharpDelta", sharpSoundDelta);
        runVolumeThreshold = PlayerPrefs.GetFloat("VoiceRunThreshold", runVolumeThreshold);
        jumpVolumeThreshold = PlayerPrefs.GetFloat("VoiceJumpThreshold", jumpVolumeThreshold);
        micSensitivity = PlayerPrefs.GetFloat("VoiceSensitivity", micSensitivity);
    }

    void OnApplicationQuit() => SaveSettings();

    void OnDestroy()
    {
        SaveSettings();
        if (!string.IsNullOrEmpty(micDevice) && Microphone.IsRecording(micDevice))
            Microphone.End(micDevice);
    }

    void UpdateWaveBars(float loudness)
    {
        if (waveBars == null || waveBars.Length == 0) return;

        float normalized = Mathf.Clamp01(loudness / Mathf.Max(0.01f, maxJumpVolume * 0.6f));
        int center = waveBars.Length / 2;

        for (int i = 0; i < waveBars.Length; i++)
        {
            if (waveBars[i] == null) continue;

            float distFromCenter = Mathf.Abs(i - center) / (float)Mathf.Max(1, center);
            float shapeFactor = 1f - (distFromCenter * 0.65f);
            float waveMotion = 0.7f + 0.3f * Mathf.Sin(Time.time * 18f + i * 0.9f);
            float targetHeight = Mathf.Lerp(minBarHeight, maxBarHeight * shapeFactor * waveMotion, normalized);

            Vector2 size = waveBars[i].sizeDelta;
            size.y = Mathf.Lerp(size.y, targetHeight, Time.deltaTime * waveSmoothSpeed);
            waveBars[i].sizeDelta = size;
        }
    }
}