using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameStateManager : MonoBehaviour
{
    [SerializeField] private CardInstance m_lastPlayedCard;
    [SerializeField] private PlayerManagerScript m_attackingPlayer;
    [SerializeField] private PlayerManagerScript m_defendingPlayer;
    public static GameStateManager m_instance;
    private bool m_isGameOver = true;
    public enum RoundPhase { RoundStart, RoundMid, RoundEnd };
    private RoundPhase m_currPhase = RoundPhase.RoundStart;
    private bool m_hasChosenFirstAttacker = false;
    [SerializeField] private MouseControls m_controls;
    private PlayerManagerScript m_nextStrikeStar;
    private CardInstance m_choiceCard;
    private bool m_choiceIsResponse;
    private readonly HashSet<PlayerManagerScript> m_players = new HashSet<PlayerManagerScript>();

    private void Awake()
    {
        if (m_instance == null)
        {
            m_instance = this;
        }
        DontDestroyOnLoad(gameObject);
    }

    public void SetAttackingPlayer(PlayerManagerScript i_attacker)
    {
        m_attackingPlayer = i_attacker;
    }

    public void SetDefendingPlayer(PlayerManagerScript i_defender)
    {
        m_defendingPlayer = i_defender;
    }

    public void SetLastPlayedCard(CardInstance i_card)
    {
        m_lastPlayedCard = i_card;
    }

    public bool IsGameOver()
    {
        return m_isGameOver;
    }

    public void SetGameOver(bool i_bool)
    {
        m_isGameOver = i_bool;
    }

    public PlayerManagerScript GetAttackingPlayer()
    {
        return m_attackingPlayer;
    }

    public PlayerManagerScript GetDefendingPlayer()
    {
        return m_defendingPlayer;
    }

    public RoundPhase GetCurrPhase()
    {
        return m_currPhase;
    }

    public void SetCurrPhase(RoundPhase i_phase)
    {
        m_currPhase = i_phase;
    }

    public bool FirstPlayerChosen()
    {
        return m_hasChosenFirstAttacker;
    }

    public void SetFirstPlayerChosen(bool i_bool)
    {
        m_hasChosenFirstAttacker = i_bool;
    }

    public void EnablePassButton()
    {
        m_controls.EnablePassButton();
    }

    public void DisablePassButton()
    {
        m_controls.DisablePassButton();
    }

    public CardInstance GetLastPlayedCard()
    {
        return m_lastPlayedCard;
    }

    public void SwapAttackingPlayer()
    {
        PlayerManagerScript temp = m_attackingPlayer;
        m_attackingPlayer = m_defendingPlayer;
        m_defendingPlayer = temp;
    }

    public void GrantStarOnNextStrike(PlayerManagerScript player)
    {
        m_nextStrikeStar = player;
    }

    public bool TryConsumeNextStrikeStar(PlayerManagerScript player)
    {
        if (m_nextStrikeStar == null || player == null || m_nextStrikeStar != player)
            return false;

        m_nextStrikeStar = null;
        return true;
    }

    public void ResetMatch()
    {
        m_isGameOver = true;
        m_hasChosenFirstAttacker = false;
        m_currPhase = RoundPhase.RoundStart;
        m_attackingPlayer = null;
        m_defendingPlayer = null;
        m_lastPlayedCard = null;
        m_nextStrikeStar = null;
        m_choiceCard = null;
        m_choiceIsResponse = false;
    }

    public void BeginChoice(CardInstance card)
    {
        m_choiceCard = card;
        DisablePassButton();
    }

    public bool HasPendingChoice()
    {
        return m_choiceCard != null;
    }

    public void SetChoiceIsResponse(bool asResponse)
    {
        m_choiceIsResponse = asResponse;
    }

    public void ResumeChoice()
    {
        CardInstance card = m_choiceCard;
        bool asResponse = m_choiceIsResponse;
        m_choiceCard = null;
        if (card == null)
            return;

        if (asResponse)
            card.Response();
        else
            card.SwitchPriority();
    }

    public void RegisterPlayer(PlayerManagerScript player)
    {
        if (player != null)
            m_players.Add(player);
    }

    public void UnregisterPlayer(PlayerManagerScript player)
    {
        if (player != null)
            m_players.Remove(player);
    }

    public int PlayerCount
    {
        get
        {
            m_players.RemoveWhere(player => player == null);
            return m_players.Count;
        }
    }

    public PlayerManagerScript FindOpponent(PlayerManagerScript self)
    {
        m_players.RemoveWhere(player => player == null);
        PlayerManagerScript opponent = null;
        int count = 0;
        foreach (PlayerManagerScript player in m_players)
        {
            if (player == self)
                continue;

            opponent = player;
            count++;
        }

        return count == 1 ? opponent : null;
    }

}
