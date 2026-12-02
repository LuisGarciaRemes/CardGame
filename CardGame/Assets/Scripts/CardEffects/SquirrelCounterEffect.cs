using UnityEngine;

public class SquirrelCounterEffect : CardEffect
{
    public override CardResponseKind ResponseKind => CardResponseKind.Counter;

    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Squirrel Counter Played");

        if (card.StarWasSpent)
            Debug.Log("Squirrel Counter powered up");

        if (card.IsOwner)
        {
            Opponent(card).TakeDamage(card.Damage);
            Opponent(card).AddStar(-1);
        }
        else
        {
            card.Player.TakeDamage(card.Damage);
            card.Player.AddStar(-1);
        }
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Squirrel Counter with response");
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Squirrel Counter no response");
    }
}
