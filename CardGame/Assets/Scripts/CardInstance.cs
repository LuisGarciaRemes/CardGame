using System.Collections.Generic;
using UnityEngine;
using Mirror;

public class CardInstance : NetworkBehaviour, ClickableInterface
{
    public enum CardState { InHand, InPlay, InDeck, InDiscard, Selected };

    [SerializeField] private GameObject m_cardBack;
    [SyncVar] private PlayerManagerScript m_owner;
    public PlayerManagerScript Owner => m_owner;
    private PlayerManagerScript m_player;
    public PlayerManagerScript Player => m_player;
    private CardInfo m_card = null;
    public CardInfo Card => m_card;
    private CardSymbol m_symbol;
    public CardSymbol Symbol => m_symbol;
    private CardColor m_cardColor;
    public CardColor Color => m_cardColor;
    private CardHeight m_cardHeight;
    public CardHeight Height => m_cardHeight;
    private CardSide m_cardSide;
    public CardSide Side => m_cardSide;
    private CardState m_currState = CardState.InDeck;
    public CardState State => m_currState;
    public StarValue StarValue => m_card.star;
    public CardType CardType => m_card.cardType;
    public int Damage => m_card.cardDamage * m_damageMultiplier;
    public int Daze => m_card != null ? m_card.cardDaze : 0;
    public bool CantBeBlocked => m_card.m_cantBeBlocked || m_overrideUnblockable;
    public bool CantBeDodged => m_card.m_cantBeDodged || m_overrideUndodgeable;
    public bool CantBeCountered=> m_card.m_cantBeCountered || m_overrideUncounterable;
    public bool CanSpendStar => m_card.m_canSpendStar;
    public bool IsCombo => m_card != null && m_card.cardType == CardType.Combo;
    public CardInfo.ComboCardList ComboCards => m_card != null ? m_card.cardsInCombo : null;
    public bool IsOwner => isOwned;
    [SyncVar] private bool m_isConstituent;
    public bool IsConstituent => m_isConstituent;
    private bool m_canPlay = false;
    public bool CanPlay => m_canPlay;
    private bool m_starSpent = false;
    public bool StarWasSpent => m_starSpent;
    private int m_damageMultiplier = 1;
    private bool m_overrideUnblockable = false;
    private bool m_overrideUncounterable = false;
    private bool m_overrideUndodgeable = false;

    [SerializeField] private CardUI m_ui;
    public CardUI UI => m_ui;

    private void Start()
    {
        if (NetworkClient.connection?.identity != null)
            m_player = NetworkClient.connection.identity.GetComponent<PlayerManagerScript>();
    }

    public void OnClick(MouseControls.GameZone zone)
    {
        if (m_player)
        {
            if (m_currState == CardState.InHand && isOwned)
            {
                m_player.HideHighlightedCard();
                m_currState = CardState.Selected;
                if (m_card != null)
                    m_player.CmdSetHeldCard(gameObject, m_card.id);
            }
            else if (m_currState == CardState.InPlay)
            {
                Debug.Log("Clicked on card in play");
            }
            else if (m_currState == CardState.InDiscard)
            {
                if (m_player.IsHoldingACard())
                    return;

                DiscardPile pile = GetComponentInParent<DiscardPile>();
                if (pile == null || pile != m_player.GetDiscardPile() || !pile.IsDisplayedCard(this))
                    return;

                if (!m_player.AcceptsReturn(this))
                {
                    if (m_player.CanReturn())
                        MusicManager.m_instance.PlayClickError();
                    return;
                }

                pile.CmdReturnCard(pile.DisplayedIndex);
            }
            else
            {
                Debug.Log("Clicked");
            }
        }
    }

    public void OnHighlighted()
    {
        if (m_player && !m_player.IsHoldingACard())
        {
            if (!m_cardBack.activeSelf && (m_currState == CardState.InHand || m_currState == CardState.InPlay || m_currState == CardState.InDiscard))
            {
                m_player.DisplayHighlightedCard(this, m_canPlay, StarWasSpent && CanSpendStar);
            }
        }
    }

