using UnityEngine;

public class PsychUpEffect : CardEffect
{
    public override void OnPlay(CardInstance card)
    {
        card.SwitchPriority();
        GameStateManager.m_instance.SetRedStarPlayed(true);
        Debug.Log("Psych Up Played");
    }

    public override void WithResponse(CardInstance card)
    {
        Debug.Log("Psych Up with response");
    }

    public override void NoResponse(CardInstance card)
    {
        Debug.Log("Psych Up no response");

        if (card.StarWasSpent)
            Debug.Log("Psych Up powered up");

        if (card.IsOwner)
            card.Player.ResetDaze();
        else
            Opponent(card).ResetDaze();

        GameStateManager.m_instance.SetRedStarPlayed(false);
    }
}
