using DateTimePickerControl.Controls.HorizontalDatePicker.Models;
using Microsoft.Maui.Controls.Shapes;

namespace DateTimePickerControl.Controls.HorizontalDatePicker;

/// <summary>
/// Single-date picker displayed as a horizontal scrollable day strip.
///
/// Header shows current month/year; tap it to open a horizontal month picker,
/// then tap a month to open a horizontal year picker.
///
/// Each day cell shows:
///   T.1        ← month label (only on 1st of month)
///   T2         ← day-of-week abbreviation
///   ( 15 )     ← day number with border circle; filled when selected
/// </summary>
public sealed class HorizontalDatePicker : ContentView
{
    private readonly HorizontalDatePickerViewModel _vm;
    private readonly CollectionView _dayStrip;
    private readonly CollectionView _monthPickerCv;
    private readonly CollectionView _yearPickerCv;
    private readonly Button _prevBtn;
    private readonly Button _nextBtn;
    private readonly Button _titleBtn;
    private bool _suppressExternalSync;

    // ══════════════════════════════════════════════════════════════════════════
    // BindableProperties
    // ══════════════════════════════════════════════════════════════════════════

    #region SelectedDate
    public static readonly BindableProperty SelectedDateProperty = BindableProperty.Create(
        nameof(SelectedDate), typeof(DateTime?), typeof(HorizontalDatePicker), null,
        propertyChanged: (b, _, v) =>
        {
            var c = (HorizontalDatePicker)b;
            if (!c._suppressExternalSync) c._vm.ApplyExternalSelection((DateTime?)v);
        });
    public DateTime? SelectedDate
    {
        get => (DateTime?)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }
    #endregion

    #region MinDate
    public static readonly BindableProperty MinDateProperty = BindableProperty.Create(
        nameof(MinDate), typeof(DateTime?), typeof(HorizontalDatePicker), null,
        propertyChanged: (b, _, _) => ((HorizontalDatePicker)b).RebuildDays());
    public DateTime? MinDate
    {
        get => (DateTime?)GetValue(MinDateProperty);
        set => SetValue(MinDateProperty, value);
    }
    #endregion

    #region MaxDate
    public static readonly BindableProperty MaxDateProperty = BindableProperty.Create(
        nameof(MaxDate), typeof(DateTime?), typeof(HorizontalDatePicker), null,
        propertyChanged: (b, _, _) => ((HorizontalDatePicker)b).RebuildDays());
    public DateTime? MaxDate
    {
        get => (DateTime?)GetValue(MaxDateProperty);
        set => SetValue(MaxDateProperty, value);
    }
    #endregion

