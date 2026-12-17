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
    private bool m_handoffClearPlayArea;
    private float m_handoffTimer;
    [SerializeField] private float m_turnHandoffDelay = 0.35f;

    private readonly HashSet<PlayerManagerScript> m_players = new HashSet<PlayerManagerScript>();
    private int m_consecutiveAttackerPasses;

    private enum TransitionStage { None, PlayingBell, WaitingForCount, PlayingCountdown }

    private bool m_pendingKnockdownRound;
    private bool m_pendingGameOver;
    private bool m_pendingIsTKO;
    private int m_pendingCountdownTarget = -1;
    private TransitionStage m_transitionStage = TransitionStage.None;
    private PlayerManagerScript m_pendingRoundAttacker;
    private PlayerManagerScript m_pendingRoundDefender;
    private PlayerManagerScript m_pendingGameOverLoser;

    private void Awake()
    {
        if (m_instance == null)
            m_instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (m_pendingKnockdownRound || m_pendingGameOver)
        {
            UpdatePendingRoundTransition();
            return;
        }

        if (!m_handoffPending)
            return;

        m_handoffTimer -= Time.deltaTime;
        if (m_handoffTimer > 0f || IsAnyCombatAnimating())
            return;

        CompleteTurnHandoff();
    }

    public bool IsWaitingForRoundTransition => m_pendingKnockdownRound || m_pendingGameOver;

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
        m_handoffClearPlayArea = false;
        m_handoffTimer = 0f;
        m_consecutiveAttackerPasses = 0;
        ClearPendingRoundTransition();
        ClearCombo();
        DisablePassButton();
    }

    public void ResetAttackerPassStreak()
    {
        m_consecutiveAttackerPasses = 0;
    }

    /// <summary>
    /// Counts an open attacker pass. Returns true when the second consecutive one should start a new round.
    /// Streak clears on new round start, or when an attack card is played.
    /// </summary>
    public bool NoteAttackerPass()
    {
        m_consecutiveAttackerPasses++;
        if (m_consecutiveAttackerPasses < 2)
            return false;

        m_consecutiveAttackerPasses = 0;
        return true;
    }

    /// <summary>
    /// Non-KO knockdown: lock into RoundStart immediately, then enable draw after knockdown anim.
    /// Knocked player attacks first.
    /// </summary>
    public void BeginKnockdownRound(PlayerManagerScript knockedPlayer)
    {
        if (m_isGameOver || knockedPlayer == null || m_pendingKnockdownRound || m_pendingGameOver)
            return;

        PlayerManagerScript opponent = FindOpponent(knockedPlayer);
        if (opponent == null)
            return;

        LockIntoRoundStart(knockedPlayer, opponent, enableDraw: false);
        ClearPlayAreaForNewRound();
        m_pendingKnockdownRound = true;
        m_pendingIsTKO = false;
        m_pendingCountdownTarget = -1;
        m_pendingRoundAttacker = knockedPlayer;
        m_pendingRoundDefender = opponent;
        StartTransitionBell();
    }

    public void SetKnockdownCountdownTarget(int count)
    {
        if (!m_pendingKnockdownRound || m_pendingIsTKO)
            return;

        m_pendingCountdownTarget = count;
        if (m_transitionStage == TransitionStage.WaitingForCount)
            StartTransitionCountdown();
    }

    /// <summary>
    /// Two consecutive attacker passes: new RoundStart with no health/daze changes.
    /// Attacker/defender should already reflect normal priority pass before this is called.
    /// </summary>
    public void BeginPassStalemateRound()
    {
        if (m_isGameOver || m_attackingPlayer == null || m_defendingPlayer == null)
            return;

        BeginNewRound(m_attackingPlayer, m_defendingPlayer);
    }

    private void BeginNewRound(PlayerManagerScript attacker, PlayerManagerScript defender)
    {
        LockIntoRoundStart(attacker, defender, enableDraw: true);
        ClearPlayAreaForNewRound();
    }

    private void LockIntoRoundStart(PlayerManagerScript attacker, PlayerManagerScript defender, bool enableDraw)
    {
        m_handoffPending = false;
        m_handoffActive = null;
        m_handoffClearPlayArea = false;
        m_handoffTimer = 0f;
        m_lastPlayedCard = null;
        m_choiceCard = null;
        m_choiceIsResponse = false;
        m_consecutiveAttackerPasses = 0;
        FinishCombo();
        DisablePassButton();

        m_currPhase = RoundPhase.RoundStart;
        m_attackingPlayer = attacker;
        m_defendingPlayer = defender;

        foreach (PlayerManagerScript player in m_players)
        {
            if (player == null)
                continue;

            player.PrepareForNewRound(enableDraw);
        }
    }

    private void ClearPlayAreaForNewRound()
    {
        if (NetworkClient.localPlayer == null)
            return;

        PlayerManagerScript local = NetworkClient.localPlayer.GetComponent<PlayerManagerScript>();
        if (local != null)
        {
            local.HideHighlightedCard();
            local.CmdClearMyPlayArea();
        }
    }

    private void StartTransitionBell()
    {
        m_transitionStage = TransitionStage.PlayingBell;
        BellAnimator bell = HudManager.Instance != null ? HudManager.Instance.BellAnimator : null;
        if (bell != null)
            bell.PlayAnimation();
    }

    private void StartTransitionCountdown()
    {
        CountdownAnimator countdown = HudManager.Instance != null ? HudManager.Instance.CountdownAnimator : null;
        if (countdown == null)
        {
            m_transitionStage = TransitionStage.None;
            CompletePendingRoundTransition();
            return;
        }

        m_transitionStage = TransitionStage.PlayingCountdown;
        if (m_pendingIsTKO)
            countdown.PlayTKO();
        else
            countdown.PlayCountdown(m_pendingCountdownTarget);
    }

    private void UpdatePendingRoundTransition()
    {
        BellAnimator bell = HudManager.Instance != null ? HudManager.Instance.BellAnimator : null;
        CountdownAnimator countdown = HudManager.Instance != null ? HudManager.Instance.CountdownAnimator : null;

        switch (m_transitionStage)
        {
            case TransitionStage.PlayingBell:
                if (bell != null && bell.IsPlaying)
                    return;

                if (m_pendingIsTKO || m_pendingCountdownTarget > 0)
                    StartTransitionCountdown();
                else
                    m_transitionStage = TransitionStage.WaitingForCount;
                return;

            case TransitionStage.WaitingForCount:
                if (m_pendingCountdownTarget > 0)
                    StartTransitionCountdown();
                return;

            case TransitionStage.PlayingCountdown:
                if ((countdown != null && countdown.IsPlaying) || IsAnyCombatAnimating())
                    return;

                m_transitionStage = TransitionStage.None;
                CompletePendingRoundTransition();
                return;
        }
    }

    private void CompletePendingRoundTransition()
    {
        if (m_pendingKnockdownRound)
        {
            m_pendingKnockdownRound = false;
            m_pendingIsTKO = false;
            m_pendingCountdownTarget = -1;
            PlayerManagerScript attacker = m_pendingRoundAttacker;
            PlayerManagerScript defender = m_pendingRoundDefender;
            m_pendingRoundAttacker = null;
            m_pendingRoundDefender = null;

            if (attacker != null && attacker.GetMyInfo() != null && attacker.GetMyInfo().Animator != null)
                attacker.GetMyInfo().Animator.StandUp();

            foreach (PlayerManagerScript player in m_players)
            {
                if (player != null)
                    player.EnableRoundDraw();
            }

            if (attacker != null)
                m_attackingPlayer = attacker;
            if (defender != null)
                m_defendingPlayer = defender;

            ClearPlayAreaForNewRound();
            return;
        }

        if (m_pendingGameOver)
        {
            m_pendingGameOver = false;
            m_pendingIsTKO = false;
            m_pendingCountdownTarget = -1;
            PlayerManagerScript loser = m_pendingGameOverLoser;
            m_pendingGameOverLoser = null;
            FinishGameOver(loser);
        }
    }

    private void ClearPendingRoundTransition()
    {
        m_pendingKnockdownRound = false;
        m_pendingGameOver = false;
        m_pendingIsTKO = false;
        m_pendingCountdownTarget = -1;
        m_transitionStage = TransitionStage.None;
        m_pendingRoundAttacker = null;
        m_pendingRoundDefender = null;
        m_pendingGameOverLoser = null;
    }

    /// <summary>
    /// Final KO: play bell then countdown to 10 (or TKO on 3rd knockdown), then end the match.
    /// </summary>
    public void TriggerGameOver(PlayerManagerScript loser, bool isTKO = false)
    {
        if (m_isGameOver || m_pendingGameOver)
            return;

        m_handoffPending = false;
        m_handoffActive = null;
        m_handoffClearPlayArea = false;
        m_handoffTimer = 0f;
        m_pendingKnockdownRound = false;
        m_lastPlayedCard = null;
        m_choiceCard = null;
        m_choiceIsResponse = false;
        FinishCombo();
        DisablePassButton();

        m_currPhase = RoundPhase.RoundEnd;
        m_pendingGameOver = true;
        m_pendingIsTKO = isTKO;
        m_pendingCountdownTarget = isTKO ? -1 : 10;
        m_pendingGameOverLoser = loser;

        foreach (PlayerManagerScript player in m_players)
        {
            if (player == null)
                continue;

            player.SetCanPlayCards(false);
            player.SetAllUnplayable();
            player.SetCanDraw(false);
        }

        ClearPlayAreaForNewRound();
        StartTransitionBell();
    }

    private void FinishGameOver(PlayerManagerScript loser)
    {
        m_isGameOver = true;
        m_currPhase = RoundPhase.RoundEnd;
        DisablePassButton();

        PlayerManagerScript winner = loser != null ? FindOpponent(loser) : null;

        foreach (PlayerManagerScript player in m_players)
        {
            if (player == null)
                continue;

            player.SetCanPlayCards(false);
            player.SetAllUnplayable();
            player.SetCanDraw(false);

            PlayerInfo info = player.GetMyInfo();
            if (info != null && info.Animator != null)
                info.Animator.PlayGameOver(player == winner);
        }

        ClearPlayAreaForNewRound();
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
                m_comboDefender.GetMyInfo().Animator.SetDazeStars(false);
        }

        for (int i = m_comboIndex; i < m_comboParts.Count; i++)
        {
            CardInstance part = m_comboParts[i];
            if (part == null)
                continue;

            m_lastPlayedCard = part;
            part.ApplyUnansweredHit();

            if (m_isGameOver || IsWaitingForRoundTransition || m_currPhase != RoundPhase.RoundMid)
                break;
        }
        m_resolvingComboFail = false;

        if (m_comboDefender != null && !m_isGameOver && !IsWaitingForRoundTransition && m_currPhase == RoundPhase.RoundMid)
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
        GivePriority(GetComboDefender());
    }

    public PlayerManagerScript GetComboDefender()
    {
        return m_comboDefender;
    }

    /// <summary>
    /// Hands the turn to activePlayer after combat animations finish.
    /// Clears the play area when the chain is fully resolved.
    /// </summary>
    public void GivePriority(PlayerManagerScript activePlayer)
    {
        if (m_isGameOver || m_pendingKnockdownRound || m_pendingGameOver || m_currPhase != RoundPhase.RoundMid)
        {
            m_handoffPending = false;
            m_handoffActive = null;
            m_handoffClearPlayArea = false;
            m_handoffTimer = 0f;
            DisablePassButton();
            return;
        }

        bool clearPlayArea = m_lastPlayedCard == null && !HasActiveCombo();

        m_handoffPending = true;
        m_handoffActive = activePlayer;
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
        bool clearPlayArea = m_handoffClearPlayArea;

        m_handoffPending = false;
        m_handoffActive = null;
        m_handoffClearPlayArea = false;
        m_handoffTimer = 0f;

        if (m_isGameOver || m_pendingKnockdownRound || m_pendingGameOver || m_currPhase != RoundPhase.RoundMid)
        {
            DisablePassButton();
            return;
        }

        if (clearPlayArea && NetworkClient.localPlayer != null)
        {
            PlayerManagerScript local = NetworkClient.localPlayer.GetComponent<PlayerManagerScript>();
            if (local != null)
                local.CmdClearMyPlayArea();
        }

        ApplyPriority(active);
    }

    private void ApplyPriority(PlayerManagerScript activePlayer)
    {
        if (m_isGameOver || m_pendingKnockdownRound || m_pendingGameOver || m_currPhase != RoundPhase.RoundMid)
        {
            DisablePassButton();
            return;
        }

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

        if (activePlayer != null && activePlayer.isOwned)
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
