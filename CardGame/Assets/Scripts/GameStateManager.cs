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
        ClearCombo();
    }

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

        // Clear daze once for the whole miss burst — not between each constituent hit.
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

        // If high hits filled the meter this miss, enter dazed after the combo (next attack is unrespondable).
        if (m_comboDefender != null)
            m_comboDefender.CommitDazeIfFull();

        FinishCombo();
        m_lastPlayedCard = null;
        TryClearResolvedChain();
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
        GiveComboDefenderPriority();
    }

    public void TryClearResolvedChain()
    {
        if (m_lastPlayedCard != null || HasActiveCombo())
            return;

        if (NetworkClient.localPlayer == null)
            return;

        PlayerManagerScript local = NetworkClient.localPlayer.GetComponent<PlayerManagerScript>();
        if (local != null)
            local.CmdClearMyPlayArea();
    }

    public void GiveComboDefenderPriority()
    {
        if (m_comboDefender == null)
            return;

        PlayerManagerScript attacker = m_comboDefender.GetOppPlayer();
        if (attacker != null)
        {
            attacker.SetCanPlayCards(false);
            attacker.SetAllUnplayable();
            if (attacker.GetMyInfo() != null)
                attacker.GetMyInfo().SetUnselected();
        }

        m_comboDefender.SetCanPlayCards(true);
        m_comboDefender.SetAllUnplayable();
        m_comboDefender.UpdatePlayable();
        if (m_comboDefender.GetMyInfo() != null)
            m_comboDefender.GetMyInfo().SetSelected();

        if (m_comboDefender.isOwned)
            EnablePassButton();
        else
            DisablePassButton();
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
