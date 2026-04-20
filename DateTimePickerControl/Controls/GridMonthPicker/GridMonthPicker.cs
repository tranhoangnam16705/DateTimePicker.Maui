namespace DateTimePickerControl.Controls.GridMonthPicker;

/// <summary>
/// Standalone month grid picker — 4 columns × 3 rows of months.
///
/// Sizing maps to GridDatePicker's calendar grid:
///   baseUnit  = containerWidth / 7   (same as calendar cell size)
///   cellW     = containerWidth / 4   (4 cols fill full width)
///   cellH     = baseUnit = W / 7
///   total H   = 3 × baseUnit
///
/// Usage:
///   &lt;controls:GridMonthPicker
///       DisplayYear="{Binding Year}"
///       SelectedMonth="{Binding Month}"
///       MonthSelected="OnMonthSelected" /&gt;
/// </summary>
public sealed class GridMonthPicker : ContentView
{
    private readonly DrawingCanvas _canvas;

    // ── BindableProperties ────────────────────────────────────────────────────

    public static readonly BindableProperty DisplayYearProperty = BindableProperty.Create(
        nameof(DisplayYear), typeof(int), typeof(GridMonthPicker),
        defaultValue: DateTime.Today.Year,
        propertyChanged: (b, _, _) => ((GridMonthPicker)b).Refresh());

    /// <summary>Year currently being displayed — used to disable out-of-range months.</summary>
    public int DisplayYear
    {
        get => (int)GetValue(DisplayYearProperty);
        set => SetValue(DisplayYearProperty, value);
    }

    public static readonly BindableProperty SelectedMonthProperty = BindableProperty.Create(
        nameof(SelectedMonth), typeof(int), typeof(GridMonthPicker),
        defaultValue: 0,
        propertyChanged: (b, _, _) => ((GridMonthPicker)b).Refresh());

    /// <summary>Highlighted month (1–12). 0 = none selected.</summary>
    public int SelectedMonth
    {
        get => (int)GetValue(SelectedMonthProperty);
        set => SetValue(SelectedMonthProperty, value);
    }

    public static readonly BindableProperty MinDateProperty = BindableProperty.Create(
        nameof(MinDate), typeof(DateTime?), typeof(GridMonthPicker),
        defaultValue: null,
        propertyChanged: (b, _, _) => ((GridMonthPicker)b).Refresh());

    public DateTime? MinDate
    {
        get => (DateTime?)GetValue(MinDateProperty);
        set => SetValue(MinDateProperty, value);
    }

    public static readonly BindableProperty MaxDateProperty = BindableProperty.Create(
        nameof(MaxDate), typeof(DateTime?), typeof(GridMonthPicker),
        defaultValue: null,
        propertyChanged: (b, _, _) => ((GridMonthPicker)b).Refresh());

    public DateTime? MaxDate
    {
        get => (DateTime?)GetValue(MaxDateProperty);
        set => SetValue(MaxDateProperty, value);
    }

