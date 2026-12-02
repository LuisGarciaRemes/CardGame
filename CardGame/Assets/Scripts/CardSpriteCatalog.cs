using System;
using UnityEngine;

[CreateAssetMenu(fileName = "CardSpriteCatalog", menuName = "Card Sprite Catalog")]
public class CardSpriteCatalog : ScriptableObject
{
    [Serializable]
    public struct SymbolSprite
    {
        public CardSymbol symbol;
        public Sprite sprite;
    }

    [Serializable]
    public struct StarSprite
    {
        public StarValue star;
        public Sprite sprite;
    }

    [SerializeField] private SymbolSprite[] m_symbols;
    [SerializeField] private StarSprite[] m_stars;

    public Sprite GetSymbol(CardSymbol symbol)
    {
        if (m_symbols == null)
            return null;

        for (int i = 0; i < m_symbols.Length; i++)
        {
            if (m_symbols[i].symbol == symbol)
                return m_symbols[i].sprite;
        }

        return null;
    }

    public Sprite GetStar(StarValue star)
    {
        if (m_stars == null)
            return null;

        for (int i = 0; i < m_stars.Length; i++)
        {
            if (m_stars[i].star == star)
                return m_stars[i].sprite;
        }

        return null;
    }
}
