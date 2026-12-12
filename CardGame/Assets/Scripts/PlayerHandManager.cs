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
                    card.UI.SetOutlineColor(CardUI.CardOutline.Selectable);
                }
            }
            else if (lastPlayedCard.Color == CardColor.Blue && card.Color == CardColor.Red)
            {
                ResponseType responseType = card.GetResponseType();
                if (CanAnswer(lastPlayedCard, card, responseType) && !IsResponseDisabled(lastPlayedCard, responseType))
                {
                    card.SetCanPlay(true);
                    card.UI.SetOutlineColor(CardUI.CardOutline.Selectable);
                }
            }
            else if (lastPlayedCard.Color == CardColor.Yellow && card.Color == CardColor.Blue)
            {
                if (SidesMatch(lastPlayedCard, card) || HeightsMatch(lastPlayedCard, card))
                {
                    card.SetCanPlay(true);
                    card.UI.SetOutlineColor(CardUI.CardOutline.Selectable);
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

            card.UI.SetOutlineColor(player.AcceptsDiscard(card) ? CardUI.CardOutline.Discardable : CardUI.CardOutline.NotSelectable);
        }
    }

    public void SetAllUnplayable()
    {
        if (m_myHand == null)
            return;

        foreach(CardInstance card in m_myHand.GetComponentsInChildren<CardInstance>())
        {
            card.SetCanPlay(false);
            card.UI.SetOutlineColor(CardUI.CardOutline.NotSelectable);
        }
    }

    // Block → height only. Dodge → side or height (slips + duck). Counter → Any/Any, or facing match.
    static bool CanAnswer(CardInstance attack, CardInstance response, ResponseType responseType)
    {
        switch (responseType)
        {
            case ResponseType.Block:
                return HeightsMatch(attack, response);
            case ResponseType.Dodge:
                return SidesMatch(attack, response) || HeightsMatch(attack, response);
            case ResponseType.Counter:
                return IsOpenFacing(response) || SidesMatch(attack, response) || HeightsMatch(attack, response);
            default:
                return false;
        }
    }

    static bool IsResponseDisabled(CardInstance attack, ResponseType responseType)
    {
        return (responseType == ResponseType.Block && attack.CantBeBlocked)
            || (responseType == ResponseType.Dodge && attack.CantBeDodged)
            || (responseType == ResponseType.Counter && attack.CantBeCountered);
    }

    static bool IsOpenFacing(CardInstance response)
    {
        return response.Height == CardHeight.Any && response.Side == CardSide.Any;
    }

    static bool SidesMatch(CardInstance attack, CardInstance response)
    {
        // None means "no side channel" (e.g. Duck, straight attacks) — not a Left/Right slip.
        if (attack.Side == CardSide.None || response.Side == CardSide.None)
            return false;
        if (attack.Side == CardSide.Any || response.Side == CardSide.Any)
            return true;
        return attack.Side == response.Side;
    }

    static bool HeightsMatch(CardInstance attack, CardInstance response)
    {
        if (attack.Height == CardHeight.None || response.Height == CardHeight.None)
            return false;
        if (attack.Height == CardHeight.Any || response.Height == CardHeight.Any)
            return true;
        return attack.Height == response.Height;
    }
}
