using UnityEngine;

public class PlayerLook : MonoBehaviour
{
    [Header("Анімація спокою (Idle)")]
    public Sprite[] upIdle;
    public Sprite[] leftIdle;
    public Sprite[] downIdle;
    public Sprite[] rightIdle;

    [Header("Анімація ходьби (Walk)")]
    public Sprite[] upWalk;
    public Sprite[] leftWalk;
    public Sprite[] downWalk;
    public Sprite[] rightWalk;

    [Header("Анімація швидкого бігу (Run Hood)")]
    public Sprite[] upRun;
    public Sprite[] leftRun;
    public Sprite[] downRun;
    public Sprite[] rightRun;

    [Header("Кадри стрибка та падіння (Jump Hood)")]
    public Sprite[] upJump;
    public Sprite[] leftJump;
    public Sprite[] downJump;
    public Sprite[] rightJump;

    [Header("Налаштування швидкості анімацій")]
    public float idleAnimSpeed = 4f;
    public float walkAnimSpeed = 8f;
    public float runAnimSpeed = 12f;

    [Header("Рух по рельєфу землі та стрибок")]
    public LayerMask groundLayer;             // Сюди виберемо шар Ground
    public float footOffset = 0.45f;          // Відстань від центру персонажа до підошви чобіт
    public float walkSpeed = 2.2f;
    public float maxRunSpeed = 6.5f;
    public float minJumpForce = 5f;
    public float maxJumpForce = 15f;
    public float gravity = 24f;
    public bool allowSpaceJump = true;
    public float stopDistance = 0.25f;

    [Header("Пороги гучності голосу (налаштування гравця)")]
    [Range(0f, 0.1f)]
    public float noiseGate = 0.008f;          // Шумоподавлення (ігнорує шум ноута)
    [Range(1f, 50f)]
    public float micSensitivity = 25f;        // Чутливість мікрофона

    [Range(0.001f, 0.1f)]
    public float minVolumeThreshold = 0.012f;
    [Range(0.001f, 0.05f)]
    public float sharpSoundDelta = 0.004f;
    public float sharpWalkBurstTime = 0.35f;

    [Range(0.02f, 0.3f)]
    public float runVolumeThreshold = 0.055f;
    [Range(0.05f, 0.6f)]
    public float jumpVolumeThreshold = 0.16f;
    [Range(0.2f, 1.0f)]
    public float maxJumpVolume = 0.55f;

    [Header("Поточна гучність (перевірка в Inspector)")]
    public float currentLoudness;

    private SpriteRenderer spriteRenderer;
    private AudioClip micClip;
    private string micDevice;
    private const int SampleWindow = 128;

    private float verticalVelocity;
    private bool isGrounded = true;
    private bool facingRight = true;
    private float fallbackGroundY;

    private float smoothedNoiseFloor;
    private float sharpBurstTimer;

    private bool isMeasuringShout;
    private float shoutMeasureTimer;
    private float peakShoutVolume;
    private const float ShoutMeasureWindow = 0.05f;

