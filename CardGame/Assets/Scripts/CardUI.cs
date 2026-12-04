using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CardUI : MonoBehaviour
{
    [SerializeField] Image cardArt;
    [SerializeField] Image starValue;
    [SerializeField] Image cardSymbol;
    [SerializeField] TextMeshProUGUI cardDamageText;
    [SerializeField] TextMeshProUGUI cardText;
    [SerializeField] TextMeshProUGUI cardTypeText;
    [SerializeField] TextMeshProUGUI cardNameText;
    [SerializeField] Image cardOutline;
    [SerializeField] CardSpriteCatalog m_catalog;
    [SerializeField] private Color m_unselected;
    [SerializeField] private Color m_selected;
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
            cardDamageText.text = cardInfo.cardDamage.ToString();

            if(cardDamageText.text == "0")
            {
                cardDamageText.text = "";
            }
            
            cardTypeText.text = cardInfo.cardType.ToString();
            cardNameText.text = cardInfo.cardName;
        }
    }

    public void SetOutlineColor(bool selected)
    {
        if (selected)
        {
            cardOutline.color = m_selected;
        }
        else
        {
            cardOutline.color = m_unselected;
        }
    }

}
