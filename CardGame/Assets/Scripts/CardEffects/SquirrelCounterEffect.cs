using UnityEngine;

public class SquirrelCounterEffect : CardEffect
{
    public override CardResponseKind ResponseKind => CardResponseKind.Counter;

    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Squirrel Counter Played");

        if (card.StarWasSpent)
            AskOpponentToDiscardRed(card);

        if (card.IsOwner)
            Opponent(card).TakeDamage(card.Damage);
        else
            card.Player.TakeDamage(card.Damage);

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
