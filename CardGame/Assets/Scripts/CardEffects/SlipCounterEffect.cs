using UnityEngine;

public class SlipCounterEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Slip Counter Played");

        if (card.StarWasSpent)
        {
            card.MultiplyDamage(2);
            Debug.Log("Slip Counter powered up");
        }

        PlayerManagerScript target = card.IsOwner ? Opponent(card) : card.Player;
        card.ApplyHitTo(target);

        base.NoResponse(card);
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Slip Counter with response");
        base.WithResponse(card);
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Slip Counter no response");
    }
}
