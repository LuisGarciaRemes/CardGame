using UnityEngine;

public class PsychUpEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
    }

    public override void WithResponse(CardInstance card)
    {
        base.WithResponse(card);
    }

    public override void NoResponse(CardInstance card)
    {
        PlayerManagerScript owner = card.IsOwner ? card.Player : Opponent(card);
        if (owner == null)
        {
            base.NoResponse(card);
            return;
        }

        // Only the owning client may issue the draw Command.
        if (card.StarWasSpent && owner.isOwned)
            owner.DrawOneCard();

        owner.ResetDaze();
        base.NoResponse(card);
    }
}
