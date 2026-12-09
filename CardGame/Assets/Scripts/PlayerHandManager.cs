using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerHandManager : MonoBehaviour
{   
    [SerializeField] GameObject m_myHand;

    public void SetPlayableCards(PlayerManagerScript player)
    {
        if (m_myHand == null || player == null || player.IsDazed() || GameStateManager.m_instance == null)
            return;

        CardInstance lastPlayedCard = GameStateManager.m_instance.GetLastPlayedCard();
        bool pendingAttack = lastPlayedCard != null
            && (lastPlayedCard.Color == CardColor.Blue || lastPlayedCard.Color == CardColor.Yellow);
        // A pending blue/yellow attack always needs responses, even mid-combo after Response() swaps roles.
        bool isAttacking = !pendingAttack
            && (lastPlayedCard == null || GameStateManager.m_instance.GetAttackingPlayer() == player);

        foreach (CardInstance card in m_myHand.GetComponentsInChildren<CardInstance>())
        {
            if (card == null)
                continue;

            if (isAttacking)
            {
                if (card.Color == CardColor.Blue || card.Color == CardColor.Yellow)
                {
                    card.SetCanPlay(true);
                    card.transform.GetComponent<CardUI>().SetOutlineColor(CardUI.CardOutline.Selectable);
                }
            }
            else if (lastPlayedCard.Color == CardColor.Blue && card.Color == CardColor.Red)
            {
                CardResponseKind kind = card.GetResponseKind();
                if (kind == CardResponseKind.Counter || lastPlayedCard.Side == card.Side || lastPlayedCard.Height == card.Height || (lastPlayedCard.Side == CardSide.Straight && (card.Side == CardSide.Left || card.Side == CardSide.Right)))
                {
                    if ((lastPlayedCard.CantBeBlocked && kind == CardResponseKind.Block) || (lastPlayedCard.CantBeDodged && kind == CardResponseKind.Dodge) || (lastPlayedCard.CantBeCountered && kind == CardResponseKind.Counter))
                    {

                    }
                    else
                    {
                        card.SetCanPlay(true);
                        card.transform.GetComponent<CardUI>().SetOutlineColor(CardUI.CardOutline.Selectable);
                    }
                }
            }
            else if (lastPlayedCard.Color == CardColor.Yellow && card.Color == CardColor.Blue)
            {
                if (lastPlayedCard.Side == card.Side || lastPlayedCard.Height == card.Height || (lastPlayedCard.Side == CardSide.Straight && (card.Side == CardSide.Left || card.Side == CardSide.Right)))
                {
                    card.SetCanPlay(true);
                    card.transform.GetComponent<CardUI>().SetOutlineColor(CardUI.CardOutline.Selectable);
                }
            }
        }
    }

    public void SetDiscardChoices(PlayerManagerScript player)
    {
        if (m_myHand == null || player == null)
            return;

        foreach (CardInstance card in m_myHand.GetComponentsInChildren<CardInstance>())
        {
            if (card == null)
                continue;

            CardUI ui = card.GetComponent<CardUI>();
            if (ui == null)
                continue;

            ui.SetOutlineColor(player.AcceptsDiscard(card) ? CardUI.CardOutline.Discardable : CardUI.CardOutline.NotSelectable);
        }
    }

    public void SetAllUnplayable()
    {
        if (m_myHand == null)
            return;

        foreach(CardInstance card in m_myHand.GetComponentsInChildren<CardInstance>())
        {
            card.SetCanPlay(false);
            card.transform.GetComponent<CardUI>().SetOutlineColor(CardUI.CardOutline.NotSelectable);
        }
    }
}
