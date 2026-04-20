using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using DateTimePickerControl.Controls.GridDatePicker.Models;

namespace DateTimePickerControl.Controls.GridDatePicker;

public enum PickerMode { Calendar, Month, Year }

/// <summary>
/// Private ViewModel owned exclusively by the GridDatePicker control.
///
/// Navigation flow:
///   Calendar ──[tap title]──► Month ──[tap month]──► Year ──[tap year]──► Calendar
///             ◄──[tap title]──        ◄──[tap title]──
/// </summary>
internal class GridDatePickerViewModel : INotifyPropertyChanged
{
    // ── State ─────────────────────────────────────────────────────────────────
    private DateTime? _selectedDate;
    private DateTime  _currentMonthDate = DateTime.Today;

    // ── Constraints ───────────────────────────────────────────────────────────
    private DateTime? _minDate;
    private DateTime? _maxDate;

    // ── Colors ────────────────────────────────────────────────────────────────
    private Color _selectedColor = Color.FromArgb("#FF0000");
    private Color _textColor     = Color.FromArgb("#1C1C1E");

    // ── Current calendar month ────────────────────────────────────────────────
    private GridMonthModel? _currentMonth;
    public GridMonthModel? CurrentMonth
    {
        get => _currentMonth;
        private set { _currentMonth = value; OnPropertyChanged(); }
    }

    public DateTime? SelectedDate
    {
        get => _selectedDate;
        private set { _selectedDate = value; OnPropertyChanged(); }
    }

    // ── Picker mode ───────────────────────────────────────────────────────────
    private PickerMode _mode = PickerMode.Calendar;
    public PickerMode Mode
    {
        get => _mode;
        private set
        {
            var prev = _mode;
            if (prev == value) return;
            _mode = value;
            OnPropertyChanged();
            ModeChanged?.Invoke(prev, value);
        }
    }

    /// <summary>Fired when picker mode changes. View uses this to animate.</summary>
    public event Action<PickerMode, PickerMode>? ModeChanged;

    // ── Picker year/month (bound to GridYearPicker & GridMonthPicker) ──────────
    private int _pickerYear;
    private int _pendingMonth; // month chosen in MonthPicker, waiting for year

    public int PickerYear
    {
        get => _pickerYear;
        private set { _pickerYear = value; OnPropertyChanged(); }
    }

    /// <summary>Month to highlight in GridMonthPicker (current calendar month, if same year).</summary>
    public int PickerDisplayMonth
        => _pickerYear == _currentMonthDate.Year ? _currentMonthDate.Month : 0;

    // ── Commands ──────────────────────────────────────────────────────────────
    public ICommand DayTappedCommand     { get; }
    public ICommand PreviousMonthCommand { get; }
    public ICommand NextMonthCommand     { get; }
    public ICommand TitleTappedCommand   { get; }

    // ── Constructor ───────────────────────────────────────────────────────────
    public GridDatePickerViewModel()
    {
        DayTappedCommand     = new Command<GridDayItem>(OnDayTapped, d => d?.IsDisabled == false && !d.IsEmpty);
        PreviousMonthCommand = new Command(GoToPrevious, CanGoToPrevious);
        NextMonthCommand     = new Command(GoToNext,     CanGoToNext);

        TitleTappedCommand = new Command(() =>
        {
            if (_mode == PickerMode.Calendar)
            {
                // Open month picker, sync year
                PickerYear = _currentMonthDate.Year;
                OnPropertyChanged(nameof(PickerDisplayMonth));
                Mode = PickerMode.Month;
            }
            else
            {
                // Cancel — return to calendar from any picker state
                Mode = PickerMode.Calendar;
            }
        });
    }

    // ── Initialization ────────────────────────────────────────────────────────

