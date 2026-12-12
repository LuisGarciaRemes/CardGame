using System.Collections.Generic;
using UnityEngine;

public enum CardType { Strike, Technique, Combo}
public enum StarValue { None, Gray, Yellow, Red }
public enum CardColor { Red, Blue, Yellow }
public enum CardSide { Left, Right, None, Any}
public enum CardHeight { Low, High, None, Any}
public enum ResponseType { None, Block, Dodge, Counter }

public enum CardSymbol
{
    BlueHighAny,
    BlueLowAny,
    BlueNoneAny,
    BlueHighRight,
    BlueLowRight,
    BlueLowLeft,
    BlueHighLeft,
    RedAnyAny,
    YellowAnyAny,
    YellowRandom,
    BlueChoose,
    RedLowNone,
    RedHighNone,
    RedNoneRight,
    RedNoneLeft,
    BlueNoneLeft,
    BlueNoneRight,
    YellowChoose,
    BlueRandom,
    YellowHighLeft,
    YellowHighRight,
    YellowLowLeft,
    YellowLowRight,
    BlueHighNone,
    BlueLowNone,
    None,
}

public enum CardId
{
    None,
    BearHug,
    BellyBump,
    BlockHigh,
    BlockLow,
    ChocoBar,
    DodgeLeft,
    DodgeRight,
    Duck,
    FakeOut,
    GrizzlySwipes,
    JabHighLeft,
    JabHighRight,
    JabLowLeft,
    JabLowRight,
    JoltHaymaker,
    KodiakSmash,
    PsychUp,
    RisingUppercut,
    SlipCounter,
    SquirrelCounter,
    StraightLunge,
    Taunt,
    GrizzlySwipeLeft,
    GrizzlySwipeRight,
}

public static class CardSymbolRules
{
    public static void Describe(CardSymbol symbol, out CardColor color, out CardHeight height, out CardSide side)
    {
        switch (symbol)
        {
            case CardSymbol.BlueHighAny:
                color = CardColor.Blue;
                height = CardHeight.High;
                side = CardSide.Any;
                break;
            case CardSymbol.BlueLowAny:
                color = CardColor.Blue;
                height = CardHeight.Low;
                side = CardSide.Any;
                break;
            case CardSymbol.BlueNoneAny:
                color = CardColor.Blue;
                height = CardHeight.None;
                side = CardSide.Any;
                break;
            case CardSymbol.BlueHighRight:
                color = CardColor.Blue;
                height = CardHeight.High;
                side = CardSide.Right;
                break;
            case CardSymbol.BlueLowRight:
                color = CardColor.Blue;
                height = CardHeight.Low;
                side = CardSide.Right;
                break;
            case CardSymbol.BlueLowLeft:
                color = CardColor.Blue;
                height = CardHeight.Low;
                side = CardSide.Left;
                break;
            case CardSymbol.BlueHighLeft:
                color = CardColor.Blue;
                height = CardHeight.High;
                side = CardSide.Left;
                break;
            case CardSymbol.RedAnyAny:
                color = CardColor.Red;
                height = CardHeight.Any;
                side = CardSide.Any;
                break;
            case CardSymbol.YellowAnyAny:
                color = CardColor.Yellow;
                height = CardHeight.Any;
                side = CardSide.Any;
                break;
            case CardSymbol.YellowRandom:
                color = CardColor.Yellow;
                height = CardHeight.None;
                side = CardSide.None;
                break;
            case CardSymbol.BlueChoose:
                color = CardColor.Blue;
                height = CardHeight.None;
                side = CardSide.None;
                break;
            case CardSymbol.RedLowNone:
                color = CardColor.Red;
                height = CardHeight.Low;
                side = CardSide.None;
                break;
            case CardSymbol.RedHighNone:
                color = CardColor.Red;
                height = CardHeight.High;
                side = CardSide.None;
                break;
            case CardSymbol.RedNoneRight:
                color = CardColor.Red;
                height = CardHeight.None;
                side = CardSide.Right;
                break;
            case CardSymbol.RedNoneLeft:
                color = CardColor.Red;
                height = CardHeight.None;
                side = CardSide.Left;
                break;
            case CardSymbol.BlueNoneLeft:
                color = CardColor.Blue;
                height = CardHeight.None;
                side = CardSide.Left;
                break;
            case CardSymbol.BlueNoneRight:
                color = CardColor.Blue;
                height = CardHeight.None;
                side = CardSide.Right;
                break;
            case CardSymbol.YellowChoose:
                color = CardColor.Yellow;
                height = CardHeight.None;
                side = CardSide.None;
                break;
            case CardSymbol.BlueRandom:
                color = CardColor.Blue;
                height = CardHeight.None;
                side = CardSide.None;
                break;
            case CardSymbol.YellowHighLeft:
                color = CardColor.Yellow;
                height = CardHeight.High;
                side = CardSide.Left;
                break;
            case CardSymbol.YellowHighRight:
                color = CardColor.Yellow;
                height = CardHeight.High;
                side = CardSide.Right;
                break;
            case CardSymbol.YellowLowLeft:
                color = CardColor.Yellow;
                height = CardHeight.Low;
                side = CardSide.Left;
                break;
            case CardSymbol.YellowLowRight:
                color = CardColor.Yellow;
                height = CardHeight.Low;
                side = CardSide.Right;
                break;
            case CardSymbol.BlueHighNone:
                color = CardColor.Blue;
                height = CardHeight.High;
                side = CardSide.None;
                break;
            case CardSymbol.BlueLowNone:
                color = CardColor.Blue;
                height = CardHeight.Low;
                side = CardSide.None;
                break;
            case CardSymbol.None:
            default:
                color = CardColor.Blue;
                height = CardHeight.None;
                side = CardSide.None;
                break;
        }
    }

    private static readonly Dictionary<(CardColor, CardHeight, CardSide), CardSymbol> s_symbols = BuildSymbolLookup();

    // Every symbol that is fully described by Color/Height/Side. Choose and Random symbols have no fixed facing.
    private static Dictionary<(CardColor, CardHeight, CardSide), CardSymbol> BuildSymbolLookup()
    {
        var lookup = new Dictionary<(CardColor, CardHeight, CardSide), CardSymbol>();

        foreach (CardSymbol symbol in System.Enum.GetValues(typeof(CardSymbol)))
        {
            if (symbol == CardSymbol.None || NeedsRandomFacing(symbol) || NeedsChosenFacing(symbol))
                continue;

            Describe(symbol, out CardColor color, out CardHeight height, out CardSide side);
            lookup.Add((color, height, side), symbol);
        }

        return lookup;
    }

    public static CardSymbol GetSymbol(CardColor color, CardHeight height, CardSide side)
    {
        return s_symbols.TryGetValue((color, height, side), out CardSymbol symbol) ? symbol : CardSymbol.None;
    }

    public static bool NeedsRandomFacing(CardSymbol symbol)
    {
        return symbol == CardSymbol.YellowRandom || symbol == CardSymbol.BlueRandom;
    }

    public static bool NeedsChosenFacing(CardSymbol symbol)
    {
        return symbol == CardSymbol.BlueChoose || symbol == CardSymbol.YellowChoose;
    }

    public static void RollRandomFacing(out CardHeight height, out CardSide side)
    {
        height = Random.Range(0, 2) == 0 ? CardHeight.High : CardHeight.Low;
        side = (CardSide)Random.Range((int)CardSide.Left, (int)CardSide.Right + 1);
    }
}
