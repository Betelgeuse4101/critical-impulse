using System;

internal sealed class FixedSetup : Random
{
    private readonly bool stableFirst;
    private int call;

    public FixedSetup(bool stableFirst) => this.stableFirst = stableFirst;

    public override int Next(int maximum)
    {
        call++;
        if (call <= 5)
            return stableFirst && maximum == 3 ? 0 : maximum - 1;
        return (call - 6) % maximum;
    }
}
