using UnityEngine;
using UnityEngine.UI;

public class PlayerInfo : MonoBehaviour
{
    [SerializeField] private PlayerAnimator m_animator;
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
    [SerializeField] private Color m_unselected;
    [SerializeField] private Color m_selected;

    public PlayerAnimator Animator => m_animator;

    public bool IsCombatAnimating => m_animator.IsAnimating;

    private void Awake()
    {
        m_animator.HealthApplied += UpdateHealth;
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
        m_animator.ResetAnimations();

        if (m_char != null)
            m_char.sprite = null;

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
        gameObject.SetActive(false);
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
}