    public void OnRelease(MouseControls.GameZone zone)
    {
        if (m_player)
        {
            bool choicePending = GameStateManager.m_instance != null && GameStateManager.m_instance.HasPendingChoice();
            if (zone == MouseControls.GameZone.Play && m_player.CanPlayCards() && !choicePending)
            {
                if (m_canPlay)
                {
                    bool needsDiscard = m_card != null && m_card.effect != null && m_card.effect.RequiresDiscardToPlay;
                    bool hasOtherCard = m_player.GetHandCardCount() > 0;
                    if (needsDiscard && hasOtherCard)
                    {
                        m_player.CancelDiscardCost();
                        m_currState = CardState.InPlay;
                        m_player.CmdSetInPlay();
                        m_player.BeginDiscardCost(this);
                        if (IsCombo)
                        {
                            m_starSpent = m_player.WasStarSpent();
                            m_player.CmdStartCombo(gameObject, BuildComboOrder(), false);
                        }
                    }
                    else
                    {
                        m_player.CancelDiscardCost();
                        m_currState = CardState.InPlay;
                        m_player.CmdSetInPlay();
                        RequestPlay();
                    }
                }
                else
                {
                    m_currState = CardState.InHand;
                    m_player.CmdSetInHand();
                    MusicManager.m_instance.PlayClickError();
                }
            }
            else if (zone == MouseControls.GameZone.MyDiscard && m_player.CanDiscard())
            {
                if (m_card != null && m_player.AcceptsDiscard(this) && m_player.GetDiscardPile() != null)
                {
                    m_player.ClearHeldCard();
                    m_player.GetDiscardPile().CmdDiscardCard(m_card.id, gameObject);
                }
                else
                {
                    m_currState = CardState.InHand;
                    m_player.CmdSetInHand();
                    MusicManager.m_instance.PlayClickError();
                }
            }
            else
            {
                if (m_player.IsPendingDiscardCost(this))
                {
                    m_player.CancelDiscardCost();
                }
                else if (m_player.HasPendingFacingChoice())
                {
                    m_player.CancelFacingChoice();
                }
                else
                {
                    m_currState = CardState.InHand;
                    m_player.CmdSetInHand();
                }
            }
        }
    }

    public void RequestPlay()
    {
        if (m_card != null && CardSymbolRules.NeedsChosenFacing(m_card.symbol))
        {
            m_player.BeginFacingChoice(this);
            return;
        }

        CmdPlayCard(m_cardHeight, m_cardSide);
    }

    public void FlipCard(bool isFlipped)
    {
        if (isFlipped)
        {
            m_cardBack.SetActive(true);
        }
        else
        {
            m_cardBack.SetActive(false);
        }
    }

    public void LoadCardInfo(CardInfo info)
    {
        m_card = info;
        if (info == null)
            return;
        m_symbol = info.symbol;
        CardSymbolRules.Describe(info.symbol, out m_cardColor, out m_cardHeight, out m_cardSide);
        m_ui.LoadCard(info);
    }

    public void SetCardState(CardState state)
    {
        m_currState = state;
    }

    [Server]
    public void SetConstituent(bool value)
    {
        m_isConstituent = value;
    }

    [Command]
    public void CmdPlayCard(CardHeight height, CardSide side)
    {
        if (m_card != null)
        {
            if (CardSymbolRules.NeedsRandomFacing(m_card.symbol))
                CardSymbolRules.RollRandomFacing(out height, out side);
            else if (!CardSymbolRules.NeedsChosenFacing(m_card.symbol))
                CardSymbolRules.Describe(m_card.symbol, out _, out height, out side);
        }

        RpcPlayCard(height, side);
    }

    [ClientRpc]
    public void RpcPlayCard(CardHeight resolvedHeight, CardSide resolvedSide)
    {
        // Blue/Yellow attacks break the consecutive attacker-pass streak.
        if (GameStateManager.m_instance != null
            && (m_cardColor == CardColor.Blue || m_cardColor == CardColor.Yellow))
        {
            GameStateManager.m_instance.ResetAttackerPassStreak();
        }

        PlayerManagerScript owner = m_owner;
        if (owner == null && m_player != null)
            owner = isOwned ? m_player : m_player.GetOppPlayer();

        m_starSpent = owner != null && owner.WasStarSpent();

        if(m_starSpent && !CanSpendStar && owner != null)
        {
            //Give star back since it didn't need to be spent
            owner.AddStar(1, false);
        }

        if (isOwned)
        {
            m_canPlay = false;
        }
        
        //Set outline color based on whether the card was powered up or not
        m_ui.SetOutlineColor(m_starSpent && CanSpendStar ? CardUI.CardOutline.PoweredUp : CardUI.CardOutline.NotSelectable);

        m_cardHeight = resolvedHeight;
        m_cardSide = resolvedSide;

        // Choose/Random cards become the concrete symbol they resolved to until they are loaded again from their CardInfo.
        if (CardSymbolRules.NeedsChosenFacing(m_card.symbol) || CardSymbolRules.NeedsRandomFacing(m_card.symbol))
        {
            m_symbol = CardSymbolRules.GetSymbol(m_cardColor, m_cardHeight, m_cardSide);
            m_ui.SetSymbol(m_symbol);
        }

        if (CardType == CardType.Strike && owner != null && owner.ConsumeNextStrikeUndodgeable())
            SetUndodgeableOverride();

        if (IsCombo)
        {
            gameObject.SetActive(false);
            PlayEffect(effect => effect.OnPlay(this));

            if (isOwned && owner != null)
            {
                bool alreadySpawned = GameStateManager.m_instance != null
                    && GameStateManager.m_instance.GetComboParent() == this
                    && GameStateManager.m_instance.HasActiveCombo();
                if (alreadySpawned)
                    owner.CmdActivateCombo();
                else
                    owner.CmdStartCombo(gameObject, BuildComboOrder(), true);
            }

            if (owner != null)
                owner.SetStarSpent(false);
            return;
        }
     
        bool asResponse = GameStateManager.m_instance.GetLastPlayedCard() != null;
        if (!asResponse)
            SetLastPlayedCard(this);

        PlayEffect(effect => effect.OnPlay(this));

        if (GameStateManager.m_instance.HasPendingChoice())
            GameStateManager.m_instance.SetChoiceIsResponse(asResponse);
        else if (asResponse)
            Response();
        else
            SwitchPriority();

        if (owner != null)
            owner.SetStarSpent(false);

        if (GameStateManager.m_instance.GetLastPlayedCard() != this)
            ResetOverrides();
    }

