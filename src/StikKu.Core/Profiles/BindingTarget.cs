using System.Text.Json.Serialization;
using StikKu.Core.Output;

namespace StikKu.Core.Profiles;

/// <summary>
/// Tujuan sebuah pemetaan. Di file JSON, jenisnya ditandai properti "type".
/// Threshold dipakai saat sumbernya analog (trigger) tetapi tujuannya digital.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(PadButtonTarget), "padButton")]
[JsonDerivedType(typeof(PadTriggerTarget), "padTrigger")]
[JsonDerivedType(typeof(PadStickTarget), "padStick")]
[JsonDerivedType(typeof(KeyTarget), "key")]
[JsonDerivedType(typeof(MouseButtonTarget), "mouseButton")]
[JsonDerivedType(typeof(StickKeysTarget), "stickKeys")]
[JsonDerivedType(typeof(MouseMoveTarget), "mouseMove")]
[JsonDerivedType(typeof(ScrollTarget), "scroll")]
public abstract record BindingTarget;

/// <summary>Tombol stik virtual.</summary>
public sealed record PadButtonTarget(PadButton Button, float Threshold = 0.5f) : BindingTarget;

/// <summary>Trigger stik virtual; dari tombol berarti tekan penuh.</summary>
public sealed record PadTriggerTarget(PadTrigger Trigger) : BindingTarget;

/// <summary>Analog stik virtual.</summary>
public sealed record PadStickTarget(PadStick Stick) : BindingTarget;

/// <summary>Satu tombol atau kombinasi keyboard, mis. "Space" atau "Alt+Tab".</summary>
public sealed record KeyTarget(string Keys, float Threshold = 0.5f) : BindingTarget;

/// <summary>Tombol mouse.</summary>
public sealed record MouseButtonTarget(MouseButton Button, float Threshold = 0.5f) : BindingTarget;

/// <summary>Analog menjadi empat (atau delapan) arah tombol, mis. WASD.</summary>
public sealed record StickKeysTarget(
    string Up,
    string Down,
    string Left,
    string Right,
    float Threshold = 0.5f,
    bool Diagonals = true) : BindingTarget;

/// <summary>Analog menggerakkan kursor; Speed = piksel per detik saat analog didorong penuh.</summary>
public sealed record MouseMoveTarget(float Speed = 1500f) : BindingTarget;

/// <summary>Analog menjadi scroll; Speed = notch per detik saat analog didorong penuh.</summary>
public sealed record ScrollTarget(float Speed = 8f) : BindingTarget;
