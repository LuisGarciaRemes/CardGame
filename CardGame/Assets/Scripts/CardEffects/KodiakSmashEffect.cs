using UnityEngine;

public class KodiakSmashEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        card.SwitchPriority();
        Debug.Log("Kodiak Smash Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Kodiak Smash with response");
    }

    public override void NoResponse(CardInstance card)
    {
        if (card.StarWasSpent)
        {
            if (card.IsOwner)
                Opponent(card).AddStar(-1);
            else
                card.Player.AddStar(-1);

            Debug.Log("Kodiak Smash powered up");
        }

        Debug.Log("Kodiak Smash no response");

        if (card.IsOwner)
            card.Player.AddStar(1);
        else
            Opponent(card).AddStar(1);
    }
}
