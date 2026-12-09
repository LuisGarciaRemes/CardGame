using UnityEngine;

public enum CardType { Strike, Technique, Combo}
public enum StarValue { None, Gray, Yellow, Red }
public enum CardColor { Red, Blue, Yellow }
public enum CardSide { Left, Right, Straight, None }
public enum CardHeight { Low, High, Mid, None }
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
    RedChoose,
    YellowMidStraight,
    YellowRandom,
    BlueChoose,
    RedLow,
    RedHigh,
    RedRight,
    RedLeft,
    BlueLeft,
    BlueRight,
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
                side = CardSide.Straight;
                break;
            case CardSymbol.BlueLowStraight:
                color = CardColor.Blue;
                height = CardHeight.Low;
                side = CardSide.Straight;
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
            case CardSymbol.RedChoose:
                color = CardColor.Red;
                height = CardHeight.None;
                side = CardSide.None;
                break;
            case CardSymbol.YellowMidStraight:
                color = CardColor.Yellow;
                height = CardHeight.Mid;
                side = CardSide.Straight;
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
            default:
                color = CardColor.Blue;
                height = CardHeight.None;
                side = CardSide.None;
                break;
        }
    }
}
