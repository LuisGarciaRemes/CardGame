using UnityEngine;

public class BoardManager : MonoBehaviour
{
    public static BoardManager Instance { get; private set; }

    [SerializeField] private Transform m_deckParent;
    [SerializeField] private Transform m_cardParent;
    [SerializeField] private GameObject m_myHand;
    [SerializeField] private GameObject m_oppHand;
    [SerializeField] private GameObject m_myArea;
    [SerializeField] private GameObject m_oppArea;
    [SerializeField] private Vector3 m_localDeckPosition = new Vector3(347.5f, -155.0f, 0.0f);
    [SerializeField] private Vector3 m_localDiscardPosition = new Vector3(-347.5f, -155.0f, 0.0f);
    [SerializeField] private Vector3 m_opponentDeckPosition = new Vector3(-347.5f, 155.0f, 0.0f);
    [SerializeField] private Vector3 m_opponentDiscardPosition = new Vector3(347.5f, 155.0f, 0.0f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("More than one BoardManager is in the scene.");
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public Transform DeckParent => Activate(m_deckParent);
    public Transform CardParent => Activate(m_cardParent);
    public GameObject MyHand => Activate(m_myHand);
    public GameObject OppHand => Activate(m_oppHand);
    public GameObject MyArea => Activate(m_myArea);
    public GameObject OppArea => Activate(m_oppArea);
    public Vector3 LocalDeckPosition => m_localDeckPosition;
    public Vector3 LocalDiscardPosition => m_localDiscardPosition;
    public Vector3 OpponentDeckPosition => m_opponentDeckPosition;
    public Vector3 OpponentDiscardPosition => m_opponentDiscardPosition;

    public static T Activate<T>(T component) where T : Component
    {
        if (component == null)
            return null;

        Activate(component.gameObject);
        return component;
    }

    public static GameObject Activate(GameObject obj)
    {
        if (obj == null || obj.activeInHierarchy)
            return obj;

        GameObject root = obj.transform.root.gameObject;
        if (!root.activeSelf)
            root.SetActive(true);
        if (!obj.activeSelf)
            obj.SetActive(true);
        return obj;
    }
}
