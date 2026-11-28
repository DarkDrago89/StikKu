namespace StikKu.Core.Tests;

/// <summary>Mencatat setiap input tiruan sebagai teks, mis. "down:Space" atau "move:10,0".</summary>
public sealed class FakeInjector : IInputInjector
{
    public List<string> Calls { get; } = [];

    public void KeyDown(Key key) => Calls.Add($"down:{KeyNames.NameOf(key)}");
    public void KeyUp(Key key) => Calls.Add($"up:{KeyNames.NameOf(key)}");
    public void MouseButtonDown(MouseButton button) => Calls.Add($"mdown:{button}");
    public void MouseButtonUp(MouseButton button) => Calls.Add($"mup:{button}");
    public void MouseMove(int dx, int dy) => Calls.Add($"move:{dx},{dy}");
    public void Wheel(int vertical, int horizontal) => Calls.Add($"wheel:{vertical},{horizontal}");
}

/// <summary>Stik virtual palsu: menyimpan setiap laporan yang dikirim.</summary>
public sealed class FakePad(OutputKind kind) : IVirtualPad
{
    public OutputKind Kind { get; } = kind;
    public int? XInputSlot => Kind == OutputKind.Xbox360 ? 0 : null;
    public List<PadState> Submits { get; } = [];
    public bool Disposed { get; private set; }
    public bool ThrowOnSubmit { get; set; }
    public bool ThrowOnDispose { get; set; }

    public event Action<float, float>? Rumble;

    public void Submit(PadState state)
    {
        if (ThrowOnSubmit)
            throw new InvalidOperationException("Bus ViGEm hilang.");
        Submits.Add(state);
    }

    public void RaiseRumble(float large, float small) => Rumble?.Invoke(large, small);

    public void Dispose()
    {
        if (ThrowOnDispose)
            throw new InvalidOperationException("Bus ViGEm hilang.");
        Disposed = true;
    }
}

public sealed class FakePadFactory : IVirtualPadFactory
{
    public bool IsAvailable { get; set; } = true;
    public bool ThrowOnCreate { get; set; }
    public bool PadsThrowOnSubmit { get; set; }
    public List<FakePad> Created { get; } = [];

    public IVirtualPad Create(OutputKind kind)
    {
        if (ThrowOnCreate)
            throw new InvalidOperationException("Driver menolak membuat stik virtual.");
        var pad = new FakePad(kind) { ThrowOnSubmit = PadsThrowOnSubmit };
        Created.Add(pad);
        return pad;
    }
}
