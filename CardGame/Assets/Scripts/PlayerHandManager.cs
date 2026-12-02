using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerHandManager : MonoBehaviour
{   
    [SerializeField] GameObject m_myHand;

    public void SetPlayableCards(PlayerManagerScript i_player)
    {
        if (m_myHand == null || i_player == null || i_player.IsDazed() || GameStateManager.m_instance == null)
            return;

        CardInstance lastPlayedCard = GameStateManager.m_instance.GetLastPlayedCard();
        bool isAttacking = GameStateManager.m_instance.GetAttackingPlayer() == i_player || lastPlayedCard == null;

        foreach (CardInstance card in m_myHand.GetComponentsInChildren<CardInstance>())
        {
            if (card == null)
                continue;

            if (isAttacking)
            {
                if (card.GetColor() == CardColor.Blue || card.GetColor() == CardColor.Yellow)
                {
                    card.SetCanPlay(true);
                    card.transform.GetComponent<CardUI>().SetOutlineColor(true);
                }
            }
            else if (lastPlayedCard.GetColor() == CardColor.Blue && card.GetColor() == CardColor.Red)
            {
                CardResponseKind kind = card.GetResponseKind();
                if (kind == CardResponseKind.Counter || lastPlayedCard.GetSide() == card.GetSide() || lastPlayedCard.GetHeight() == card.GetHeight() || (lastPlayedCard.GetSide() == CardSide.Straight && (card.GetSide() == CardSide.Left || card.GetSide() == CardSide.Right)))
                {
                    if ((lastPlayedCard.IsUnblockable() && kind == CardResponseKind.Block) || (lastPlayedCard.IsUndodgeable() && kind == CardResponseKind.Dodge) || (lastPlayedCard.IsUncounterable() && kind == CardResponseKind.Counter))
                    {

                    }
                    else
                    {
                        card.SetCanPlay(true);
                        card.transform.GetComponent<CardUI>().SetOutlineColor(true);
                    }
                }
            }
            else if (lastPlayedCard.GetColor() == CardColor.Yellow && card.GetColor() == CardColor.Blue)
            {
                if (lastPlayedCard.GetSide() == card.GetSide() || lastPlayedCard.GetHeight() == card.GetHeight() || (lastPlayedCard.GetSide() == CardSide.Straight && (card.GetSide() == CardSide.Left || card.GetSide() == CardSide.Right)))
                {
                    card.SetCanPlay(true);
                    card.transform.GetComponent<CardUI>().SetOutlineColor(true);
                }
            }
        }
    }

    public void SetAllUnplayable()
    {
        if (m_myHand == null)
            return;

        foreach(CardInstance card in m_myHand.GetComponentsInChildren<CardInstance>())
        {
            card.SetCanPlay(false);
            card.transform.GetComponent<CardUI>().SetOutlineColor(false);
        }
    }
}
