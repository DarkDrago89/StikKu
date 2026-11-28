using System.Runtime.InteropServices;
using StikKu.Core.Runtime;
using static StikKu.App.Platform.NativeMethods;
using CoreKey = StikKu.Core.Output.Key;
using CoreMouseButton = StikKu.Core.Output.MouseButton;

namespace StikKu.App.Platform;

/// <summary>
/// Keyboard/mouse tiruan lewat SendInput. Key dikirim sebagai scancode (bukan virtual-key)
/// karena banyak game membaca scancode. Tidak bisa mengirim ke aplikasi yang berjalan
/// sebagai Administrator kecuali StikKu juga Administrator (UIPI).
/// </summary>
public sealed class SendInputInjector : IInputInjector
{
    private static readonly int InputSize = Marshal.SizeOf<INPUT>();

    public void KeyDown(CoreKey key) => SendKey(key, up: false);

    public void KeyUp(CoreKey key) => SendKey(key, up: true);

    public void MouseButtonDown(CoreMouseButton button) => SendMouseButton(button, down: true);

    public void MouseButtonUp(CoreMouseButton button) => SendMouseButton(button, down: false);

    public void MouseMove(int dx, int dy) => SendMouse(dx, dy, 0, MOUSEEVENTF_MOVE);

    public void Wheel(int vertical, int horizontal)
    {
        if (vertical != 0)
            SendMouse(0, 0, unchecked((uint)vertical), MOUSEEVENTF_WHEEL);
        if (horizontal != 0)
            SendMouse(0, 0, unchecked((uint)horizontal), MOUSEEVENTF_HWHEEL);
    }

    private static void SendKey(CoreKey key, bool up)
    {
        uint flags = KEYEVENTF_SCANCODE;
        if (key.Extended) flags |= KEYEVENTF_EXTENDEDKEY;
        if (up) flags |= KEYEVENTF_KEYUP;

        Send(new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion { ki = new KEYBDINPUT { wScan = key.ScanCode, dwFlags = flags } },
        });
    }

    private static void SendMouseButton(CoreMouseButton button, bool down)
    {
        var (flags, data) = button switch
        {
            CoreMouseButton.Left => (down ? MOUSEEVENTF_LEFTDOWN : MOUSEEVENTF_LEFTUP, 0u),
            CoreMouseButton.Right => (down ? MOUSEEVENTF_RIGHTDOWN : MOUSEEVENTF_RIGHTUP, 0u),
            CoreMouseButton.Middle => (down ? MOUSEEVENTF_MIDDLEDOWN : MOUSEEVENTF_MIDDLEUP, 0u),
            CoreMouseButton.X1 => (down ? MOUSEEVENTF_XDOWN : MOUSEEVENTF_XUP, XBUTTON1),
            CoreMouseButton.X2 => (down ? MOUSEEVENTF_XDOWN : MOUSEEVENTF_XUP, XBUTTON2),
            _ => throw new ArgumentOutOfRangeException(nameof(button), button, null),
        };
        SendMouse(0, 0, data, flags);
    }

    private static void SendMouse(int dx, int dy, uint data, uint flags) =>
        Send(new INPUT
        {
            type = INPUT_MOUSE,
            U = new InputUnion { mi = new MOUSEINPUT { dx = dx, dy = dy, mouseData = data, dwFlags = flags } },
        });

    // Gagal kirim (mis. diblokir UIPI) tidak dilaporkan per kejadian supaya log tidak banjir 1000×/detik.
    private static void Send(INPUT input) => SendInput(1, [input], InputSize);
}
