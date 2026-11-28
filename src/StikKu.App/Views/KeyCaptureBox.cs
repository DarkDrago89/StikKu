using System.Windows.Controls;
using System.Windows.Input;
using StikKu.App.Platform;
using StikKu.Core.Output;
using CoreKey = StikKu.Core.Output.Key;
using WpfKey = System.Windows.Input.Key;

namespace StikKu.App.Views;

/// <summary>
/// Kotak yang merekam tombol keyboard: klik, lalu tekan tombol (boleh sambil menahan Ctrl/Alt/Shift/Win).
/// Hasilnya chord berupa nama StikKu (mis. "Ctrl+E"), dari scancode yang sama dengan yang nanti dikirim.
/// </summary>
public sealed class KeyCaptureBox : TextBox
{
    public KeyCaptureBox()
    {
        IsReadOnly = true;
        IsReadOnlyCaretVisible = false;
        MinWidth = 140;
        ToolTip = "Klik di sini lalu tekan tombolnya (boleh sambil menahan Ctrl/Alt/Shift/Win).";
    }

    /// <summary>Chord terpilih, mis. "Space" atau "Ctrl+E"; kosong bila belum ada.</summary>
    public string Chord
    {
        get => Text;
        set => Text = value;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == WpfKey.System ? e.SystemKey : e.Key;
        if (key is WpfKey.ImeProcessed or WpfKey.DeadCharProcessed or WpfKey.None)
            return;
        if (ToCoreKey(key) is not { } main)
            return;

        var keys = new List<CoreKey>();
        if (!main.IsModifier)
        {
            // Modifier yang sedang ditahan ikut masuk ke chord.
            var mods = Keyboard.Modifiers;
            if (mods.HasFlag(ModifierKeys.Control)) keys.Add(Named("Ctrl"));
            if (mods.HasFlag(ModifierKeys.Alt)) keys.Add(Named("Alt"));
            if (mods.HasFlag(ModifierKeys.Shift)) keys.Add(Named("Shift"));
            if (mods.HasFlag(ModifierKeys.Windows)) keys.Add(Named("Win"));
        }
        keys.Add(main);
        Text = KeyNames.FormatChord(keys);
    }

    private static CoreKey? ToCoreKey(WpfKey key)
    {
        int vk = KeyInterop.VirtualKeyFromKey(key);
        if (vk == 0)
            return null;
        uint scan = NativeMethods.MapVirtualKey((uint)vk, NativeMethods.MAPVK_VK_TO_VSC_EX);
        if ((scan & 0xFF) == 0)
            return null;
        return new CoreKey((ushort)(scan & 0xFF), (scan & 0xFF00) == 0xE000);
    }

    private static CoreKey Named(string name) => KeyNames.TryParse(name, out var k) ? k : default;
}
