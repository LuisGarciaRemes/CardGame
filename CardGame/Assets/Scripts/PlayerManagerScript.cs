using System.Collections.Generic;
using UnityEngine;
using Mirror;
using System;
using UnityEngine.UI;

public class PlayerManagerScript : NetworkBehaviour
{
    [SerializeField] private List<CharacterStats> m_characters;
    [SerializeField] private GameObject DeckPrefab;
    [SerializeField] private GameObject DiscardPrefab;
    [SerializeField] private GameObject CardPrefab;
    private Deck m_myDeck;
    private DiscardPile m_myDiscard;
    private Deck m_oppDeck;
    private DiscardPile m_oppDiscard;
    private enum PileChoice { None, HandLimit, DiscardOne, ReturnOne }
    private PileChoice m_pileChoice = PileChoice.None;
    private bool m_filterColor = false;
    private CardColor m_requiredColor;
    private bool m_mandatoryChoice = false;
    private CardInstance m_pendingDiscardCost;
    private CardInstance m_pendingFacingChoice;
    private bool m_canDraw = false;
    private bool m_canPlay = false;
    private bool m_isDazed = false;

    private CardUI m_highlightedCard;
    private GameObject m_myHeldCard = null;
    private GameObject m_myHand;

    private PlayerManagerScript m_oppPlayer;
    private GameObject m_oppHand;
    private GameObject m_myArea;
    private GameObject m_oppArea;

    private int[] m_health = {0,0,0};
    private int m_currHealthIndex = 0;
    private int m_maxDaze = 0;
    private int m_currDaze = 0;
    private int m_maxStar = 0;
    private int m_currStar = 0;

    [SerializeField] private PlayerInfo m_myInfo;
    private int m_deckID = -1;
    private int[] m_deckOrder = Array.Empty<int>();
    private bool m_hasReadied = false;
    private bool m_readiedForRound = false;
    private bool m_localRoundReady = false;
    private bool m_rematchReady = false;
    private bool m_waitingForRematch = false;

    private int m_drawnThisRound = 0;
    private bool m_roundDrawComplete = false;
    private bool m_spentStar = false;
    private bool m_nextStrikeUndodgeable = false;

    public override void OnStartServer()
    {
        base.OnStartServer();
        if (GameStateManager.m_instance != null)
            GameStateManager.m_instance.RegisterPlayer(this);
    }

    public override void OnStopServer()
    {
        PlayerManagerScript remaining = null;
        if (GameStateManager.m_instance != null)
        {
            GameStateManager.m_instance.UnregisterPlayer(this);
            remaining = GameStateManager.m_instance.FindOpponent(this);
        }

        if (remaining != null && remaining.connectionToClient != null && remaining.connectionToClient.isReady)
            remaining.ResetForNewOpponent();

        base.OnStopServer();
    }

    [Server]
    public void ResetForNewOpponent()
    {
        m_hasReadied = false;
        m_readiedForRound = false;
        m_localRoundReady = false;
        m_rematchReady = false;
        m_waitingForRematch = false;
        m_canDraw = false;
        m_canPlay = false;
        m_isDazed = false;
        m_drawnThisRound = 0;
        m_roundDrawComplete = false;
        m_spentStar = false;
        m_currDaze = 0;
        m_currStar = 0;
        m_oppPlayer = null;
        m_oppDeck = null;
        m_oppDiscard = null;
        ClearPileChoice();
        m_pendingFacingChoice = null;

        DestroySpawnedCards(connectionToClient);

        if (m_myDeck != null && m_characters != null && m_deckID >= 0 && m_deckID < m_characters.Count)
        {
            m_deckOrder = BuildShuffledOrder(m_characters[m_deckID].m_deckList);
            m_myDeck.SetDeckOrder(m_deckOrder);
        }

        if (GameStateManager.m_instance != null)
            GameStateManager.m_instance.ResetMatch();

        RpcResetForNewOpponent(m_deckOrder);
    }

    [ClientRpc]
    public void RpcResetForNewOpponent(int[] deckOrder)
    {
        m_hasReadied = false;
        m_readiedForRound = false;
        m_localRoundReady = false;
        m_rematchReady = false;
        m_waitingForRematch = false;
        m_canDraw = false;
        m_canPlay = false;
        m_isDazed = false;
        m_drawnThisRound = 0;
        m_roundDrawComplete = false;
        m_spentStar = false;
        m_currDaze = 0;
        m_currStar = 0;
        m_oppPlayer = null;
        m_oppDeck = null;
        m_oppDiscard = null;
        ClearPileChoice();
        m_pendingFacingChoice = null;
        if (HudManager.Instance != null && HudManager.Instance.SelectHeightAndSide != null)
            HudManager.Instance.SelectHeightAndSide.Hide();

        if (m_myDeck != null && deckOrder != null && deckOrder.Length > 0)
        {
            m_deckOrder = deckOrder;
            m_myDeck.SetDeckOrder(deckOrder);
            m_myDeck.SetOutline(false);
        }

        if (m_myDiscard != null)
        {
            m_myDiscard.ClearPile();
            m_myDiscard.SetOutlineColor(DiscardPile.DiscardOutline.NotSelectable);
        }

        if (m_characters != null && m_deckID >= 0 && m_deckID < m_characters.Count)
        {
            UpdateCharStats();
            if (m_myInfo != null)
            {
                m_myInfo.ResetMatchView();
                m_myInfo.UpdateCharacterStats(m_characters[m_deckID]);
            }
        }

        if (HudManager.Instance != null)
        {
            if (HudManager.Instance.OpponentInfo != null)
                HudManager.Instance.OpponentInfo.ResetMatchView();

            if (HudManager.Instance.HighlightedCard != null)
                HudManager.Instance.HighlightedCard.gameObject.SetActive(false);

            if (HudManager.Instance.Controls != null)
                HudManager.Instance.Controls.ShowWaitingForOpponent();
        }

        if (GameStateManager.m_instance != null)
            GameStateManager.m_instance.ResetMatch();

        MouseControls.ResetReadyCount();
    }

    [Server]
    private static void DestroySpawnedCards(NetworkConnectionToClient owner)
    {
        List<NetworkIdentity> cards = new List<NetworkIdentity>();
        foreach (NetworkIdentity identity in NetworkServer.spawned.Values)
        {
            if (identity != null && identity.connectionToClient == owner && identity.GetComponent<CardInstance>() != null)
                cards.Add(identity);
        }

        foreach (NetworkIdentity identity in cards)
        {
            if (identity != null)
                NetworkServer.Destroy(identity.gameObject);
        }
    }

    public override void OnStartClient()
    {
        base.OnStartClient();
        if (GameStateManager.m_instance != null)
            GameStateManager.m_instance.RegisterPlayer(this);

        if (isOwned)
        {
            if (HudManager.Instance != null)
                HudManager.Instance.PrepareForNewMatch(true);
            else if (GameStateManager.m_instance != null)
                GameStateManager.m_instance.ResetMatch();

            MouseControls.ResetReadyCount();

            CharSelect charSelect = HudManager.Instance != null ? HudManager.Instance.CharacterSelect : null;
            if (charSelect == null)
            {
                Debug.LogError("Character select is missing. Pick a character before joining.");
                return;
            }

            m_deckID = charSelect.GetDeckID();
            if(m_deckID >= 0)
                CmdCreateDeckAndDiscard(m_deckID);
            else
                Debug.LogError("Please stop the current client and make sure you have a character selected before trying again");
        }
    }

    public override void OnStopClient()
    {
        if (GameStateManager.m_instance != null)
            GameStateManager.m_instance.UnregisterPlayer(this);

        base.OnStopClient();
        if (isOwned && HudManager.Instance != null)
            HudManager.Instance.PrepareForNewMatch(false);
    }

