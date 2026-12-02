using System.Collections.Generic;
using UnityEngine;

public class CardLibrary : MonoBehaviour
{
    public static CardLibrary Instance { get; private set; }

    [SerializeField] private CardInfo[] m_cards;
    private readonly Dictionary<CardId, CardInfo> m_lookup = new Dictionary<CardId, CardInfo>();

    private void Awake()
    {
        Instance = this;
        m_lookup.Clear();

        if (m_cards == null)
            return;

        for (int i = 0; i < m_cards.Length; i++)
        {
            if (m_cards[i] != null)
                m_lookup[m_cards[i].id] = m_cards[i];
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public static CardInfo Get(CardId id)
    {
        if (Instance != null && Instance.m_lookup.TryGetValue(id, out CardInfo card))
            return card;

        Debug.LogError("Card library is missing " + id + ".");
        return null;
    }
}
