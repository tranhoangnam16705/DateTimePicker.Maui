using DateTimePickerControl.Controls.DateRangePicker.Models;

namespace DateTimePickerControl.Controls.DateRangePicker;

/// <summary>
/// High-performance calendar month view — draws a full month grid on one canvas.
///
/// Architecture:
///   ContentView (tap/gesture) ← this class
///     └─ DrawingCanvas : GraphicsView, InputTransparent=true  (draw only, no touch)
///
/// Why ContentView instead of GraphicsView:
///   MAUI's PlatformTouchGraphicsView.TouchesMoved has an Android bug where
///   MotionEvent.FindPointerIndex can return -1 (stale pointer), and GetX(-1)
///   throws IndexOutOfRangeException. This fires on any finger-move over the
///   view — including CollectionView scroll — and crashes the app.
///   Setting InputTransparent=true on the inner DrawingCanvas causes MAUI's
///   WrapperView.DispatchTouchEvent to return false early, so OnTouchEvent /
///   TouchesMoved are never reached. TapGestureRecognizer lives on the outer
///   ContentView which uses a normal platform view (no bug).
/// </summary>
public sealed class MonthCalendarView : ContentView
{
    // Volatile so the render thread always sees the latest reference.
    private volatile MonthModel? _month;

    private readonly DrawingCanvas _canvas;

    // ── BindableProperty ─────────────────────────────────────────────────────
    public static readonly BindableProperty MonthProperty = BindableProperty.Create(
        nameof(Month),
        typeof(MonthModel),
        typeof(MonthCalendarView),
        propertyChanged: OnMonthChanged);

    public MonthModel? Month
    {
        get => (MonthModel?)GetValue(MonthProperty);
        set => SetValue(MonthProperty, value);
    }

    // ── Constructor ──────────────────────────────────────────────────────────
    public MonthCalendarView()
    {
        _canvas = new DrawingCanvas(this)
        {
            BackgroundColor  = Colors.Transparent,
            // KEY: prevents WrapperView.DispatchTouchEvent from forwarding any
            // touch event to PlatformTouchGraphicsView → TouchesMoved never called.
            InputTransparent = true,
        };

        BackgroundColor = Colors.Transparent;
        Content = _canvas;

        var tap = new TapGestureRecognizer();
        tap.Tapped += OnTapped;
        GestureRecognizers.Add(tap);
    }

    // ── Month binding ────────────────────────────────────────────────────────
    private static void OnMonthChanged(BindableObject b, object? old, object? @new)
    {
        var self = (MonthCalendarView)b;

        if (old is MonthModel prev)
            prev.DrawingInvalidated -= self.OnInvalidated;

        self._month = @new as MonthModel;

        if (self._month is not null)
        {
            self._month.DrawingInvalidated += self.OnInvalidated;
            self.UpdateHeightRequest();
        }

        self._canvas.InvalidateCanvas();
    }

    private void OnInvalidated(object? s, EventArgs e)
        => MainThread.BeginInvokeOnMainThread(_canvas.InvalidateCanvas);

    // ── Layout ───────────────────────────────────────────────────────────────
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width > 0) UpdateHeightRequest(width);
    }

    private void UpdateHeightRequest(double containerWidth = 0)
    {
        double w = containerWidth > 0 ? containerWidth : Width;
        if (w <= 0) w = 350;

        HeightRequest = 6 * (w / 7.0); // always 6 rows
    }

    // ── Drawing (delegated from inner canvas) ────────────────────────────────
    internal void DrawMonth(ICanvas canvas, RectF dirtyRect)
    {
        var month = _month;
        if (month is null) return;

        float cellW = dirtyRect.Width / 7f;
        if (cellW <= 0) return;

        float cellH = cellW;

        var days  = month.Days;
        int count = days.Count;

        for (int i = 0; i < count; i++)
        {
            if (i >= days.Count) break;
            DrawCell(canvas, days[i], (i % 7) * cellW, (i / 7) * cellH, cellW, cellH);
        }
    }

    private static void DrawCell(ICanvas canvas, DayItemModel day,
                                  float x, float y, float w, float h)
    {
        if (day.IsEmpty || day.IsOverflow) return;

        float stripH  = h * 0.72f;
        float stripY  = y + (h - stripH) / 2f;
        float circleD = MathF.Min(w, h) * 0.76f;
        float circleX = x + (w - circleD) / 2f;
        float circleY = y + (h - circleD) / 2f;

        // ── Range strips ──────────────────────────────────────────────────
        if (day.ShowLeftStrip)
        {
            canvas.FillColor = day.RangeColor;
            canvas.FillRectangle(x, stripY, w / 2f, stripH);
        }

        if (day.ShowRightStrip)
        {
            canvas.FillColor = day.RangeColor;
            canvas.FillRectangle(x + w / 2f, stripY, w / 2f, stripH);
        }

        // ── Selected circle ───────────────────────────────────────────────
        if (day.ShowCircle)
        {
            canvas.FillColor = day.SelectedColor;
            canvas.FillEllipse(circleX, circleY, circleD, circleD);
        }

        // ── Today ring ────────────────────────────────────────────────────
        if (day.ShowTodayRing)
        {
            canvas.StrokeColor = day.SelectedColor;
            canvas.StrokeSize  = 1.5f;
            canvas.DrawEllipse(circleX, circleY, circleD, circleD);
        }

        // ── Day number ────────────────────────────────────────────────────
        if (day.DayText.Length > 0)
        {
            canvas.FontColor = day.TextColor;
            canvas.FontSize  = 13;
            canvas.DrawString(day.DayText, x, y, w, h,
                HorizontalAlignment.Center, VerticalAlignment.Center);
        }
    }

    // ── Tap detection ────────────────────────────────────────────────────────
    private void OnTapped(object? sender, TappedEventArgs args)
    {
        // Capture position before any thread switch.
        var pos = args.GetPosition(this);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            var month = _month;
            if (month is null) return;

            double viewWidth = Width;
            if (viewWidth <= 0) return;

            if (pos is null) return;

            float cellSize = (float)viewWidth / 7f;
            if (cellSize <= 0) return;

            int col    = Math.Clamp((int)(pos.Value.X / cellSize), 0, 6);
            int maxRow = (month.Days.Count / 7) - 1;
            int row    = Math.Clamp((int)(pos.Value.Y / cellSize), 0, maxRow);
            int index  = row * 7 + col;
            int count  = month.Days.Count;
            if ((uint)index >= (uint)count) return;

            var day = month.Days[index];
            if (!day.IsEmpty && !day.IsDisabled && day.TapCommand?.CanExecute(day) == true)
                day.TapCommand.Execute(day);
        });
    }

    // ── Inner drawing canvas ─────────────────────────────────────────────────
    /// <summary>
    /// Pure-draw GraphicsView. InputTransparent=true (set in constructor)
    /// prevents MAUI's WrapperView from dispatching any touch event here,
    /// so PlatformTouchGraphicsView.TouchesMoved is never reached.
    /// </summary>
    private sealed class DrawingCanvas : GraphicsView, IDrawable
    {
        private readonly MonthCalendarView _owner;

        public DrawingCanvas(MonthCalendarView owner)
        {
            _owner   = owner;
            Drawable = this;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
            => _owner.DrawMonth(canvas, dirtyRect);

        internal void InvalidateCanvas() => Invalidate();
    }
}