    [Command]
    public void CmdSpawnCard(CardId i_id)
    {
        Transform parent = BoardManager.Instance != null ? BoardManager.Instance.CardParent : null;
        GameObject temp = parent != null ? Instantiate(CardPrefab, parent) : Instantiate(CardPrefab);
        CardInstance card = temp.GetComponent<CardInstance>();
        card.SetOwner(this);
        NetworkServer.Spawn(temp, connectionToClient);
        CardInfo info = CardLibrary.Get(i_id);
        card.LoadCardInfo(info);
        card.SetCardState(CardInstance.CardState.Selected);
        RpcSetHeldCard(temp, i_id);
    }

    [Command]
    public void CmdSpawnCardInHand(CardId id)
    {
        SpawnCardInHand(id);
    }

    [Server]
    public void SpawnCardInHand(CardId id)
    {
        if (connectionToClient == null || CardPrefab == null)
            return;

        Transform parent = BoardManager.Instance != null ? BoardManager.Instance.CardParent : null;
        GameObject temp = parent != null ? Instantiate(CardPrefab, parent) : Instantiate(CardPrefab);
        CardInstance card = temp.GetComponent<CardInstance>();
        card.SetOwner(this);
        NetworkServer.Spawn(temp, connectionToClient);
        CardInfo info = CardLibrary.Get(id);
        card.LoadCardInfo(info);
        card.SetCardState(CardInstance.CardState.InHand);
        RpcPlaceInHand(temp, id);
    }

    [ClientRpc]
    public void RpcPlaceInHand(GameObject card, CardId id)
    {
        if (card == null)
            return;

        CardInfo info = CardLibrary.Get(id);
        CardInstance instance = card.GetComponent<CardInstance>();
        if (instance == null || m_myHand == null)
            return;

        instance.LoadCardInfo(info);
        instance.SetCardState(CardInstance.CardState.InHand);

        card.transform.SetParent(m_myHand.transform, false);
        if (!isOwned)
            instance.FlipCard(true);

        card.transform.localScale = Vector3.one;
        card.transform.localRotation = Quaternion.identity;
        if (m_myHeldCard == card)
            m_myHeldCard = null;

        if (isOwned)
            RefreshChoiceCards();
    }

    [Command]
    public void CmdStartCombo(GameObject parentCard, CardId[] order, bool activate)
    {
        if (parentCard == null || order == null || order.Length == 0 || CardPrefab == null)
            return;

        CardInstance parent = parentCard.GetComponent<CardInstance>();
        if (parent == null)
            return;

        Transform spawnParent = BoardManager.Instance != null ? BoardManager.Instance.CardParent : null;
        GameObject[] parts = new GameObject[order.Length];
        for (int i = 0; i < order.Length; i++)
        {
            GameObject temp = spawnParent != null ? Instantiate(CardPrefab, spawnParent) : Instantiate(CardPrefab);
            CardInstance card = temp.GetComponent<CardInstance>();
            card.SetOwner(this);
            card.SetConstituent(true);
            NetworkServer.Spawn(temp, connectionToClient);
            CardInfo info = CardLibrary.Get(order[i]);
            card.LoadCardInfo(info);
            card.SetCardState(CardInstance.CardState.InPlay);
            parts[i] = temp;
        }

        RpcStartCombo(parentCard, parts, order, activate);
    }

    [ClientRpc]
    public void RpcStartCombo(GameObject parentCard, GameObject[] parts, CardId[] order, bool activate)
    {
        if (parts == null || parts.Length == 0 || GameStateManager.m_instance == null)
            return;

        CardInstance parent = parentCard != null ? parentCard.GetComponent<CardInstance>() : null;
        if (parent != null)
            parent.gameObject.SetActive(false);

        List<CardInstance> partInstances = new List<CardInstance>();
        for (int i = 0; i < parts.Length; i++)
        {
            GameObject partObject = parts[i];
            if (partObject == null)
                continue;

            CardInstance instance = partObject.GetComponent<CardInstance>();
            if (instance == null || m_myArea == null)
                continue;

            CardId id = order != null && i < order.Length ? order[i] : CardId.None;
            CardInfo info = CardLibrary.Get(id);
            instance.LoadCardInfo(info);
            instance.SetCardState(CardInstance.CardState.InPlay);

            partObject.transform.SetParent(m_myArea.transform, false);
            instance.FlipCard(false);
            partObject.transform.localScale = Vector3.one;
            partObject.transform.localRotation = Quaternion.identity;
            partInstances.Add(instance);
        }

        if (partInstances.Count == 0)
            return;

        PlayerManagerScript defender = GetOppPlayer();
        GameStateManager.m_instance.BeginCombo(parent, partInstances, defender);
        if (activate)
            ActivateCurrentCombo();
    }

    [Command]
    public void CmdActivateCombo()
    {
        RpcActivateCombo();
    }

    [ClientRpc]
    public void RpcActivateCombo()
    {
        ActivateCurrentCombo();
    }

    private void ActivateCurrentCombo()
    {
        if (GameStateManager.m_instance == null || !GameStateManager.m_instance.HasActiveCombo())
            return;

        CardInstance current = GameStateManager.m_instance.GetCurrentComboPart();
        if (current == null)
            return;

        GameStateManager.m_instance.SetLastPlayedCard(current);
        GameStateManager.m_instance.GivePriority(GameStateManager.m_instance.GetComboDefender());
    }

    [Command]
    public void CmdDestroyComboParts(uint[] netIds)
    {
        if (netIds == null)
            return;

        for (int i = 0; i < netIds.Length; i++)
        {
            if (netIds[i] == 0)
                continue;

            if (NetworkServer.spawned.TryGetValue(netIds[i], out NetworkIdentity identity) && identity != null)
                NetworkServer.Destroy(identity.gameObject);
        }
    }

    [Command]
    public void CmdClearMyPlayArea()
    {
        if (m_myDiscard == null)
            return;

        List<CardInstance> toDiscard = new List<CardInstance>();
        foreach (NetworkIdentity identity in NetworkServer.spawned.Values)
        {
            if (identity == null)
                continue;

            CardInstance card = identity.GetComponent<CardInstance>();
            if (card == null || card.Owner != this || card.IsConstituent)
                continue;
            if (card.State != CardInstance.CardState.InPlay || card.Card == null)
                continue;

            toDiscard.Add(card);
        }

        for (int i = 0; i < toDiscard.Count; i++)
        {
            CardInstance card = toDiscard[i];
            if (card != null && card.Card != null)
                m_myDiscard.ServerDiscard(card.Card.id, card.gameObject);
        }
    }

    public void DisplayHighlightedCard(CardInstance card, bool selectable, bool poweredUp)
    {
        if (!m_highlightedCard.gameObject.activeSelf)
        {
            m_highlightedCard.gameObject.SetActive(true);

            if (!m_highlightedCard.transform.GetChild(0).gameObject.activeSelf)
            {
                for (int i = 0; i < 9; i++)
                {
                    m_highlightedCard.transform.GetChild(i).gameObject.SetActive(true);
                }
            }
        }

        if (card.Card.id != m_highlightedCard.CardId)
            m_highlightedCard.LoadCard(card.Card);

        // Show the card's runtime values instead of its base CardInfo.
        m_highlightedCard.SetSymbol(card.Symbol);
        m_highlightedCard.SetDamage(card.Damage);
        m_highlightedCard.SetDaze(card.Daze);

        CardUI.CardOutline outline = poweredUp
            ? CardUI.CardOutline.PoweredUp
            : selectable ? CardUI.CardOutline.Selectable : CardUI.CardOutline.NotSelectable;
        m_highlightedCard.SetOutlineColor(outline);
    }

    public void HideHighlightedCard()
    {
        if (m_highlightedCard.gameObject.activeSelf)
        {
            m_highlightedCard.gameObject.SetActive(false);
        }
    }

    [Command]
    public void CmdSetHeldCard(GameObject i_card, CardId i_id)
    {
        RpcSetHeldCard(i_card, i_id);
    }

