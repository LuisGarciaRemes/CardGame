using UnityEngine;

public class SlipCounterEffect : CardEffect
{
    public override CardResponseKind ResponseKind => CardResponseKind.Counter;

    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Slip Counter Played");

        if (card.StarWasSpent)
        {
            card.MultiplyDamage(2);
            Debug.Log("Slip Counter powered up");
        }

        if (card.IsOwner)
            Opponent(card).TakeDamage(card.Damage);
        else
            card.Player.TakeDamage(card.Damage);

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
