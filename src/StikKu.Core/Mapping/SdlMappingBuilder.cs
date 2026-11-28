using System.Text;

namespace StikKu.Core.Mapping;

/// <summary>Kontrol tujuan dalam string mapping SDL (urutan = urutan di string).</summary>
public enum MappingSlot
{
    A, B, X, Y, Back, Guide, Start, LeftStick, RightStick, LeftShoulder, RightShoulder,
    DpUp, DpDown, DpLeft, DpRight, LeftTrigger, RightTrigger, LeftX, LeftY, RightX, RightY,
}

/// <summary>Elemen mentah joystick yang dipetakan ke satu slot.</summary>
public abstract record RawElement;

/// <summary>Tombol mentah → "b{i}".</summary>
public sealed record RawButton(int Index) : RawElement;

/// <summary>Sumbu penuh → "a{i}", atau "a{i}~" bila terbalik.</summary>
public sealed record RawAxis(int Index, bool Inverted) : RawElement;

/// <summary>Setengah sumbu sebagai tombol (mis. D-pad berupa sumbu) → "+a{i}" / "-a{i}".</summary>
public sealed record RawHalfAxis(int Index, bool Positive) : RawElement;

/// <summary>Hat/POV → "h{i}.{mask}" (1 atas, 2 kanan, 4 bawah, 8 kiri).</summary>
public sealed record RawHat(int Index, int Mask) : RawElement;

/// <summary>Potret mentah joystick yang belum dikenali SDL.</summary>
public sealed record RawJoystickState(bool[] Buttons, short[] Axes, byte[] Hats);

/// <summary>Menyusun string mapping SDL dari hasil wizard Kenali Stik.</summary>
public static class SdlMappingBuilder
{
    /// <summary>Sumbu harus bergeser sejauh ini dari keadaan diam (±50% dari setengah rentang).</summary>
    private const int AxisThreshold = 16384;

    private static readonly string[] SlotNames =
    [
        "a", "b", "x", "y", "back", "guide", "start", "leftstick", "rightstick", "leftshoulder", "rightshoulder",
        "dpup", "dpdown", "dpleft", "dpright", "lefttrigger", "righttrigger", "leftx", "lefty", "rightx", "righty",
    ];

    public static string SlotName(MappingSlot slot) => SlotNames[(int)slot];

    public static string Build(string guid, string name, IReadOnlyDictionary<MappingSlot, RawElement> elements)
    {
        var sb = new StringBuilder();
        sb.Append(guid).Append(',').Append(name.Replace(',', ' ')).Append(',');
        foreach (var slot in Enum.GetValues<MappingSlot>())
        {
            if (!elements.TryGetValue(slot, out var element))
                continue;
            sb.Append(SlotName(slot)).Append(':').Append(Format(element)).Append(',');
        }
        sb.Append("platform:Windows,");
        return sb.ToString();
    }

    /// <summary>
    /// Elemen yang berubah dibanding keadaan diam, atau null bila belum ada yang cukup berubah.
    /// Urutan: tombol, hat, lalu sumbu. Slot analog/trigger memakai sumbu penuh; slot tombol memakai setengah sumbu.
    /// </summary>
    public static RawElement? Detect(MappingSlot slot, RawJoystickState baseline, RawJoystickState now)
    {
        for (int i = 0; i < Math.Min(now.Buttons.Length, baseline.Buttons.Length); i++)
        {
            if (now.Buttons[i] && !baseline.Buttons[i])
                return new RawButton(i);
        }

        for (int i = 0; i < Math.Min(now.Hats.Length, baseline.Hats.Length); i++)
        {
            if (now.Hats[i] != baseline.Hats[i] && now.Hats[i] != 0)
                return new RawHat(i, now.Hats[i]);
        }

        int best = -1, bestDelta = 0;
        for (int i = 0; i < Math.Min(now.Axes.Length, baseline.Axes.Length); i++)
        {
            int delta = now.Axes[i] - baseline.Axes[i];
            if (Math.Abs(delta) >= AxisThreshold && Math.Abs(delta) > Math.Abs(bestDelta))
            {
                best = i;
                bestDelta = delta;
            }
        }
        if (best < 0)
            return null;

        bool fullAxis = slot is MappingSlot.LeftX or MappingSlot.LeftY or MappingSlot.RightX or MappingSlot.RightY
            or MappingSlot.LeftTrigger or MappingSlot.RightTrigger;
        return fullAxis ? new RawAxis(best, bestDelta < 0) : new RawHalfAxis(best, now.Axes[best] > 0);
    }

    private static string Format(RawElement e) => e switch
    {
        RawButton b => $"b{b.Index}",
        RawAxis a => $"a{a.Index}{(a.Inverted ? "~" : "")}",
        RawHalfAxis h => $"{(h.Positive ? "+" : "-")}a{h.Index}",
        RawHat h => $"h{h.Index}.{h.Mask}",
        _ => throw new ArgumentOutOfRangeException(nameof(e), e, null),
    };
}