    [ClientRpc]
    public void RpcSetHeldCard(GameObject i_card, CardId i_id)
    {
        CardInfo info = CardLibrary.Get(i_id);
        i_card.GetComponent<CardInstance>().LoadCardInfo(info);
        i_card.GetComponent<CardInstance>().SetCardState(CardInstance.CardState.Selected);

        if (isOwned)
        {
            i_card.transform.SetParent(m_myHand.transform.parent, false);
        }
        else
        {
            i_card.transform.SetParent(m_myHand.transform, false);
            i_card.GetComponent<CardInstance>().FlipCard(true);
        }
        i_card.transform.localScale = new Vector3(1.0f, 1.0f, 1.0f);
        i_card.transform.localRotation = new Quaternion();
        m_myHeldCard = i_card;
    }

    [Command]
    public void CmdSetInPlay()
    {
        RpcSetInPlay();
    }

    [ClientRpc]
    public void RpcSetInPlay()
    {
        if (!isOwned)
        {
            m_myHeldCard.GetComponent<CardInstance>().FlipCard(false);
        }
        m_myHeldCard.GetComponent<CardInstance>().SetCardState(CardInstance.CardState.InPlay);
        m_myHeldCard.transform.SetParent(m_myArea.transform, false);
        m_myHeldCard.transform.localScale = new Vector3(1.0f, 1.0f, 1.0f);
        m_myHeldCard.transform.localRotation = new Quaternion();
        m_myHeldCard = null;
    }

    [Command]
    public void CmdSetInHand()
    {
        RpcSetInHand();
    }

    [ClientRpc]
    public void RpcSetInHand()
    {
        if (m_myHeldCard)
        {
            m_myHeldCard.GetComponent<CardInstance>().SetCardState(CardInstance.CardState.InHand);
            m_myHeldCard.transform.SetParent(m_myHand.transform, false);
            m_myHeldCard.transform.localScale = new Vector3(1.0f, 1.0f, 1.0f);
            m_myHeldCard.transform.localRotation = new Quaternion();
            m_myHeldCard = null;
        }

        // Newly returned cards must pick up hand-limit / return outlines.
        RefreshHandChoiceOutlines();
    }


    [Command]
    public void CmdCreateDeckAndDiscard(int i_deckID)
    {
        if (BoardManager.Instance == null || BoardManager.Instance.DeckParent == null || DeckPrefab == null || DiscardPrefab == null)
        {
            Debug.LogError("Cannot create a deck and discard. Board manager or prefabs are missing.");
            return;
        }

        if (m_characters == null || i_deckID < 0 || i_deckID >= m_characters.Count)
        {
            Debug.LogError("Cannot create a deck for an invalid character.");
            return;
        }

        Transform deckParent = BoardManager.Instance.DeckParent;
        GameObject temp = Instantiate(DeckPrefab, deckParent);
        NetworkServer.Spawn(temp, connectionToClient);
        m_myDeck = temp.GetComponent<Deck>();
        temp = Instantiate(DiscardPrefab, deckParent);
        NetworkServer.Spawn(temp, connectionToClient);
        m_myDiscard = temp.GetComponent<DiscardPile>();
        if (m_myDeck == null || m_myDiscard == null)
        {
            Debug.LogError("Spawned deck or discard is missing its component.");
            return;
        }

        m_deckID = i_deckID;
        m_deckOrder = BuildShuffledOrder(m_characters[m_deckID].m_deckList);
        m_myDeck.SetDeckOrder(m_deckOrder);
        m_myHand = BoardManager.Instance.MyHand;
        m_oppHand = BoardManager.Instance.OppHand;
        m_myArea = BoardManager.Instance.MyArea;
        m_oppArea = BoardManager.Instance.OppArea;
        m_myInfo = HudManager.Instance != null ? HudManager.Instance.PlayerInfo : null;
        RpcSetMyPlayerReferences(m_myDeck.gameObject, m_myDiscard.gameObject, m_deckID, m_deckOrder);
        PublishExistingOpponent();
    }

    private void PublishExistingOpponent()
    {
        if (GameStateManager.m_instance == null)
            return;

        PlayerManagerScript opponent = GameStateManager.m_instance.FindOpponent(this);
        if (opponent == null || opponent.m_myDeck == null || opponent.m_myDiscard == null)
            return;

        opponent.RpcPresentToOpponents(opponent.m_myDeck.gameObject, opponent.m_myDiscard.gameObject, opponent.m_deckID, opponent.m_deckOrder);
    }

    [ClientRpc]
    public void RpcPresentToOpponents(GameObject deck, GameObject discard, int deckId, int[] deckOrder)
    {
        if (isOwned)
            return;

        ShowAsOpponent(deck, discard, deckId, deckOrder);
    }

    [ClientRpc]
    public void RpcSetMyPlayerReferences(GameObject myDeck, GameObject myDiscard, int i_deckID, int[] deckOrder)
    {
        if (!isOwned)
        {
            ShowAsOpponent(myDeck, myDiscard, i_deckID, deckOrder);
            return;
        }

        if (myDeck == null || myDiscard == null)
        {
            Debug.LogError("Deck or discard spawn was missing.");
            return;
        }

        if (m_characters == null || i_deckID < 0 || i_deckID >= m_characters.Count)
        {
            Debug.LogError("Selected character deck is invalid.");
            return;
        }

        if (BoardManager.Instance == null || HudManager.Instance == null || BoardManager.Instance.DeckParent == null)
        {
            Debug.LogError("Board or HUD manager is missing.");
            return;
        }

        m_myHand = BoardManager.Instance.MyHand;
        m_oppHand = BoardManager.Instance.OppHand;
        m_myArea = BoardManager.Instance.MyArea;
        m_oppArea = BoardManager.Instance.OppArea;
        m_highlightedCard = HudManager.Instance.HighlightedCard;
        m_myInfo = HudManager.Instance.PlayerInfo;
        MouseControls mouseControls = HudManager.Instance.Controls;
        m_myDeck = myDeck.GetComponent<Deck>();
        m_myDiscard = myDiscard.GetComponent<DiscardPile>();

        if (m_highlightedCard == null || m_myInfo == null || mouseControls == null || m_myDeck == null || m_myDiscard == null || m_myHand == null || m_oppHand == null || m_myArea == null || m_oppArea == null)
        {
            Debug.LogError("Local player UI is missing a required reference.");
            return;
        }

        m_deckID = i_deckID;
        m_deckOrder = deckOrder ?? Array.Empty<int>();
        m_myDeck.SetDeckOrder(m_deckOrder);
        myDeck.name = "MyDeck";
        myDiscard.name = "MyDiscard";
        m_myInfo.UpdateCharacterStats(m_characters[i_deckID]);
        UpdateCharStats();
        PlaceDeckAndDiscard(myDeck, myDiscard, BoardManager.Instance.LocalDeckPosition, BoardManager.Instance.LocalDiscardPosition);
        gameObject.name = "MyPlayer";
        mouseControls.SetPlayer(this);
        HudManager.Instance.SetCharacterSelectVisible(false);
    }

    private void ShowAsOpponent(GameObject deck, GameObject discard, int deckId, int[] deckOrder)
    {
        Vector3 deckPosition = BoardManager.Instance != null ? BoardManager.Instance.OpponentDeckPosition : Vector3.zero;
        Vector3 discardPosition = BoardManager.Instance != null ? BoardManager.Instance.OpponentDiscardPosition : Vector3.zero;
        PlaceDeckAndDiscard(deck, discard, deckPosition, discardPosition);
        m_deckOrder = deckOrder ?? Array.Empty<int>();
        if (m_myDeck != null)
            m_myDeck.SetDeckOrder(m_deckOrder);

        if (HudManager.Instance != null && HudManager.Instance.OpponentInfo != null && m_characters != null && deckId >= 0 && deckId < m_characters.Count)
            HudManager.Instance.OpponentInfo.UpdateCharacterStats(m_characters[deckId]);
    }

