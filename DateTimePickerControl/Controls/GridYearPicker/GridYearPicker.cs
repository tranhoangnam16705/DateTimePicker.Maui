namespace DateTimePickerControl.Controls.GridYearPicker;

/// <summary>
/// Standalone year grid picker — 3 columns × 3 rows = 9 years per page.
/// Navigation buttons scroll by 9 years (one "page").
///
/// Sizing maps to GridDatePicker's calendar grid:
///   baseUnit  = containerWidth / 7   (same as calendar cell size)
///   cellW     = containerWidth / 3   (3 cols fill full width)
///   cellH     = baseUnit = W / 7
///   canvas H  = 3 × baseUnit
///   total H   = navBarHeight + canvas H
///
/// Usage:
///   &lt;controls:GridYearPicker
///       SelectedYear="{Binding Year}"
///       YearSelected="OnYearSelected" /&gt;
/// </summary>
public sealed class GridYearPicker : ContentView
{
    private int _pageStart; // first year on the current page
    private readonly DrawingCanvas _canvas;
    private readonly Label  _rangeLabel;
    private readonly Button _prevBtn;
    private readonly Button _nextBtn;

    // ── BindableProperties ────────────────────────────────────────────────────

    public static readonly BindableProperty SelectedYearProperty = BindableProperty.Create(
        nameof(SelectedYear), typeof(int), typeof(GridYearPicker),
        defaultValue: DateTime.Today.Year,
        propertyChanged: (b, _, _) => ((GridYearPicker)b).OnSelectedYearChanged());

    /// <summary>Currently highlighted year.</summary>
    public int SelectedYear
    {
        get => (int)GetValue(SelectedYearProperty);
        set => SetValue(SelectedYearProperty, value);
    }

    public static readonly BindableProperty MinYearProperty = BindableProperty.Create(
        nameof(MinYear), typeof(int), typeof(GridYearPicker),
        defaultValue: 1900,
        propertyChanged: (b, _, _) => ((GridYearPicker)b).Refresh());

    public int MinYear
    {
        get => (int)GetValue(MinYearProperty);
        set => SetValue(MinYearProperty, value);
    }

    public static readonly BindableProperty MaxYearProperty = BindableProperty.Create(
        nameof(MaxYear), typeof(int), typeof(GridYearPicker),
        defaultValue: 2100,
        propertyChanged: (b, _, _) => ((GridYearPicker)b).Refresh());

    public int MaxYear
    {
        get => (int)GetValue(MaxYearProperty);
        set => SetValue(MaxYearProperty, value);
    }

