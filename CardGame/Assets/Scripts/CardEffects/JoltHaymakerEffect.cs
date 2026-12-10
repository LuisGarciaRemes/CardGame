using UnityEngine;

public class JoltHaymakerEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        if (card.StarWasSpent)
        {
            Debug.Log("Powered up version of jolt haymaker");
            card.SetUnblockableOverride();
        }

        Debug.Log("Jolt Haymaker Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Jolt Haymaker with response");
        base.WithResponse(card);
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Jolt Haymaker no response");
        base.NoResponse(card);
    }
}
