using System.Globalization;
using System.Numerics;
using System.Windows;
using System.Windows.Media;
using StikKu.Core.Input;

namespace StikKu.App.Views;

/// <summary>
/// Gambar stik untuk Tes langsung. Tombol menyala saat ditekan, titik analog mengikuti dorongan.
/// Label tombol muka mengikuti posisi (bawah = A), sama seperti pemetaan StikKu.
/// </summary>
public sealed class PadVisual : FrameworkElement
{
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(
        nameof(State), typeof(GamepadState), typeof(PadVisual),
        new FrameworkPropertyMetadata(GamepadState.Neutral, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly Brush BodyBrush = Frozen(new SolidColorBrush(Color.FromArgb(0x26, 0x80, 0x80, 0x80)));
    private static readonly Brush IdleBrush = Frozen(new SolidColorBrush(Color.FromArgb(0x59, 0x80, 0x80, 0x80)));
    private static readonly Brush ActiveBrush = Frozen(new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB)));
    private static readonly Brush LabelBrush = Frozen(new SolidColorBrush(Color.FromRgb(0x8A, 0x8A, 0x8A)));
    private static readonly Pen RingPen = Frozen(new Pen(IdleBrush, 2));
    private static readonly Pen ActiveRingPen = Frozen(new Pen(ActiveBrush, 3));

    public GamepadState State
    {
        get => (GamepadState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize) => new(360, 200);

    protected override void OnRender(DrawingContext dc)
    {
        var s = State;
        dc.DrawRoundedRectangle(BodyBrush, null, new Rect(10, 34, 340, 160), 48, 48);

        // Trigger (bar terisi sesuai tekanan) dan bahu.
        DrawTrigger(dc, new Rect(40, 2, 80, 10), s.LeftTrigger, "LT");
        DrawTrigger(dc, new Rect(240, 2, 80, 10), s.RightTrigger, "RT");
        DrawButton(dc, new Rect(40, 18, 80, 12), s.IsDown(Source.LeftShoulder), "LB");
        DrawButton(dc, new Rect(240, 18, 80, 12), s.IsDown(Source.RightShoulder), "RB");

        // Analog: lingkaran + titik; cincin menyala saat analog diklik.
        DrawStick(dc, new Point(95, 92), s.LeftStick, s.IsDown(Source.LeftStickClick));
        DrawStick(dc, new Point(228, 150), s.RightStick, s.IsDown(Source.RightStickClick));

        // D-pad.
        var d = new Point(132, 150);
        DrawButton(dc, new Rect(d.X - 8, d.Y - 30, 16, 20), s.IsDown(Source.DPadUp), null);
        DrawButton(dc, new Rect(d.X - 8, d.Y + 10, 16, 20), s.IsDown(Source.DPadDown), null);
        DrawButton(dc, new Rect(d.X - 30, d.Y - 8, 20, 16), s.IsDown(Source.DPadLeft), null);
        DrawButton(dc, new Rect(d.X + 10, d.Y - 8, 20, 16), s.IsDown(Source.DPadRight), null);

        // Tombol muka berdasarkan posisi.
        var f = new Point(275, 92);
        DrawFace(dc, new Point(f.X, f.Y - 24), s.IsDown(Source.North), "Y");
        DrawFace(dc, new Point(f.X, f.Y + 24), s.IsDown(Source.South), "A");
        DrawFace(dc, new Point(f.X - 24, f.Y), s.IsDown(Source.West), "X");
        DrawFace(dc, new Point(f.X + 24, f.Y), s.IsDown(Source.East), "B");

        // Tengah.
        DrawSmall(dc, new Point(152, 92), s.IsDown(Source.Back), "Back");
        DrawSmall(dc, new Point(180, 72), s.IsDown(Source.Guide), "Guide");
        DrawSmall(dc, new Point(208, 92), s.IsDown(Source.Start), "Start");
    }

    private void DrawTrigger(DrawingContext dc, Rect r, float value, string label)
    {
        dc.DrawRoundedRectangle(IdleBrush, null, r, 4, 4);
        if (value > 0f)
            dc.DrawRoundedRectangle(ActiveBrush, null, new Rect(r.X, r.Y, r.Width * Math.Clamp(value, 0f, 1f), r.Height), 4, 4);
        DrawLabel(dc, label, new Point(r.Right + 4, r.Y - 2));
    }

    private void DrawButton(DrawingContext dc, Rect r, bool down, string? label)
    {
        dc.DrawRoundedRectangle(down ? ActiveBrush : IdleBrush, null, r, 3, 3);
        if (label is not null)
            DrawLabel(dc, label, new Point(r.X + r.Width / 2 - 6, r.Y - 1), centered: false);
    }

    private static void DrawStick(DrawingContext dc, Point center, Vector2 v, bool clicked)
    {
        const double radius = 26;
        dc.DrawEllipse(null, clicked ? ActiveRingPen : RingPen, center, radius, radius);
        // Layar: Y ke bawah, Core: Y ke atas.
        var dot = new Point(center.X + v.X * (radius - 6), center.Y - v.Y * (radius - 6));
        dc.DrawEllipse(v.LengthSquared() > 0.0025f ? ActiveBrush : IdleBrush, null, dot, 7, 7);
    }

    private void DrawFace(DrawingContext dc, Point center, bool down, string label)
    {
        dc.DrawEllipse(down ? ActiveBrush : IdleBrush, null, center, 11, 11);
        DrawLabel(dc, label, center, centered: true);
    }

    private void DrawSmall(DrawingContext dc, Point center, bool down, string label)
    {
        dc.DrawEllipse(down ? ActiveBrush : IdleBrush, null, center, 7, 7);
        DrawLabel(dc, label, new Point(center.X, center.Y + 16), centered: true);
    }

    private void DrawLabel(DrawingContext dc, string text, Point at, bool centered = false)
    {
        var formatted = new FormattedText(
            text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI"), 10, LabelBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var origin = centered ? new Point(at.X - formatted.Width / 2, at.Y - formatted.Height / 2) : at;
        dc.DrawText(formatted, origin);
    }

    private static T Frozen<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
