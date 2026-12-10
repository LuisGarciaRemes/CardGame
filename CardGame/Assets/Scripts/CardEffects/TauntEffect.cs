using UnityEngine;

public class TauntEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Taunt Played");

        if (card.StarWasSpent)
            AskOwnerToReturnRed(card);
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Taunt with response");
        base.WithResponse(card);
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Taunt no response");
        base.NoResponse(card);
    }

    private static void AskOwnerToReturnRed(CardInstance card)
    {
        if (card.Player == null || GameStateManager.m_instance == null)
            return;

        PlayerManagerScript owner = card.IsOwner ? card.Player : Opponent(card);
        if (owner == null)
            return;

        DiscardPile pile = owner.GetDiscardPile();
        if (pile == null || !pile.HasColor(CardColor.Red))
            return;

        GameStateManager.m_instance.BeginChoice(card);
        if (owner.isOwned)
            owner.BeginReturnOne(CardColor.Red);
    }
}
