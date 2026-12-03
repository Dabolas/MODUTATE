using Planeswalker.Core;

namespace Planeswalker.TableHost;

public enum BotMotionKind { Turn, Draw, Cast, Activate, Enter, Copy }

public sealed record BotTableMotion(BotMotionKind Kind, CardView? Card=null, string Origin="", bool Director=false, int Seat=1)
{
    public int OriginSeat { get; init; } = -1;
}
