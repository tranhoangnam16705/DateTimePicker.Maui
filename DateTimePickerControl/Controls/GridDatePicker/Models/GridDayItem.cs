using System.Windows.Input;

namespace DateTimePickerControl.Controls.GridDatePicker.Models;

/// <summary>
/// Represents a single day cell in the grid calendar.
/// State is read directly by the canvas — no INotifyPropertyChanged needed.
/// </summary>
public class GridDayItem
{
    public DateTime? Date        { get; init; }
    public int       WeekPosition { get; init; }
    public bool      IsDisabled  { get; init; }
    public ICommand? TapCommand  { get; set; }

    // Colors injected by ViewModel
    public Color SelectedColor   { get; set; } = Color.FromArgb("#FF0000");
    public Color DefaultTextColor { get; set; } = Color.FromArgb("#1C1C1E");

    // ── Selection state (set by ViewModel before canvas invalidation) ─────────
    public bool IsSelected { get; set; }

    // ── Derived ───────────────────────────────────────────────────────────────
    public bool   IsOverflow { get; init; }  // day belongs to prev/next month
    public bool   IsEmpty    => !Date.HasValue;
    public bool   IsToday    => Date.HasValue && Date.Value.Date == DateTime.Today;
    public string DayText    => Date.HasValue ? Date.Value.Day.ToString() : string.Empty;

    public Color TextColor
    {
        get
        {
            if (IsEmpty)      return Colors.Transparent;
            if (IsSelected)   return Colors.White;
            if (IsOverflow)   return Color.FromArgb("#C0C0C0");
            if (IsDisabled)   return Color.FromArgb("#C0C0C0");
            return DefaultTextColor;
        }
    }
}