    public void Initialize(
        DateTime? minDate, DateTime? maxDate,
        DateTime? initialSelected,
        Color selectedColor, Color textColor)
    {
        _minDate       = minDate;
        _maxDate       = maxDate;
        _selectedColor = selectedColor;
        _textColor     = textColor;

        _currentMonthDate = (initialSelected ?? DateTime.Today).Date;
        _pickerYear       = _currentMonthDate.Year;
        _mode             = PickerMode.Calendar;

        RebuildCurrentMonth();
        RefreshNavCommands();

        if (initialSelected.HasValue)
            ApplySelection(initialSelected, broadcast: false);
    }

    public void ApplyColors(Color selectedColor, Color textColor)
    {
        _selectedColor = selectedColor;
        _textColor     = textColor;
        CurrentMonth?.UpdateColors(selectedColor, textColor);
    }

    public void ApplyExternalSelection(DateTime? selected)
    {
        if (selected.HasValue)
        {
            var t = selected.Value.Date;
            if (t.Year != _currentMonthDate.Year || t.Month != _currentMonthDate.Month)
            {
                _currentMonthDate = new DateTime(t.Year, t.Month, 1);
                RebuildCurrentMonth();
                RefreshNavCommands();
            }
        }
        ApplySelection(selected, broadcast: false);
    }

    // ── Picker callbacks (called by View event handlers) ──────────────────────

    /// <summary>User tapped a month in GridMonthPicker → remember it and open YearPicker.</summary>
    public void OnPickerMonthSelected(int month)
    {
        _pendingMonth = month;
        Mode = PickerMode.Year;
    }

    /// <summary>User tapped a year in GridYearPicker → navigate and close picker.</summary>
    public void OnPickerYearSelected(int year)
    {
        _currentMonthDate = new DateTime(year, _pendingMonth, 1);
        Mode              = PickerMode.Calendar;
        RebuildCurrentMonth();
        RefreshNavCommands();
    }

    // ── Calendar navigation ───────────────────────────────────────────────────

    private void GoToPrevious()
    {
        _currentMonthDate = _currentMonthDate.AddMonths(-1);
        RebuildCurrentMonth();
        RefreshNavCommands();
    }

    private void GoToNext()
    {
        _currentMonthDate = _currentMonthDate.AddMonths(1);
        RebuildCurrentMonth();
        RefreshNavCommands();
    }

    private bool CanGoToPrevious()
    {
        if (!_minDate.HasValue) return true;
        return new DateTime(_currentMonthDate.Year, _currentMonthDate.Month, 1)
             > new DateTime(_minDate.Value.Year, _minDate.Value.Month, 1);
    }

    private bool CanGoToNext()
    {
        if (!_maxDate.HasValue) return true;
        return new DateTime(_currentMonthDate.Year, _currentMonthDate.Month, 1)
             < new DateTime(_maxDate.Value.Year, _maxDate.Value.Month, 1);
    }

    private void RefreshNavCommands()
    {
        ((Command)PreviousMonthCommand).ChangeCanExecute();
        ((Command)NextMonthCommand).ChangeCanExecute();
    }

    // ── Month building ────────────────────────────────────────────────────────

    private void RebuildCurrentMonth()
    {
        var m = new GridMonthModel(
            _currentMonthDate.Year, _currentMonthDate.Month,
            DayTappedCommand,
            _selectedColor, _textColor,
            _minDate, _maxDate);
        m.UpdateSelection(_selectedDate);
        CurrentMonth = m;
    }

    // ── Selection logic ───────────────────────────────────────────────────────

    private void OnDayTapped(GridDayItem day)
    {
        if (day.IsEmpty || day.IsDisabled) return;
        ApplySelection(day.Date!.Value.Date, broadcast: true);
    }

    private void ApplySelection(DateTime? selected, bool broadcast)
    {
        SelectedDate = selected;
        CurrentMonth?.UpdateSelection(selected);
        CurrentMonth?.RaiseDrawingInvalidated();
        if (broadcast) SelectionChanged?.Invoke(selected);
    }

    public event Action<DateTime?>? SelectionChanged;

    // ── INotifyPropertyChanged ────────────────────────────────────────────────
    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
