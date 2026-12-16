using UnityEngine;

public class FakeOutEffect : CardEffect
{
    public override bool KeepsPriority => true;

    public override void OnPlay(CardInstance card)
    {
    }

    public override void WithResponse(CardInstance card)
    {
        base.WithResponse(card);
    }

    public override void NoResponse(CardInstance card)
    {
        if (card.StarWasSpent)
        {
            PlayerManagerScript owner = card.IsOwner ? card.Player : Opponent(card);
            if (owner != null)
                owner.ArmNextStrikeUndodgeable();
        }

        base.NoResponse(card);
    }
}
