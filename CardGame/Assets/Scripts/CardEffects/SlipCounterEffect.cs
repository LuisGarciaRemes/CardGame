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
        {
            Opponent(card).TakeDamage(card.Damage);
            card.Player.AddStar(1);
        }
        else
        {
            card.Player.TakeDamage(card.Damage);
            Opponent(card).AddStar(1);
        }
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Slip Counter with response");
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Slip Counter no response");
    }
}
