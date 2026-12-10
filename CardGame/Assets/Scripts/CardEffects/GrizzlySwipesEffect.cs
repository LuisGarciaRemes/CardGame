using System.Collections.Generic;
using UnityEngine;

public class GrizzlySwipesEffect : CardEffect
{
    public override bool RequiresDiscardToPlay => true;

    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Grizzly Swipes Played");
    }

    public override void ModifyComboOrder(CardInstance card, List<CardId> order)
    {
        if (card == null || !card.StarWasSpent || order == null || card.Card == null)
            return;

        CardInfo.ComboCardList combo = card.Card.cardsInCombo;
        if (combo == null || combo.cards == null || combo.cards.Count == 0)
            return;

        CardInfo pick = combo.cards[Random.Range(0, combo.cards.Count)];
        if (pick != null)
            order.Add(pick.id);
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Grizzly Swipes with response");
        base.WithResponse(card);
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Grizzly Swipes no response");
        base.NoResponse(card);
    }
}