    private void PlaceDeckAndDiscard(GameObject deck, GameObject discard, Vector3 deckPosition, Vector3 discardPosition)
    {
        if (deck == null || discard == null || BoardManager.Instance == null || BoardManager.Instance.DeckParent == null)
            return;

        Deck deckComponent = deck.GetComponent<Deck>();
        DiscardPile discardComponent = discard.GetComponent<DiscardPile>();
        if (deckComponent != null)
            m_myDeck = deckComponent;
        if (discardComponent != null)
            m_myDiscard = discardComponent;

        deck.transform.SetParent(BoardManager.Instance.DeckParent, false);
        discard.transform.SetParent(BoardManager.Instance.DeckParent, false);
        deck.transform.localPosition = deckPosition;
        discard.transform.localPosition = discardPosition;
        deck.transform.localScale = Vector3.one;
        discard.transform.localScale = Vector3.one;

        if (!isOwned && deckComponent != null)
            deckComponent.SetOutline(false);
    }

    [Command]
    public void CmdSetOpposingReferences()
    {
        if (GameStateManager.m_instance == null)
        {
            Debug.LogError("GameStateManager is missing.");
            return;
        }

        PlayerManagerScript opponent = GameStateManager.m_instance.FindOpponent(this);

        if (m_hasReadied)
            return;

        if (opponent == null || opponent.m_myDeck == null || opponent.m_myDiscard == null)
        {
            Debug.LogError("Both players need a deck and discard before readying up.");
            return;
        }

        m_hasReadied = true;

        if (!GameStateManager.m_instance.FirstPlayerChosen())
        {
            GameStateManager.m_instance.SetFirstPlayerChosen(true);

            bool localPlayerAttacksFirst = UnityEngine.Random.Range(0, 2) == 0;
            PlayerManagerScript attacker = localPlayerAttacksFirst ? this : opponent;
            PlayerManagerScript defender = localPlayerAttacksFirst ? opponent : this;

            GameStateManager.m_instance.SetAttackingPlayer(attacker);
            GameStateManager.m_instance.SetDefendingPlayer(defender);
            attacker.RpcSetAsAttacker();
            defender.RpcSetAsDefender();
        }

        RpcSetOppPlayerReferences(opponent, opponent.m_myDeck, opponent.m_myDiscard, opponent.m_deckID, opponent.m_deckOrder);
        RpcPlayerIsReady();
    }

    public bool IsWaitingForRematch => m_waitingForRematch;

    public void ReadyForRematch()
    {
        if (m_waitingForRematch)
            return;

        m_waitingForRematch = true;
        CmdReadyForRematch();
    }

    [Command]
    public void CmdReadyForRematch()
    {
        if (m_rematchReady || GameStateManager.m_instance == null || !GameStateManager.m_instance.IsGameOver())
            return;

        PlayerManagerScript opponent = GameStateManager.m_instance.FindOpponent(this);
        if (opponent == null)
            return;

        m_rematchReady = true;
        if (!opponent.m_rematchReady)
            return;

        m_rematchReady = false;
        opponent.m_rematchReady = false;

        DestroySpawnedCards(connectionToClient);
        DestroySpawnedCards(opponent.connectionToClient);

        int[] myOrder = ReshuffleDeck();
        int[] opponentOrder = opponent.ReshuffleDeck();
        bool attacksFirst = UnityEngine.Random.Range(0, 2) == 0;
        PlayerManagerScript attacker = attacksFirst ? this : opponent;
        PlayerManagerScript defender = attacksFirst ? opponent : this;

        RpcStartRematch(attacker.netId, defender.netId, attacker == this ? myOrder : opponentOrder, defender == this ? myOrder : opponentOrder);
    }

    [Server]
    private int[] ReshuffleDeck()
    {
        if (m_myDiscard != null)
            m_myDiscard.ClearPile();

        if (m_myDeck == null || m_characters == null || m_deckID < 0 || m_deckID >= m_characters.Count)
            return m_deckOrder ?? Array.Empty<int>();

        m_deckOrder = BuildShuffledOrder(m_characters[m_deckID].m_deckList);
        m_myDeck.SetDeckOrder(m_deckOrder);
        return m_deckOrder;
    }

    [ClientRpc]
    private void RpcStartRematch(uint attackerNetId, uint defenderNetId, int[] attackerOrder, int[] defenderOrder)
    {
        PlayerManagerScript attacker = FindSpawnedPlayer(attackerNetId);
        PlayerManagerScript defender = FindSpawnedPlayer(defenderNetId);
        if (attacker == null || defender == null || GameStateManager.m_instance == null)
            return;

        attacker.ApplyRematch(attackerOrder);
        defender.ApplyRematch(defenderOrder);

        GameStateManager.m_instance.ResetMatch();
        GameStateManager.m_instance.SetGameOver(false);
        GameStateManager.m_instance.SetFirstPlayerChosen(true);
        GameStateManager.m_instance.SetCurrPhase(GameStateManager.RoundPhase.RoundStart);
        GameStateManager.m_instance.SetAttackingPlayer(attacker);
        GameStateManager.m_instance.SetDefendingPlayer(defender);

        if (HudManager.Instance != null)
        {
            if (HudManager.Instance.BellAnimator != null)
                HudManager.Instance.BellAnimator.Reset();
            if (HudManager.Instance.CountdownAnimator != null)
                HudManager.Instance.CountdownAnimator.Reset();
            if (HudManager.Instance.SelectHeightAndSide != null)
                HudManager.Instance.SelectHeightAndSide.Hide();
            if (HudManager.Instance.HighlightedCard != null)
                HudManager.Instance.HighlightedCard.gameObject.SetActive(false);
            if (HudManager.Instance.Controls != null)
                HudManager.Instance.Controls.HideActionButton();
        }

        MouseControls.ResetReadyCount();

        if (NetworkClient.localPlayer == null || HudManager.Instance == null)
            return;

        PlayerManagerScript local = NetworkClient.localPlayer.GetComponent<PlayerManagerScript>();
        if (local == null)
            return;

        PlayerManagerScript other = local.GetOppPlayer();
        if (other == null)
            other = local == attacker ? defender : attacker;

        local.RefreshMatchView(HudManager.Instance.PlayerInfo);
        if (other != null)
            other.RefreshMatchView(HudManager.Instance.OpponentInfo);

        local.SetCardsDrawn(0);
        local.SetCanDraw(true);
    }

    private static PlayerManagerScript FindSpawnedPlayer(uint netId)
    {
        if (netId == 0 || !NetworkClient.spawned.TryGetValue(netId, out NetworkIdentity identity) || identity == null)
            return null;

        return identity.GetComponent<PlayerManagerScript>();
    }

    private void ApplyRematch(int[] deckOrder)
    {
        m_waitingForRematch = false;
        m_rematchReady = false;
        m_readiedForRound = false;
        m_localRoundReady = false;
        m_canPlay = false;
        m_isDazed = false;
        m_drawnThisRound = 0;
        m_roundDrawComplete = false;
        m_spentStar = false;
        m_nextStrikeUndodgeable = false;
        m_currDaze = 0;
        m_currStar = 0;
        m_currHealthIndex = 0;
        m_myHeldCard = null;
        ClearPileChoice();
        m_pendingFacingChoice = null;

        if (m_characters != null && m_deckID >= 0 && m_deckID < m_characters.Count)
            UpdateCharStats();

        if (m_myDeck != null && deckOrder != null && deckOrder.Length > 0)
        {
            m_deckOrder = deckOrder;
            m_myDeck.SetDeckOrder(deckOrder);
            m_myDeck.SetOutline(false);
        }

        if (m_myDiscard != null)
        {
            m_myDiscard.ClearPile();
            m_myDiscard.SetOutlineColor(DiscardPile.DiscardOutline.NotSelectable);
        }
    }

    private void RefreshMatchView(PlayerInfo info)
    {
        if (info == null)
            return;

        if (info.Animator != null)
            info.Animator.ResetAnimations();

        if (m_characters != null && m_deckID >= 0 && m_deckID < m_characters.Count)
            info.UpdateCharacterStats(m_characters[m_deckID]);

        info.SetUnselected();
        info.SetYellowStar();
    }

