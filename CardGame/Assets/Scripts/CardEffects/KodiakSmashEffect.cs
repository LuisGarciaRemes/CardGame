using UnityEngine;

public class KodiakSmashEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Kodiak Smash Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Kodiak Smash with response");
        base.WithResponse(card);
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Kodiak Smash no response");
        base.NoResponse(card);

        if (!card.StarWasSpent)
            return;

        Debug.Log("Kodiak Smash powered up");

        if (card.IsOwner)
            Opponent(card).AddStar(-1);
        else
            card.Player.AddStar(-1);
    }
}
