using System;

public static class MathLib
{
    public static bool FloatEqual(float a, float b, float tolerance = 1e-5f)
    {
        return MathF.Abs(a - b) <= tolerance;
    }
}
