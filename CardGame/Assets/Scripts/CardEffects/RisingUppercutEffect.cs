using UnityEngine;

public class RisingUppercutEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        card.SwitchPriority();
        Debug.Log("Rising Uppercut Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Rising Uppercut with response");
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Rising Uppercut no response");

        if (card.StarWasSpent)
            Debug.Log("Rising Uppercut powered up");

        if (card.IsOwner)
            card.Player.AddStar(1);
        else
            Opponent(card).AddStar(1);
    }
}