    public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
        nameof(SelectedColor), typeof(Color), typeof(GridYearPicker),
        defaultValue: Color.FromArgb("#FF0000"),
        propertyChanged: (b, _, _) => ((GridYearPicker)b).Refresh());

    public Color SelectedColor
    {
        get => (Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public static readonly BindableProperty TextColorProperty = BindableProperty.Create(
        nameof(TextColor), typeof(Color), typeof(GridYearPicker),
        defaultValue: Color.FromArgb("#1C1C1E"),
        propertyChanged: (b, _, _) => ((GridYearPicker)b).Refresh());

    public Color TextColor
    {
        get => (Color)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    // ── Event ─────────────────────────────────────────────────────────────────

    /// <summary>Fires when the user taps a year.</summary>
    public event EventHandler<int>? YearSelected;

    // ── Constructor ───────────────────────────────────────────────────────────

    public GridYearPicker()
    {
        _pageStart = PageStartFor(SelectedYear);

        // Nav bar
        _prevBtn = new Button
        {
            Text = "‹", FontSize = 20, FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#1C1C1E"), BackgroundColor = Colors.Transparent,
            HeightRequest = 36, WidthRequest = 44, Padding = Thickness.Zero,
        };
        _nextBtn = new Button
        {
            Text = "›", FontSize = 20, FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#1C1C1E"), BackgroundColor = Colors.Transparent,
            HeightRequest = 36, WidthRequest = 44, Padding = Thickness.Zero,
        };
        _rangeLabel = new Label
        {
            FontSize = 14, FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#1C1C1E"),
            HorizontalOptions = LayoutOptions.Fill,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalOptions = LayoutOptions.Center,
        };

        _prevBtn.Clicked += (_, _) => { _pageStart -= 9; Refresh(); };
        _nextBtn.Clicked += (_, _) => { _pageStart += 9; Refresh(); };

        var navBar = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection(
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)),
            HeightRequest = 36,
        };
        navBar.Add(_prevBtn, 0);
        navBar.Add(_rangeLabel, 1);
        navBar.Add(_nextBtn, 2);

        // Canvas
        _canvas = new DrawingCanvas(this) { BackgroundColor = Colors.Transparent, InputTransparent = true };

        var tap = new TapGestureRecognizer();
        tap.Tapped += OnTapped;

        var canvasWrapper = new ContentView
        {
            Content = _canvas,
            BackgroundColor = Colors.Transparent,
        };
        canvasWrapper.GestureRecognizers.Add(tap);

        var grid = new Grid
        {
            RowDefinitions = new RowDefinitionCollection(
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)),
            RowSpacing = 0,
        };
        grid.Add(navBar,        0, 0);
        grid.Add(canvasWrapper, 0, 1);

        Content = grid;

        UpdateNavBar();
    }

    // ── Layout ────────────────────────────────────────────────────────────────

    private void Refresh()
    {
        UpdateNavBar();
        _canvas.Invalidate();
    }

    private void UpdateNavBar()
    {
        int end = Math.Min(_pageStart + 8, MaxYear);
        _rangeLabel.Text = $"{_pageStart} – {end}";
        _prevBtn.IsEnabled = _pageStart - 9 >= MinYear;
        _nextBtn.IsEnabled = _pageStart + 9 <= MaxYear;
    }

    private void OnSelectedYearChanged()
    {
        if (SelectedYear < _pageStart || SelectedYear >= _pageStart + 9)
        {
            _pageStart = PageStartFor(SelectedYear);
            UpdateNavBar();
        }
        _canvas.Invalidate();
    }

    // ── Drawing ───────────────────────────────────────────────────────────────

    internal void Draw(ICanvas canvas, RectF rect)
    {
        if (rect.Width <= 0) return;

        float cellW = rect.Width  / 3f;
        float cellH = rect.Height / 3f; // fills allocated height equally across 3 rows

        for (int i = 0; i < 9; i++)
        {
            int year = _pageStart + i;
            if (year > MaxYear) break;

            int col = i % 3;
            int row = i / 3;
            float x = col * cellW;
            float y = row * cellH;

            bool selected = year == SelectedYear;
            bool isToday  = year == DateTime.Today.Year;
            bool disabled = year < MinYear || year > MaxYear;

            DrawCell(canvas, year.ToString(), x, y, cellW, cellH,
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

    // ── Tap detection ─────────────────────────────────────────────────────────

    private void OnTapped(object? sender, TappedEventArgs args)
    {
        var wrapper = sender as View ?? this;
        var pos = args.GetPosition(wrapper);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            double w = _canvas.Width > 0 ? _canvas.Width : Width;
            if (w <= 0 || pos is null) return;

            float cellW = (float)w / 3f;
            float cellH = (float)_canvas.Height / 3f;

            int col = Math.Clamp((int)(pos.Value.X / cellW), 0, 2);
            int row = Math.Clamp((int)(pos.Value.Y / cellH), 0, 2);
            int year = _pageStart + row * 3 + col;

            if (year < MinYear || year > MaxYear) return;

            YearSelected?.Invoke(this, year);
        });
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static int PageStartFor(int year) => year - (year % 9 == 0 ? 9 : year % 9) + 1;

    // ── Inner canvas ─────────────────────────────────────────────────────────

    private sealed class DrawingCanvas : GraphicsView, IDrawable
    {
        private readonly GridYearPicker _owner;
        public DrawingCanvas(GridYearPicker owner) { _owner = owner; Drawable = this; }
        public void Draw(ICanvas canvas, RectF rect) => _owner.Draw(canvas, rect);
    }
}
