using UnityEngine;

public class RisingUppercutEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Rising Uppercut Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Rising Uppercut with response");
        base.WithResponse(card);
    }

    public override void NoResponse(CardInstance card)
    {
        // Printed cardDaze already applied on connect; star adds one more.
        if (card.StarWasSpent)
        {
            PlayerManagerScript target = card.IsOwner ? Opponent(card) : card.Player;
            if (target != null)
                target.AddDaze(2);
        }

        base.NoResponse(card);
    }
}
