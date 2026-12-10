using UnityEngine;

public class HudManager : MonoBehaviour
{
    public static HudManager Instance { get; private set; }

    [SerializeField] private PlayerInfo m_playerInfo;
    [SerializeField] private PlayerInfo m_opponentInfo;
    [SerializeField] private CardUI m_highlightedCard;
    [SerializeField] private CharSelect m_characterSelect;
    [SerializeField] private MouseControls m_controls;
    [SerializeField] private SelectHeightAndSideUI m_selectHeightAndSideUI;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("More than one HudManager is in the scene.");
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public PlayerInfo PlayerInfo => BoardManager.Activate(m_playerInfo);
    public PlayerInfo OpponentInfo => BoardManager.Activate(m_opponentInfo);
    public CardUI HighlightedCard => BoardManager.Activate(m_highlightedCard);
    public CharSelect CharacterSelect => m_characterSelect;
    public MouseControls Controls => m_controls;
    public SelectHeightAndSideUI SelectHeightAndSide => m_selectHeightAndSideUI;

    public void PrepareForNewMatch(bool clearSpawnedPieces)
    {
        if (clearSpawnedPieces && BoardManager.Instance != null)
            BoardManager.Instance.ClearSpawnedPieces();

        if (m_playerInfo != null)
            m_playerInfo.ResetMatchView();

        if (m_opponentInfo != null)
            m_opponentInfo.ResetMatchView();

        if (m_highlightedCard != null)
            m_highlightedCard.gameObject.SetActive(false);

        if (m_selectHeightAndSideUI != null)
            m_selectHeightAndSideUI.Hide();

        SetCharacterSelectVisible(true);

        if (m_controls != null)
            m_controls.ResetForNewMatch();

        if (GameStateManager.m_instance != null)
            GameStateManager.m_instance.ResetMatch();

        if (BoardManager.Instance != null)
            BoardManager.Instance.HideBoard();
    }

    public void SetCharacterSelectVisible(bool visible)
    {
        if (m_characterSelect == null)
            return;

        if (m_characterSelect.gameObject.activeSelf != visible)
            m_characterSelect.gameObject.SetActive(visible);
    }
}
