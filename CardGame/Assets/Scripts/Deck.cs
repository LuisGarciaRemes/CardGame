using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Mirror;

public class Deck : NetworkBehaviour
{
    [SerializeField] private List<CardInfo> DeckList;
    [SerializeField] private Text Amount;
    [SerializeField] private GameObject CardBack;
    private PlayerManagerScript player;
    private static System.Random rng = new System.Random();
    [SerializeField] private Color m_notSelectable;
    [SerializeField] private Color m_selectable;
    [SerializeField] private Image m_outline;

    private void Start()
    {
        if (DeckList == null)
            DeckList = new List<CardInfo>();

        if (Amount != null)
            Amount.text = DeckList.Count.ToString();

        if (DeckList.Count <= 0 && CardBack != null)
        {
            CardBack.SetActive(false);
        }
        
        if (NetworkClient.connection?.identity != null)
            player = NetworkClient.connection.identity.GetComponent<PlayerManagerScript>();
    }

    public void DrawTopCard()
    {
        if (player == null || BoardManager.Instance == null || DeckList == null)
            return;

        CardInfo drawn = TakeTopCard();
        if (drawn == null)
            return;

        player.CmdSpawnCard(drawn.id);
        player.SetCardsDrawn(player.GetCardsDrawn() + 1);

        if (player.GetCardsDrawn() >= 7)
            player.CompleteRoundDraw();

        if (MusicManager.m_instance != null)
            MusicManager.m_instance.PlayDrawCard();
    }

    /// <summary>
    /// Mid-round draw (Psych Up, defender pass): card goes straight into hand, not to the cursor.
    /// Does not count against the round-start draw-7 limit.
    /// </summary>
    public void DrawTopCardIntoHand()
    {
        if (player == null || BoardManager.Instance == null || DeckList == null)
            return;

        CardInfo drawn = TakeTopCard();
        if (drawn == null)
            return;

        player.CmdSpawnCardInHand(drawn.id);

        if (MusicManager.m_instance != null)
            MusicManager.m_instance.PlayDrawCard();
    }

    private CardInfo TakeTopCard()
    {
        if (DeckList.Count <= 0)
        {
            player.ShuffleDiscardIntoDeck();
            if (CardBack != null)
                CardBack.SetActive(true);
        }

        if (DeckList.Count <= 0)
        {
            if (CardBack != null)
                CardBack.SetActive(false);
            if (Amount != null)
                Amount.text = "0";
            return null;
        }

        CardInfo top = DeckList[DeckList.Count - 1];
        DeckList.RemoveAt(DeckList.Count - 1);
        CmdRemoveCardFromDeck();

        if (DeckList.Count <= 0 && CardBack != null)
            CardBack.SetActive(false);

        if (Amount != null)
            Amount.text = DeckList.Count.ToString();

        return top;
    }

    [Command]
    public void CmdRemoveCardFromDeck()
    {
        RpcRemoveCardFromDeck();
    }

    [ClientRpc]
    public void RpcRemoveCardFromDeck()
    {
        if (!isOwned)
        {
            if (DeckList.Count > 0)
            {
                DeckList.RemoveAt(DeckList.Count - 1);
            }

            if (DeckList.Count <= 0)
            {
                CardBack.SetActive(false);
            }
            Amount.text = DeckList.Count.ToString();
        }
    }

    public void SetDeckOrder(int[] cardIds)
    {
        List<CardInfo> cards = new List<CardInfo>();
        if (cardIds != null)
        {
            for (int i = 0; i < cardIds.Length; i++)
            {
                CardInfo info = CardLibrary.Get((CardId)cardIds[i]);
                if (info != null)
                    cards.Add(info);
            }
        }

        SetDeckList(cards);
    }

    public void SetDeckList(List<CardInfo> i_DeckList)
    {
        DeckList = new List<CardInfo>(i_DeckList);

        if (DeckList.Count <= 0)
        {
            CardBack.SetActive(false);
        }
        else
        {
            CardBack.SetActive(true);
        }

        Amount.text = DeckList.Count.ToString();
    }

    public List<CardInfo> GetDeckList()
    {
        return DeckList;
    }

    public void Shuffle()
    {
        int n = DeckList.Count;
        while (n > 1)
        {
            n--;
            int k = rng.Next(n + 1);
            CardInfo value = DeckList[k];
            DeckList[k] = DeckList[n];
            DeckList[n] = value;
        }
    }

    public void SetOutline(bool i_val)
    {
        if(i_val)
        {
            m_outline.color = m_selectable;
        }
        else
        {
            m_outline.color = m_notSelectable;
        }
    }
}
