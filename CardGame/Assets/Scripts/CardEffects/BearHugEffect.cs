using UnityEngine;

public class BearHugEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        card.SwitchPriority();
        Debug.Log("Bear Hug Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Bear Hug with response");
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Bear Hug no response");
        int val = 0;

        if (card.StarWasSpent)
        {
            Debug.Log("Powered up version of bear hug");
            val = 2;
        }

        if (card.IsOwner)
        {
            card.Player.GainHealth(val);
            Opponent(card).AddStar(-1);
        }
        else
        {
            Opponent(card).GainHealth(val);
            card.Player.AddStar(-1);
        }
    }
}
