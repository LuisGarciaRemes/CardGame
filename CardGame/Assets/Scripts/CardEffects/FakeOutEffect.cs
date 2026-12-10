using UnityEngine;

public class FakeOutEffect : CardEffect
{
    public override bool KeepsPriority => true;

    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Fake Out Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Fake Out with response");
        base.WithResponse(card);
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Fake Out no response");

        if (card.StarWasSpent)
            Debug.Log("Powered up version of fake out");

        base.NoResponse(card);
    }
}
