using System.Collections.ObjectModel;
using System.Windows.Input;

namespace DateTimePickerControl.Controls.GridDatePicker.Models;

/// <summary>
/// Represents one calendar month for the GridDatePicker.
/// </summary>
public class GridMonthModel
{
    public int Year  { get; }
    public int Month { get; }

    /// <summary>Vietnamese month label: "tháng X năm YYYY"</summary>
    public string Title => $"tháng {Month} năm {Year}";

    public ObservableCollection<GridDayItem> Days { get; }

    public GridMonthModel(
        int year,
        int month,
        ICommand tapCommand,
        Color selectedColor,
        Color textColor,
        DateTime? minDate,
        DateTime? maxDate)
    {
        Year  = year;
        Month = month;
        Days  = new ObservableCollection<GridDayItem>(
            BuildDays(year, month, tapCommand, selectedColor, textColor, minDate, maxDate));
    }

    // ── Day cell construction ─────────────────────────────────────────────────
    private static IEnumerable<GridDayItem> BuildDays(
        int year, int month,
        ICommand tapCommand,
        Color selectedColor, Color textColor,
        DateTime? minDate, DateTime? maxDate)
    {
        var firstDay = new DateTime(year, month, 1);
        int offset   = ((int)firstDay.DayOfWeek + 6) % 7; // Monday=0 … Sunday=6
        int position = 0;

        // Leading overflow days from previous month
        if (offset > 0)
        {
            var prevMonth      = firstDay.AddDays(-offset);
            for (int i = 0; i < offset; i++, position++)
            {
                var date = prevMonth.AddDays(i);
                yield return new GridDayItem
                {
                    Date             = date,
                    WeekPosition     = position % 7,
                    IsDisabled       = true,
                    IsOverflow       = true,
                    SelectedColor    = selectedColor,
                    DefaultTextColor = textColor,
                };
            }
        }

        // Actual days of current month
        int daysInMonth = DateTime.DaysInMonth(year, month);
        for (int d = 1; d <= daysInMonth; d++, position++)
        {
            var date     = new DateTime(year, month, d);
            bool disabled =
                (minDate.HasValue && date.Date < minDate.Value.Date) ||
                (maxDate.HasValue && date.Date > maxDate.Value.Date);

            yield return new GridDayItem
            {
                Date             = date,
                WeekPosition     = position % 7,
                IsDisabled       = disabled,
                TapCommand       = tapCommand,
                SelectedColor    = selectedColor,
                DefaultTextColor = textColor,
            };
        }

        // Trailing overflow days from next month — always fill to exactly 42 cells (6 rows)
        const int totalCells = 42;
        int trailing  = totalCells - position;
        var nextStart = new DateTime(year, month, daysInMonth).AddDays(1);
        for (int i = 0; i < trailing; i++, position++)
        {
            var date = nextStart.AddDays(i);
            yield return new GridDayItem
            {
                Date             = date,
                WeekPosition     = position % 7,
                IsDisabled       = true,
                IsOverflow       = true,
                SelectedColor    = selectedColor,
                DefaultTextColor = textColor,
            };
        }
    }

    // ── Selection update ──────────────────────────────────────────────────────
    public void UpdateSelection(DateTime? selected)
    {
        var sel = selected?.Date;
        foreach (var day in Days)
        {
            if (day.IsEmpty) continue;
            day.IsSelected = sel.HasValue && day.Date!.Value.Date == sel.Value;
        }
    }

    // ── Color update ──────────────────────────────────────────────────────────
    public void UpdateColors(Color selectedColor, Color textColor)
    {
        foreach (var day in Days)
        {
            day.SelectedColor    = selectedColor;
            day.DefaultTextColor = textColor;
        }
        RaiseDrawingInvalidated();
    }

    // ── Canvas redraw notification ────────────────────────────────────────────
    public event EventHandler? DrawingInvalidated;

    internal void RaiseDrawingInvalidated()
        => DrawingInvalidated?.Invoke(this, EventArgs.Empty);
}
