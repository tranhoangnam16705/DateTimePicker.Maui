using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DateTimePickerControl.Controls.HorizontalDatePicker.Models;

/// <summary>
/// A single cell in the horizontal month or year picker.
/// </summary>
internal sealed class HPickerItem : INotifyPropertyChanged
{
    private bool _isSelected;

    public int    Value         { get; init; }
    public string Label         { get; init; } = "";
    public bool   IsDisabled    { get; init; }
    public bool   IsToday       { get; init; }
    public Color  SelectedColor { get; init; } = Color.FromArgb("#FF0000");
    public Color  TextColor     { get; init; } = Color.FromArgb("#1C1C1E");

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Background));
            OnPropertyChanged(nameof(LabelColor));
            OnPropertyChanged(nameof(BorderColor));
        }
    }

    public Color Background  => IsSelected ? SelectedColor : Colors.Transparent;
    public Color LabelColor  => IsSelected  ? Colors.White
                              : IsDisabled  ? Color.FromArgb("#C0C0C0")
                              : IsToday     ? SelectedColor
                              : TextColor;
    public Color BorderColor => IsToday && !IsSelected ? SelectedColor : Color.FromArgb("#E5E5EA");

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
