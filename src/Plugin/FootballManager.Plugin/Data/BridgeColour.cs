namespace FootballManager.Plugin.Data;

internal static class BridgeColour
{
    // Keep the original type tag. Unity uses normalized floats for highlights and bytes for club colours.
    public static object? FromFloats(float r, float g, float b, float a)
    {
        if (!float.IsFinite(r) || !float.IsFinite(g) || !float.IsFinite(b) || !float.IsFinite(a))
        {
            return null;
        }

        return Pack("UnityEngine.Color", Channel(r), Channel(g), Channel(b), Channel(a));
    }

    public static object FromBytes(byte r, byte g, byte b, byte a)
    {
        return Pack("UnityEngine.Color32", r, g, b, a);
    }

    private static byte Channel(float value)
    {
        return (byte)MathF.Round(Math.Clamp(value, 0f, 1f) * 255f);
    }

    private static Dictionary<string, object> Pack(string type, byte r, byte g, byte b, byte a)
    {
        return new Dictionary<string, object>
        {
            ["$type"] = type, ["hex"] = $"#{r:X2}{g:X2}{b:X2}",
            ["r"] = r, ["g"] = g, ["b"] = b, ["a"] = a
        };
    }
}
