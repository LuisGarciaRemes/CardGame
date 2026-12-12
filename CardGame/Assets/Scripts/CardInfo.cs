using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "New Card", menuName = "Card")]
public class CardInfo : ScriptableObject
{
    public string cardName;
    public Sprite art;
    [TextArea] public string cardText;
    public CardType cardType;
    public StarValue star;
    public CardSymbol symbol;
    [Tooltip("Only used for Red cards")]
    public ResponseType responseType;
    public CardId id;
    public CardEffect effect;
    // Damage / daze / star spend are not tied to card color — only to these values and resolve timing.
    public int cardDamage;
    public int cardDaze;
    public bool m_cantBeDodged = false;
    public bool m_cantBeBlocked = false;
    public bool m_cantBeCountered = false;
    public bool m_canSpendStar = false;
    [ShowIf(nameof(cardType), CardType.Combo)]
    public ComboCardList cardsInCombo = new ComboCardList();

    [System.Serializable]
    public class ComboCardList
    {
        public List<CardInfo> cards = new List<CardInfo>();
        [Tooltip("If true, the combo order will be randomized.")] 
        public bool isRandom = false;
    }
}
