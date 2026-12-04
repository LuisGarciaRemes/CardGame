using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;

public class CardInstance : NetworkBehaviour, ClickableInterface
{
    public enum CardState { InHand, InPlay, InDeck, InDiscard, Selected };

    private CardInfo m_card = null;
    private CardState m_currState = CardState.InDeck;
    private CardColor m_cardColor;
    private CardSide m_cardSide;
    private CardType m_cardType;
    private CardHeight m_cardHeight;
    private int m_runtimeDamage;
    [SerializeField] private GameObject m_cardBack;
    private PlayerManagerScript m_player;
    [SyncVar] private PlayerManagerScript m_owner;
    private const int MAXPLAYEDCARDS = 5;
    private bool m_canPlay = false;
    private bool m_cantBeBlocked = false;
    private bool m_cantBeDodged = false;
    private bool m_cantBeCountered= false;
    private bool m_starSpent = false;
    private bool m_canSpendStar = false;

    private void Start()
    {
        if (NetworkClient.connection?.identity != null)
            m_player = NetworkClient.connection.identity.GetComponent<PlayerManagerScript>();
    }

    public void OnClick(MouseControls.GameZone i_zone)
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
                m_player.DisplayHighlightedCard(m_card, m_canPlay);
            }
        }
    }

    public void OnRelease(MouseControls.GameZone i_zone)
    {
        if (m_player)
        {
            if (i_zone == MouseControls.GameZone.Play && m_player.GetPlayAreaCardCount() < MAXPLAYEDCARDS && m_player.CanPlayCards())
            {
                if (m_canPlay)
                {
                    m_currState = CardState.InPlay;
                    m_player.CmdSetInPlay();
                    CmdPlayCard();
                }
                else
                {
                    m_currState = CardState.InHand;
                    m_player.CmdSetInHand();
                    MusicManager.m_instance.PlayClickError();
                }
            }
            else if (i_zone == MouseControls.GameZone.MyDiscard && m_player.CanDiscard())
            {
                if (m_card != null)
                    m_player.GetDiscardPile().CmdDiscardCard(m_card.id, this.gameObject);
            }
            else
            {
                m_currState = CardState.InHand;
                m_player.CmdSetInHand();              
            }
        }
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

        m_runtimeDamage = info.cardDamage;
        m_cardType = info.cardType;
        CardSymbolRules.Describe(info.symbol, out m_cardColor, out m_cardHeight, out m_cardSide);
        m_cantBeBlocked = info.m_cantBeBlocked;
        m_cantBeDodged = info.m_cantBeDodged;
        m_cantBeCountered = info.m_cantBeCountered;
        m_canSpendStar = info.m_canSpendStar;
    }

    public CardInfo GetCard()
    {
        return m_card;
    }

    public CardState GetCardState()
    {
        return m_currState;
    }

    public void SetCardState(CardState i_state)
    {
        m_currState = i_state;
    }

    [Command]
    public void CmdPlayCard()
    {
        RpcPlayCard();
    }

    [ClientRpc]
    public void RpcPlayCard()
    {
        PlayerManagerScript owner = m_owner;
        if (owner == null && m_player != null)
            owner = isOwned ? m_player : m_player.GetOppPlayer();

        m_starSpent = owner != null && owner.WasStarSpent();

        if(m_starSpent && !m_canSpendStar && owner != null)
        {
            //Give star back since it didn't need to be spent
            owner.AddStar(1, false);
        }

        if (isOwned)
        {
            m_canPlay = false;
            transform.GetComponent<CardUI>().SetOutlineColor(false);
        }
     
        if (GameStateManager.m_instance.GetLastPlayedCard())
        {
            PlayEffect(effect => effect.OnPlay(this));
            Response();
        }
        else
        {
            SetLastPlayedCard(this);
            PlayEffect(effect => effect.OnPlay(this));
            SwitchPriority();
        }

        if (owner != null)
            owner.SetStarSpent(false);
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


    private void SetLastPlayedCard(CardInstance i_card)
    {
        GameStateManager.m_instance.SetLastPlayedCard(i_card);
    }

    public void Response()
    {
        GameStateManager.m_instance.SwapAttackingPlayer();

        CardResponseKind kind = GetResponseKind();
        CardInstance lastPlayed = GameStateManager.m_instance.GetLastPlayedCard();
        bool answeredWithoutDodge = kind == CardResponseKind.Block || kind == CardResponseKind.Counter || (lastPlayed != null && lastPlayed.GetColor() == CardColor.Yellow);

        PlayerManagerScript responder = isOwned ? m_player : m_player.GetOppPlayer();
        PlayerManagerScript waiting = isOwned ? m_player.GetOppPlayer() : m_player;

        if (responder != null)
        {
            if (kind == CardResponseKind.Block)
                responder.BlockDamage();
            else if (!answeredWithoutDodge)
                responder.DodgeDamage();
        }

        if (lastPlayed != null && lastPlayed.GetCard() != null && lastPlayed.GetCard().effect != null)
            lastPlayed.GetCard().effect.WithResponse(lastPlayed);

        bool blueAnswer = m_cardColor == CardColor.Blue;
        bool keepsPriority = lastPlayed != null && lastPlayed.GetCard() != null && lastPlayed.GetCard().effect != null && lastPlayed.GetCard().effect.KeepsPriority;
        if (blueAnswer)
            SetLastPlayedCard(this);
        else
            SetLastPlayedCard(null);

        if (keepsPriority)
            GameStateManager.m_instance.SwapAttackingPlayer();

        if (responder == null || waiting == null)
            return;

        if (blueAnswer)
        {
            responder.SetCanPlayCards(false);
            responder.SetAllUnplayable();
            if (responder.GetMyInfo() != null)
                responder.GetMyInfo().SetUnselected();

            waiting.SetCanPlayCards(true);
            waiting.SetAllUnplayable();
            waiting.UpdatePlayable();
            if (waiting.GetMyInfo() != null)
                waiting.GetMyInfo().SetSelected();

            if (isOwned)
                GameStateManager.m_instance.DisablePassButton();
            else
                GameStateManager.m_instance.EnablePassButton();
        }
        else if (keepsPriority)
        {
            responder.SetCanPlayCards(false);
            responder.SetAllUnplayable();
            if (responder.GetMyInfo() != null)
                responder.GetMyInfo().SetUnselected();

            waiting.SetCanPlayCards(true);
            waiting.SetAllUnplayable();
            waiting.UpdatePlayable();
            if (waiting.GetMyInfo() != null)
                waiting.GetMyInfo().SetSelected();
            GameStateManager.m_instance.DisablePassButton();
        }
        else
        {
            waiting.SetCanPlayCards(false);
            waiting.SetAllUnplayable();
            responder.SetCanPlayCards(true);
            responder.SetAllUnplayable();
            responder.UpdatePlayable();
        }
    }

    public void NoResponse()
    {
        if(isOwned)
        {
            if(m_player.GetOppPlayer().IsDazed())
            {
                m_player.GetOppPlayer().SetIsDazed(false);
                m_player.GetOppPlayer().GetMyInfo().SetDazeStars(false);
            }

            m_player.GetOppPlayer().TakeDamage(m_runtimeDamage);

            if(GameStateManager.m_instance.WasRedStarPlayed())
            {
                m_player.AddStar(1);
               GameStateManager.m_instance.SetRedStarPlayed(false);
            }

            if(GameStateManager.m_instance.GetLastPlayedCard().GetHeight() == CardHeight.High && GameStateManager.m_instance.GetLastPlayedCard().GetColor() == CardColor.Blue)
            {
                m_player.GetOppPlayer().AddDaze(1);
            }
        }
        else
        {
            if (m_player.IsDazed())
            {
                m_player.SetIsDazed(false);
                m_player.GetMyInfo().SetDazeStars(false);
            }

            m_player.TakeDamage(m_runtimeDamage);

            if (GameStateManager.m_instance.WasRedStarPlayed())
            {
                m_player.GetOppPlayer().AddStar(1);
                GameStateManager.m_instance.SetRedStarPlayed(false);
            }

            if (GameStateManager.m_instance.GetLastPlayedCard().GetHeight() == CardHeight.High && GameStateManager.m_instance.GetLastPlayedCard().GetColor() == CardColor.Blue)
            {
                m_player.AddDaze(1);
            }
        }

        PlayEffect(effect => effect.NoResponse(this));
        SetLastPlayedCard(null);
    }

    public void SwitchPriority()
    {
        CardInstance lastPlayed = GameStateManager.m_instance != null ? GameStateManager.m_instance.GetLastPlayedCard() : null;
        if (lastPlayed != null && lastPlayed != this)
            return;

        //Because a card instance will always have the localPlayer as its player reference.
        if (isOwned)
        {
            m_player.SetCanPlayCards(false);
            m_player.SetAllUnplayable();
            m_player.GetOppPlayer().SetCanPlayCards(true);
            m_player.GetMyInfo().SetUnselected();
            m_player.GetOppPlayer().GetMyInfo().SetSelected();
            GameStateManager.m_instance.DisablePassButton();        
        }
        else
        {
            m_player.SetCanPlayCards(true);
            m_player.UpdatePlayable();
            m_player.GetOppPlayer().SetCanPlayCards(false);
            m_player.GetMyInfo().SetSelected();
            m_player.GetOppPlayer().GetMyInfo().SetUnselected();
            GameStateManager.m_instance.EnablePassButton();
        }
    }

    public bool CanPlay()
    {
        return m_canPlay;
    }

    public void SetCanPlay(bool i_val)
    {
        m_canPlay = i_val;
    }

    public CardColor GetColor()
    {
        return m_cardColor;
    }

    public CardHeight GetHeight()
    {
        return m_cardHeight;
    }

    public CardSide GetSide()
    {
        return m_cardSide;
    }

    public bool IsUnblockable()
    {
        return m_cantBeBlocked;
    }

    public bool IsUndodgeable()
    {
        return m_cantBeDodged;
    }

    public bool IsUncounterable()
    {
        return m_cantBeCountered;
    }

    public CardResponseKind GetResponseKind()
    {
        if (m_card == null || m_card.effect == null)
            return CardResponseKind.None;

        return m_card.effect.ResponseKind;
    }

    public PlayerManagerScript Player => m_player;
    public PlayerManagerScript Owner => m_owner;

    [Server]
    public void SetOwner(PlayerManagerScript owner)
    {
        m_owner = owner;
    }
    public bool IsOwner => isOwned;
    public bool StarWasSpent => m_starSpent;
    public int Damage => m_runtimeDamage;

    public void MultiplyDamage(int i_factor)
    {
        m_runtimeDamage *= i_factor;
    }

    public void SetUnblockable(bool i_val)
    {
        m_cantBeBlocked = i_val;
    }
}
