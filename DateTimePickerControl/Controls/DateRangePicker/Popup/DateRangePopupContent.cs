using DateTimePickerControl.Controls.DateRangePicker;

namespace DateTimePickerControl.Controls.DateRangePicker.Popup;

/// <summary>
/// Self-contained popup view for CommunityToolkit.Maui 14.x (View-based Popup API).
///
/// Layout:
///   ┌─────────────────────────────┐
///   │  Chọn khoảng ngày           │  ← title
///   │  Chọn ngày bắt đầu          │  ← subtitle (live)
///   │─────────────────────────────│
///   │  [  calendar  ]             │
///   │─────────────────────────────│
///   │            [ Lưu ]          │  ← enabled when both dates selected
///   └─────────────────────────────┘
///
/// Usage:
///   var popup = new DateRangePopupContent();
///   popup.RangeSelected += async (s, e) => {
///       await this.ClosePopupAsync();
///       // use e.StartDate, e.EndDate
///   };
///   popup.Cancelled += async (s, _) => await this.ClosePopupAsync();
///   await this.ShowPopupAsync(popup, new PopupOptions { ... }, CancellationToken.None);
/// </summary>
public sealed class DateRangePopupContent : ContentView
{
    // ── Events ────────────────────────────────────────────────────────────────
    public event EventHandler<DateRangeSelectedEventArgs>? RangeSelected;
    public event EventHandler?                             Cancelled;

    // ── Constructor ───────────────────────────────────────────────────────────
    public DateRangePopupContent(
        DateTime?  startDate     = null,
        DateTime?  endDate       = null,
        DateTime?  minDate       = null,
        DateTime?  maxDate       = null,
        Color?     selectedColor = null,
        Color?     rangeColor    = null,
        Color?     textColor     = null,
        int        monthsToShow  = 13)
    {
        var accentColor = selectedColor ?? Color.FromArgb("#FF0000");

        var picker = new DateRangePicker
        {
            StartDate     = startDate,
            EndDate       = endDate,
            MinDate       = minDate,
            MaxDate       = maxDate,
            SelectedColor = accentColor,
            RangeColor    = rangeColor    ?? Color.FromArgb("#FDEAEA"),
            TextColor     = textColor     ?? Color.FromArgb("#1C1C1E"),
            MonthsToShow  = monthsToShow,
            // HeightRequest constrains the inner ScrollView so it scrolls
            // within this height. Without it the ScrollView expands to full
            // content height and ScrollToAsync has nothing to scroll.
            HeightRequest = 500,
        };

        // ── Subtitle label (updates live as user selects) ─────────────────────
        var subtitleLabel = new Label
        {
            Text              = GetSubtitle(startDate, endDate),
            FontSize          = 13,
            TextColor         = Color.FromArgb("#8A8A8E"),
            HorizontalOptions = LayoutOptions.Center,
            Margin            = new Thickness(0, 2, 0, 0),
        };

        // ── Save button ───────────────────────────────────────────────────────
        var saveBtn = new Button
        {
            Text              = "Lưu",
            BackgroundColor   = accentColor,
            TextColor         = Colors.White,
            CornerRadius      = 10,
            FontSize          = 15,
            FontAttributes    = FontAttributes.Bold,
            HeightRequest     = 48,
            HorizontalOptions = LayoutOptions.Fill,
            Margin            = new Thickness(16, 8, 16, 0),
            IsEnabled         = startDate.HasValue && endDate.HasValue,
        };

        // Live update subtitle + save button state when picker selection changes
        picker.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName is not (nameof(DateRangePicker.StartDate)
                                   or nameof(DateRangePicker.EndDate)))
                return;

            var start = picker.StartDate;
            var end   = picker.EndDate;
            subtitleLabel.Text = GetSubtitle(start, end);
            saveBtn.IsEnabled  = start.HasValue && end.HasValue;
        };

        // Save tapped → fire RangeSelected
        saveBtn.Clicked += (s, e) =>
        {
            var start = picker.StartDate;
            var end   = picker.EndDate;
            if (start.HasValue && end.HasValue)
                RangeSelected?.Invoke(this, new DateRangeSelectedEventArgs(start.Value, end.Value));
        };

        // ── Layout ────────────────────────────────────────────────────────────
        Content = new Border
        {
            BackgroundColor = Colors.White,
            StrokeShape     = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 20 },
            StrokeThickness = 0,
            Padding         = 0,
            Shadow          = new Shadow
            {
                Brush   = Colors.Black,
                Opacity = 0.15f,
                Radius  = 16,
                Offset  = new Point(0, 4),
            },
            Content = new VerticalStackLayout
            {
                Spacing = 0,
                Children =
                {
                    // ── Header ────────────────────────────────────────────
                    new VerticalStackLayout
                    {
                        Padding  = new Thickness(16, 16, 16, 12),
                        Spacing  = 4,
                        Children =
                        {
                            new Label
                            {
                                Text              = "Chọn khoảng ngày",
                                FontSize          = 16,
                                FontAttributes    = FontAttributes.Bold,
                                TextColor         = Color.FromArgb("#1C1C1E"),
                                HorizontalOptions = LayoutOptions.Center,
                            },
                            subtitleLabel,
                        },
                    },
                    new BoxView { Color = Color.FromArgb("#E5E5EA"), HeightRequest = 1 },

                    // ── Calendar ──────────────────────────────────────────
                    picker,

                    // ── Footer ────────────────────────────────────────────
                    new BoxView { Color = Color.FromArgb("#E5E5EA"), HeightRequest = 1 },
                    new VerticalStackLayout
                    {
                        Padding  = new Thickness(16, 12, 16, 16),
                        Children = { saveBtn },
                    },
                },
            },
        };
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string GetSubtitle(DateTime? start, DateTime? end)
    {
        if (!start.HasValue)
            return "Chọn ngày bắt đầu";

        if (!end.HasValue)
            return $"Từ {start.Value:dd/MM/yyyy} → Chọn ngày kết thúc";

        int days = (int)(end.Value.Date - start.Value.Date).TotalDays + 1;
        return $"{start.Value:dd/MM/yyyy} – {end.Value:dd/MM/yyyy}  ({days} ngày)";
    }
}
