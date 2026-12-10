using UnityEngine;

public class JabEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        Debug.Log("Jab Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Jab with response");
        base.WithResponse(card);
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Jab no response");
        base.NoResponse(card);
    }
}
