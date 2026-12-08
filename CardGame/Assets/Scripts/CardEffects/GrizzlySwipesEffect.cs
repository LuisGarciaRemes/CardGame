using UnityEngine;

public class GrizzlySwipesEffect : CardEffect
{
    public override bool RequiresDiscardToPlay => true;

    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Grizzly Swipes Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Grizzly Swipes with response");
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Grizzly Swipes no response");
        base.NoResponse(card);
    }
}
