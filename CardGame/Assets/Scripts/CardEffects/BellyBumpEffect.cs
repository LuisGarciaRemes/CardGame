using UnityEngine;

public class BellyBumpEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Belly Bump Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Belly Bump with response");
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Belly Bump no response");

        if (card.StarWasSpent)
            Debug.Log("Powered up version of belly bump");

        base.NoResponse(card);
    }
}
