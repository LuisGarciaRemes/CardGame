using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Mirror;

public class DiscardPile : NetworkBehaviour
{
    public enum DiscardOutline { Selectable, NotSelectable, RequiresDiscard};
    [SerializeField] private List<CardInfo> PileList;
    [SerializeField] private Text Amount;
    [SerializeField] private CardUI TopCard;
    private int DisplayIndex = 0;
    [SerializeField] private Color m_notSelectable;
    [SerializeField] private Color m_selectable;
    [SerializeField] private Color m_requiresDiscard;
    [SerializeField] private Image m_outline;

    public int DisplayedIndex => DisplayIndex;

    private void Start()
    {
        if (PileList == null)
            PileList = new List<CardInfo>();
        TopCard.GetComponent<CardInstance>().SetCardState(CardInstance.CardState.InDiscard);
    }

    private void DisplayCard()
    {
        if (PileList == null || PileList.Count == 0 || DisplayIndex < 0 || DisplayIndex >= PileList.Count)
        {
            if (TopCard != null)
                TopCard.gameObject.SetActive(false);
            if (Amount != null)
                Amount.text = "0";
            return;
        }

        if (!TopCard.gameObject.activeSelf)
            TopCard.gameObject.SetActive(true);

        if (TopCard.CardId == CardId.None || PileList[DisplayIndex].id != TopCard.CardId)
        {
            TopCard.LoadCard(PileList[DisplayIndex]);
            TopCard.GetComponent<CardInstance>().LoadCardInfo(PileList[DisplayIndex]);
        }

        Amount.text = PileList.Count.ToString();
        RefreshReturnOutline();
    }

    public void DisplayNext()
    {
        if (PileList == null || PileList.Count <= 0)
            return;

        if (DisplayIndex < PileList.Count - 1)
            DisplayIndex++;
        else
            DisplayIndex = 0;

        DisplayCard();
    }

    public void DisplayPrevious()
    {
        if (PileList == null || PileList.Count <= 0)
            return;

        if (DisplayIndex <= 0)
            DisplayIndex = PileList.Count - 1;
        else
            DisplayIndex--;

        DisplayCard();
    }

    public bool HasColor(CardColor color)
    {
        if (PileList == null)
            return false;

        for (int i = 0; i < PileList.Count; i++)
        {
            if (PileList[i] != null && CardColorOf(PileList[i]) == color)
                return true;
        }

        return false;
    }

    public bool IsDisplayedCard(CardInstance card)
    {
        return card != null && TopCard != null && card == TopCard.GetComponent<CardInstance>();
    }

    [Command]
    public void CmdDiscardCard(CardId id, GameObject obj)
    {
        ServerDiscard(id, obj);
    }

    public void ServerDiscard(CardId id, GameObject obj)
    {
        if (!isServer)
            return;

        uint netId = 0;
        if (obj != null)
        {
            NetworkIdentity identity = obj.GetComponent<NetworkIdentity>();
            if (identity != null)
                netId = identity.netId;
        }

        RpcDiscardCard(id, netId);
        if (obj != null)
            NetworkServer.Destroy(obj);
    }

    [ClientRpc]
    public void RpcDiscardCard(CardId id, uint netId)
    {
        CardInfo info = CardLibrary.Get(id);
        if (info == null)
            return;

        if (PileList == null)
            PileList = new List<CardInfo>();

        PileList.Add(info);
        DisplayIndex = PileList.Count - 1;
        DisplayCard();
        ClearHeldCard(netId);

        if (isOwned)
            NotifyOwner(false);
    }

    [Command]
    public void CmdReturnCard(int index)
    {
        if (connectionToClient == null || PileList == null || index < 0 || index >= PileList.Count || PileList[index] == null)
            return;

        CardId id = PileList[index].id;
        PlayerManagerScript player = connectionToClient.identity != null
            ? connectionToClient.identity.GetComponent<PlayerManagerScript>()
            : null;
        if (player == null)
            return;

        RpcRemoveCard(index);
        player.SpawnCardInHand(id);
    }

    [ClientRpc]
    public void RpcRemoveCard(int index)
    {
        if (PileList == null || index < 0 || index >= PileList.Count)
            return;

        PileList.RemoveAt(index);
        if (PileList.Count == 0)
        {
            DisplayIndex = 0;
            if (Amount != null)
                Amount.text = "0";
            if (TopCard != null)
                TopCard.gameObject.SetActive(false);
        }
        else
        {
            if (DisplayIndex > index)
                DisplayIndex--;
            if (DisplayIndex >= PileList.Count)
                DisplayIndex = PileList.Count - 1;
            DisplayCard();
        }

        if (isOwned)
            NotifyOwner(true);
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

    public void SetOutlineColor(DiscardOutline outline)
    {
        switch (outline)
        {
            case DiscardOutline.Selectable:
                m_outline.color = m_selectable;
                break;
            case DiscardOutline.NotSelectable:
                m_outline.color = m_notSelectable;
                break;
            case DiscardOutline.RequiresDiscard:
                m_outline.color = m_requiresDiscard;
                break;
        }
    }

    public void RefreshReturnOutline()
    {
        if (TopCard == null)
            return;

        bool selectable = false;
        if (TopCard.gameObject.activeSelf && NetworkClient.localPlayer != null)
        {
            PlayerManagerScript player = NetworkClient.localPlayer.GetComponent<PlayerManagerScript>();
            CardInstance card = TopCard.GetComponent<CardInstance>();
            if (player != null && player.GetDiscardPile() == this && card != null)
                selectable = player.AcceptsReturn(card);
        }

        TopCard.SetOutlineColor(selectable ? CardUI.CardOutline.Selectable : CardUI.CardOutline.NotSelectable);
    }

    private void NotifyOwner(bool returned)
    {
        if (NetworkClient.localPlayer == null)
            return;

        PlayerManagerScript player = NetworkClient.localPlayer.GetComponent<PlayerManagerScript>();
        if (player == null || player.GetDiscardPile() != this)
            return;

        if (returned)
            player.OnReturnCompleted();
        else
            player.OnDiscardCompleted();
    }

    private static void ClearHeldCard(uint netId)
    {
        if (netId == 0 || NetworkClient.localPlayer == null)
            return;

        PlayerManagerScript player = NetworkClient.localPlayer.GetComponent<PlayerManagerScript>();
        if (player == null)
            return;

        player.ClearHeldNetId(netId);
        if (player.GetOppPlayer() != null)
            player.GetOppPlayer().ClearHeldNetId(netId);
    }

    private static CardColor CardColorOf(CardInfo info)
    {
        CardSymbolRules.Describe(info.symbol, out CardColor color, out _, out _);
        return color;
    }
}
