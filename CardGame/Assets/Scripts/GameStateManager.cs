using System.Collections.Generic;
using UnityEngine;
using Mirror;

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
    private CardInstance m_choiceCard;
    private bool m_choiceIsResponse;
    private CardInstance m_comboParent;
    private readonly List<CardInstance> m_comboParts = new List<CardInstance>();
    private int m_comboIndex;
    private PlayerManagerScript m_comboDefender;
    private bool m_resolvingComboFail;

    private bool m_handoffPending;
    private PlayerManagerScript m_handoffActive;
    private bool m_handoffAllowPass;
    private bool m_handoffClearPlayArea;
    private float m_handoffTimer;
    [SerializeField] private float m_turnHandoffDelay = 0.35f;

    private readonly HashSet<PlayerManagerScript> m_players = new HashSet<PlayerManagerScript>();

    private void Awake()
    {
        if (m_instance == null)
            m_instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (!m_handoffPending)
            return;

        m_handoffTimer -= Time.deltaTime;
        if (m_handoffTimer > 0f || IsAnyCombatAnimating())
            return;

        CompleteTurnHandoff();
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
        if (m_controls != null)
            m_controls.EnablePassButton();
    }

    public void DisablePassButton()
    {
        if (m_controls != null)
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

    public void ResetMatch()
    {
        m_isGameOver = true;
        m_hasChosenFirstAttacker = false;
        m_currPhase = RoundPhase.RoundStart;
        m_attackingPlayer = null;
        m_defendingPlayer = null;
        m_lastPlayedCard = null;
        m_choiceCard = null;
        m_choiceIsResponse = false;
        m_handoffPending = false;
        m_handoffActive = null;
        m_handoffAllowPass = false;
        m_handoffClearPlayArea = false;
        m_handoffTimer = 0f;
        ClearCombo();
        DisablePassButton();
    }

    public bool IsHoldingForTurnHandoff => m_handoffPending;

    public bool HasActiveCombo()
    {
        return m_comboParent != null && m_comboParts.Count > 0;
    }

    public CardInstance GetComboParent()
    {
        return m_comboParent;
    }

    public bool IsComboAwaitingActivation()
    {
        return HasActiveCombo() && m_lastPlayedCard == null;
    }

    public bool IsResolvingComboFail => m_resolvingComboFail;

    public CardInstance GetCurrentComboPart()
    {
        if (m_comboIndex < 0 || m_comboIndex >= m_comboParts.Count)
            return null;
        return m_comboParts[m_comboIndex];
    }

    public void BeginCombo(CardInstance parent, List<CardInstance> parts, PlayerManagerScript defender)
    {
        m_comboParent = parent;
        m_comboParts.Clear();
        if (parts != null)
            m_comboParts.AddRange(parts);
        m_comboIndex = 0;
        m_comboDefender = defender;
    }

    public bool AdvanceComboAfterAnswer()
    {
        if (!HasActiveCombo())
            return false;

        m_comboIndex++;
        return m_comboIndex < m_comboParts.Count;
    }

    public void FailCombo()
    {
        if (!HasActiveCombo())
            return;

        m_resolvingComboFail = true;

        if (m_comboDefender != null && m_comboDefender.IsDazed())
        {
            m_comboDefender.SetIsDazed(false);
            if (m_comboDefender.GetMyInfo() != null)
                m_comboDefender.GetMyInfo().SetDazeStars(false);
        }

        for (int i = m_comboIndex; i < m_comboParts.Count; i++)
        {
            CardInstance part = m_comboParts[i];
            if (part == null)
                continue;

            m_lastPlayedCard = part;
            part.ApplyUnansweredHit();
        }
        m_resolvingComboFail = false;

        if (m_comboDefender != null)
            m_comboDefender.CommitDazeIfFull();

        FinishCombo();
        m_lastPlayedCard = null;
    }

    public void FinishCombo()
    {
        if (m_comboParts.Count > 0)
        {
            PlayerManagerScript owner = null;
            if (m_comboParent != null)
                owner = m_comboParent.Owner;
            if (owner == null && m_comboParts[0] != null)
                owner = m_comboParts[0].Owner;

            if (owner != null && owner.isOwned)
            {
                uint[] netIds = new uint[m_comboParts.Count];
                for (int i = 0; i < m_comboParts.Count; i++)
                {
                    NetworkIdentity identity = m_comboParts[i] != null ? m_comboParts[i].GetComponent<NetworkIdentity>() : null;
                    netIds[i] = identity != null ? identity.netId : 0;
                }
                owner.CmdDestroyComboParts(netIds);
            }
        }

        ClearCombo();
    }

    public void TryResumeCombo()
    {
        if (!HasActiveCombo() || m_resolvingComboFail)
            return;

        if (m_comboIndex >= m_comboParts.Count)
        {
            FinishCombo();
            return;
        }

        CardInstance next = m_comboParts[m_comboIndex];
        if (next == null)
        {
            FinishCombo();
            return;
        }

        m_lastPlayedCard = next;
        GivePriority(GetComboDefender(), true);
    }

    public PlayerManagerScript GetComboDefender()
    {
        return m_comboDefender;
    }

    /// <summary>
    /// Hands the turn to activePlayer after combat animations finish.
    /// Clears the play area when the chain is fully resolved.
    /// </summary>
    public void GivePriority(PlayerManagerScript activePlayer, bool allowPass)
    {
        bool clearPlayArea = m_lastPlayedCard == null && !HasActiveCombo();

        m_handoffPending = true;
        m_handoffActive = activePlayer;
        m_handoffAllowPass = allowPass;
        m_handoffClearPlayArea = clearPlayArea;
        m_handoffTimer = clearPlayArea ? Mathf.Max(0.01f, m_turnHandoffDelay) : 0f;

        DisablePassButton();

        foreach (PlayerManagerScript player in m_players)
        {
            if (player == null)
                continue;
            player.SetCanPlayCards(false);
            player.SetAllUnplayable();
        }
    }

    private void CompleteTurnHandoff()
    {
        PlayerManagerScript active = m_handoffActive;
        bool allowPass = m_handoffAllowPass;
        bool clearPlayArea = m_handoffClearPlayArea;

        m_handoffPending = false;
        m_handoffActive = null;
        m_handoffAllowPass = false;
        m_handoffClearPlayArea = false;
        m_handoffTimer = 0f;

        if (clearPlayArea && NetworkClient.localPlayer != null)
        {
            PlayerManagerScript local = NetworkClient.localPlayer.GetComponent<PlayerManagerScript>();
            if (local != null)
                local.CmdClearMyPlayArea();
        }

        ApplyPriority(active, allowPass);
    }

    private void ApplyPriority(PlayerManagerScript activePlayer, bool allowPass)
    {
        foreach (PlayerManagerScript player in m_players)
        {
            if (player == null)
                continue;

            bool isActive = player == activePlayer;
            player.SetCanPlayCards(isActive);
            player.SetAllUnplayable();

            if (player.GetMyInfo() != null)
            {
                if (isActive)
                    player.GetMyInfo().SetSelected();
                else
                    player.GetMyInfo().SetUnselected();
            }

            if (isActive)
                player.UpdatePlayable();
        }

        if (allowPass && activePlayer != null && activePlayer.isOwned)
            EnablePassButton();
        else
            DisablePassButton();
    }

    private bool IsAnyCombatAnimating()
    {
        foreach (PlayerManagerScript player in m_players)
        {
            if (player == null)
                continue;

            PlayerInfo info = player.GetMyInfo();
            if (info != null && info.IsCombatAnimating)
                return true;
        }

        return false;
    }

    private void ClearCombo()
    {
        m_comboParent = null;
        m_comboParts.Clear();
        m_comboIndex = 0;
        m_comboDefender = null;
        m_resolvingComboFail = false;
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
