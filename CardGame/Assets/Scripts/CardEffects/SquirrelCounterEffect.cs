using UnityEngine;

public class SquirrelCounterEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Squirrel Counter Played");

        if (card.StarWasSpent)
            AskOpponentToDiscardRed(card);

        PlayerManagerScript target = card.IsOwner ? Opponent(card) : card.Player;
        card.ApplyHitTo(target);

        base.NoResponse(card);
    }

    private static void AskOpponentToDiscardRed(CardInstance card)
    {
        if (card.Player == null || GameStateManager.m_instance == null)
            return;

        PlayerManagerScript discarder = card.IsOwner ? Opponent(card) : card.Player;
        if (discarder == null || !discarder.HandHasColor(CardColor.Red))
            return;

        GameStateManager.m_instance.BeginChoice(card);
        if (discarder.isOwned)
            discarder.BeginDiscardOne(CardColor.Red);
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Squirrel Counter with response");
        base.WithResponse(card);
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Squirrel Counter no response");
    }
}
