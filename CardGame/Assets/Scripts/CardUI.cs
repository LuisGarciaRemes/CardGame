using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CardUI : MonoBehaviour
{
    public enum CardOutline { Selectable, NotSelectable, PoweredUp, Discardable};
    [SerializeField] Image cardArt;
    [SerializeField] Image starValue;
    [SerializeField] Image cardSymbol;
    [SerializeField] TextMeshProUGUI cardDamageText;
    [SerializeField] TextMeshProUGUI cardDazeText;
    [SerializeField] TextMeshProUGUI cardText;
    [SerializeField] TextMeshProUGUI cardTypeText;
    [SerializeField] TextMeshProUGUI cardNameText;
    [SerializeField] Image cardOutline;
    [SerializeField] CardSpriteCatalog m_catalog;
    [SerializeField] private Color m_notSelectable;
    [SerializeField] private Color m_selectable;
    [SerializeField] private Color m_poweredUp;
    [SerializeField] private Color m_discardable;
    private CardId m_cardId = CardId.None;
    public CardId CardId => m_cardId;

    private void OnEnable()
    {
        var cardInfo = GetComponent<CardInstance>()?.Card;
        LoadCard(cardInfo);
    }

    public void LoadCard(CardInfo cardInfo)
    {
        if (cardInfo != null)
        {
            m_cardId = cardInfo.id;
            cardArt.sprite = cardInfo.art;
            if (m_catalog != null)
            {
                starValue.sprite = m_catalog.GetStar(cardInfo.star);
                cardSymbol.sprite = m_catalog.GetSymbol(cardInfo.symbol);
            }
            cardText.text = cardInfo.cardText;
            SetDamage(cardInfo.cardDamage);
            SetDaze(cardInfo.cardDaze);
            cardTypeText.text = cardInfo.cardType.ToString();
            cardNameText.text = cardInfo.cardName;
        }
    }

    public void SetDamage(int damage)
    {
        cardDamageText.text = damage == 0 ? "" : damage.ToString();
    }

    public void SetDaze(int daze)
    {
        cardDazeText.text = daze == 0 ? "" : daze.ToString();
    }

    public void SetSymbol(CardSymbol symbol)
    {
        cardSymbol.sprite = m_catalog.GetSymbol(symbol);
    }

    public void SetOutlineColor(CardOutline outline)
    {
        switch (outline)
        {
            case CardOutline.Selectable:
                cardOutline.color = m_selectable;
                break;
            case CardOutline.NotSelectable:
                cardOutline.color = m_notSelectable;
                break;
            case CardOutline.PoweredUp:
                cardOutline.color = m_poweredUp;
                break;
            case CardOutline.Discardable:
                cardOutline.color = m_discardable;
                break;
        }
    }
}
