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
    [SerializeField] private Button button;
    private static int playersReady = 0;

    public enum GameZone { Hand, MyDiscard, OppDiscard, Deck, Play, Null };

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Confined;
    }

    public void ReadyUp()
    {
        if (button == null || m_player == null || GameStateManager.m_instance == null)
            return;

        if (button.GetComponentInChildren<Text>().text == "Pass")
        {
            if (m_player.HasMandatoryChoice())
            {
                MusicManager.m_instance.PlayClickError();
                return;
            }

            MusicManager.m_instance.PlayClick();
            button.gameObject.SetActive(false);
            m_player.CancelDiscardCost();
            m_player.CmdPassTheTurn();
        }
        else if (CountPlayers() == 2 && m_player && GameStateManager.m_instance.IsGameOver())
        {
            m_player.CmdSetOpposingReferences();
            MusicManager.m_instance.PlayClick();
        }
        else if(!GameStateManager.m_instance.IsGameOver() && m_player.GetHandCardCount() == 7 && !m_player.HasReadiedForRound)
        {
            MusicManager.m_instance.PlayClick();
            m_player.ReadyForRound();
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (m_player && button != null)
        {

        int count = m_player.GetHandCardCount();

        if (CountPlayers() < 2)
        {
            ShowWaitingForOpponent();
        }
        else if (!button.interactable && GameStateManager.m_instance != null && GameStateManager.m_instance.IsGameOver())
        {
            ShowPressable("Ready Up");
        }
        else if(CountPlayers() == 2 && count >= 7 && GameStateManager.m_instance != null && GameStateManager.m_instance.GetCurrPhase() == GameStateManager.RoundPhase.RoundStart)
        {
            if (m_player.HasReadiedForRound)
            {
                ShowWaitingForOpponent();
            }
            else if (count > 7 || (m_player.IsInHandLimit() && m_player.IsHoldingACard()))
            {
                button.gameObject.SetActive(false);
                m_player.BeginHandLimit();
            }
            else
            {
                m_player.EndHandLimit();
                ShowPressable("Ready Up");
            }
        }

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
                {
                    m_player.GetDiscardPile().DisplayNext();
                }
                else if (Input.GetAxis("Mouse ScrollWheel") < 0f)
                {
                    m_player.GetDiscardPile().DisplayPrevious();
                }
                currZone = GameZone.MyDiscard;
            }
            else if (PointerOver(m_player.GetOppDiscardPile()))
            {             
                if (Input.GetAxis("Mouse ScrollWheel") > 0f)
                {
                    m_player.GetOppDiscardPile().DisplayNext();
                }
                else if (Input.GetAxis("Mouse ScrollWheel") < 0f)
                {
                    m_player.GetOppDiscardPile().DisplayPrevious();
                }
               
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
                else
                {
                    m_player.HideHighlightedCard();
                }
            }

            if (Input.GetMouseButtonDown(0))
            {
                if (c != null)
                {
                    c.OnClick(currZone);
                }
                else if (currZone == GameZone.Deck && m_player.CanDrawCards())
                {
                    m_player.GetMyDeck().DrawTopCard();
                }
            }
            else if (Input.GetMouseButtonUp(0))
            {
                if (m_player.IsHoldingACard())
                {
                    if (c == null)
                    {
                        c = m_player.GetHeldCard().GetComponent<ClickableInterface>();
                    }

                    c.OnRelease(currZone);
                }
            }

            if (m_player.IsHoldingACard())
            {
                m_player.GetHeldCard().transform.position = pointerData.position;
            }
        }
    }

    public void SetPlayer(PlayerManagerScript i_player)
    {
        m_player = i_player;
    }

    public void ResetForNewMatch()
    {
        m_player = null;
        playersReady = 0;

        if (button == null)
            return;

        ShowWaitingForOpponent();
    }

    public void ShowWaitingForOpponent()
    {
        if (button == null)
            return;

        Text label = button.GetComponentInChildren<Text>();
        if (label != null)
            label.text = "Waiting For Opponent...";

        button.interactable = false;
        button.gameObject.SetActive(true);
    }

    public void ShowPressable(string label)
    {
        if (button == null)
            return;

        Text text = button.GetComponentInChildren<Text>();
        if (text != null)
            text.text = label;

        button.interactable = true;
        if (button.targetGraphic != null)
        {
            Color color = button.targetGraphic.color;
            color.a = 1f;
            button.targetGraphic.color = color;
        }

        button.gameObject.SetActive(true);
    }

    public void HideActionButton()
    {
        if (button != null)
            button.gameObject.SetActive(false);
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

    public void EnablePassButton()
    {
        ShowPressable("Pass");
    }

    public void DisablePassButton()
    {
        button.GetComponentInChildren<Text>().text = "Pass";
        button.gameObject.SetActive(false);
    }

    public void CallSpendStar()
    {
        if (!m_player.CanPlayCards())
        {
            MusicManager.m_instance.PlayClickError();
            return;
        }

        if(m_player.WasStarSpent())
        {
            if(m_player.UnspendStar())
                m_player.GetMyInfo().SetYellowStar();
        }
        else
        {
            if(m_player.SpendStar())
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