    [ClientRpc]
    public void RpcSetOppPlayerReferences(PlayerManagerScript opponent, Deck opponentDeck, DiscardPile opponentDiscard, int deckID, int[] deckOrder)
    {
        if (opponent == null)
            return;

        if (!isOwned)
        {
            m_oppPlayer = opponent;
            return;
        }

        if (opponentDeck == null || opponentDiscard == null)
        {
            Debug.LogError("Opponent deck or discard was not available.");
            return;
        }

        if (m_characters == null || deckID < 0 || deckID >= m_characters.Count)
        {
            Debug.LogError("Opponent deck id is invalid.");
            return;
        }

        if (BoardManager.Instance == null || HudManager.Instance == null || BoardManager.Instance.DeckParent == null)
        {
            Debug.LogError("Opponent board UI is missing.");
            return;
        }

        PlayerInfo opponentInfo = HudManager.Instance.OpponentInfo;
        if (opponentInfo == null)
        {
            Debug.LogError("OpponentInfo is missing PlayerInfo.");
            return;
        }

        if (GameStateManager.m_instance != null)
            GameStateManager.m_instance.SetFirstPlayerChosen(true);

        m_oppPlayer = opponent;
        m_oppDeck = opponentDeck;
        m_oppDiscard = opponentDiscard;
        m_oppDeck.transform.SetParent(BoardManager.Instance.DeckParent, false);
        m_oppDiscard.transform.SetParent(BoardManager.Instance.DeckParent, false);
        m_oppDeck.transform.localPosition = BoardManager.Instance.OpponentDeckPosition;
        m_oppDiscard.transform.localPosition = BoardManager.Instance.OpponentDiscardPosition;
        m_oppDeck.transform.localScale = Vector3.one;
        m_oppDiscard.transform.localScale = Vector3.one;
        m_oppDeck.SetOutline(false);
        m_oppPlayer.m_myDeck = m_oppDeck;
        m_oppPlayer.m_myDiscard = m_oppDiscard;
        m_oppPlayer.m_oppDeck = m_myDeck;
        m_oppPlayer.m_oppDiscard = m_myDiscard;
        m_oppPlayer.m_myHand = m_oppHand;
        m_oppPlayer.m_myArea = m_oppArea;
        m_oppPlayer.m_oppArea = m_myArea;
        m_oppPlayer.m_deckID = deckID;
        m_oppPlayer.m_deckOrder = deckOrder ?? Array.Empty<int>();
        m_oppPlayer.m_myDeck.SetDeckOrder(m_oppPlayer.m_deckOrder);
        m_oppPlayer.m_oppHand = m_myHand;
        m_oppPlayer.m_myInfo = opponentInfo;
        m_oppPlayer.m_myInfo.UpdateCharacterStats(m_characters[deckID]);
        m_oppPlayer.UpdateCharStats();

        if (GameStateManager.m_instance != null)
            GameStateManager.m_instance.SetGameOver(false);

        if (HudManager.Instance.Controls != null)
            HudManager.Instance.Controls.HideActionButton();
    }

    [Command]
    public void CmdPlayerIsReady()
    {
        RpcPlayerIsReady();
    }

    [ClientRpc]
    public void RpcPlayerIsReady()
    {
        MouseControls.AddPlayerReady();
    }

    public bool HasReadiedForRound => m_localRoundReady;

    public void ReadyForRound()
    {
        if (m_localRoundReady)
            return;

        m_localRoundReady = true;
        CmdReadyForRound();
    }

    [Command]
    public void CmdReadyForRound()
    {
        if (m_readiedForRound || GameStateManager.m_instance == null)
            return;

        m_readiedForRound = true;

        PlayerManagerScript opponent = GameStateManager.m_instance.FindOpponent(this);
        if (opponent != null && opponent.m_readiedForRound)
            RpcBeginRound();
    }

    [ClientRpc]
    public void RpcBeginRound()
    {
        if (GameStateManager.m_instance == null || GameStateManager.m_instance.GetCurrPhase() == GameStateManager.RoundPhase.RoundMid)
            return;

        GameStateManager.m_instance.SetCurrPhase(GameStateManager.RoundPhase.RoundMid);

        if (NetworkClient.localPlayer == null)
            return;

        PlayerManagerScript local = NetworkClient.localPlayer.GetComponent<PlayerManagerScript>();
        if (local == null)
            return;

        if (HudManager.Instance != null && HudManager.Instance.Controls != null)
            HudManager.Instance.Controls.HideActionButton();

        local.EndHandLimit();

        PlayerManagerScript attacker = GameStateManager.m_instance.GetAttackingPlayer();

        if (HudManager.Instance != null && HudManager.Instance.BellAnimator != null)
            HudManager.Instance.BellAnimator.PlayAnimation();

        if (MusicManager.m_instance != null)
            MusicManager.m_instance.PlayFight();

        GameStateManager.m_instance.GivePriority(attacker);
    }

    private void UpdateCharStats()
    {
        for(int i = 0; i < 3; i++)
        {
            m_health[i] = m_characters[m_deckID].m_health[i];
        }

        m_maxDaze = m_characters[m_deckID].m_dazeVal;
        m_maxStar = m_characters[m_deckID].m_starVal;
    }

    public void TakeDamage(int amount)
    {
        m_health[m_currHealthIndex] -= amount;

        if (amount > 0.0f)
        {
            m_myInfo.Animator.PlayUnblockedPunch(m_health[m_currHealthIndex]);
        }

        if (m_health[m_currHealthIndex] <= 0)
        {
            m_health[m_currHealthIndex] = 0;

            bool isThirdKnockdown = m_currHealthIndex >= m_health.Length - 1;
            bool isDazedKO = m_isDazed || m_currDaze >= m_maxDaze;

            // Dazed knockdown (KO) or final health bank (TKO on 3rd knockdown).
            if (isDazedKO || isThirdKnockdown)
                BeginKnockout(isThirdKnockdown);
            else
                BeginKnockdown();
        }
    }

    private void BeginKnockout(bool isTKO)
    {
        if (m_myInfo != null)
        {
            m_myInfo.UpdateHealth(0);
            if (m_myInfo.Animator != null)
                m_myInfo.Animator.PlayKnockout();
        }

        if (GameStateManager.m_instance != null)
            GameStateManager.m_instance.TriggerGameOver(this, isTKO);
    }

    private void BeginKnockdown()
    {
        if (m_myInfo != null && m_myInfo.Animator != null)
            m_myInfo.Animator.PlayKnockdown();

        m_currHealthIndex++;
        if (m_myInfo != null)
            m_myInfo.UpdateHealth(m_health[m_currHealthIndex]);

        ClearDazeState();
        ResetDaze();

        if (GameStateManager.m_instance != null)
            GameStateManager.m_instance.BeginKnockdownRound(this);

        if (isServer)
            RpcSetKnockdownCount(UnityEngine.Random.Range(3, 10));
    }

    [ClientRpc]
    private void RpcSetKnockdownCount(int count)
    {
        if (GameStateManager.m_instance != null)
            GameStateManager.m_instance.SetKnockdownCountdownTarget(count);
    }

    public void ArmNextStrikeUndodgeable()
    {
        m_nextStrikeUndodgeable = true;
    }

    public bool ConsumeNextStrikeUndodgeable()
    {
        if (!m_nextStrikeUndodgeable)
            return false;

        m_nextStrikeUndodgeable = false;
        return true;
    }

    public void DrawOneCard()
    {
        if (m_myDeck != null)
            m_myDeck.DrawTopCardIntoHand();
    }

