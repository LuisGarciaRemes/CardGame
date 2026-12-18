using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MouseControls : MonoBehaviour
{
    private GameZone currZone = GameZone.Null;
    [SerializeField] private Vector2 PlayZonePos;
    [SerializeField] private Vector2 PlayZoneDim;
    [SerializeField] private Vector2 DiscardZonePos;
    [SerializeField] private Vector2 DiscardZoneDim;
    [SerializeField] private Vector2 DeckZonePos;
    [SerializeField] private Vector2 DeckZoneDim;
    [SerializeField] private Vector2 OppDiscardZonePos;
    [SerializeField] private Vector2 OppDiscardZoneDim;
    private PlayerManagerScript m_player;
    [SerializeField] private Button ReadyButton;
    [SerializeField] private Button PassButton;
    [SerializeField] private GameObject WaitingForOpponentUI;
    private static int playersReady = 0;

    public enum GameZone { Hand, MyDiscard, OppDiscard, Deck, Play, Null };

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Confined;

        if (ReadyButton != null)
            ReadyButton.onClick.AddListener(OnReadyClicked);

        if (PassButton != null)
            PassButton.onClick.AddListener(OnPassClicked);
    }

    private void OnDestroy()
    {
        if (ReadyButton != null)
            ReadyButton.onClick.RemoveListener(OnReadyClicked);

        if (PassButton != null)
            PassButton.onClick.RemoveListener(OnPassClicked);
    }

    public void OnReadyClicked()
    {
        if (ReadyButton == null || m_player == null || GameStateManager.m_instance == null)
            return;

        if (CountPlayers() == 2 && GameStateManager.m_instance.IsGameOver())
        {
            MusicManager.m_instance.PlayClick();
            m_player.ReadyForRematch();
            return;
        }

        if (!GameStateManager.m_instance.IsGameOver()
            && GameStateManager.m_instance.GetCurrPhase() == GameStateManager.RoundPhase.RoundStart
            && m_player.IsReadyToConfirmRound())
        {
            MusicManager.m_instance.PlayClick();
            m_player.ReadyForRound();
        }
    }

    public void OnPassClicked()
    {
        if (PassButton == null || m_player == null || GameStateManager.m_instance == null)
            return;

        if (m_player.HasMandatoryChoice() || GameStateManager.m_instance.IsHoldingForTurnHandoff)
        {
            MusicManager.m_instance.PlayClickError();
            return;
        }

        MusicManager.m_instance.PlayClick();
        DisablePassButton();
        m_player.CancelDiscardCost();
    
        if(m_player == GameStateManager.m_instance.GetDefendingPlayer())
        {
            m_player.DrawOneCard();
        }

        m_player.CmdPassTheTurn();
    }

    private void Update()
    {
        if (m_player == null)
            return;

        UpdateMatchButtons();

        if (playersReady >= 2)
        {
            m_player.SetCanDraw(true);
            playersReady = 0;
        }

        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition
        };

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, results);

        ClickableInterface c = null;

        if (PointerOver(m_player.GetMyArea() != null ? m_player.GetMyArea().transform : null))
        {
            currZone = GameZone.Play;
        }
        else if (PointerOver(m_player.GetDiscardPile()))
        {
            if (Input.GetAxis("Mouse ScrollWheel") > 0f)
                m_player.GetDiscardPile().DisplayNext();
            else if (Input.GetAxis("Mouse ScrollWheel") < 0f)
                m_player.GetDiscardPile().DisplayPrevious();
            currZone = GameZone.MyDiscard;
        }
        else if (PointerOver(m_player.GetOppDiscardPile()))
        {
            if (Input.GetAxis("Mouse ScrollWheel") > 0f)
                m_player.GetOppDiscardPile().DisplayNext();
            else if (Input.GetAxis("Mouse ScrollWheel") < 0f)
                m_player.GetOppDiscardPile().DisplayPrevious();
            currZone = GameZone.OppDiscard;
        }
        else if (PointerOver(m_player.GetMyDeck()))
        {
            currZone = GameZone.Deck;
        }
        else
        {
            currZone = GameZone.Null;
        }

        foreach (RaycastResult r in results)
        {
            c = r.gameObject.GetComponentInParent<ClickableInterface>();
            if (c != null)
            {
                c.OnHighlighted();
                break;
            }

            m_player.HideHighlightedCard();
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (c != null)
            {
                c.OnClick(currZone);
            }
            else if (currZone == GameZone.Deck
                && m_player.CanDrawCards()
                && (GameStateManager.m_instance == null
                    || GameStateManager.m_instance.GetCurrPhase() == GameStateManager.RoundPhase.RoundStart))
            {
                m_player.GetMyDeck().DrawTopCard();
            }
        }
        else if (Input.GetMouseButtonUp(0))
        {
            if (m_player.IsHoldingACard())
            {
                if (c == null)
                    c = m_player.GetHeldCard().GetComponent<ClickableInterface>();

                c.OnRelease(currZone);
            }
        }

        if (m_player.IsHoldingACard())
            m_player.GetHeldCard().transform.position = pointerData.position;
    }

    private void UpdateMatchButtons()
    {
        if (CountPlayers() < 2)
        {
            ShowWaitingForOpponent();
            SetReadyButtonActive(false);
            return;
        }

        HideWaitingForOpponent();

        if (GameStateManager.m_instance != null && GameStateManager.m_instance.IsGameOver())
        {
            if (m_player.IsWaitingForRematch)
            {
                ShowWaitingForOpponent();
                SetReadyButtonActive(false);
            }
            else
            {
                HideWaitingForOpponent();
                SetReadyButtonActive(true);
            }
            return;
        }

        if (GameStateManager.m_instance == null)
            return;

        if (GameStateManager.m_instance.GetCurrPhase() == GameStateManager.RoundPhase.RoundStart)
        {
            // Round-start is draw / discard / ready only — never keep Pass up from the prior turn.
            DisablePassButton();

            if (GameStateManager.m_instance.IsWaitingForRoundTransition)
            {
                SetReadyButtonActive(false);
                HideWaitingForOpponent();
                return;
            }

            if (m_player.HasReadiedForRound)
            {
                ShowWaitingForOpponent();
                SetReadyButtonActive(false);
                return;
            }

            HideWaitingForOpponent();
            SetReadyButtonActive(false);

            // Wait until the full new 7 are drawn before hand-limit discard or ready.
            if (!m_player.HasFinishedRoundDraw)
            {
                m_player.EndHandLimit();
                return;
            }

            // Don't evaluate ready / hand-limit while a drawn card is still on the cursor.
            if (m_player.IsHoldingACard())
            {
                if (m_player.IsInHandLimit() || m_player.GetHandCardCount() > 7)
                    m_player.BeginHandLimit();
                return;
            }

            if (m_player.GetHandCardCount() > 7)
            {
                m_player.BeginHandLimit();
                return;
            }

            if (m_player.IsReadyToConfirmRound())
            {
                m_player.EndHandLimit();
                SetReadyButtonActive(true);
            }

            return;
        }

        SetReadyButtonActive(false);
    }

    public void SetPlayer(PlayerManagerScript i_player)
    {
        m_player = i_player;
    }

    public void ResetForNewMatch()
    {
        m_player = null;
        playersReady = 0;
        DisablePassButton();
        SetReadyButtonActive(false);
        ShowWaitingForOpponent();
    }

    public void ShowWaitingForOpponent()
    {
        if (WaitingForOpponentUI != null)
            WaitingForOpponentUI.SetActive(true);
    }

    public void HideWaitingForOpponent()
    {
        if (WaitingForOpponentUI != null)
            WaitingForOpponentUI.SetActive(false);
    }

    public void HideActionButton()
    {
        SetReadyButtonActive(false);
        DisablePassButton();
        HideWaitingForOpponent();
    }

    public void EnablePassButton()
    {
        if (PassButton != null)
            PassButton.gameObject.SetActive(true);
    }

    public void DisablePassButton()
    {
        if (PassButton != null)
            PassButton.gameObject.SetActive(false);
    }

    private void SetReadyButtonActive(bool active)
    {
        if (ReadyButton != null)
            ReadyButton.gameObject.SetActive(active);
    }

    static int CountPlayers()
    {
        return GameStateManager.m_instance != null ? GameStateManager.m_instance.PlayerCount : 0;
    }

    public static void ResetReadyCount()
    {
        playersReady = 0;
    }

    static public void AddPlayerReady()
    {
        playersReady++;
    }

    public void CallSpendStar()
    {
        if (!m_player.CanPlayCards())
        {
            MusicManager.m_instance.PlayClickError();
            return;
        }

        if (m_player.WasStarSpent())
        {
            if (m_player.UnspendStar())
                m_player.GetMyInfo().SetYellowStar();
        }
        else
        {
            if (m_player.SpendStar())
                m_player.GetMyInfo().SetGreyStar();
        }
    }

    static bool PointerOver(Component target)
    {
        if (target == null)
            return false;

        RectTransform rect = target.GetComponent<RectTransform>();
        if (rect == null)
            return false;

        Canvas canvas = rect.GetComponentInParent<Canvas>();
        Camera eventCamera = null;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            eventCamera = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;

        return RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition, eventCamera);
    }
}
