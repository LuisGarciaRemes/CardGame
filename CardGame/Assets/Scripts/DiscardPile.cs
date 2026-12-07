using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Mirror;

public class DiscardPile : NetworkBehaviour
{
    [SerializeField] private List<CardInfo> PileList;
    [SerializeField] private Text Amount;
    [SerializeField] private CardUI TopCard;
    private int DisplayIndex = 0;
    [SerializeField] private Color m_notSelectable;
    [SerializeField] private Color m_selectable;
    [SerializeField] private Image m_outline;

    private void Start()
    {
        PileList = new List<CardInfo>();
        TopCard.GetComponent<CardInstance>().SetCardState(CardInstance.CardState.InDiscard);
    }

    private void DisplayCard()
    {
        if (!TopCard.gameObject.activeSelf)
        {
            TopCard.gameObject.SetActive(true);
        }

        if (TopCard.CardId == CardId.None || PileList[DisplayIndex].id != TopCard.CardId)
        {
            TopCard.LoadCard(PileList[DisplayIndex]);
            TopCard.transform.GetComponent<CardInstance>().LoadCardInfo(PileList[DisplayIndex]);
        }

        Amount.text = PileList.Count.ToString();
    }

    public void DisplayNext()
    {
        if (PileList.Count <= 0)
        {
            return;
        }

        if (DisplayIndex < PileList.Count-1)
        {
            DisplayIndex++;
        }
        else
        {
            DisplayIndex = 0;
        }
        DisplayCard();
    }

    public void DisplayPrevious()
    {
        if (PileList.Count <= 0)
        {
            return;
        }

        if (DisplayIndex <= 0)
        {
            DisplayIndex = PileList.Count-1;
        }
        else
        {
            DisplayIndex--;
        }
        DisplayCard();
    }

    [Command]
    public void CmdDiscardCard(CardId id, GameObject obj)
    {
        RpcDiscardCard(id);
        NetworkServer.Destroy(obj);
    }

    [ClientRpc]
    public void RpcDiscardCard(CardId id)
    {
        CardInfo info = CardLibrary.Get(id);
        if (info == null)
            return;

        PileList.Add(info);
        DisplayIndex = PileList.Count - 1;
        DisplayCard();
    }

    public void ClearPile()
    {
        if (PileList != null)
            PileList.Clear();

        DisplayIndex = 0;

        if (Amount != null)
            Amount.text = "0";

        if (TopCard != null)
            TopCard.gameObject.SetActive(false);
    }

    public void SetOutline(bool selected)
    {
        if (selected)
        {
            m_outline.color = m_selectable;
        }
        else
        {
            m_outline.color = m_notSelectable;
        }
    }

    public void ReturnCardToHand()
    {

    }
}