    public void PrepareForNewRound(bool enableDraw = true)
    {
        m_readiedForRound = false;
        m_localRoundReady = false;
        m_drawnThisRound = 0;
        m_roundDrawComplete = false;
        m_spentStar = false;
        m_nextStrikeUndodgeable = false;
        ClearPileChoice();
        SetCanPlayCards(false);
        SetAllUnplayable();
        SetCanDraw(enableDraw);

        if (isOwned && HudManager.Instance != null && HudManager.Instance.Controls != null)
            HudManager.Instance.Controls.HideActionButton();
    }

    public void EnableRoundDraw()
    {
        m_drawnThisRound = 0;
        m_roundDrawComplete = false;
        SetCanDraw(true);
    }

    public bool HasFinishedRoundDraw => m_roundDrawComplete;

    public void CompleteRoundDraw()
    {
        m_roundDrawComplete = true;
        m_drawnThisRound = 7;
        SetCanDraw(false);
    }

    public bool IsReadyToConfirmRound()
    {
        return m_roundDrawComplete
            && !m_localRoundReady
            && GetHandCardCount() == 7
            && !IsHoldingACard();
    }

    public void RefreshHandChoiceOutlines()
    {
        if (CanDiscard() || CanReturn())
            RefreshChoiceCards();
    }

    public void BlockDamage()
    {
        m_myInfo.Animator.PlayBlockedPunch();
    }

    public void DodgeDamage()
    {
        m_myInfo.Animator.PlayDodge();
    }

    public void Taunt()
    {
        m_myInfo.Animator.PlayTaunt();
    }

    public void GainHealth(int amount)
    {
        m_health[m_currHealthIndex] += amount;
        m_health[m_currHealthIndex] = Math.Min(m_health[m_currHealthIndex],m_characters[m_deckID].m_health[m_currHealthIndex]);

        if (amount > 0.0f)
        {
            m_myInfo.Animator.PlayHealthGain(m_health[m_currHealthIndex]);
        }
    }

    public void ShuffleDiscardIntoDeck()
    {
        if (m_myDeck == null || m_myDiscard == null)
            return;

        List<CardInfo> discarded = m_myDiscard.CopyPile();
        if (discarded.Count == 0)
            return;

        List<CardInfo> combined = new List<CardInfo>(m_myDeck.GetDeckList());
        combined.AddRange(discarded);

        for (int n = combined.Count; n > 1; n--)
        {
            int k = UnityEngine.Random.Range(0, n);
            CardInfo value = combined[k];
            combined[k] = combined[n - 1];
            combined[n - 1] = value;
        }

        int[] order = new int[combined.Count];
        for (int i = 0; i < combined.Count; i++)
            order[i] = combined[i] != null ? (int)combined[i].id : 0;

        m_myDiscard.ClearPile();
        m_myDeck.SetDeckOrder(order);

        if (isOwned)
            CmdSyncDeckAfterShuffle(order);
    }

    [Command]
    private void CmdSyncDeckAfterShuffle(int[] order)
    {
        RpcSyncDeckAfterShuffle(order);
    }

    [ClientRpc]
    private void RpcSyncDeckAfterShuffle(int[] order)
    {
        if (isOwned)
            return;

        if (m_myDiscard != null)
            m_myDiscard.ClearPile();
        if (m_myDeck != null)
            m_myDeck.SetDeckOrder(order);
    }

    private static int[] BuildShuffledOrder(List<CardInfo> list)
    {
        if (list == null || list.Count == 0)
            return Array.Empty<int>();

        int[] order = new int[list.Count];
        for (int i = 0; i < list.Count; i++)
            order[i] = list[i] != null ? (int)list[i].id : 0;

        for (int n = order.Length; n > 1; n--)
        {
            int k = UnityEngine.Random.Range(0, n);
            int value = order[k];
            order[k] = order[n - 1];
            order[n - 1] = value;
        }

        return order;
    }

    public void AddDaze(int amount, bool deferDazedState = false)
    {
        if (amount <= 0 || m_maxDaze <= 0)
            return;

        m_currDaze = Math.Min(m_currDaze + amount, m_maxDaze);

        if (m_myInfo != null)
            m_myInfo.UpdateDazeCurr(m_currDaze);

        if (!deferDazedState)
            CommitDazeIfFull();
    }

    public void CommitDazeIfFull()
    {
        if (m_maxDaze <= 0 || m_currDaze < m_maxDaze)
            return;

        m_currDaze = 0;
        m_isDazed = true;
        if (m_myInfo != null)
        {
            m_myInfo.Animator.SetDazeStars(true);
            m_myInfo.UpdateDazeCurr(m_currDaze);
        }
    }

    public void ClearDazeState()
    {
        if (!m_isDazed)
            return;

        m_isDazed = false;
        if (m_myInfo != null)
            m_myInfo.Animator.SetDazeStars(false);
    }

    public void RemoveDaze(int amount)
    {
        m_currDaze -= amount;

        m_currDaze = Math.Max(m_currDaze,0);

        m_myInfo.UpdateDazeCurr(m_currDaze);
    }

    public void ResetDaze()
    {
        m_currDaze = 0;
        m_myInfo.UpdateDazeCurr(m_currDaze);
    }

    [Command]
    public void CmdSetAsAttacker()
    {
        GameStateManager.m_instance.SetAttackingPlayer(this);
        RpcSetAsAttacker();
    }

    [ClientRpc]
    public void RpcSetAsAttacker()
    {
        GameStateManager.m_instance.SetAttackingPlayer(this);
    }

    [Command]
    public void CmdSetAsDefender()
    {
        GameStateManager.m_instance.SetDefendingPlayer(this);
        RpcSetAsDefender();
    }

    [ClientRpc]
    public void RpcSetAsDefender()
    {
        GameStateManager.m_instance.SetDefendingPlayer(this);
    }

    public DiscardPile GetDiscardPile()
    {
        return m_myDiscard;
    }

    public DiscardPile GetOppDiscardPile()
    {
        return m_oppDiscard;
    }

    public bool CanDiscard()
    {
        return m_pileChoice == PileChoice.HandLimit || m_pileChoice == PileChoice.DiscardOne;
    }

    public bool CanReturn()
    {
        return m_pileChoice == PileChoice.HandLimit || m_pileChoice == PileChoice.ReturnOne;
    }

    public bool IsInHandLimit()
    {
        return m_pileChoice == PileChoice.HandLimit;
    }

    public bool HasMandatoryChoice()
    {
        return m_mandatoryChoice;
    }

    public bool IsPendingDiscardCost(CardInstance card)
    {
        return card != null && card == m_pendingDiscardCost;
    }

    public void BeginHandLimit()
    {
        if (m_pileChoice == PileChoice.HandLimit)
            return;
        if (m_pileChoice != PileChoice.None)
            return;

        m_pileChoice = PileChoice.HandLimit;
        m_filterColor = false;
        m_mandatoryChoice = false;
        RefreshPileOutline();
        RefreshChoiceCards();
    }

    public void EndHandLimit()
    {
        if (m_pileChoice != PileChoice.HandLimit)
            return;

        ClearPileChoice();
    }

    public void BeginDiscardOne(CardColor color)
    {
        m_pileChoice = PileChoice.DiscardOne;
        m_filterColor = true;
        m_requiredColor = color;
        m_mandatoryChoice = true;
        m_pendingDiscardCost = null;
        RefreshPileOutline();
        RefreshChoiceCards();
    }

    public void BeginDiscardCost(CardInstance card)
    {
        if (card == null || m_mandatoryChoice)
            return;
        if (GameStateManager.m_instance != null && GameStateManager.m_instance.HasPendingChoice())
            return;

        m_pendingDiscardCost = card;
        m_pileChoice = PileChoice.DiscardOne;
        m_filterColor = false;
        m_mandatoryChoice = false;
        SetCanPlayCards(false);
        SetAllUnplayable();
        if (GameStateManager.m_instance != null)
            GameStateManager.m_instance.DisablePassButton();
        RefreshPileOutline();
        RefreshChoiceCards();
    }

    public void BeginReturnOne(CardColor color)
    {
        m_pileChoice = PileChoice.ReturnOne;
        m_filterColor = true;
        m_requiredColor = color;
        m_mandatoryChoice = true;
        RefreshPileOutline();
        RefreshChoiceCards();
    }

