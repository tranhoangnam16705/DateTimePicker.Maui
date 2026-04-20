using System.ComponentModel;
using System.Runtime.CompilerServices;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui;
using DateTimePickerControl.Controls.DateRangePicker;
using DateTimePickerControl.Controls.DateRangePicker.Popup;

namespace DateTimePickerControl.Pages;

public partial class ExamplePage : ContentPage
{
    private readonly ExampleViewModel _vm;

    public ExamplePage()
    {
        _vm = new ExampleViewModel
        {
            MinDate = DateTime.Today.AddYears(-1),
            MaxDate = DateTime.Today.AddYears(1),
        };

        BindingContext = _vm;
        InitializeComponent();

        // Inline picker: StartDate/EndDate update in real-time via two-way binding.
        // Update the result labels whenever the ViewModel changes.
        _vm.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName is nameof(ExampleViewModel.StartDate)
                               or nameof(ExampleViewModel.EndDate))
            {
                if (_vm.StartDate.HasValue && _vm.EndDate.HasValue)
                    UpdateResultLabel(_vm.StartDate.Value, _vm.EndDate.Value);
            }

            if (e.PropertyName == nameof(ExampleViewModel.GridSelectedDate))
            {
                GridResultLabel.Text = _vm.GridSelectedDate.HasValue
                    ? _vm.GridSelectedDate.Value.ToString("dd/MM/yyyy  (dddd)")
                    : "—";
            }

            if (e.PropertyName == nameof(ExampleViewModel.HorizSelectedDate))
            {
                HorizResultLabel.Text = _vm.HorizSelectedDate.HasValue
                    ? _vm.HorizSelectedDate.Value.ToString("dd/MM/yyyy  (dddd)")
                    : "—";
            }
        };
    }

    // ── Popup ────────────────────────────────────────────────────────────────

    private async void OnOpenPopupClicked(object sender, EventArgs e)
    {
        DateRangeSelectedEventArgs? result = null;

        var popupContent = new DateRangePopupContent(
            startDate:     _vm.StartDate,
            endDate:       _vm.EndDate,
            minDate:       _vm.MinDate,
            maxDate:       _vm.MaxDate,
            selectedColor: Color.FromArgb("#FF0000"),
            rangeColor:    Color.FromArgb("#FDEAEA"));

        popupContent.RangeSelected += async (s, args) =>
        {
            result = args;
            await this.ClosePopupAsync();
        };

        popupContent.Cancelled += async (s, _) =>
            await this.ClosePopupAsync();

        await this.ShowPopupAsync(popupContent, new PopupOptions
        {
            OnTappingOutsideOfPopup = async () => await this.ClosePopupAsync(),
        }, CancellationToken.None);

        if (result is not null)
        {
            _vm.StartDate = result.StartDate;
            _vm.EndDate   = result.EndDate;
            UpdateResultLabel(result.StartDate, result.EndDate);
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private void UpdateResultLabel(DateTime start, DateTime end)
    {
        int nights = (int)(end.Date - start.Date).TotalDays;
        PopupResultLabel.Text = $"{start:dd/MM/yyyy} → {end:dd/MM/yyyy}  ({nights + 1} ngày, {nights} đêm)";
    }
}

// ── Page ViewModel ────────────────────────────────────────────────────────────

public class ExampleViewModel : INotifyPropertyChanged
{
    private DateTime? _startDate;
    private DateTime? _endDate;
    private DateTime? _gridSelectedDate;
    private DateTime? _horizSelectedDate;

    public DateTime? StartDate
    {
        get => _startDate;
        set { _startDate = value; OnPropertyChanged(); }
    }

    public DateTime? EndDate
    {
        get => _endDate;
        set { _endDate = value; OnPropertyChanged(); }
    }

    public DateTime? GridSelectedDate
    {
        get => _gridSelectedDate;
        set { _gridSelectedDate = value; OnPropertyChanged(); }
    }

    public DateTime? HorizSelectedDate
    {
        get => _horizSelectedDate;
        set { _horizSelectedDate = value; OnPropertyChanged(); }
    }

    public DateTime? MinDate { get; init; }
    public DateTime? MaxDate { get; init; }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? n = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
