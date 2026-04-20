using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using DateTimePickerControl.Controls.DateRangePicker.Models;

namespace DateTimePickerControl.Controls.DateRangePicker;

/// <summary>
/// Private ViewModel owned exclusively by the DateRangePicker control.
/// External pages never interact with this directly.
/// </summary>
internal class DateRangePickerViewModel : INotifyPropertyChanged
{
    // ── State ────────────────────────────────────────────────────────────────
    private DateTime? _startDate;
    private DateTime? _endDate;

    // ── Colors (mirrored from control BindableProperties) ───────────────────
    private Color _selectedColor = Color.FromArgb("#FF0000");
    private Color _rangeColor    = Color.FromArgb("#FDEAEA");
    private Color _textColor     = Color.FromArgb("#1C1C1E");

    // ── Public observable data ───────────────────────────────────────────────
    public ObservableCollection<MonthModel> Months { get; } = new();

    public DateTime? StartDate
    {
        get => _startDate;
        private set { _startDate = value; OnPropertyChanged(); }
    }

    public DateTime? EndDate
    {
        get => _endDate;
        private set { _endDate = value; OnPropertyChanged(); }
    }

    // ── Commands ─────────────────────────────────────────────────────────────
    public ICommand DayTappedCommand { get; }

    // ── Constructor ──────────────────────────────────────────────────────────
    public DateRangePickerViewModel()
    {
        DayTappedCommand = new Command<DayItemModel>(OnDayTapped, d => d?.IsDisabled == false && !d.IsEmpty);
    }

    // ── Initialization ───────────────────────────────────────────────────────

    public void Initialize(
        DateTime?  minDate,
        DateTime?  maxDate,
        DateTime?  initialStart,
        DateTime?  initialEnd,
        Color      selectedColor,
        Color      rangeColor,
        Color      textColor,
        int        monthsBefore = 0,
        int        monthsAfter  = 13)
    {
        _selectedColor = selectedColor;
        _rangeColor    = rangeColor;
        _textColor     = textColor;

        BuildMonths(minDate, maxDate, monthsBefore, monthsAfter);

        if (initialStart.HasValue)
            ApplySelection(initialStart, initialEnd, broadcast: false);
    }

    public void ApplyColors(Color selectedColor, Color rangeColor, Color textColor)
    {
        _selectedColor = selectedColor;
        _rangeColor    = rangeColor;
        _textColor     = textColor;

        foreach (var m in Months)
            m.UpdateColors(selectedColor, rangeColor, textColor);
    }

    /// <summary>Called when the control's StartDate/EndDate BindableProperty changes externally.</summary>
    public void ApplyExternalSelection(DateTime? start, DateTime? end)
        => ApplySelection(start, end, broadcast: false);

    // ── Month building ───────────────────────────────────────────────────────

    private void BuildMonths(DateTime? minDate, DateTime? maxDate, int before, int after)
    {
        Months.Clear();

        var pivot = DateTime.Today;
        var from  = pivot.AddMonths(-before);
        var to    = pivot.AddMonths(after);

        if (minDate.HasValue && from < minDate.Value)
            from = new DateTime(minDate.Value.Year, minDate.Value.Month, 1);
        if (maxDate.HasValue && to > maxDate.Value)
            to = new DateTime(maxDate.Value.Year, maxDate.Value.Month, 1);

        var cursor = new DateTime(from.Year, from.Month, 1);
        var limit  = new DateTime(to.Year,   to.Month,   1);

        while (cursor <= limit)
        {
            Months.Add(new MonthModel(
                cursor.Year, cursor.Month,
                DayTappedCommand,
                _selectedColor, _rangeColor, _textColor,
                minDate, maxDate));

            cursor = cursor.AddMonths(1);
        }
    }

    // ── Selection logic ──────────────────────────────────────────────────────

    private void OnDayTapped(DayItemModel day)
    {
        if (day.IsEmpty || day.IsDisabled) return;

        var tapped = day.Date!.Value.Date;

        if (!_startDate.HasValue || (_startDate.HasValue && _endDate.HasValue))
        {
            ApplySelection(tapped, null, broadcast: true);
        }
        else
        {
            if (tapped < _startDate.Value.Date)
                ApplySelection(tapped, null, broadcast: true);
            else if (tapped == _startDate.Value.Date)
                ApplySelection(tapped, tapped, broadcast: true);
            else
                ApplySelection(_startDate, tapped, broadcast: true);
        }
    }

    private void ApplySelection(DateTime? start, DateTime? end, bool broadcast)
    {
        StartDate = start;
        EndDate   = end;

        foreach (var month in Months)
        {
            month.UpdateSelection(start, end);
            month.RaiseDrawingInvalidated();
        }

        if (broadcast)
            SelectionChanged?.Invoke(start, end);
    }

    /// <summary>Fires during interactive selection so the control can relay to BindableProperty.</summary>
    public event Action<DateTime?, DateTime?>? SelectionChanged;

    // ── INotifyPropertyChanged ────────────────────────────────────────────────
    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