    private int currentAnimState = -1;
    private float timer;
    private int currentFrame;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        fallbackGroundY = transform.position.y;
        LoadVoiceSettings();
        InitMicrophone();
    }

    void InitMicrophone()
    {
        if (Microphone.devices.Length > 0)
        {
            string savedMic = PlayerPrefs.GetString("SelectedMic", Microphone.devices[0]);
            bool found = false;

            foreach (string device in Microphone.devices)
            {
                if (device == savedMic)
                {
                    micDevice = savedMic;
                    found = true;
                    break;
                }
            }

            if (!found)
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
        {
            sum += waveData[i] * waveData[i];
        }
        return Mathf.Sqrt(sum / SampleWindow);
    }

    // Знаходить точну висоту поверхні землі під ногами персонажа
    float GetSurfaceY(float xPos, float currentY)
    {
        Vector2 rayOrigin = new Vector2(xPos, currentY + 2f);
        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, 10f, groundLayer);
        if (hit.collider != null)
        {
            return hit.point.y + footOffset;
        }
        return fallbackGroundY;
    }

    void Update()
    {
        Vector3 pos = transform.position;

        // 1. Напрямок за мишкою
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        float diffX = mousePos.x - pos.x;

        if (Mathf.Abs(diffX) > 0.05f)
        {
            facingRight = diffX > 0;
        }

        // 2. Зчитування голосу з урахуванням чутливості та Noise Gate
        float rawLoudness = GetMicLoudness() * (micSensitivity / 25f);
        currentLoudness = rawLoudness < noiseGate ? 0f : rawLoudness;

        if (smoothedNoiseFloor == 0f) smoothedNoiseFloor = currentLoudness;

        float volumeSpike = currentLoudness - smoothedNoiseFloor;
        smoothedNoiseFloor = Mathf.Lerp(smoothedNoiseFloor, currentLoudness, Time.deltaTime * 5f);

        if (volumeSpike >= sharpSoundDelta && currentLoudness < runVolumeThreshold)
        {
            sharpBurstTimer = sharpWalkBurstTime;
        }

        if (sharpBurstTimer > 0f)
        {
            sharpBurstTimer -= Time.deltaTime;
        }

        // 3. Розрахунок швидкості
        int moveState = 0;
        float moveSpeed = 0f;

        if (Mathf.Abs(diffX) > stopDistance)
        {
            if (currentLoudness >= runVolumeThreshold)
            {
                moveState = 2;
                float runFactor = Mathf.InverseLerp(runVolumeThreshold, jumpVolumeThreshold, currentLoudness);
                moveSpeed = Mathf.Lerp(walkSpeed + 1.2f, maxRunSpeed, runFactor);
            }
            else if (currentLoudness > minVolumeThreshold || sharpBurstTimer > 0f)
            {
                moveState = 1;
                moveSpeed = walkSpeed;
            }
        }

        if (moveState > 0)
        {
            float directionX = facingRight ? 1f : -1f;
            pos.x += directionX * moveSpeed * Time.deltaTime;
        }

        // 4. Стрибок
        if (isGrounded)
        {
            if (allowSpaceJump && Input.GetKeyDown(KeyCode.Space))
            {
                verticalVelocity = (minJumpForce + maxJumpForce) * 0.5f;
                isGrounded = false;
                isMeasuringShout = false;
            }
            else if (currentLoudness >= jumpVolumeThreshold && !isMeasuringShout)
            {
                isMeasuringShout = true;
                shoutMeasureTimer = 0f;
                peakShoutVolume = currentLoudness;
            }

            if (isMeasuringShout)
            {
                shoutMeasureTimer += Time.deltaTime;
                if (currentLoudness > peakShoutVolume)
                {
                    peakShoutVolume = currentLoudness;
                }

                if (shoutMeasureTimer >= ShoutMeasureWindow)
                {
                    float shoutPower = Mathf.InverseLerp(jumpVolumeThreshold, maxJumpVolume, peakShoutVolume);
                    verticalVelocity = Mathf.Lerp(minJumpForce, maxJumpForce, shoutPower);

                    isGrounded = false;
                    isMeasuringShout = false;
                }
            }
        }

        // 5. Рух по нерівній землі або падіння в повітрі
        float surfaceY = GetSurfaceY(pos.x, pos.y);

        if (isGrounded)
        {
            // Плавно слідуємо за вигинами пагорбів та спусків BG8
            pos.y = surfaceY;
        }
        else
        {
            verticalVelocity -= gravity * Time.deltaTime;
            pos.y += verticalVelocity * Time.deltaTime;

            if (pos.y <= surfaceY && verticalVelocity <= 0f)
            {
                pos.y = surfaceY;
                verticalVelocity = 0f;
                isGrounded = true;
            }
        }

        transform.position = pos;

        // 6. Анімація
        UpdateAnimation(moveState, !isGrounded);
    }

    void UpdateAnimation(int targetState, bool inAir)
    {
        if (inAir)
        {
            Sprite[] jumpAnim = facingRight
                ? (rightJump.Length > 0 ? rightJump : rightIdle)
                : (leftJump.Length > 0 ? leftJump : leftIdle);

            if (jumpAnim == null || jumpAnim.Length == 0) return;

            int frame = verticalVelocity > 0
                ? 0
                : Mathf.Clamp(jumpAnim.Length - 2, 0, jumpAnim.Length - 1);
            spriteRenderer.sprite = jumpAnim[frame];
            currentAnimState = -1;
            return;
        }

        Sprite[] activeAnimation;
        float animSpeed;

        if (targetState == 2)
        {
            activeAnimation = facingRight
                ? (rightRun.Length > 0 ? rightRun : rightWalk)
                : (leftRun.Length > 0 ? leftRun : leftWalk);
            animSpeed = runAnimSpeed;
        }
        else if (targetState == 1)
        {
            activeAnimation = facingRight
                ? (rightWalk.Length > 0 ? rightWalk : rightIdle)
                : (leftWalk.Length > 0 ? leftWalk : leftIdle);
            animSpeed = walkAnimSpeed;
        }
        else
        {
            activeAnimation = facingRight ? rightIdle : leftIdle;
            animSpeed = idleAnimSpeed;
        }

        if (activeAnimation == null || activeAnimation.Length == 0) return;

        if (targetState != currentAnimState)
        {
            currentFrame = 0;
            timer = 0f;
            currentAnimState = targetState;
        }

        timer += Time.deltaTime * animSpeed;
        if (timer >= 1f)
        {
            timer -= 1f;
            currentFrame = (currentFrame + 1) % activeAnimation.Length;
        }
        spriteRenderer.sprite = activeAnimation[currentFrame];
    }

    public void SetNoiseGate(float value)
    {
        noiseGate = value;
        PlayerPrefs.SetFloat("VoiceNoiseGate", value);
        PlayerPrefs.Save();
    }

    public void SetSensitivity(float value)
    {
        micSensitivity = value;
        PlayerPrefs.SetFloat("VoiceSensitivity", value);
        PlayerPrefs.Save();
    }

    public void SetThreshold(float value)
    {
        minVolumeThreshold = value;
        PlayerPrefs.SetFloat("VoiceThreshold", value);
        PlayerPrefs.Save();
    }

    public void SetSharpSoundDelta(float value)
    {
        sharpSoundDelta = value;
        PlayerPrefs.SetFloat("VoiceSharpDelta", value);
        PlayerPrefs.Save();
    }

    public void SetRunThreshold(float value)
    {
        runVolumeThreshold = value;
        PlayerPrefs.SetFloat("VoiceRunThreshold", value);
        PlayerPrefs.Save();
    }

    public void SetJumpThreshold(float value)
    {
        jumpVolumeThreshold = value;
        PlayerPrefs.SetFloat("VoiceJumpThreshold", value);
        PlayerPrefs.Save();
    }

    public void SetMaxJumpVolume(float value)
    {
        maxJumpVolume = value;
        PlayerPrefs.SetFloat("VoiceMaxJumpVolume", value);
        PlayerPrefs.Save();
    }

    public void LoadVoiceSettings()
    {
        if (PlayerPrefs.HasKey("VoiceNoiseGate"))
            noiseGate = PlayerPrefs.GetFloat("VoiceNoiseGate");

        if (PlayerPrefs.HasKey("VoiceSensitivity"))
            micSensitivity = PlayerPrefs.GetFloat("VoiceSensitivity");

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

    void OnDestroy()
    {
        if (!string.IsNullOrEmpty(micDevice) && Microphone.IsRecording(micDevice))
            Microphone.End(micDevice);
    }
}