using System.Collections.Generic;
using UnityEngine;

//[CreateAssetMenu(fileName = "MyEffect", menuName = "Card Effects/My Effect")]
public class CardEffect : ScriptableObject
{
    public virtual bool KeepsPriority => false;

    public virtual bool RequiresDiscardToPlay => false;

    public virtual void OnPlay(CardInstance card) { }

    public virtual void ModifyComboOrder(CardInstance card, List<CardId> order) { }

    // Timing is color-agnostic: Red star pays when this card is answered; Gray/Yellow when it connects unanswered.
    // Powered effects (m_canSpendStar) check StarWasSpent in OnPlay / NoResponse / WithResponse as each card defines.
    public virtual void WithResponse(CardInstance card)
    {
        if (card.StarValue != StarValue.Red)
            return;

        PlayerManagerScript opponent = card.IsOwner ? Opponent(card) : card.Player;
        if (opponent != null)
            opponent.AddStar(1);
    }

    public virtual void NoResponse(CardInstance card)
    {
        PlayerManagerScript owner = card.IsOwner ? card.Player : Opponent(card);
        PlayerManagerScript opponent = card.IsOwner ? Opponent(card) : card.Player;

        // Yellow-color cards taunt on unanswered resolve (presentation), independent of StarValue.Yellow.
        if (card.Color == CardColor.Yellow && owner != null)
            owner.Taunt();

        switch (card.StarValue)
        {
            case StarValue.Gray:
                if (opponent != null)
                    opponent.AddStar(-1);
                break;
            case StarValue.Yellow:
                if (owner != null)
                    owner.AddStar(1);
                break;
        }
    }

    protected static PlayerManagerScript Opponent(CardInstance card)
    {
        return card.Player.GetOppPlayer();
    }
}