using System.Collections.Generic;
using UnityEngine;

//[CreateAssetMenu(fileName = "MyEffect", menuName = "Card Effects/My Effect")]
public class CardEffect : ScriptableObject
{
    public virtual CardResponseKind ResponseKind => CardResponseKind.None;

    public virtual bool KeepsPriority => false;

    public virtual bool RequiresDiscardToPlay => false;

    public virtual void OnPlay(CardInstance card) { }

    public virtual void ModifyComboOrder(CardInstance card, List<CardId> order) { }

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

        if (card.Color == CardColor.Yellow)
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