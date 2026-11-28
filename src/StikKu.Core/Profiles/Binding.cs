using StikKu.Core.Input;

namespace StikKu.Core.Profiles;

/// <summary>Satu pemetaan: kontrol fisik <paramref name="From"/> diarahkan ke <paramref name="To"/>.</summary>
public sealed record Binding(Source From, BindingTarget To);
