using System;

internal sealed class KeepOrderRandom : Random
{
    public override int Next(int maxValue) => maxValue - 1;
}
