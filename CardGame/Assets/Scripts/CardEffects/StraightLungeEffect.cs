using UnityEngine;

public class StraightLungeEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Straight Lunge Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Straight Lunge with response");
        base.WithResponse(card);
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Straight Lunge no response");
        base.NoResponse(card);

        if (!card.StarWasSpent)
            return;

        Debug.Log("Straight Lunge powered up");

        if (card.IsOwner)
            Opponent(card).AddStar(-1);
        else
            card.Player.AddStar(-1);
    }
}
