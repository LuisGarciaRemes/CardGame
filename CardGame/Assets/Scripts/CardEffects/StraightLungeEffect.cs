using UnityEngine;

public class StraightLungeEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        card.SwitchPriority();
        Debug.Log("Straight Lunge Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Straight Lunge with response");
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Straight Lunge no response");
        int val = 1;

        if (card.StarWasSpent)
        {
            val = 2;
            Debug.Log("Straight Lunge powered up");
        }

        if (card.IsOwner)
            Opponent(card).AddStar(-val);
        else
            card.Player.AddStar(-val);
    }
}
