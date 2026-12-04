using UnityEngine;

//[CreateAssetMenu(fileName = "MyEffect", menuName = "Card Effects/My Effect")]
public class CardEffect : ScriptableObject
{
    public virtual CardResponseKind ResponseKind => CardResponseKind.None;

    public virtual bool KeepsPriority => false;

    public virtual void OnPlay(CardInstance card) { }

    public virtual void WithResponse(CardInstance card) { }

    public virtual void NoResponse(CardInstance card) { }

    protected static PlayerManagerScript Opponent(CardInstance card)
    {
        return card.Player.GetOppPlayer();
    }
}