    private CardId[] BuildComboOrder()
    {
        List<CardId> order = new List<CardId>();
        CardInfo.ComboCardList combo = ComboCards;
        if (combo != null && combo.cards != null)
        {
            for (int i = 0; i < combo.cards.Count; i++)
            {
                if (combo.cards[i] != null)
                    order.Add(combo.cards[i].id);
            }

            if (combo.isRandom)
            {
                for (int n = order.Count; n > 1; n--)
                {
                    int k = Random.Range(0, n);
                    CardId value = order[k];
                    order[k] = order[n - 1];
                    order[n - 1] = value;
                }
            }
        }

        if (m_card != null && m_card.effect != null)
            m_card.effect.ModifyComboOrder(this, order);

        return order.ToArray();
    }

    private void PlayEffect(System.Action<CardEffect> play)
    {
        if (m_card == null || m_card.effect == null)
        {
            Debug.LogError("Card has no effect: " + (m_card != null ? m_card.cardName : name));
            return;
        }

        play(m_card.effect);
    }


    private void SetLastPlayedCard(CardInstance card)
    {
        CardInstance previous = GameStateManager.m_instance.GetLastPlayedCard();
        if (previous != null && previous != card)
            previous.ResetOverrides();

        GameStateManager.m_instance.SetLastPlayedCard(card);

        if (card == null)
            GameStateManager.m_instance.TryResumeCombo();
    }

    public void Response()
    {
        GameStateManager.m_instance.SwapAttackingPlayer();

        ResponseType responseType = GetResponseType();
        CardInstance lastPlayed = GameStateManager.m_instance.GetLastPlayedCard();
        bool answeredWithoutDodge = responseType == ResponseType.Block || responseType == ResponseType.Counter || (lastPlayed != null && lastPlayed.Color == CardColor.Yellow);
        bool answeredComboPart = lastPlayed != null && lastPlayed.IsConstituent && GameStateManager.m_instance.HasActiveCombo();

        PlayerManagerScript responder = isOwned ? m_player : m_player.GetOppPlayer();
        PlayerManagerScript waiting = isOwned ? m_player.GetOppPlayer() : m_player;

        if (responder != null)
        {
            if (responseType == ResponseType.Block)
                responder.BlockDamage();
            else if (!answeredWithoutDodge)
                responder.DodgeDamage();
        }

        if (lastPlayed != null && lastPlayed.Card != null && lastPlayed.Card.effect != null)
            lastPlayed.Card.effect.WithResponse(lastPlayed);

        bool blueAnswer = m_cardColor == CardColor.Blue;
        bool yellowAnsweredByBlue = blueAnswer && lastPlayed != null && lastPlayed.Color == CardColor.Yellow;
        bool keepsPriority = lastPlayed != null && lastPlayed.Card != null && lastPlayed.Card.effect != null && lastPlayed.Card.effect.KeepsPriority;

        // Blue answering yellow ends the chain like a counter: blue deals damage, blue player stays attacker.
        if (yellowAnsweredByBlue)
        {
            if (answeredComboPart)
                GameStateManager.m_instance.FinishCombo();

            ApplyUnansweredHit();
            SetLastPlayedCard(null);

            if (responder != null)
                GameStateManager.m_instance.GivePriority(responder);
            return;
        }

        if (answeredComboPart && !blueAnswer)
        {
            // A counter answers the whole remaining combo. Block/dodge only answers the current part.
            bool counterEndsCombo = responseType == ResponseType.Counter;
            bool more = !counterEndsCombo && GameStateManager.m_instance.AdvanceComboAfterAnswer();
            if (more)
            {
                // Response() already swapped roles; put the original attacker back while the series continues.
                GameStateManager.m_instance.SwapAttackingPlayer();
                CardInstance next = GameStateManager.m_instance.GetCurrentComboPart();
                SetLastPlayedCard(next);
                GameStateManager.m_instance.GivePriority(GameStateManager.m_instance.GetComboDefender());
                return;
            }

            GameStateManager.m_instance.FinishCombo();
            SetLastPlayedCard(null);

            // After a counter, the defender stays attacker (swap at Response start). Same for finishing on the last part.
            if (keepsPriority && !counterEndsCombo)
                GameStateManager.m_instance.SwapAttackingPlayer();

            if (keepsPriority && !counterEndsCombo)
                GameStateManager.m_instance.GivePriority(waiting);
            else if (responder != null)
                GameStateManager.m_instance.GivePriority(responder);
            return;
        }

        if (answeredComboPart && blueAnswer)
        {
            GameStateManager.m_instance.AdvanceComboAfterAnswer();
            SetLastPlayedCard(this);

            if (waiting != null)
                GameStateManager.m_instance.GivePriority(waiting);
            return;
        }

        if (blueAnswer)
            SetLastPlayedCard(this);
        else
            SetLastPlayedCard(null);

        if (keepsPriority)
            GameStateManager.m_instance.SwapAttackingPlayer();

        if (blueAnswer)
        {
            if (waiting != null)
                GameStateManager.m_instance.GivePriority(waiting);
        }
        else if (keepsPriority)
        {
            if (waiting != null)
                GameStateManager.m_instance.GivePriority(waiting);
        }
        else if (responder != null)
        {
            GameStateManager.m_instance.GivePriority(responder);
        }
    }

