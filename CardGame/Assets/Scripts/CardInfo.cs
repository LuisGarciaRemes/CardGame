using UnityEngine;

[CreateAssetMenu(fileName = "New Card", menuName = "Card")]
public class CardInfo : ScriptableObject
{
    public string cardName;
    public Sprite art;
    [TextArea] public string cardText;
    public CardType cardType;
    public StarValue star;
    public CardSymbol symbol;
    public CardId id;
    public CardEffect effect;
    public int cardDamage;
    public bool m_cantBeDodged = false;
    public bool m_cantBeBlocked = false;
    public bool m_cantBeCountered = false;
    public bool m_canSpendStar = false;
}
