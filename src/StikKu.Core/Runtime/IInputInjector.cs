using StikKu.Core.Output;

namespace StikKu.Core.Runtime;

/// <summary>Mengirim keyboard/mouse tiruan ke Windows (implementasi aslinya memakai SendInput).</summary>
public interface IInputInjector
{
    void KeyDown(Key key);
    void KeyUp(Key key);
    void MouseButtonDown(MouseButton button);
    void MouseButtonUp(MouseButton button);

    /// <summary>Gerak relatif dalam piksel.</summary>
    void MouseMove(int dx, int dy);

    /// <summary>Scroll dalam satuan 1/120 notch (WHEEL_DELTA); positif = atas/kanan.</summary>
    void Wheel(int vertical, int horizontal);
}
