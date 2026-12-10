using UnityEngine;

public class PlayerHandManager : MonoBehaviour
{   
    [SerializeField] GameObject m_myHand;

    public void SetPlayableCards(PlayerManagerScript player)
    {
        if (m_myHand == null || player == null || GameStateManager.m_instance == null)
            return;

        if (GameStateManager.m_instance.IsHoldingForTurnHandoff)
            return;

        CardInstance lastPlayedCard = GameStateManager.m_instance.GetLastPlayedCard();
        bool pendingAttack = lastPlayedCard != null
            && (lastPlayedCard.Color == CardColor.Blue || lastPlayedCard.Color == CardColor.Yellow);
        // Dazed: cannot respond to the next attack. Attacking is still allowed.
        if (player.IsDazed() && pendingAttack)
            return;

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
                if (kind == CardResponseKind.Counter || SidesMatch(lastPlayedCard, card) || HeightsMatch(lastPlayedCard, card))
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
                if (SidesMatch(lastPlayedCard, card) || HeightsMatch(lastPlayedCard, card))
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

    static bool SidesMatch(CardInstance attack, CardInstance response)
    {
        if (attack.Side == CardSide.Any || response.Side == CardSide.Any)
            return true;
        return attack.Side == response.Side && attack.Side != CardSide.None;
    }

    static bool HeightsMatch(CardInstance attack, CardInstance response)
    {
        if (attack.Height == CardHeight.Any || response.Height == CardHeight.Any)
            return true;
        return attack.Height == response.Height && attack.Height != CardHeight.None;
    }
}
