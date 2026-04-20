using DateTimePickerControl.Controls.DateRangePicker.Models;

namespace DateTimePickerControl.Controls.DateRangePicker;

/// <summary>
/// Reusable date-range picker ContentView.
///
/// Usage:
///   &lt;controls:DateRangePicker
///       StartDate="{Binding Start}"
///       EndDate="{Binding End}"
///       RangeSelected="OnRangeSelected" /&gt;
///
/// The control is fully self-contained — it owns its own ViewModel and
/// never requires a specific parent ViewModel to function.
/// </summary>
public partial class DateRangePicker : ContentView
{
    // ── Internal ViewModel (private — never exposed) ──────────────────────
    private readonly DateRangePickerViewModel _vm;
    private bool _suppressExternalSync; // prevents feedback loops

    // ══════════════════════════════════════════════════════════════════════
    // BindableProperties
    // ══════════════════════════════════════════════════════════════════════

    #region StartDate

    public static readonly BindableProperty StartDateProperty = BindableProperty.Create(
        nameof(StartDate),
        typeof(DateTime?),
        typeof(DateRangePicker),
        defaultValue: null,
        propertyChanged: OnStartDateChanged);

    public DateTime? StartDate
    {
        get => (DateTime?)GetValue(StartDateProperty);
        set => SetValue(StartDateProperty, value);
    }

    private static void OnStartDateChanged(BindableObject b, object oldVal, object newVal)
    {
        var ctrl = (DateRangePicker)b;
        if (ctrl._suppressExternalSync) return;
        ctrl._vm.ApplyExternalSelection((DateTime?)newVal, ctrl.EndDate);
    }

    #endregion

    #region EndDate

    public static readonly BindableProperty EndDateProperty = BindableProperty.Create(
        nameof(EndDate),
        typeof(DateTime?),
        typeof(DateRangePicker),
        defaultValue: null,
        propertyChanged: OnEndDateChanged);

    public DateTime? EndDate
    {
        get => (DateTime?)GetValue(EndDateProperty);
        set => SetValue(EndDateProperty, value);
    }

    private static void OnEndDateChanged(BindableObject b, object oldVal, object newVal)
    {
        var ctrl = (DateRangePicker)b;
        if (ctrl._suppressExternalSync) return;
        ctrl._vm.ApplyExternalSelection(ctrl.StartDate, (DateTime?)newVal);
    }

    #endregion

    #region MinDate

    public static readonly BindableProperty MinDateProperty = BindableProperty.Create(
        nameof(MinDate),
        typeof(DateTime?),
        typeof(DateRangePicker),
        defaultValue: null,
        propertyChanged: (b, _, _) => ((DateRangePicker)b).RebuildCalendar());

    public DateTime? MinDate
    {
        get => (DateTime?)GetValue(MinDateProperty);
        set => SetValue(MinDateProperty, value);
    }

    #endregion

    #region MaxDate

    public static readonly BindableProperty MaxDateProperty = BindableProperty.Create(
        nameof(MaxDate),
        typeof(DateTime?),
        typeof(DateRangePicker),
        defaultValue: null,
        propertyChanged: (b, _, _) => ((DateRangePicker)b).RebuildCalendar());

    public DateTime? MaxDate
    {
        get => (DateTime?)GetValue(MaxDateProperty);
        set => SetValue(MaxDateProperty, value);
    }

    #endregion

    #region SelectedColor

    public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
        nameof(SelectedColor),
        typeof(Color),
        typeof(DateRangePicker),
        defaultValue: Color.FromArgb("#FF0000"),
        propertyChanged: (b, _, _) => ((DateRangePicker)b).PushColorsToVm());

    public Color SelectedColor
    {
        get => (Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    #endregion

    #region RangeColor

    public static readonly BindableProperty RangeColorProperty = BindableProperty.Create(
        nameof(RangeColor),
        typeof(Color),
        typeof(DateRangePicker),
        defaultValue: Color.FromArgb("#FDEAEA"),
        propertyChanged: (b, _, _) => ((DateRangePicker)b).PushColorsToVm());

    public Color RangeColor
    {
        get => (Color)GetValue(RangeColorProperty);
        set => SetValue(RangeColorProperty, value);
    }

    #endregion

    #region TextColor

    public static readonly BindableProperty TextColorProperty = BindableProperty.Create(
        nameof(TextColor),
        typeof(Color),
        typeof(DateRangePicker),
        defaultValue: Color.FromArgb("#1C1C1E"),
        propertyChanged: (b, _, _) => ((DateRangePicker)b).PushColorsToVm());

    public Color TextColor
    {
        get => (Color)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    #endregion

    #region MonthsToShow

    public static readonly BindableProperty MonthsToShowProperty = BindableProperty.Create(
        nameof(MonthsToShow),
        typeof(int),
        typeof(DateRangePicker),
        defaultValue: 13,
        propertyChanged: (b, _, _) => ((DateRangePicker)b).RebuildCalendar());

    /// <summary>Total number of months to render ahead of today (default 13).</summary>
    public int MonthsToShow
    {
        get => (int)GetValue(MonthsToShowProperty);
        set => SetValue(MonthsToShowProperty, value);
    }

    #endregion

    // ══════════════════════════════════════════════════════════════════════
    // Constructor
    // ══════════════════════════════════════════════════════════════════════

    public DateRangePicker()
    {
        _vm = new DateRangePickerViewModel();

        _vm.SelectionChanged += OnVmSelectionChanged;

        BindingContext = _vm;

        InitializeComponent();

        // Build calendar then scroll to target month once layout is ready
        Loaded += async (_, _) =>
        {
            RebuildCalendar();
            await ScrollToTargetAsync();
        };
    }

    // ══════════════════════════════════════════════════════════════════════
    // Private helpers
    // ══════════════════════════════════════════════════════════════════════

    private void RebuildCalendar()
    {
        _vm.Initialize(
            MinDate, MaxDate,
            StartDate, EndDate,
            SelectedColor, RangeColor, TextColor,
            monthsBefore: 12,
            monthsAfter: MonthsToShow - 1);
    }

    /// <summary>
    /// Scrolls the CollectionView to the selected start month,
    /// or to the current month if nothing is selected yet.
    /// </summary>
    private async Task ScrollToTargetAsync()
    {
        var target = (StartDate ?? DateTime.Today).Date;

        int index = -1;
        for (int i = 0; i < _vm.Months.Count; i++)
        {
            if (_vm.Months[i].Year == target.Year &&
                _vm.Months[i].Month == target.Month) { index = i; break; }
        }
        if (index < 0) return;

        await Task.Delay(100);
        CalendarCollection.ScrollTo(
            _vm.Months[index], null, ScrollToPosition.Start, animate: false);
    }

    private void PushColorsToVm()
        => _vm.ApplyColors(SelectedColor, RangeColor, TextColor);

    // ── VM → control surface ─────────────────────────────────────────────

    private void OnVmSelectionChanged(DateTime? start, DateTime? end)
    {
        // Keep BindableProperties in sync during interactive selection
        _suppressExternalSync = true;
        StartDate = start;
        EndDate   = end;
        _suppressExternalSync = false;
    }
}

// ── Event args ────────────────────────────────────────────────────────────

/// <summary>Carries start and end dates when the user confirms a range.</summary>
public class DateRangeSelectedEventArgs : EventArgs
{
    public DateTime StartDate { get; }
    public DateTime EndDate   { get; }

    public DateRangeSelectedEventArgs(DateTime start, DateTime end)
    {
        StartDate = start;
        EndDate   = end;
    }
}
