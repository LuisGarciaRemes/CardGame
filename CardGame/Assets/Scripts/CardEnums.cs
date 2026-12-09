using UnityEngine;

public enum CardType { Strike, Technique, Combo}
public enum StarValue { None, Gray, Yellow, Red }
public enum CardColor { Red, Blue, Yellow }
public enum CardSide { Left, Right, None, Any}
public enum CardHeight { Low, High, None, Any}
public enum CardResponseKind { None, Block, Dodge, Counter }

public enum CardSymbol
{
    BlueHighStraight,
    BlueLowStraight,
    BlueLeftRight,
    BlueHighRight,
    BlueLowRight,
    BlueLowLeft,
    BlueHighLeft,
    RedAny,
    YellowAny,
    YellowRandom,
    BlueChoose,
    RedLow,
    RedHigh,
    RedRight,
    RedLeft,
    BlueLeft,
    BlueRight,
    YellowChoose,
    BlueRandom,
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
            case CardSymbol.BlueHighStraight:
                color = CardColor.Blue;
                height = CardHeight.High;
                side = CardSide.None;
                break;
            case CardSymbol.BlueLowStraight:
                color = CardColor.Blue;
                height = CardHeight.Low;
                side = CardSide.None;
                break;
            case CardSymbol.BlueLeftRight:
                color = CardColor.Blue;
                height = CardHeight.None;
                side = CardSide.Left;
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
            case CardSymbol.RedAny:
                color = CardColor.Red;
                height = CardHeight.Any;
                side = CardSide.Any;
                break;
            case CardSymbol.YellowAny:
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
            case CardSymbol.RedLow:
                color = CardColor.Red;
                height = CardHeight.Low;
                side = CardSide.None;
                break;
            case CardSymbol.RedHigh:
                color = CardColor.Red;
                height = CardHeight.High;
                side = CardSide.None;
                break;
            case CardSymbol.RedRight:
                color = CardColor.Red;
                height = CardHeight.None;
                side = CardSide.Right;
                break;
            case CardSymbol.RedLeft:
                color = CardColor.Red;
                height = CardHeight.None;
                side = CardSide.Left;
                break;
            case CardSymbol.BlueLeft:
                color = CardColor.Blue;
                height = CardHeight.None;
                side = CardSide.Left;
                break;
            case CardSymbol.BlueRight:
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
            default:
                color = CardColor.Blue;
                height = CardHeight.None;
                side = CardSide.None;
                break;
        }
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
