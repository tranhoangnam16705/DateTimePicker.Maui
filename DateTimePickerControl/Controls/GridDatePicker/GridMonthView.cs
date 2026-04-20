using DateTimePickerControl.Controls.GridDatePicker.Models;

namespace DateTimePickerControl.Controls.GridDatePicker;

/// <summary>
/// Canvas-based single-month grid view for GridDatePicker.
///
/// Architecture (same pattern as DateRangePicker.MonthCalendarView):
///   ContentView (tap/gesture) ← this class
///     └─ DrawingCanvas : GraphicsView, InputTransparent=true  (draw only, no touch)
///
/// InputTransparent=true prevents the MAUI Android PlatformTouchGraphicsView crash.
/// </summary>
public sealed class GridMonthView : ContentView
{
    private volatile GridMonthModel? _month;
    private readonly DrawingCanvas   _canvas;

    // ── BindableProperty ──────────────────────────────────────────────────────
    public static readonly BindableProperty MonthProperty = BindableProperty.Create(
        nameof(Month),
        typeof(GridMonthModel),
        typeof(GridMonthView),
        propertyChanged: OnMonthChanged);

    public GridMonthModel? Month
    {
        get => (GridMonthModel?)GetValue(MonthProperty);
        set => SetValue(MonthProperty, value);
    }

    // ── Constructor ───────────────────────────────────────────────────────────
    public GridMonthView()
    {
        _canvas = new DrawingCanvas(this)
        {
            BackgroundColor  = Colors.Transparent,
            InputTransparent = true,
        };
        BackgroundColor = Colors.Transparent;
        Content         = _canvas;

        var tap = new TapGestureRecognizer();
        tap.Tapped += OnTapped;
        GestureRecognizers.Add(tap);
    }

    // ── Month binding ─────────────────────────────────────────────────────────
    private static void OnMonthChanged(BindableObject b, object? old, object? @new)
    {
        var self = (GridMonthView)b;

        if (old is GridMonthModel prev)
            prev.DrawingInvalidated -= self.OnInvalidated;

        self._month = @new as GridMonthModel;

        if (self._month is not null)
        {
            self._month.DrawingInvalidated += self.OnInvalidated;
            self.UpdateHeightRequest();
        }

        self._canvas.InvalidateCanvas();
    }

    private void OnInvalidated(object? s, EventArgs e)
        => MainThread.BeginInvokeOnMainThread(_canvas.InvalidateCanvas);

    // ── Layout ────────────────────────────────────────────────────────────────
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

    // ── Drawing ───────────────────────────────────────────────────────────────
    internal void DrawMonth(ICanvas canvas, RectF dirtyRect)
    {
        var month = _month;
        if (month is null) return;

        float cellW = dirtyRect.Width / 7f;
        if (cellW <= 0) return;

        float cellH = cellW;
        var   days  = month.Days;
        int   count = days.Count;

        for (int i = 0; i < count; i++)
        {
            if (i >= days.Count) break;
            DrawCell(canvas, days[i], (i % 7) * cellW, (i / 7) * cellH, cellW, cellH);
        }
    }

    private static void DrawCell(ICanvas canvas, GridDayItem day,
                                  float x, float y, float w, float h)
    {
        if (day.IsEmpty) return;

        float circleD = MathF.Min(w, h) * 0.76f;
        float circleX = x + (w - circleD) / 2f;
        float circleY = y + (h - circleD) / 2f;

        // ── Selected circle ───────────────────────────────────────────────────
        if (day.IsSelected)
        {
            canvas.FillColor = day.SelectedColor;
            canvas.FillEllipse(circleX, circleY, circleD, circleD);
        }

        // ── Today ring (when not selected, not overflow) ──────────────────────
        if (day.IsToday && !day.IsSelected && !day.IsOverflow)
        {
            canvas.StrokeColor = day.SelectedColor;
            canvas.StrokeSize  = 1.5f;
            canvas.DrawEllipse(circleX, circleY, circleD, circleD);
        }

        // ── Day number ────────────────────────────────────────────────────────
        if (day.DayText.Length > 0)
        {
            canvas.FontColor = day.TextColor;
            canvas.FontSize  = 13;
            canvas.DrawString(day.DayText, x, y, w, h,
                HorizontalAlignment.Center, VerticalAlignment.Center);
        }
    }

    // ── Tap detection ─────────────────────────────────────────────────────────
    private void OnTapped(object? sender, TappedEventArgs args)
    {
        var pos = args.GetPosition(this);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            var month = _month;
            if (month is null) return;

            double viewWidth = Width;
            if (viewWidth <= 0 || pos is null) return;

            float cellSize = (float)viewWidth / 7f;
            if (cellSize <= 0) return;

            int col    = Math.Clamp((int)(pos.Value.X / cellSize), 0, 6);
            int maxRow = (month.Days.Count / 7) - 1;
            int row    = Math.Clamp((int)(pos.Value.Y / cellSize), 0, maxRow);
            int index  = row * 7 + col;

            if ((uint)index >= (uint)month.Days.Count) return;

            var day = month.Days[index];
            if (!day.IsEmpty && !day.IsDisabled && day.TapCommand?.CanExecute(day) == true)
                day.TapCommand.Execute(day);
        });
    }

    // ── Inner drawing canvas ──────────────────────────────────────────────────
    private sealed class DrawingCanvas : GraphicsView, IDrawable
    {
        private readonly GridMonthView _owner;

        public DrawingCanvas(GridMonthView owner)
        {
            _owner   = owner;
            Drawable = this;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
            => _owner.DrawMonth(canvas, dirtyRect);

        internal void InvalidateCanvas() => Invalidate();
    }
}
