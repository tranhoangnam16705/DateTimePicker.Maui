using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace DateTimePickerControl.Controls.DateRangePicker.Models;

/// <summary>
/// Represents a single day cell in the calendar grid.
/// Contains all visual state properties needed for binding.
/// </summary>
public class DayItemModel : INotifyPropertyChanged
{
    // ── Selection state backing fields ──────────────────────────────────────
    private bool _isStart;
    private bool _isEnd;
    private bool _isInRange;

    // ── Colors (injected by ViewModel so DataTemplate stays clean) ──────────
    public Color SelectedColor { get; set; } = Color.FromArgb("#FF0000");
    public Color RangeColor    { get; set; } = Color.FromArgb("#FDEAEA");
    public Color DefaultTextColor { get; set; } = Color.FromArgb("#1C1C1E");

    // ── Core data ───────────────────────────────────────────────────────────
    public DateTime? Date { get; init; }

    /// <summary>0 = Monday … 6 = Sunday position within the week row.</summary>
    public int WeekPosition { get; init; }

    public ICommand? TapCommand { get; set; }

    // ── Derived simple props ────────────────────────────────────────────────
    public bool IsOverflow { get; init; }  // day belongs to prev/next month
    public bool IsEmpty    => !Date.HasValue;
    public bool IsToday    => Date.HasValue && Date.Value.Date == DateTime.Today;
    public string DayText  => Date.HasValue ? Date.Value.Day.ToString() : string.Empty;

    private bool _isDisabled;
    public bool IsDisabled
    {
        get => _isDisabled;
        init => _isDisabled = value;
    }

    // ── Selection props (trigger full visual refresh on change) ─────────────
    public bool IsStart
    {
        get => _isStart;
        set { if (_isStart == value) return; _isStart = value; RefreshVisuals(); }
    }

    public bool IsEnd
    {
        get => _isEnd;
        set { if (_isEnd == value) return; _isEnd = value; RefreshVisuals(); }
    }

    public bool IsInRange
    {
        get => _isInRange;
        set { if (_isInRange == value) return; _isInRange = value; RefreshVisuals(); }
    }

    // ── Computed visual properties (bound directly in XAML) ─────────────────

    /// <summary>Show left-half range background strip.</summary>
    public bool ShowLeftStrip  => IsInRange && !IsStart;

    /// <summary>Show right-half range background strip.</summary>
    public bool ShowRightStrip => IsInRange && !IsEnd;

    /// <summary>Filled circle for start / end days.</summary>
    public bool ShowCircle => (IsStart || IsEnd) && !IsEmpty;

    /// <summary>Hollow ring to mark today when not selected.</summary>
    public bool ShowTodayRing => IsToday && !IsStart && !IsEnd && !IsOverflow;

    public Color CircleFill  => ShowCircle ? SelectedColor : Colors.Transparent;
    public Color LeftBgColor => ShowLeftStrip  ? RangeColor : Colors.Transparent;
    public Color RightBgColor=> ShowRightStrip ? RangeColor : Colors.Transparent;

    public Color TextColor
    {
        get
        {
            if (IsEmpty)            return Colors.Transparent;
            if (IsStart || IsEnd)   return Colors.White;
            if (IsOverflow)         return Color.FromArgb("#C0C0C0");
            if (IsDisabled)         return Color.FromArgb("#C0C0C0");
            return DefaultTextColor;
        }
    }

    // ── Batch update (called by MonthModel to avoid triple refresh) ─────────

    /// <summary>
    /// Update all three selection flags in one pass, firing change events only once.
    /// Avoids the cascading refresh that happens when setting IsStart/IsEnd/IsInRange
    /// individually through their property setters.
    /// </summary>
    internal void SetSelectionState(bool isStart, bool isEnd, bool isInRange)
    {
        bool changed = _isStart != isStart || _isEnd != isEnd || _isInRange != isInRange;
        if (!changed) return;

        _isStart   = isStart;
        _isEnd     = isEnd;
        _isInRange = isInRange;

        RefreshVisuals();
    }

    // ── INotifyPropertyChanged ───────────────────────────────────────────────
    public event PropertyChangedEventHandler? PropertyChanged;

    private void RefreshVisuals()
    {
        OnPropertyChanged(nameof(IsStart));
        OnPropertyChanged(nameof(IsEnd));
        OnPropertyChanged(nameof(IsInRange));
        OnPropertyChanged(nameof(ShowLeftStrip));
        OnPropertyChanged(nameof(ShowRightStrip));
        OnPropertyChanged(nameof(ShowCircle));
        OnPropertyChanged(nameof(ShowTodayRing));
        OnPropertyChanged(nameof(CircleFill));
        OnPropertyChanged(nameof(LeftBgColor));
        OnPropertyChanged(nameof(RightBgColor));
        OnPropertyChanged(nameof(TextColor));
    }

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