    public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
        nameof(SelectedColor), typeof(Color), typeof(GridMonthPicker),
        defaultValue: Color.FromArgb("#FF0000"),
        propertyChanged: (b, _, _) => ((GridMonthPicker)b).Refresh());

    public Color SelectedColor
    {
        get => (Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public static readonly BindableProperty TextColorProperty = BindableProperty.Create(
        nameof(TextColor), typeof(Color), typeof(GridMonthPicker),
        defaultValue: Color.FromArgb("#1C1C1E"),
        propertyChanged: (b, _, _) => ((GridMonthPicker)b).Refresh());

    public Color TextColor
    {
        get => (Color)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    // ── Event ─────────────────────────────────────────────────────────────────

    /// <summary>Fires when the user taps an enabled month.</summary>
    public event EventHandler<int>? MonthSelected;

    // ── Constructor ───────────────────────────────────────────────────────────

    public GridMonthPicker()
    {
        _canvas = new DrawingCanvas(this) { BackgroundColor = Colors.Transparent, InputTransparent = true };
        BackgroundColor = Colors.Transparent;
        Content         = _canvas;

        var tap = new TapGestureRecognizer();
        tap.Tapped += OnTapped;
        GestureRecognizers.Add(tap);
    }

    // ── Layout ────────────────────────────────────────────────────────────────

    private void Refresh() => _canvas.Invalidate();

    // ── Drawing ───────────────────────────────────────────────────────────────

    internal void Draw(ICanvas canvas, RectF rect)
    {
        if (rect.Width <= 0) return;

        float cellW = rect.Width  / 4f;
        float cellH = rect.Height / 3f; // fills allocated height equally across 3 rows

        int today = DateTime.Today.Month;
        int todayYear = DateTime.Today.Year;

        for (int m = 1; m <= 12; m++)
        {
            int col = (m - 1) % 4;
            int row = (m - 1) / 4;
            float x = col * cellW;
            float y = row * cellH;

            bool disabled = IsMonthDisabled(m);
            bool selected = m == SelectedMonth;
            bool isToday  = m == today && DisplayYear == todayYear;

            DrawCell(canvas, $"T.{m}", x, y, cellW, cellH,
                     selected, isToday, disabled);
        }
    }

    private void DrawCell(ICanvas canvas, string label,
                          float x, float y, float w, float h,
                          bool selected, bool isToday, bool disabled)
    {
        float pillH = 28f;
        float pillW = w - 20f;
        float pillX = x + (w - pillW) / 2f;
        float pillY = y + (h - pillH) / 2f;
        float radius = pillH / 2f;

        if (selected)
        {
            canvas.FillColor = SelectedColor;
            canvas.FillRoundedRectangle(pillX, pillY, pillW, pillH, radius);
        }
        else if (isToday)
        {
            canvas.StrokeColor = SelectedColor;
            canvas.StrokeSize  = 1.5f;
            canvas.DrawRoundedRectangle(pillX, pillY, pillW, pillH, radius);
        }

        Color textColor = selected  ? Colors.White
                        : disabled  ? Color.FromArgb("#C0C0C0")
                        : isToday   ? SelectedColor
                        : TextColor;

        canvas.FontColor = textColor;
        canvas.FontSize  = 13f;
        canvas.DrawString(label, x, y, w, h,
                          HorizontalAlignment.Center, VerticalAlignment.Center);
    }

    private bool IsMonthDisabled(int month)
    {
        if (DisplayYear <= 0) return false;
        var first = new DateTime(DisplayYear, month, 1);
        var last  = first.AddMonths(1).AddDays(-1);
        if (MinDate.HasValue && last  < MinDate.Value.Date) return true;
        if (MaxDate.HasValue && first > MaxDate.Value.Date) return true;
        return false;
    }

    // ── Tap detection ─────────────────────────────────────────────────────────

    private void OnTapped(object? sender, TappedEventArgs args)
    {
        var pos = args.GetPosition(this);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            double w = Width;
            if (w <= 0 || pos is null) return;

            float cellW = (float)w / 4f;
            float cellH = (float)Height / 3f;

            int col = Math.Clamp((int)(pos.Value.X / cellW), 0, 3);
            int row = Math.Clamp((int)(pos.Value.Y / cellH), 0, 2);
            int month = row * 4 + col + 1;

            if (month < 1 || month > 12) return;
            if (IsMonthDisabled(month)) return;

            MonthSelected?.Invoke(this, month);
        });
    }

    // ── Inner canvas ─────────────────────────────────────────────────────────

    private sealed class DrawingCanvas : GraphicsView, IDrawable
    {
        private readonly GridMonthPicker _owner;
        public DrawingCanvas(GridMonthPicker owner) { _owner = owner; Drawable = this; }
        public void Draw(ICanvas canvas, RectF rect) => _owner.Draw(canvas, rect);
    }
}