    #region SelectedColor
    public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
        nameof(SelectedColor), typeof(Color), typeof(HorizontalDatePicker),
        Color.FromArgb("#FF0000"),
        propertyChanged: (b, _, _) => ((HorizontalDatePicker)b).PushColorsToVm());
    public Color SelectedColor
    {
        get => (Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }
    #endregion

    #region TextColor
    public static readonly BindableProperty TextColorProperty = BindableProperty.Create(
        nameof(TextColor), typeof(Color), typeof(HorizontalDatePicker),
        Color.FromArgb("#1C1C1E"),
        propertyChanged: (b, _, _) => ((HorizontalDatePicker)b).PushColorsToVm());
    public Color TextColor
    {
        get => (Color)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }
    #endregion

    #region DaysBefore
    public static readonly BindableProperty DaysBeforeProperty = BindableProperty.Create(
        nameof(DaysBefore), typeof(int), typeof(HorizontalDatePicker), 30,
        propertyChanged: (b, _, _) => ((HorizontalDatePicker)b).RebuildDays());
    public int DaysBefore
    {
        get => (int)GetValue(DaysBeforeProperty);
        set => SetValue(DaysBeforeProperty, value);
    }
    #endregion

    #region DaysAfter
    public static readonly BindableProperty DaysAfterProperty = BindableProperty.Create(
        nameof(DaysAfter), typeof(int), typeof(HorizontalDatePicker), 365,
        propertyChanged: (b, _, _) => ((HorizontalDatePicker)b).RebuildDays());
    public int DaysAfter
    {
        get => (int)GetValue(DaysAfterProperty);
        set => SetValue(DaysAfterProperty, value);
    }
    #endregion

    // ══════════════════════════════════════════════════════════════════════════
    // Constructor
    // ══════════════════════════════════════════════════════════════════════════

    public HorizontalDatePicker()
    {
        _vm = new HorizontalDatePickerViewModel();
        _vm.SelectionChanged    += OnVmSelectionChanged;
        _vm.ModeChanged         += OnModeChanged;
        _vm.NavigationRequested += ScrollToDate;

        // ── Header ────────────────────────────────────────────────────────────
        _prevBtn = new Button
        {
            Text = "‹", FontSize = 20, FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#1C1C1E"), BackgroundColor = Colors.Transparent,
            HeightRequest = 36, WidthRequest = 44, Padding = Thickness.Zero,
            IsVisible = false,
        };
        _nextBtn = new Button
        {
            Text = "›", FontSize = 20, FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#1C1C1E"), BackgroundColor = Colors.Transparent,
            HeightRequest = 36, WidthRequest = 44, Padding = Thickness.Zero,
            IsVisible = false,
        };
        _titleBtn = new Button
        {
            Text = _vm.HeaderTitle,
            FontSize = 14, FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#1C1C1E"), BackgroundColor = Colors.Transparent,
            HeightRequest = 36, Padding = Thickness.Zero,
            HorizontalOptions = LayoutOptions.Fill,
        };

        _prevBtn.Clicked  += (_, _) => _vm.PickerPrevCommand.Execute(null);
        _nextBtn.Clicked  += (_, _) => _vm.PickerNextCommand.Execute(null);
        _titleBtn.Clicked += (_, _) => _vm.TitleTappedCommand.Execute(null);

        _vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(HorizontalDatePickerViewModel.HeaderTitle))
                _titleBtn.Text = _vm.HeaderTitle;
            else if (e.PropertyName == nameof(HorizontalDatePickerViewModel.ShowPickerNav))
            {
                _prevBtn.IsVisible = _vm.ShowPickerNav;
                _nextBtn.IsVisible = _vm.ShowPickerNav;
            }
        };

        var header = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection(
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)),
            Margin = new Thickness(0, 0, 0, 4),
        };
        header.Add(_prevBtn,  0, 0);
        header.Add(_titleBtn, 1, 0);
        header.Add(_nextBtn,  2, 0);

        // ── Content: day strip + pickers overlaid ─────────────────────────────
        _dayStrip      = BuildDayCollectionView();
        _monthPickerCv = BuildPickerCollectionView(_vm.PickerMonths);
        _yearPickerCv  = BuildPickerCollectionView(_vm.PickerYears);

        _monthPickerCv.Opacity          = 0;
        _monthPickerCv.InputTransparent = true;
        _yearPickerCv.Opacity           = 0;
        _yearPickerCv.InputTransparent  = true;

        var contentGrid = new Grid
        {
            Children = { _dayStrip, _monthPickerCv, _yearPickerCv },
        };

        Content = new VerticalStackLayout
        {
            Spacing  = 0,
            Children = { header, contentGrid },
        };

        Loaded += async (_, _) =>
        {
            RebuildDays();
            await ScrollToTargetAsync(SelectedDate ?? DateTime.Today);
        };
    }

    // ══════════════════════════════════════════════════════════════════════════
    // CollectionView builders
    // ══════════════════════════════════════════════════════════════════════════

    private CollectionView BuildDayCollectionView()
    {
        var cv = new CollectionView
        {
            ItemsLayout  = new LinearItemsLayout(ItemsLayoutOrientation.Horizontal) { ItemSpacing = 4 },
            ItemsSource  = _vm.Days,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
            VerticalOptions = LayoutOptions.Center,
            ItemTemplate = BuildDayItemTemplate(),
        };

        cv.Scrolled += (_, e) =>
        {
            if (_vm.Mode != HorizontalPickerMode.Strip) return;
            int idx = Math.Clamp(e.CenterItemIndex, 0, _vm.Days.Count - 1);
            if (idx < 0 || idx >= _vm.Days.Count) return;
            var day = _vm.Days[idx];
            var title = $"tháng {day.Date.Month} năm {day.Date.Year}";
            if (_titleBtn.Text != title)
                _titleBtn.Text = title;
        };

        return cv;
    }

    private CollectionView BuildPickerCollectionView(System.Collections.IEnumerable source) => new CollectionView
    {
        ItemsLayout  = new LinearItemsLayout(ItemsLayoutOrientation.Horizontal) { ItemSpacing = 8 },
        ItemsSource  = source,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
        VerticalOptions = LayoutOptions.Center,
        ItemTemplate = BuildPickerItemTemplate(),
    };

    // ── Day item template ─────────────────────────────────────────────────────

    private DataTemplate BuildDayItemTemplate()
    {
        return new DataTemplate(() =>
        {
            // Month label (only on 1st of each month)
            var monthLabel = new Label
            {
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.Center,
                HorizontalTextAlignment = TextAlignment.Center,
                TextColor = Color.FromArgb("#1C1C1E"),
                HeightRequest = 18,
            };
            monthLabel.SetBinding(Label.TextProperty, nameof(HorizontalDayItem.MonthLabel));

            // Day-of-week abbreviation
            var dowLabel = new Label
            {
                FontSize = 11,
                HorizontalOptions = LayoutOptions.Center,
                HorizontalTextAlignment = TextAlignment.Center,
            };
            dowLabel.SetBinding(Label.TextProperty,      nameof(HorizontalDayItem.DayOfWeekText));
            dowLabel.SetBinding(Label.TextColorProperty, nameof(HorizontalDayItem.DayOfWeekColor));

            // Day number
            var dayLabel = new Label
            {
                FontSize = 15,
                FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
            };
            dayLabel.SetBinding(Label.TextProperty,      nameof(HorizontalDayItem.DayNumber));
            dayLabel.SetBinding(Label.TextColorProperty, nameof(HorizontalDayItem.DayNumberColor));

            // Border circle (always visible — provides day outline)
            var borderCircle = new Ellipse
            {
                WidthRequest = 44, HeightRequest = 44,
                StrokeThickness = 1,
                Stroke = new SolidColorBrush(Color.FromArgb("#E5E5EA")),
            };

            // Fill circle (selected)
            var fillCircle = new Ellipse { WidthRequest = 44, HeightRequest = 44 };
            fillCircle.SetBinding(Shape.FillProperty,
                new Binding(nameof(HorizontalDayItem.CircleColor), converter: ColorToBrush.Instance));

            // Today ring
            var ringCircle = new Ellipse
            {
                WidthRequest = 44, HeightRequest = 44, StrokeThickness = 1.5,
            };
            ringCircle.SetBinding(Shape.StrokeProperty,
                new Binding(nameof(HorizontalDayItem.TodayRingColor), converter: ColorToBrush.Instance));

            var circleGrid = new Grid
            {
                WidthRequest = 44, HeightRequest = 44,
                Children = { borderCircle, fillCircle, ringCircle, dayLabel },
            };

            var root = new VerticalStackLayout
            {
                Spacing = 2,
                WidthRequest = 52,
                HorizontalOptions = LayoutOptions.Center,
                Children = { monthLabel, dowLabel, circleGrid },
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                if (root.BindingContext is HorizontalDayItem item && !item.IsDisabled)
                    if (_vm.DayTappedCommand.CanExecute(item))
                        _vm.DayTappedCommand.Execute(item);
            };
            root.GestureRecognizers.Add(tap);

            return root;
        });
    }

    // ── Picker item template (shared by month & year) ─────────────────────────

    private DataTemplate BuildPickerItemTemplate()
    {
        return new DataTemplate(() =>
        {
            var label = new Label
            {
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
            };
            label.SetBinding(Label.TextProperty,      nameof(HPickerItem.Label));
            label.SetBinding(Label.TextColorProperty, nameof(HPickerItem.LabelColor));

            var pill = new Border
            {
                WidthRequest = 60,
                HeightRequest = 36,
                StrokeThickness = 1.5,
                StrokeShape = new RoundRectangle { CornerRadius = 18 },
                Padding = Thickness.Zero,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Content = label,
            };
            pill.SetBinding(Border.StrokeProperty,
                new Binding(nameof(HPickerItem.BorderColor), converter: ColorToBrush.Instance));
            pill.SetBinding(Border.BackgroundColorProperty, nameof(HPickerItem.Background));

            var wrapper = new ContentView
            {
                WidthRequest = 68,
                HeightRequest = 80,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Content = pill,
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                if (wrapper.BindingContext is HPickerItem item && !item.IsDisabled)
                {
                    if (_vm.Mode == HorizontalPickerMode.Month)
                        _vm.OnPickerMonthSelected(item.Value);
                    else if (_vm.Mode == HorizontalPickerMode.Year)
                        _vm.OnPickerYearSelected(item.Value);
                }
            };
            wrapper.GestureRecognizers.Add(tap);

            return wrapper;
        });
    }

    // ══════════════════════════════════════════════════════════════════════════
    // Mode animation
    // ══════════════════════════════════════════════════════════════════════════

    private async void OnModeChanged(HorizontalPickerMode from, HorizontalPickerMode to)
    {
        View outgoing = ViewFor(from);
        View incoming = ViewFor(to);

        // Cancel any running animations so rapid taps don't get stuck
        outgoing.CancelAnimations();
        incoming.CancelAnimations();

        // Ensure every view not involved is fully hidden
        foreach (var v in new[] { _dayStrip, _monthPickerCv, _yearPickerCv })
        {
            if (v != outgoing && v != incoming)
            {
                v.Opacity          = 0;
                v.InputTransparent = true;
                v.TranslationX     = 0;
            }
        }

        bool forward = (int)to > (int)from;

        _prevBtn.IsVisible = to != HorizontalPickerMode.Strip;
        _nextBtn.IsVisible = to != HorizontalPickerMode.Strip;

        incoming.Opacity          = 0;
        incoming.TranslationX     = forward ? 24 : -24;
        incoming.InputTransparent = false;

        await Task.WhenAll(
            outgoing.FadeToAsync(0, 160, Easing.CubicIn),
            outgoing.TranslateToAsync(forward ? -24 : 24, 0, 160, Easing.CubicIn),
            incoming.FadeToAsync(1, 220, Easing.CubicOut),
            incoming.TranslateToAsync(0, 0, 220, Easing.CubicOut));

        outgoing.InputTransparent = true;
        outgoing.TranslationX     = 0;

        if (to == HorizontalPickerMode.Month)
            ScrollPickerToSelected(_monthPickerCv, _vm.PickerMonths.FirstOrDefault(x => x.IsSelected));
        else if (to == HorizontalPickerMode.Year)
            ScrollPickerToSelected(_yearPickerCv, _vm.PickerYears.FirstOrDefault(x => x.IsSelected));
    }

    private View ViewFor(HorizontalPickerMode mode) => mode switch
    {
        HorizontalPickerMode.Month => _monthPickerCv,
        HorizontalPickerMode.Year  => _yearPickerCv,
        _                          => _dayStrip,
    };

    private static void ScrollPickerToSelected(CollectionView cv, HPickerItem? item)
    {
        if (item is null) return;
        MainThread.BeginInvokeOnMainThread(() =>
            cv.ScrollTo(item, null, ScrollToPosition.Center, animate: false));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // Scroll helpers
    // ══════════════════════════════════════════════════════════════════════════

    private async Task ScrollToTargetAsync(DateTime target)
    {
        await Task.Delay(100);
        var item = _vm.Days.FirstOrDefault(d => d.Date.Date == target.Date)
                ?? _vm.Days.FirstOrDefault(d => d.Date.Date >= target.Date);
        if (item is not null)
            _dayStrip.ScrollTo(item, null, ScrollToPosition.Center, animate: false);
    }

    private async void ScrollToDate(DateTime target)
    {
        await Task.Delay(280); // Wait for mode animation

        // If target is outside the current strip, rebuild the day list around it
        var first = _vm.Days.FirstOrDefault();
        var last  = _vm.Days.LastOrDefault();
        if (first is null || last is null
            || target.Date < first.Date.Date
            || target.Date > last.Date.Date)
        {
            _vm.RebuildAroundDate(target);
            await Task.Delay(150); // Give CollectionView time to render new items
        }

        var item = _vm.Days.FirstOrDefault(d => d.Date.Date == target.Date)
                ?? _vm.Days.FirstOrDefault(d => d.Date.Date >= target.Date);
        if (item is not null)
            _dayStrip.ScrollTo(item, null, ScrollToPosition.Center, animate: false);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // Private helpers
    // ══════════════════════════════════════════════════════════════════════════

    private void RebuildDays()
    {
        _vm.Initialize(MinDate, MaxDate, SelectedDate, SelectedColor, TextColor,
            daysBefore: DaysBefore, daysAfter: DaysAfter);
    }

    private void PushColorsToVm()
        => _vm.ApplyColors(SelectedColor, TextColor);

    private void OnVmSelectionChanged(DateTime? selected)
    {
        _suppressExternalSync = true;
        SelectedDate          = selected;
        _suppressExternalSync = false;
    }

    // ══════════════════════════════════════════════════════════════════════════
    // Converter
    // ══════════════════════════════════════════════════════════════════════════

    private sealed class ColorToBrush : IValueConverter
    {
        public static readonly ColorToBrush Instance = new();
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
            => value is Color c ? new SolidColorBrush(c) : new SolidColorBrush(Colors.Transparent);
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
            => throw new NotImplementedException();
    }
}
