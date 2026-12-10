using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PlayerInfo : MonoBehaviour
{
    [SerializeField] private Text m_maxStar;
    [SerializeField] private Text m_currStar;
    [SerializeField] private Text m_maxDaze;
    [SerializeField] private Text m_currDaze;
    [SerializeField] private Text m_name;
    [SerializeField] private Text m_health;
    [SerializeField] private Image m_char;
    [SerializeField] private Image m_turnMarker;
    [SerializeField] private Image m_starMarker;
    [SerializeField] private Image m_greyStarMarker;
    [SerializeField] private float m_flashTime = 1.0f;
    [SerializeField] GameObject m_attackingGlove;
    [SerializeField] GameObject m_blockingGloves;
    [SerializeField] GameObject m_dazeStars;
    [SerializeField] GameObject m_chocoBar;
    private float m_FlashTimer = 0.0f;
    private float m_blinkTimer = 0.0f;
    private bool m_shouldFlash = false;
    [SerializeField] private float m_actionDuration = 0.3f;
    [SerializeField] private float m_dodgeDistance = 80.0f;
    private RectTransform m_gloveRect;
    private RectTransform m_markerRect;
    private RectTransform m_chocoRect;
    private Vector2 m_gloveHome;
    private Vector2 m_markerHome;
    private Vector2 m_chocoHome;
    private bool m_shouldPunch = false;
    [SerializeField] private Color m_unselected;
    [SerializeField] private Color m_selected;
    private bool m_shouldDodge;
    private bool m_shouldGainHealth;
    private int m_pendingHealth = 0;
    private bool m_shouldEnlargeStar = false;
    private bool m_shouldShrinkStar = false;
    private float m_starScale = 1.0f;
    private float m_starTimer = 0.0f;
    private float m_actionTime = 0.0f;
    private float m_healthTime = 0.0f;

    private void Start()
    {
        m_gloveRect = m_attackingGlove.GetComponent<RectTransform>();
        m_markerRect = m_turnMarker.rectTransform;
        m_chocoRect = m_chocoBar.GetComponent<RectTransform>();
        m_gloveHome = m_gloveRect.anchoredPosition;
        m_markerHome = m_markerRect.anchoredPosition;
        m_chocoHome = m_chocoRect.anchoredPosition;
    }

    private void RestoreCombatPose()
    {
        m_shouldPunch = false;
        m_shouldDodge = false;
        m_gloveRect.anchoredPosition = m_gloveHome;
        m_markerRect.anchoredPosition = m_markerHome;
        m_attackingGlove.SetActive(false);

        if (m_blockingGloves.activeSelf)
            m_blockingGloves.SetActive(false);
    }

    private void PlaySound(System.Action<MusicManager> i_play)
    {
        if (MusicManager.m_instance == null)
            return;

        i_play(MusicManager.m_instance);
    }

    public void UpdateStarMax(int i_value)
    {
        m_maxStar.text = "  / " + i_value.ToString();
    }

    public void UpdateStarCurr(int i_value)
    {
        m_currStar.text = i_value.ToString();
    }

    public void UpdateDazeMax(int i_value)
    {
        m_maxDaze.text = "  / " + i_value.ToString();
    }

    public void UpdateDazeCurr(int i_value)
    {
        m_currDaze.text = i_value.ToString();
    }

    public void UpdateName(string i_name)
    {
        m_name.text = i_name;
    }

    public void UpdateHealth(int i_value)
    {
        m_health.text = i_value.ToString();
    }

    public void UpdateCharacterStats(CharacterStats i_stats)
    {
        gameObject.SetActive(true);
        m_char.sprite = i_stats.m_pic;
        UpdateDazeCurr(0);
        UpdateDazeMax(i_stats.m_dazeVal);
        UpdateStarCurr(0);
        UpdateStarMax(i_stats.m_starVal);
        UpdateHealth(i_stats.m_health[0]);
        UpdateName(i_stats.m_name);
    }

    public void FlashRed()
    {
        if (!m_shouldFlash)
            m_blinkTimer = 1.0f / 3.0f;

        m_shouldFlash = true;
    }

    public bool IsCombatAnimating => m_shouldPunch || m_shouldGainHealth;

    public void PlayUnblockedPunchAnimation(int i_val)
    {
        RestoreCombatPose();
        m_pendingHealth = i_val;
        m_shouldPunch = true;
        m_actionTime = 0.0f;
        m_attackingGlove.SetActive(true);
    }

    public void PlayBlockedPunchAnimation()
    {
        RestoreCombatPose();
        m_shouldPunch = true;
        m_actionTime = 0.0f;
        m_attackingGlove.SetActive(true);
        m_blockingGloves.SetActive(true);
    }

    public void PlayDodgeAnimation()
    {
        RestoreCombatPose();
        m_shouldPunch = true;
        m_shouldDodge = true;
        m_actionTime = 0.0f;
        m_attackingGlove.SetActive(true);
    }

    private void Update()
    {
        if (m_shouldFlash)
        {
            if (m_FlashTimer >= m_flashTime)
            {
                m_shouldFlash = false;
                m_char.color = Color.white;
                m_FlashTimer = 0.0f;
                m_blinkTimer = 0.0f;
            }
            else
            {
                m_FlashTimer += Time.deltaTime;
                m_blinkTimer += Time.deltaTime;

                if (m_blinkTimer >= 1.0f / 3.0f)
                {
                    m_blinkTimer = 0.0f;
                    m_char.color = m_char.color == Color.white ? Color.red : Color.white;
                }
            }
        }

        if (m_shouldPunch)
        {
            m_actionTime += Time.deltaTime;
            float actionT = ActionProgress(m_actionTime);
            m_gloveRect.anchoredPosition = Vector2.Lerp(m_gloveHome, m_markerHome, actionT);

            if (m_shouldDodge)
            {
                Vector2 dodgeTarget = m_markerHome + (Vector2.down * m_dodgeDistance);
                m_markerRect.anchoredPosition = Vector2.Lerp(m_markerHome, dodgeTarget, actionT);
            }

            if (actionT >= 1.0f)
            {
                bool blocked = m_blockingGloves.activeSelf;
                bool dodged = m_shouldDodge;
                RestoreCombatPose();

                if (blocked)
                {
                    PlaySound(manager => manager.PlayPunchBlocked());
                }
                else if (dodged)
                {
                    PlaySound(manager => manager.PlayPunchMiss());
                }
                else
                {
                    PlaySound(manager => manager.PlayPunchHit());
                    UpdateHealth(m_pendingHealth);
                    m_pendingHealth = 0;
                    FlashRed();
                }
            }
        }

        if (m_shouldGainHealth)
        {
            m_healthTime += Time.deltaTime;
            float healthT = ActionProgress(m_healthTime);
            m_chocoRect.anchoredPosition = Vector2.Lerp(m_chocoHome, m_markerHome, healthT);

            if (healthT >= 1.0f)
            {
                m_shouldGainHealth = false;
                m_healthTime = 0.0f;
                UpdateHealth(m_pendingHealth);
                m_pendingHealth = 0;
                PlaySound(manager => manager.PlayHealthGain());
                m_chocoBar.SetActive(false);
                m_chocoRect.anchoredPosition = m_chocoHome;
            }
        }

        if(m_shouldEnlargeStar)
        {
            m_starMarker.transform.localScale = Vector3.Lerp(m_starMarker.transform.localScale, new Vector3(m_starScale, m_starScale, m_starScale), StarBlend());

            if(m_starMarker.transform.localScale.x == m_starScale)
            {
                if(m_starScale == 1.0f)
                {
                    m_starScale = 1.5f;
                }
                else
                {
                    m_starScale = 1.0f;
                }
            }

            if(m_starTimer >= 1.5f)
            {
                m_starTimer = 0.0f;
                m_shouldEnlargeStar = false;
                m_starMarker.transform.localScale = new Vector3(1.0f, 1.0f, 1.0f);
            }
            else
            {
                m_starTimer += Time.deltaTime;
            }

        }

        if (m_shouldShrinkStar)
        {
            m_starMarker.transform.localScale = Vector3.Lerp(m_starMarker.transform.localScale, new Vector3(m_starScale, m_starScale, m_starScale), StarBlend());

            if (m_starMarker.transform.localScale.x == m_starScale)
            {
                if (m_starScale == 1.0f)
                {
                    m_starScale = 0.5f;
                }
                else
                {
                    m_starScale = 1.0f;
                }
            }

            if (m_starTimer >= 1.5f)
            {
                m_starTimer = 0.0f;
                m_starMarker.transform.localScale = new Vector3(1.0f, 1.0f, 1.0f);
               m_shouldShrinkStar = false;
            }
            else
            {
                m_starTimer += Time.deltaTime;
            }
        }
    }

    public void SetSelected()
    {
        m_turnMarker.color = m_selected;
    }

    public void SetUnselected()
    {
        m_turnMarker.color = m_unselected;
    }

    public void ResetMatchView()
    {
        if (m_gloveRect != null)
            RestoreCombatPose();

        m_shouldFlash = false;
        m_shouldGainHealth = false;
        m_shouldEnlargeStar = false;
        m_shouldShrinkStar = false;
        m_FlashTimer = 0.0f;
        m_blinkTimer = 0.0f;
        m_pendingHealth = 0;

        if (m_char != null)
        {
            m_char.color = Color.white;
            m_char.sprite = null;
        }

        if (m_name != null)
            m_name.text = string.Empty;
        if (m_health != null)
            m_health.text = string.Empty;
        UpdateStarCurr(0);
        UpdateStarMax(0);
        UpdateDazeCurr(0);
        UpdateDazeMax(0);

        SetUnselected();
        SetYellowStar();
        SetDazeStars(false);
        gameObject.SetActive(false);

        if (m_chocoBar != null)
            m_chocoBar.SetActive(false);

        if (m_starMarker != null)
            m_starMarker.transform.localScale = Vector3.one;
    }

    public void SetStars(bool i_val)
    {
        m_dazeStars.SetActive(i_val);
    }

    public void PlayHealthGainAnimation(int i_val)
    {
        m_pendingHealth = i_val;
        m_shouldGainHealth = true;
        m_healthTime = 0.0f;
        m_chocoRect.anchoredPosition = m_chocoHome;
        m_chocoBar.SetActive(true);
        m_chocoBar.GetComponentInChildren<Text>().text = "+" + i_val;
    }

    public void PlayShrink()
    {
        m_shouldEnlargeStar = false;
        m_shouldShrinkStar = true;
        m_starScale = 0.5f;
        m_starTimer = 0.0f;
        if (m_starMarker != null)
            m_starMarker.transform.localScale = Vector3.one;
    }

    public void PlayEnlarge()
    {
        m_shouldShrinkStar = false;
        m_shouldEnlargeStar = true;
        m_starScale = 1.5f;
        m_starTimer = 0.0f;
        if (m_starMarker != null)
            m_starMarker.transform.localScale = Vector3.one;
    }

    public void SetDazeStars(bool i_val)
    {
        m_dazeStars.SetActive(i_val);
    }

    public void SetGreyStar()
    {
        m_greyStarMarker.gameObject.SetActive(true);
        m_starMarker.gameObject.SetActive(false);
    }

    public void SetYellowStar()
    {
        m_greyStarMarker.gameObject.SetActive(false);
        m_starMarker.gameObject.SetActive(true);
    }

    private float ActionProgress(float i_time)
    {
        float duration = Mathf.Max(0.01f, m_actionDuration);
        return Mathf.Clamp01(i_time / duration);
    }

    private static float StarBlend()
    {
        return 1.0f - Mathf.Pow(0.25f, Time.deltaTime * 60.0f);
    }
}
