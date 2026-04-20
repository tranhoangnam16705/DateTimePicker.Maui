using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using DateTimePickerControl.Controls.HorizontalDatePicker.Models;

namespace DateTimePickerControl.Controls.HorizontalDatePicker;

public enum HorizontalPickerMode { Strip, Month, Year }

/// <summary>
/// Private ViewModel owned by HorizontalDatePicker.
/// Manages day strip, month picker, and year picker state.
/// </summary>
internal class HorizontalDatePickerViewModel : INotifyPropertyChanged
{
    private DateTime? _selectedDate;
    private DateTime? _minDate;
    private DateTime? _maxDate;
    private Color _selectedColor = Color.FromArgb("#FF0000");
    private Color _textColor     = Color.FromArgb("#1C1C1E");
    private int _daysBefore = 30;
    private int _daysAfter  = 365;

    // ── Picker mode ───────────────────────────────────────────────────────────
    private HorizontalPickerMode _mode = HorizontalPickerMode.Strip;
    private int _pickerYear;
    private int _pickerDecadeStart;
    private int _pendingMonth;

    public HorizontalPickerMode Mode
    {
        get => _mode;
        private set
        {
            var prev = _mode;
            if (prev == value) return;
            _mode = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HeaderTitle));
            OnPropertyChanged(nameof(ShowPickerNav));
            ModeChanged?.Invoke(prev, value);
        }
    }

    public event Action<HorizontalPickerMode, HorizontalPickerMode>? ModeChanged;

    public string HeaderTitle
    {
        get
        {
            var d = _selectedDate ?? DateTime.Today;
            return _mode switch
            {
                HorizontalPickerMode.Month => $"{_pickerYear}",
                HorizontalPickerMode.Year  => $"{_pickerDecadeStart} – {_pickerDecadeStart + 9}",
                _                          => $"tháng {d.Month} năm {d.Year}",
            };
        }
    }

    public bool ShowPickerNav => _mode != HorizontalPickerMode.Strip;

    // ── Collections ───────────────────────────────────────────────────────────
    public ObservableCollection<HorizontalDayItem> Days         { get; } = new();
    public ObservableCollection<HPickerItem>       PickerMonths { get; } = new();
    public ObservableCollection<HPickerItem>       PickerYears  { get; } = new();

    // ── Commands ──────────────────────────────────────────────────────────────
    public ICommand DayTappedCommand   { get; }
    public ICommand TitleTappedCommand { get; }
    public ICommand PickerPrevCommand  { get; }
    public ICommand PickerNextCommand  { get; }

    public HorizontalDatePickerViewModel()
    {
        DayTappedCommand = new Command<HorizontalDayItem>(OnDayTapped, d => d?.IsDisabled == false);

        TitleTappedCommand = new Command(() =>
        {
            if (_mode == HorizontalPickerMode.Strip)
            {
                var d = _selectedDate ?? DateTime.Today;
                _pickerYear        = d.Year;
                _pickerDecadeStart = DecadeStart(_pickerYear);
                RebuildPickerMonths();
                Mode = HorizontalPickerMode.Month;
            }
            else
            {
                Mode = HorizontalPickerMode.Strip;
            }
        });

        PickerPrevCommand = new Command(() =>
        {
            if (_mode == HorizontalPickerMode.Month)
            {
                _pickerYear--;
                RebuildPickerMonths();
                OnPropertyChanged(nameof(HeaderTitle));
            }
            else if (_mode == HorizontalPickerMode.Year)
            {
                _pickerDecadeStart -= 10;
                RebuildPickerYears();
            }
        });

        PickerNextCommand = new Command(() =>
        {
            if (_mode == HorizontalPickerMode.Month)
            {
                _pickerYear++;
                RebuildPickerMonths();
                OnPropertyChanged(nameof(HeaderTitle));
            }
            else if (_mode == HorizontalPickerMode.Year)
            {
                _pickerDecadeStart += 10;
                RebuildPickerYears();
            }
        });
    }

    // ── Initialization ────────────────────────────────────────────────────────

    public void Initialize(
        DateTime? minDate, DateTime? maxDate,
        DateTime? initialSelected,
        Color selectedColor, Color textColor,
        int daysBefore = 30, int daysAfter = 365)
    {
        _minDate       = minDate;
        _maxDate       = maxDate;
        _selectedColor = selectedColor;
        _textColor     = textColor;
        _daysBefore    = daysBefore;
        _daysAfter     = daysAfter;

        BuildDays(minDate, maxDate, daysBefore, daysAfter);

        if (initialSelected.HasValue)
            ApplySelection(initialSelected, broadcast: false);
    }

    public void ApplyColors(Color selectedColor, Color textColor)
    {
        _selectedColor = selectedColor;
        _textColor     = textColor;

        foreach (var d in Days)
        {
            d.SelectedColor = selectedColor;
            d.TextColor     = textColor;
        }
    }

    public void ApplyExternalSelection(DateTime? selected)
    {
        ApplySelection(selected, broadcast: false);
        OnPropertyChanged(nameof(HeaderTitle));
    }

    // ── Month picker ──────────────────────────────────────────────────────────

    private void RebuildPickerMonths()
    {
        PickerMonths.Clear();
        int selMonth = (_selectedDate?.Year == _pickerYear) ? (_selectedDate?.Month ?? 0) : 0;
        for (int m = 1; m <= 12; m++)
        {
            PickerMonths.Add(new HPickerItem
            {
                Value         = m,
                Label         = $"T.{m}",
                IsSelected    = m == selMonth,
                IsDisabled    = IsMonthDisabled(m, _pickerYear),
                IsToday       = m == DateTime.Today.Month && _pickerYear == DateTime.Today.Year,
                SelectedColor = _selectedColor,
                TextColor     = _textColor,
            });
        }
    }

    private bool IsMonthDisabled(int month, int year)
    {
        if (year <= 0) return false;
        var first = new DateTime(year, month, 1);
        var last  = first.AddMonths(1).AddDays(-1);
        if (_minDate.HasValue && last  < _minDate.Value.Date) return true;
        if (_maxDate.HasValue && first > _maxDate.Value.Date) return true;
        return false;
    }

    public void OnPickerMonthSelected(int month)
    {
        if (IsMonthDisabled(month, _pickerYear)) return;
        _pendingMonth      = month;
        _pickerDecadeStart = DecadeStart(_pickerYear);
        RebuildPickerYears();
        Mode = HorizontalPickerMode.Year;
    }

    // ── Year picker ───────────────────────────────────────────────────────────

    private void RebuildPickerYears()
    {
        PickerYears.Clear();
        int minY = _minDate?.Year ?? 1900;
        int maxY = _maxDate?.Year ?? 2100;

        for (int y = _pickerDecadeStart; y < _pickerDecadeStart + 10; y++)
        {
            if (y < minY || y > maxY) continue;
            PickerYears.Add(new HPickerItem
            {
                Value         = y,
                Label         = y.ToString(),
                IsSelected    = y == _pickerYear,
                IsDisabled    = false,
                IsToday       = y == DateTime.Today.Year,
                SelectedColor = _selectedColor,
                TextColor     = _textColor,
            });
        }
        OnPropertyChanged(nameof(HeaderTitle));
    }

    public void OnPickerYearSelected(int year)
    {
        var target = new DateTime(year, _pendingMonth, 1);
        if (_minDate.HasValue && target < _minDate.Value) target = _minDate.Value.Date;
        if (_maxDate.HasValue && target > _maxDate.Value) target = _maxDate.Value.Date;

        Mode = HorizontalPickerMode.Strip;
        NavigationRequested?.Invoke(target);
    }

    /// <summary>Fired after year selection to scroll the day strip to the target date.</summary>
    public event Action<DateTime>? NavigationRequested;

    // ── Day list ──────────────────────────────────────────────────────────────

    private void BuildDays(DateTime? minDate, DateTime? maxDate, int before, int after,
                           DateTime? pivot = null)
    {
        Days.Clear();
        var center = (pivot ?? DateTime.Today).Date;
        var from   = center.AddDays(-before);
        var to     = center.AddDays(after);

        if (minDate.HasValue && from < minDate.Value) from = minDate.Value.Date;
        if (maxDate.HasValue && to   > maxDate.Value) to   = maxDate.Value.Date;

        for (var d = from.Date; d <= to.Date; d = d.AddDays(1))
        {
            bool disabled =
                (minDate.HasValue && d < minDate.Value.Date) ||
                (maxDate.HasValue && d > maxDate.Value.Date);

            Days.Add(new HorizontalDayItem
            {
                Date          = d,
                IsDisabled    = disabled,
                SelectedColor = _selectedColor,
                TextColor     = _textColor,
            });
        }
    }

    /// <summary>
    /// Rebuilds the day list centred on <paramref name="pivot"/>.
    /// Called when the user navigates to a month/year outside the current strip range.
    /// </summary>
    public void RebuildAroundDate(DateTime pivot)
    {
        BuildDays(_minDate, _maxDate, _daysBefore, _daysAfter, pivot);

        // Restore selection
        if (_selectedDate.HasValue)
        {
            var sel = _selectedDate.Value.Date;
            foreach (var d in Days)
                d.IsSelected = d.Date.Date == sel;
        }
    }

    // ── Selection ─────────────────────────────────────────────────────────────

    private void OnDayTapped(HorizontalDayItem item)
    {
        if (item.IsDisabled) return;
        ApplySelection(item.Date, broadcast: true);
    }

    private void ApplySelection(DateTime? selected, bool broadcast)
    {
        var sel = selected?.Date;
        _selectedDate = sel;

        foreach (var d in Days)
            d.IsSelected = sel.HasValue && d.Date.Date == sel.Value;

        OnPropertyChanged(nameof(HeaderTitle));

        if (broadcast) SelectionChanged?.Invoke(sel);
    }

    public event Action<DateTime?>? SelectionChanged;

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static int DecadeStart(int year) => year - (year % 10);

    // ── INotifyPropertyChanged ────────────────────────────────────────────────
    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