    public void CancelDiscardCost()
    {
        if (m_pendingDiscardCost == null)
            return;

        CardInstance pending = m_pendingDiscardCost;
        m_pendingDiscardCost = null;

        if (GameStateManager.m_instance != null
            && GameStateManager.m_instance.GetComboParent() == pending
            && GameStateManager.m_instance.HasActiveCombo())
        {
            GameStateManager.m_instance.FinishCombo();
        }

        pending.gameObject.SetActive(true);
        CmdReturnPlayedCardToHand(pending.gameObject);

        if (WasStarSpent())
            UnspendStar();

        if (m_pileChoice == PileChoice.DiscardOne && !m_mandatoryChoice)
            ClearPileChoice();

        SetCanPlayCards(true);
        UpdatePlayable();
    }

    public bool AcceptsDiscard(CardInstance card)
    {
        if (!CanDiscard() || card == null || card.Card == null)
            return false;
        if (card == m_pendingDiscardCost)
            return false;
        if (m_filterColor && card.Color != m_requiredColor)
            return false;
        return true;
    }

    public bool AcceptsReturn(CardInstance card)
    {
        if (!CanReturn() || card == null || card.Card == null)
            return false;
        if (m_filterColor && card.Color != m_requiredColor)
            return false;
        return true;
    }

    public bool HandHasColor(CardColor color)
    {
        return CardsInHand(color).Count > 0;
    }

    public void DiscardRandomFromOpponent(CardColor color)
    {
        if (m_oppPlayer == null)
            return;

        List<CardInstance> matches = m_oppPlayer.CardsInHand(color);
        if (matches.Count == 0)
            return;

        CardInstance picked = matches[UnityEngine.Random.Range(0, matches.Count)];
        CmdDiscardOpponentCard(picked.gameObject, color);
    }

    public void OnDiscardCompleted()
    {
        if (m_pendingDiscardCost != null && m_pileChoice == PileChoice.DiscardOne && !m_mandatoryChoice)
        {
            CardInstance pending = m_pendingDiscardCost;
            m_pendingDiscardCost = null;
            ClearPileChoice();
            pending.RequestPlay();
            return;
        }

        if (m_pileChoice == PileChoice.DiscardOne && m_mandatoryChoice)
        {
            ClearPileChoice();
            CmdCompleteChoice();
            return;
        }

        RefreshChoiceCards();
    }

    public void OnReturnCompleted()
    {
        if (m_pileChoice == PileChoice.ReturnOne && m_mandatoryChoice)
        {
            ClearPileChoice();
            CmdCompleteChoice();
            return;
        }

        RefreshChoiceCards();
    }

    public void ClearHeldCard()
    {
        m_myHeldCard = null;
    }

    public void ClearHeldNetId(uint netId)
    {
        if (netId == 0 || m_myHeldCard == null)
            return;

        NetworkIdentity identity = m_myHeldCard.GetComponent<NetworkIdentity>();
        if (identity != null && identity.netId == netId)
            m_myHeldCard = null;
    }

    public void PlayCardFromHand(CardInstance card)
    {
        if (card == null || card.Card == null)
            return;

        card.SetCardState(CardInstance.CardState.InPlay);
        CmdMoveCardToPlay(card.gameObject);
        card.RequestPlay();
    }

    public bool HasPendingFacingChoice()
    {
        return m_pendingFacingChoice != null;
    }

    public void BeginFacingChoice(CardInstance card)
    {
        if (card == null)
            return;

        m_pendingFacingChoice = card;
        SetCanPlayCards(false);
        SetAllUnplayable();
        if (GameStateManager.m_instance != null)
            GameStateManager.m_instance.DisablePassButton();

        SelectHeightAndSideUI ui = HudManager.Instance != null ? HudManager.Instance.SelectHeightAndSide : null;
        if (ui == null)
        {
            Debug.LogError("SelectHeightAndSideUI is missing.");
            CancelFacingChoice();
            return;
        }

        ui.DisplayUI(OnFacingChosen);
    }

    public void CancelFacingChoice()
    {
        if (m_pendingFacingChoice == null)
            return;

        CardInstance pending = m_pendingFacingChoice;
        m_pendingFacingChoice = null;

        if (HudManager.Instance != null && HudManager.Instance.SelectHeightAndSide != null)
            HudManager.Instance.SelectHeightAndSide.Hide();

        pending.gameObject.SetActive(true);
        CmdReturnPlayedCardToHand(pending.gameObject);

        if (WasStarSpent())
            UnspendStar();

        SetCanPlayCards(true);
        UpdatePlayable();
    }

    private void OnFacingChosen(CardHeight height, CardSide side)
    {
        CardInstance pending = m_pendingFacingChoice;
        m_pendingFacingChoice = null;
        if (pending == null)
            return;

        pending.CmdPlayCard(height, side);
    }

    [Command]
    public void CmdReturnPlayedCardToHand(GameObject card)
    {
        RpcReturnPlayedCardToHand(card);
    }

    [ClientRpc]
    public void RpcReturnPlayedCardToHand(GameObject card)
    {
        if (card == null || m_myHand == null)
            return;

        CardInstance instance = card.GetComponent<CardInstance>();
        if (instance == null)
            return;

        card.SetActive(true);
        instance.SetCardState(CardInstance.CardState.InHand);
        card.transform.SetParent(m_myHand.transform, false);
        card.transform.localScale = Vector3.one;
        card.transform.localRotation = Quaternion.identity;
        if (!isOwned)
            instance.FlipCard(true);
        if (m_myHeldCard == card)
            m_myHeldCard = null;
    }

    [Command]
    public void CmdDiscardOpponentCard(GameObject cardObject, CardColor color)
    {
        if (m_oppPlayer == null || m_oppPlayer.m_myDiscard == null || cardObject == null)
            return;

        CardInstance card = cardObject.GetComponent<CardInstance>();
        if (card == null || card.Card == null || card.Owner != m_oppPlayer || card.Color != color)
            return;

        m_oppPlayer.m_myDiscard.ServerDiscard(card.Card.id, cardObject);
    }

    [Command]
    public void CmdMoveCardToPlay(GameObject card)
    {
        RpcMoveCardToPlay(card);
    }

    [ClientRpc]
    public void RpcMoveCardToPlay(GameObject card)
    {
        if (card == null || m_myArea == null)
            return;

        CardInstance instance = card.GetComponent<CardInstance>();
        if (!isOwned)
            instance.FlipCard(false);

        instance.SetCardState(CardInstance.CardState.InPlay);
        card.transform.SetParent(m_myArea.transform, false);
        card.transform.localScale = Vector3.one;
        card.transform.localRotation = Quaternion.identity;
        if (m_myHeldCard == card)
            m_myHeldCard = null;
    }

    [Command]
    public void CmdCompleteChoice()
    {
        RpcCompleteChoice();
    }

    [ClientRpc]
    public void RpcCompleteChoice()
    {
        if (GameStateManager.m_instance != null)
            GameStateManager.m_instance.ResumeChoice();
    }

    private List<CardInstance> CardsInHand(CardColor color)
    {
        List<CardInstance> matches = new List<CardInstance>();
        if (m_myHand == null)
            return matches;

        foreach (CardInstance card in m_myHand.GetComponentsInChildren<CardInstance>())
        {
            if (card != null && card.Card != null && card.State == CardInstance.CardState.InHand && card.Color == color)
                matches.Add(card);
        }

        return matches;
    }

    private void ClearPileChoice()
    {
        m_pileChoice = PileChoice.None;
        m_filterColor = false;
        m_mandatoryChoice = false;
        m_pendingDiscardCost = null;
        RefreshPileOutline();
        RefreshChoiceCards();
    }

