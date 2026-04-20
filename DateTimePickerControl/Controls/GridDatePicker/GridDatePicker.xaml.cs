namespace DateTimePickerControl.Controls.GridDatePicker;

public partial class GridDatePicker : ContentView
{
    private readonly GridDatePickerViewModel _vm;
    private bool _suppressExternalSync;
    private bool _animating;

    // ══════════════════════════════════════════════════════════════════════════
    // BindableProperties
    // ══════════════════════════════════════════════════════════════════════════

    #region SelectedDate
    public static readonly BindableProperty SelectedDateProperty = BindableProperty.Create(
        nameof(SelectedDate), typeof(DateTime?), typeof(GridDatePicker), null,
        propertyChanged: (b, _, v) =>
        {
            var c = (GridDatePicker)b;
            if (!c._suppressExternalSync) c._vm.ApplyExternalSelection((DateTime?)v);
        });
    public DateTime? SelectedDate
    {
        get => (DateTime?)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }
    #endregion

    #region MinDate
    public static readonly BindableProperty MinDateProperty = BindableProperty.Create(
        nameof(MinDate), typeof(DateTime?), typeof(GridDatePicker), null,
        propertyChanged: (b, _, _) => ((GridDatePicker)b).ReinitializeVm());
    public DateTime? MinDate
    {
        get => (DateTime?)GetValue(MinDateProperty);
        set => SetValue(MinDateProperty, value);
    }
    #endregion

    #region MaxDate
    public static readonly BindableProperty MaxDateProperty = BindableProperty.Create(
        nameof(MaxDate), typeof(DateTime?), typeof(GridDatePicker), null,
        propertyChanged: (b, _, _) => ((GridDatePicker)b).ReinitializeVm());
    public DateTime? MaxDate
    {
        get => (DateTime?)GetValue(MaxDateProperty);
        set => SetValue(MaxDateProperty, value);
    }
    #endregion

    #region SelectedColor
    public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
        nameof(SelectedColor), typeof(Color), typeof(GridDatePicker),
        Color.FromArgb("#FF0000"),
        propertyChanged: (b, _, _) => ((GridDatePicker)b).PushColorsToVm());
    public Color SelectedColor
    {
        get => (Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }
    #endregion

    #region TextColor
    public static readonly BindableProperty TextColorProperty = BindableProperty.Create(
        nameof(TextColor), typeof(Color), typeof(GridDatePicker),
        Color.FromArgb("#1C1C1E"),
        propertyChanged: (b, _, _) => ((GridDatePicker)b).PushColorsToVm());
    public Color TextColor
    {
        get => (Color)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }
    #endregion

    // ══════════════════════════════════════════════════════════════════════════
    // Constructor
    // ══════════════════════════════════════════════════════════════════════════

    public GridDatePicker()
    {
        _vm = new GridDatePickerViewModel();
        _vm.SelectionChanged += OnVmSelectionChanged;
        _vm.ModeChanged      += OnModeChanged;

        BindingContext = _vm;
        InitializeComponent();

        Loaded += (_, _) => ReinitializeVm();
    }

    // ══════════════════════════════════════════════════════════════════════════
    // Picker event handlers (from GridMonthPicker / GridYearPicker)
    // ══════════════════════════════════════════════════════════════════════════

    private void OnPickerMonthSelected(object sender, int month)
        => _vm.OnPickerMonthSelected(month);

    private void OnPickerYearSelected(object sender, int year)
        => _vm.OnPickerYearSelected(year);

    // ══════════════════════════════════════════════════════════════════════════
    // Swipe
    // ══════════════════════════════════════════════════════════════════════════

    private void OnSwiped(object sender, SwipedEventArgs e)
    {
        if (_vm.Mode != PickerMode.Calendar) return;
        if (e.Direction == SwipeDirection.Left  && _vm.NextMonthCommand.CanExecute(null))
            _vm.NextMonthCommand.Execute(null);
        else if (e.Direction == SwipeDirection.Right && _vm.PreviousMonthCommand.CanExecute(null))
            _vm.PreviousMonthCommand.Execute(null);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // Mode animation
    // ══════════════════════════════════════════════════════════════════════════

    private async void OnModeChanged(PickerMode from, PickerMode to)
    {
        if (_animating) return;
        _animating = true;

        View outgoing = SectionFor(from);
        View incoming = SectionFor(to);

        // Show/hide prev/next buttons only in Calendar mode
        bool showNavBtns = to == PickerMode.Calendar;
        PrevBtn.IsVisible = showNavBtns;
        NextBtn.IsVisible = showNavBtns;

        // Prepare incoming (keep in layout, just hidden + offset)
        incoming.Opacity          = 0;
        incoming.TranslationY     = 18;
        incoming.InputTransparent = false;

        // Animate out + in in parallel
        await Task.WhenAll(
            // outgoing: fade + slide up
            outgoing.FadeToAsync(0, 160, Easing.CubicIn),
            outgoing.TranslateToAsync(0, -10, 160, Easing.CubicIn),
            // incoming: fade + slide in from below
            incoming.FadeToAsync(1, 220, Easing.CubicOut),
            incoming.TranslateToAsync(0, 0, 220, Easing.CubicOut));

        outgoing.InputTransparent = true;
        outgoing.TranslationY     = 0;

        _animating = false;
    }

    private View SectionFor(PickerMode mode) => mode switch
    {
        PickerMode.Month    => MonthPickerSection,
        PickerMode.Year     => YearPickerSection,
        _                   => CalendarSection,
    };

    // ══════════════════════════════════════════════════════════════════════════
    // Private helpers
    // ══════════════════════════════════════════════════════════════════════════

    private void ReinitializeVm()
    {
        _vm.Initialize(MinDate, MaxDate, SelectedDate, SelectedColor, TextColor);
    }

    private void PushColorsToVm()
        => _vm.ApplyColors(SelectedColor, TextColor);

    private void OnVmSelectionChanged(DateTime? selected)
    {
        _suppressExternalSync = true;
        SelectedDate          = selected;
        _suppressExternalSync = false;
    }
}