    // Damage, daze, and star payoffs are color-agnostic. Color only gates who can play/answer what.
    // Unanswered connect: apply printed damage + daze, then effect.NoResponse (Gray/Yellow stars, powered effects).
    public void ApplyUnansweredHit()
    {
        bool resolvingComboFail = GameStateManager.m_instance != null && GameStateManager.m_instance.IsResolvingComboFail;
        PlayerManagerScript target = isOwned ? m_player.GetOppPlayer() : m_player;

        if (target != null)
        {
            if (!resolvingComboFail && target.IsDazed())
            {
                target.SetIsDazed(false);
                if (target.GetMyInfo() != null)
                    target.GetMyInfo().Animator.SetDazeStars(false);
            }

            ApplyHitTo(target, resolvingComboFail);
        }

        PlayEffect(effect => effect.NoResponse(this));
    }

    // Shared hit application for unanswered attacks and counters (any card color).
    public void ApplyHitTo(PlayerManagerScript target, bool deferDaze = false)
    {
        if (target == null)
            return;

        target.TakeDamage(Damage);
        if (Daze > 0)
            target.AddDaze(Daze, deferDaze);
    }

    public void NoResponse()
    {
        ApplyUnansweredHit();
        SetLastPlayedCard(null);
    }

    public void SwitchPriority()
    {
        EnsureLocalPlayer();

        CardInstance lastPlayed = GameStateManager.m_instance != null ? GameStateManager.m_instance.GetLastPlayedCard() : null;
        if (lastPlayed != null && lastPlayed != this)
            return;

        if (m_player == null || GameStateManager.m_instance == null)
            return;

        PlayerManagerScript opponent = m_player.GetOppPlayer();
        if (opponent == null)
            return;

        // CardInstance.Player is always the local player; the defender needs to answer this attack.
        PlayerManagerScript defender = isOwned ? opponent : m_player;
        GameStateManager.m_instance.GivePriority(defender);
    }

    private void EnsureLocalPlayer()
    {
        if (m_player != null)
            return;

        if (NetworkClient.connection?.identity != null)
            m_player = NetworkClient.connection.identity.GetComponent<PlayerManagerScript>();
    }

    public void SetCanPlay(bool value)
    {
        m_canPlay = value;
    }


    public ResponseType GetResponseType()
    {
        return m_card != null ? m_card.responseType : ResponseType.None;
    }

    [Server]
    public void SetOwner(PlayerManagerScript owner)
    {
        m_owner = owner;
    }

    public void MultiplyDamage(int factor)
    {
        m_damageMultiplier = factor;
    }

    public void SetUnblockableOverride()
    {
        m_overrideUnblockable = true;
    }

    public void SetUndodgeableOverride()
    {
        m_overrideUndodgeable = true;
    }

    public void SetUncounterableOverride()
    {
        m_overrideUncounterable = true;
    }

    public void ResetOverrides()
    {
        m_overrideUnblockable = false;
        m_overrideUndodgeable = false;
        m_overrideUncounterable = false;
        m_damageMultiplier = 1;
    }
}
