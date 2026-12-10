using UnityEngine;

public class BearHugEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Bear Hug Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Bear Hug with response");
        base.WithResponse(card);
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Bear Hug no response");
        base.NoResponse(card);

        if (!card.StarWasSpent)
            return;

        Debug.Log("Powered up version of bear hug");

        if (card.IsOwner)
            card.Player.GainHealth(2);
        else
            Opponent(card).GainHealth(2);
    }
}
