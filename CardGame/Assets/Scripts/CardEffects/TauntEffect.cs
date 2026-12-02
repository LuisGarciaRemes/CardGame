using UnityEngine;

public class TauntEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        if (card.StarWasSpent)
            Debug.Log("Taunt powered up");

        GameStateManager.m_instance.SetRedStarPlayed(true);
        card.SwitchPriority();
        Debug.Log("Taunt Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Taunt with response");
    }

    public override void NoResponse(CardInstance card)
    {
        GameStateManager.m_instance.SetRedStarPlayed(false);
        Debug.Log("Taunt no response");
    }
}
