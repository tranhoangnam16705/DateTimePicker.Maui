using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;

namespace DateTimePickerControl.Controls.DateRangePicker.Models;

/// <summary>
/// Represents one calendar month with its day cells.
/// </summary>
public class MonthModel
{
    public int  Year  { get; }
    public int  Month { get; }

    /// <summary>Vietnamese month label: "tháng X năm YYYY"</summary>
    public string Title => $"tháng {Month} năm {Year}";

    public ObservableCollection<DayItemModel> Days { get; }

    // ── Vietnamese weekday headers ──────────────────────────────────────────
    public static readonly string[] WeekHeaders = { "T2", "T3", "T4", "T5", "T6", "T7", "CN" };

    public MonthModel(
        int year,
        int month,
        ICommand tapCommand,
        Color selectedColor,
        Color rangeColor,
        Color textColor,
        DateTime? minDate,
        DateTime? maxDate)
    {
        Year  = year;
        Month = month;
        Days  = new ObservableCollection<DayItemModel>(
            BuildDays(year, month, tapCommand, selectedColor, rangeColor, textColor, minDate, maxDate));
    }

    // ── Day cell construction ────────────────────────────────────────────────
    private static IEnumerable<DayItemModel> BuildDays(
        int year, int month,
        ICommand tapCommand,
        Color selectedColor, Color rangeColor, Color textColor,
        DateTime? minDate, DateTime? maxDate)
    {
        var firstDay = new DateTime(year, month, 1);

        // Monday-based offset: Monday = 0 … Sunday = 6
        int offset = ((int)firstDay.DayOfWeek + 6) % 7;

        int position = 0;

        // Leading overflow days from previous month
        if (offset > 0)
        {
            var prevStart = firstDay.AddDays(-offset);
            for (int i = 0; i < offset; i++, position++)
            {
                yield return new DayItemModel
                {
                    Date             = prevStart.AddDays(i),
                    WeekPosition     = position % 7,
                    IsDisabled       = true,
                    IsOverflow       = true,
                    SelectedColor    = selectedColor,
                    RangeColor       = rangeColor,
                    DefaultTextColor = textColor,
                };
            }
        }

        // Actual days of current month
        int daysInMonth = DateTime.DaysInMonth(year, month);
        for (int d = 1; d <= daysInMonth; d++, position++)
        {
            var date = new DateTime(year, month, d);
            bool disabled =
                (minDate.HasValue && date.Date < minDate.Value.Date) ||
                (maxDate.HasValue && date.Date > maxDate.Value.Date);

            yield return new DayItemModel
            {
                Date             = date,
                WeekPosition     = position % 7,
                IsDisabled       = disabled,
                TapCommand       = tapCommand,
                SelectedColor    = selectedColor,
                RangeColor       = rangeColor,
                DefaultTextColor = textColor,
            };
        }

        // Trailing overflow days from next month — always fill to exactly 42 cells (6 rows)
        const int totalCells = 42;
        int trailing  = totalCells - position;
        var nextStart = new DateTime(year, month, daysInMonth).AddDays(1);
        for (int i = 0; i < trailing; i++, position++)
        {
            yield return new DayItemModel
            {
                Date             = nextStart.AddDays(i),
                WeekPosition     = position % 7,
                IsDisabled       = true,
                IsOverflow       = true,
                SelectedColor    = selectedColor,
                RangeColor       = rangeColor,
                DefaultTextColor = textColor,
            };
        }
    }

    /// <summary>
    /// Update visual selection state for all day cells.
    /// Uses the batched <see cref="DayItemModel.SetSelectionState"/> to fire
    /// only one round of property-change notifications per cell.
    /// </summary>
    public void UpdateSelection(DateTime? start, DateTime? end)
    {
        var startDate = start?.Date;
        var endDate   = end?.Date;

        foreach (var day in Days)
        {
            if (day.IsEmpty || day.IsOverflow) continue;

            var d = day.Date!.Value.Date;

            bool isStart   = startDate.HasValue && d == startDate.Value;
            bool isEnd     = endDate.HasValue   && d == endDate.Value;
            bool isInRange = startDate.HasValue && endDate.HasValue &&
                             d >= startDate.Value && d <= endDate.Value;

            // Batch-set all three flags — fires property changed only once per day.
            day.SetSelectionState(isStart, isEnd, isInRange);
        }
    }

    /// <summary>Propagate new colors to all day cells and request a canvas redraw.</summary>
    public void UpdateColors(Color selectedColor, Color rangeColor, Color textColor)
    {
        foreach (var day in Days)
        {
            day.SelectedColor    = selectedColor;
            day.RangeColor       = rangeColor;
            day.DefaultTextColor = textColor;
        }
        RaiseDrawingInvalidated();
    }

    // ── Canvas redraw notification ────────────────────────────────────────────
    /// <summary>
    /// Raised after selection or color state changes.
    /// <see cref="MonthCalendarView"/> subscribes to this to call
    /// <see cref="GraphicsView.Invalidate"/> on the UI thread.
    /// </summary>
    public event EventHandler? DrawingInvalidated;

    internal void RaiseDrawingInvalidated()
        => DrawingInvalidated?.Invoke(this, EventArgs.Empty);
}
