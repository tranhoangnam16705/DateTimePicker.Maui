using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DateTimePickerControl.Controls.HorizontalDatePicker.Models;

/// <summary>
/// Represents a single day cell in the horizontal date strip.
/// Uses INotifyPropertyChanged so the CollectionView DataTemplate updates live.
/// </summary>
public class HorizontalDayItem : INotifyPropertyChanged
{
    private bool  _isSelected;
    private Color _selectedColor = Color.FromArgb("#FF0000");
    private Color _textColor     = Color.FromArgb("#1C1C1E");

    public DateTime Date       { get; init; }
    public bool     IsDisabled { get; init; }

    // ── Derived data ──────────────────────────────────────────────────────────
    public bool   IsToday      => Date.Date == DateTime.Today;
    public string DayNumber    => Date.Day.ToString();
    public string DayOfWeekText => DayAbbrev(Date.DayOfWeek);

    /// <summary>Month label shown above every day cell.</summary>
    public string MonthLabel => $"T.{Date.Month}";

    // ── Selection ─────────────────────────────────────────────────────────────
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            // Notify all visual-dependent props
            OnPropertyChanged();
            OnPropertyChanged(nameof(CircleColor));
            OnPropertyChanged(nameof(DayNumberColor));
            OnPropertyChanged(nameof(DayOfWeekColor));
        }
    }

    // ── Colors ────────────────────────────────────────────────────────────────
    public Color SelectedColor
    {
        get => _selectedColor;
        set
        {
            if (_selectedColor == value) return;
            _selectedColor = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CircleColor));
            OnPropertyChanged(nameof(DayOfWeekColor));
            OnPropertyChanged(nameof(TodayRingColor));
        }
    }

    public Color TextColor
    {
        get => _textColor;
        set
        {
            if (_textColor == value) return;
            _textColor = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DayNumberColor));
            OnPropertyChanged(nameof(DayOfWeekColor));
        }
    }

    // ── Visual computed props (bound in DataTemplate) ─────────────────────────
    public Color CircleColor    => IsSelected ? SelectedColor : Colors.Transparent;
    public Color TodayRingColor => IsToday && !IsSelected ? SelectedColor : Colors.Transparent;

    public Color DayNumberColor
    {
        get
        {
            if (IsSelected)  return Colors.White;
            if (IsDisabled)  return Color.FromArgb("#C0C0C0");
            return TextColor;
        }
    }

    public Color DayOfWeekColor
    {
        get
        {
            if (IsToday && !IsSelected)              return SelectedColor;
            if (IsDisabled)                          return Color.FromArgb("#C0C0C0");
            if (Date.DayOfWeek == DayOfWeek.Sunday)  return Color.FromArgb("#C0392B");
            return Color.FromArgb("#8A8A8E");
        }
    }

    // ── INotifyPropertyChanged ────────────────────────────────────────────────
    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static string DayAbbrev(DayOfWeek dow) => dow switch
    {
        DayOfWeek.Monday    => "T2",
        DayOfWeek.Tuesday   => "T3",
        DayOfWeek.Wednesday => "T4",
        DayOfWeek.Thursday  => "T5",
        DayOfWeek.Friday    => "T6",
        DayOfWeek.Saturday  => "T7",
        DayOfWeek.Sunday    => "CN",
        _                   => string.Empty,
    };
}
