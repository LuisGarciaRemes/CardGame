using UnityEngine;

public class JabEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        card.SwitchPriority();
        Debug.Log("Jab Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Jab with response");
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Jab no response");
    }
}