    private void RefreshChoiceCards()
    {
        if (CanDiscard())
        {
            if (m_myHand != null)
            {
                PlayerHandManager hand = m_myHand.GetComponent<PlayerHandManager>();
                if (hand != null)
                    hand.SetDiscardChoices(this);
            }
        }
        else if (CanReturn())
        {
            SetAllUnplayable();
        }
        else if (m_canPlay)
        {
            UpdatePlayable();
        }
        else
        {
            SetAllUnplayable();
        }

        if (m_myDiscard != null)
            m_myDiscard.RefreshReturnOutline();
    }

    private void RefreshPileOutline()
    {
        if (m_myDiscard != null)
        {
            if(CanDiscard())
            {
               m_myDiscard.SetOutlineColor(DiscardPile.DiscardOutline.RequiresDiscard);
            }
            else if(CanReturn())
            {
                m_myDiscard.SetOutlineColor(DiscardPile.DiscardOutline.Selectable);
            }
            else
            {
                m_myDiscard.SetOutlineColor(DiscardPile.DiscardOutline.NotSelectable);
            }
        }
    }

    public bool CanPlayCards()
    {
        if (GameStateManager.m_instance != null && GameStateManager.m_instance.IsHoldingForTurnHandoff)
            return false;

        return m_canPlay;
    }

    public bool CanDrawCards()
    {
        return m_canDraw;
    }


    public void SetCanPlayCards(bool canPlay)
    {
        m_canPlay = canPlay;
        m_myInfo.SetYellowStar();
    }

    public bool IsHoldingACard()
    {
        return m_myHeldCard;
    }

    public GameObject GetHeldCard()
    {
        return m_myHeldCard;
    }

    public int GetPlayAreaCardCount()
    {
        return m_myArea.transform.childCount;
    }

    public int GetHandCardCount()
    {
        return m_myHand != null ? m_myHand.transform.childCount : 0;
    }

    public int GetCardsDrawn()
    {
        return m_drawnThisRound;
    }

    public void SetCardsDrawn(int cardsDrawn)
    {
        m_drawnThisRound = cardsDrawn;
    }

    public void SetCanDraw(bool canDraw)
    {
        m_canDraw = canDraw;
        if (m_myDeck != null)
            m_myDeck.SetOutline(canDraw);
    }

    public Deck GetMyDeck()
    {
        return m_myDeck;
    }

    public GameObject GetMyArea()
    {
        return m_myArea;
    }

    public Deck GetOppDeck()
    {
        return m_oppDeck;
    }

    public PlayerManagerScript GetOppPlayer()
    {
        return m_oppPlayer;
    }

    public PlayerInfo GetMyInfo()
    {
        return m_myInfo;
    }

    [Command]
    public void CmdPassTheTurn()
    {
        RpcPassTheTurn();
    }

    [ClientRpc]
    public void RpcPassTheTurn()
    {
        if (m_oppPlayer == null || GameStateManager.m_instance == null)
        {
            Debug.LogError("Cannot pass the turn before both players are wired up.");
            return;
        }

        if (NetworkClient.localPlayer != null)
        {
            PlayerManagerScript local = NetworkClient.localPlayer.GetComponent<PlayerManagerScript>();
            if (local != null)
                local.CancelDiscardCost();
        }

        CardInstance lastPlayed = GameStateManager.m_instance.GetLastPlayedCard();
        bool wasAttacker = this == GameStateManager.m_instance.GetAttackingPlayer();
        bool openAttackerPass = wasAttacker
            && lastPlayed == null
            && !GameStateManager.m_instance.HasActiveCombo()
            && GameStateManager.m_instance.GetCurrPhase() == GameStateManager.RoundPhase.RoundMid;

        if (lastPlayed != null && lastPlayed.IsConstituent && GameStateManager.m_instance.HasActiveCombo())
        {
            GameStateManager.m_instance.FailCombo();
        }
        else if (lastPlayed != null)
        {
            lastPlayed.NoResponse();
        }

        if (m_spentStar)
        {
            // Passing without playing a card returns the star that was spent for it.
            AddStar(1, false);
            m_spentStar = false;
        }

        // Knockdown / KO / stalemate may have already left RoundMid — do not hand priority back.
        if (GameStateManager.m_instance.IsGameOver()
            || GameStateManager.m_instance.IsWaitingForRoundTransition
            || GameStateManager.m_instance.GetCurrPhase() != GameStateManager.RoundPhase.RoundMid)
        {
            return;
        }

        if (GameStateManager.m_instance.HasActiveCombo())
        {
            GameStateManager.m_instance.GivePriority(GameStateManager.m_instance.GetComboDefender());
            return;
        }

        if (wasAttacker)
            GameStateManager.m_instance.SwapAttackingPlayer();

        // Two open attacker passes in a row: new round after the normal attacker swap.
        if (openAttackerPass && GameStateManager.m_instance.NoteAttackerPass())
        {
            GameStateManager.m_instance.BeginPassStalemateRound();
            return;
        }

        GameStateManager.m_instance.GivePriority(GetOppPlayer());
    }

    public void UpdatePlayable()
    {
        if (m_myHand == null)
            return;

        // Dazed defender who gains attack priority: daze resets.
        if (m_isDazed && GameStateManager.m_instance != null)
        {
            CardInstance lastPlayed = GameStateManager.m_instance.GetLastPlayedCard();
            bool pendingAttack = lastPlayed != null
                && (lastPlayed.Color == CardColor.Blue || lastPlayed.Color == CardColor.Yellow);
            if (!pendingAttack)
                ClearDazeState();
        }

        PlayerHandManager hand = m_myHand.GetComponent<PlayerHandManager>();
        if (hand != null)
            hand.SetPlayableCards(this);
    }

    public void SetAllUnplayable()
    {
        if (m_myHand == null)
            return;

        PlayerHandManager hand = m_myHand.GetComponent<PlayerHandManager>();
        if (hand != null)
            hand.SetAllUnplayable();
    }

    public bool WasStarSpent()
    {
        return m_spentStar;
    }

    public void SetStarSpent(bool starSpent)
    {
        Debug.Log("Star spent set to: " + starSpent);
        m_spentStar = starSpent;
    }

    public bool SpendStar()
    {
        if(m_currStar <= 0)
        {
            MusicManager.m_instance.PlayClickError();
            return false;
        }
        
        CmdUpdateStarUse();
        return true;
    }

    public bool UnspendStar()
    {
        if (m_spentStar)
        {
            CmdUnspendStar();
            return true;
        }

        MusicManager.m_instance.PlayClickError();
        return false;
    }

    [Command]

    private void CmdUnspendStar()
    {
        RpcUnspendStar();
    }

    [ClientRpc]
    private void RpcUnspendStar()
    {
        if (m_currStar < m_maxStar)
        {
            m_currStar++;
            MusicManager.m_instance.PlayGainStar();
        }
        m_spentStar = false;
        m_myInfo.UpdateStarCurr(m_currStar);
    }

    [Command]

    private void CmdUpdateStarUse()
    {
        RpcUpdateStarUse();
    }

    [ClientRpc]
    private void RpcUpdateStarUse()
    {
        MusicManager.m_instance.PlaySpentStar();
        m_currStar--;
        m_spentStar = true;
        m_myInfo.UpdateStarCurr(m_currStar);
    }

    public void AddStar(int amount, bool animate = true)
    {
        int previous = m_currStar;
        m_currStar = Math.Clamp(m_currStar + amount, 0, m_maxStar);

        if (animate && m_currStar != previous && m_myInfo != null)
        {
            if (m_currStar > previous)
            {
                MusicManager.m_instance.PlayGainStar();
                m_myInfo.Animator.PlayStarGain();
            }
            else
            {
                MusicManager.m_instance.PlayLoseStar();
                m_myInfo.Animator.PlayStarLoss();
            }
        }

        if (m_myInfo != null)
            m_myInfo.UpdateStarCurr(m_currStar);
    }

    public bool IsDazed()
    {
        return m_isDazed;
    }

    public void SetIsDazed(bool isDazed)
    {
        m_isDazed = isDazed;
    }
}

