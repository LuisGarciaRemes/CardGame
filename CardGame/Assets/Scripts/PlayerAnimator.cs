using UnityEngine;
using UnityEngine.UI;

public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private Image m_char;
    [SerializeField] private RectTransform m_marker;
    [SerializeField] private RectTransform m_starMarker;
    [SerializeField] private RectTransform m_attackingGlove;
    [SerializeField] private GameObject m_blockingGloves;
    [SerializeField] private RectTransform m_chocoBar;
    [SerializeField] private GameObject m_dazeStars;
    [SerializeField] private RectTransform m_belt;

    [SerializeField] private float m_actionDuration = 0.3f;
    [SerializeField] private float m_flashTime = 1.0f;
    [SerializeField] private float m_swayDuration = 1.0f;
    [SerializeField] private float m_swayDistance = 30.0f;
    [SerializeField] private int m_swaySwings = 2;
    [SerializeField] private float m_pulseDuration = 1.5f;
    [SerializeField] private float m_tauntPulseScale = 1.5f;
    [SerializeField] private float m_winBounceDistance = 20.0f;
    [SerializeField] private float m_winBounceSpeed = 6.0f;

    private Vector2 m_gloveHome;
    private Vector2 m_markerHome;
    private Vector2 m_chocoHome;
    private Quaternion m_charHomeRotation = Quaternion.identity;
    private Pulse m_starPulse;
    private Pulse m_tauntPulse;

    private bool m_started;
    private bool m_shouldPunch;
    private bool m_punchIsDodge;
    private bool m_shouldSway;
    private bool m_shouldGainHealth;
    private bool m_shouldFlash;
    private bool m_shouldKnockdown;
    private bool m_shouldKnockout;
    private bool m_shouldCelebrate;
    private int m_pendingHealth;
    private float m_actionTime;
    private float m_swayTime;
    private float m_healthTime;
    private float m_flashTimer;
    private float m_blinkTimer;
    private float m_knockdownTime;
    private float m_knockoutTime;
    private float m_winTime;
    [SerializeField] private float m_knockdownDuration = 1.0f;
    [SerializeField] private float m_knockoutDuration = 1.5f;

    // Scale pulse shared by the star marker and the player icon.
    private class Pulse
    {
        private readonly Transform m_target;
        private float m_peak;
        private float m_scale;
        private float m_duration;
        private float m_timer;

        public bool IsActive { get; private set; }

        public Pulse(Transform target)
        {
            m_target = target;
        }

        public void Start(float peak, float duration)
        {
            m_peak = peak;
            m_scale = peak;
            m_duration = duration;
            m_timer = 0.0f;
            IsActive = true;
            m_target.localScale = Vector3.one;
        }

        public void Cancel()
        {
            IsActive = false;
            m_target.localScale = Vector3.one;
        }

        public void Tick()
        {
            if (!IsActive)
                return;

            m_target.localScale = Vector3.Lerp(m_target.localScale, new Vector3(m_scale, m_scale, m_scale), Blend());

            if (Mathf.Abs(m_target.localScale.x - m_scale) < 0.01f)
                m_scale = m_scale == 1.0f ? m_peak : 1.0f;

            if (m_timer >= m_duration)
                Cancel();
            else
                m_timer += Time.deltaTime;
        }

        private static float Blend()
        {
            return 1.0f - Mathf.Pow(0.25f, Time.deltaTime * 60.0f);
        }
    }

    // Raised when an animation finishes and the displayed health should change.
    public event System.Action<int> HealthApplied;

    public bool IsAnimating =>
        m_shouldPunch
        || m_shouldSway
        || m_shouldGainHealth
        || m_shouldKnockdown
        || m_shouldKnockout
        || m_tauntPulse.IsActive;

    private void Awake()
    {
        m_starPulse = new Pulse(m_starMarker);
        m_tauntPulse = new Pulse(m_marker);
    }

    private void Start()
    {
        m_gloveHome = m_attackingGlove.anchoredPosition;
        m_markerHome = m_marker.anchoredPosition;
        m_chocoHome = m_chocoBar.anchoredPosition;
        if (m_char != null)
            m_charHomeRotation = m_char.rectTransform.localRotation;
        if (m_belt != null && !m_shouldCelebrate)
            m_belt.gameObject.SetActive(false);
        m_started = true;
    }

    private void Update()
    {
        UpdateFlash();
        UpdatePunch();
        UpdateSway();
        UpdateHealthGain();
        UpdateKnockdown();
        UpdateKnockout();
        UpdateCelebrate();
        m_starPulse.Tick();
        m_tauntPulse.Tick();
    }

    public void PlayUnblockedPunch(int i_remainingHealth)
    {
        StartPunch(false);
        m_pendingHealth = i_remainingHealth;
    }

    public void PlayBlockedPunch()
    {
        StartPunch(false);
        m_blockingGloves.SetActive(true);
    }

    public void PlayDodge()
    {
        StartPunch(true);
        m_shouldSway = true;
        m_swayTime = 0.0f;
    }

    public void PlayTaunt()
    {
        m_tauntPulse.Start(m_tauntPulseScale, m_pulseDuration);
    }

    public void PlayHealthGain(int i_remainingHealth)
    {
        m_pendingHealth = i_remainingHealth;
        m_shouldGainHealth = true;
        m_healthTime = 0.0f;
        m_chocoBar.anchoredPosition = m_chocoHome;
        m_chocoBar.gameObject.SetActive(true);
        m_chocoBar.GetComponentInChildren<Text>().text = "+" + i_remainingHealth;
    }

    public void PlayStarGain()
    {
        m_starPulse.Start(1.5f, m_pulseDuration);
    }

    public void PlayStarLoss()
    {
        m_starPulse.Start(0.5f, m_pulseDuration);
    }

    public void PlayKnockdown()
    {
        RestoreCombatPose();
        SetDazeStars(false);
        SetCharDownPose(true);
        m_shouldKnockdown = true;
        m_knockdownTime = 0.0f;
        m_shouldFlash = false;
        m_flashTimer = 0.0f;
        FlashRed();
    }

    public void PlayKnockout()
    {
        RestoreCombatPose();
        SetDazeStars(false);
        SetCharDownPose(true);
        m_shouldKnockout = true;
        m_knockoutTime = 0.0f;
        m_shouldFlash = false;
        m_flashTimer = 0.0f;
        FlashRed();
    }

    public void StandUp()
    {
        m_shouldKnockdown = false;
        m_knockdownTime = 0.0f;
        m_shouldFlash = false;
        m_flashTimer = 0.0f;
        m_blinkTimer = 0.0f;
        if (m_char != null)
            m_char.color = Color.white;
        SetCharDownPose(false);
    }

    public void PlayGameOver(bool i_won)
    {
        RestoreCombatPose();
        if (i_won)
        {
            m_shouldCelebrate = true;
            m_winTime = 0.0f;
            if (m_belt != null)
                m_belt.gameObject.SetActive(true);
        }
        else
        {
            StopCelebrate();
        }
    }

    private void StopCelebrate()
    {
        m_shouldCelebrate = false;
        m_winTime = 0.0f;
        if (m_belt != null)
            m_belt.gameObject.SetActive(false);
        if (m_started && m_marker != null)
            m_marker.anchoredPosition = m_markerHome;
    }

    private void UpdateCelebrate()
    {
        if (!m_shouldCelebrate || m_marker == null)
            return;

        m_winTime += Time.deltaTime;
        float offset = Mathf.Abs(Mathf.Sin(m_winTime * m_winBounceSpeed)) * m_winBounceDistance;
        m_marker.anchoredPosition = m_markerHome + (Vector2.up * offset);
    }

    private void SetCharDownPose(bool down)
    {
        if (m_char != null)
            m_char.rectTransform.localRotation = down ? Quaternion.Euler(0.0f, 0.0f, 90.0f) : m_charHomeRotation;
    }

    public void SetDazeStars(bool i_val)
    {
        m_dazeStars.SetActive(i_val);
    }

    public void ResetAnimations()
    {
        if (!m_started)
            return;

        RestoreCombatPose();
        StopCelebrate();
        SetDazeStars(false);
        m_starPulse.Cancel();
        m_tauntPulse.Cancel();
        m_shouldGainHealth = false;
        m_shouldKnockdown = false;
        m_shouldKnockout = false;
        m_shouldFlash = false;
        m_flashTimer = 0.0f;
        m_blinkTimer = 0.0f;
        m_knockdownTime = 0.0f;
        m_knockoutTime = 0.0f;
        m_pendingHealth = 0;
        if (m_char != null)
            m_char.color = Color.white;
        SetCharDownPose(false);
        m_chocoBar.gameObject.SetActive(false);
    }

    private void UpdateKnockdown()
    {
        if (!m_shouldKnockdown)
            return;

        m_knockdownTime += Time.deltaTime;
        if (m_knockdownTime < Mathf.Max(0.01f, m_knockdownDuration))
            return;

        m_shouldKnockdown = false;
        m_knockdownTime = 0.0f;
        m_shouldFlash = false;
        m_char.color = Color.white;
    }

    private void UpdateKnockout()
    {
        if (!m_shouldKnockout)
            return;

        m_knockoutTime += Time.deltaTime;
        if (m_knockoutTime < Mathf.Max(0.01f, m_knockoutDuration))
            return;

        m_shouldKnockout = false;
        m_knockoutTime = 0.0f;
        m_shouldFlash = false;
        m_char.color = Color.white;
    }

    private void StartPunch(bool i_isDodge)
    {
        RestoreCombatPose();
        m_punchIsDodge = i_isDodge;
        m_shouldPunch = true;
        m_actionTime = 0.0f;
        m_attackingGlove.gameObject.SetActive(true);
    }

    private void StopPunch()
    {
        m_shouldPunch = false;
        m_attackingGlove.anchoredPosition = m_gloveHome;
        m_attackingGlove.gameObject.SetActive(false);
        m_blockingGloves.SetActive(false);
    }

    private void RestoreCombatPose()
    {
        StopPunch();
        m_shouldSway = false;
        m_marker.anchoredPosition = m_markerHome;
    }

    private void FlashRed()
    {
        if (!m_shouldFlash)
            m_blinkTimer = 1.0f / 3.0f;

        m_shouldFlash = true;
    }

    private void UpdateFlash()
    {
        if (!m_shouldFlash)
            return;

        if (m_flashTimer >= m_flashTime)
        {
            m_shouldFlash = false;
            m_char.color = Color.white;
            m_flashTimer = 0.0f;
            m_blinkTimer = 0.0f;
            return;
        }

        m_flashTimer += Time.deltaTime;
        m_blinkTimer += Time.deltaTime;

        if (m_blinkTimer >= 1.0f / 3.0f)
        {
            m_blinkTimer = 0.0f;
            m_char.color = m_char.color == Color.white ? Color.red : Color.white;
        }
    }

    private void UpdatePunch()
    {
        if (!m_shouldPunch)
            return;

        m_actionTime += Time.deltaTime;
        float actionT = ActionProgress(m_actionTime);
        m_attackingGlove.anchoredPosition = Vector2.Lerp(m_gloveHome, m_markerHome, actionT);

        if (actionT < 1.0f)
            return;

        bool blocked = m_blockingGloves.activeSelf;
        StopPunch();

        if (blocked)
        {
            PlaySound(manager => manager.PlayPunchBlocked());
        }
        else if (m_punchIsDodge)
        {
            PlaySound(manager => manager.PlayPunchMiss());
        }
        else
        {
            PlaySound(manager => manager.PlayPunchHit());
            HealthApplied(m_pendingHealth);
            m_pendingHealth = 0;
            FlashRed();
        }
    }

    private void UpdateSway()
    {
        if (!m_shouldSway)
            return;

        m_swayTime += Time.deltaTime;
        float swayT = Mathf.Clamp01(m_swayTime / Mathf.Max(0.01f, m_swayDuration));
        float offset = Mathf.Sin(swayT * Mathf.PI * 2.0f * m_swaySwings) * m_swayDistance;
        m_marker.anchoredPosition = m_markerHome + (Vector2.right * offset);

        if (swayT >= 1.0f)
        {
            m_shouldSway = false;
            m_marker.anchoredPosition = m_markerHome;
        }
    }

    private void UpdateHealthGain()
    {
        if (!m_shouldGainHealth)
            return;

        m_healthTime += Time.deltaTime;
        float healthT = ActionProgress(m_healthTime);
        m_chocoBar.anchoredPosition = Vector2.Lerp(m_chocoHome, m_markerHome, healthT);

        if (healthT < 1.0f)
            return;

        m_shouldGainHealth = false;
        m_healthTime = 0.0f;
        HealthApplied(m_pendingHealth);
        m_pendingHealth = 0;
        PlaySound(manager => manager.PlayHealthGain());
        m_chocoBar.gameObject.SetActive(false);
        m_chocoBar.anchoredPosition = m_chocoHome;
    }

    private float ActionProgress(float i_time)
    {
        float duration = Mathf.Max(0.01f, m_actionDuration);
        return Mathf.Clamp01(i_time / duration);
    }

    private void PlaySound(System.Action<MusicManager> i_play)
    {
        if (MusicManager.m_instance == null)
            return;

        i_play(MusicManager.m_instance);
    }
}
