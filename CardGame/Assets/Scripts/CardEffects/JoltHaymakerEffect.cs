using UnityEngine;

public class JoltHaymakerEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        if (card.StarWasSpent)
        {
            Debug.Log("Powered up version of jolt haymaker");
            card.SetUnblockable(true);
        }

        card.SwitchPriority();
        Debug.Log("Jolt Haymaker Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Jolt Haymaker with response");
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Jolt Haymaker no response");

        if (card.IsOwner)
            Opponent(card).AddStar(-1);
        else
            card.Player.AddStar(-1);
    }
}
