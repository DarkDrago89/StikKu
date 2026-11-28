using StikKu.Core.Mapping;

namespace StikKu.Core.Tests;

public class StickMathTests
{
    [Fact]
    public void Deadzone_InsideInner_IsZero() =>
        AssertNear(Vector2.Zero, StickMath.ApplyRadialDeadzone(new(0.05f, 0.05f), 0.1f, 0.98f));

    [Fact]
    public void Deadzone_Midway_IsRescaled() =>
        AssertNear(new(0.5f, 0f), StickMath.ApplyRadialDeadzone(new(0.5f, 0f), 0.1f, 0.9f));

    [Fact]
    public void Deadzone_AtOuter_IsFull() =>
        AssertNear(new(1f, 0f), StickMath.ApplyRadialDeadzone(new(0.98f, 0f), 0.1f, 0.98f));

    [Fact]
    public void Deadzone_BeyondOuter_ClampsToUnit() =>
        AssertNear(new(0.70711f, 0.70711f), StickMath.ApplyRadialDeadzone(new(1f, 1f), 0.1f, 0.98f));

    [Fact]
    public void Deadzone_KeepsDirection() =>
        AssertNear(new(0f, -0.5f), StickMath.ApplyRadialDeadzone(new(0f, -0.5f), 0.1f, 0.9f));

    [Fact]
    public void Curve_Squares() =>
        AssertNear(new(0.25f, 0f), StickMath.ApplyCurve(new(0.5f, 0f), 2f));

    [Fact]
    public void Process_InvertsY() =>
        AssertNear(new(0f, -0.5f), StickMath.Process(new(0f, 0.5f), new StickSettings(0.1f, 0.9f, 1f, false, true)));
}
