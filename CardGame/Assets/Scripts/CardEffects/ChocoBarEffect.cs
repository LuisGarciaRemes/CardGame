using UnityEngine;

public class ChocoBarEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        card.SwitchPriority();
        Debug.Log("Choco Bar Played");
        GameStateManager.m_instance.SetRedStarPlayed(true);
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Choco Bar with response");
    }

    public override void NoResponse(CardInstance card)
    {
        int val = card.StarWasSpent ? 4 : 2;

        if (card.StarWasSpent)
            Debug.Log("Powered up version of choco bar");

        if (card.IsOwner)
            card.Player.GainHealth(val);
        else
            Opponent(card).GainHealth(val);

        GameStateManager.m_instance.SetRedStarPlayed(false);
        Debug.Log("Choco Bar no response");
    }
}
