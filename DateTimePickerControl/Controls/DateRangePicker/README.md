# DateRangePicker

Control chọn khoảng ngày (date range) cho .NET MAUI. Hỗ trợ 2 cách dùng: **nhúng trực tiếp (inline)** và **hiển thị dạng popup**.

---

## Yêu cầu

- .NET 10 / .NET MAUI 10
- CommunityToolkit.Maui 14.x _(chỉ cần nếu dùng popup)_

---

## BindableProperties

| Property | Type | Default | Mô tả |
|---|---|---|---|
| `StartDate` | `DateTime?` | `null` | Ngày bắt đầu. Cập nhật realtime khi user chọn. |
| `EndDate` | `DateTime?` | `null` | Ngày kết thúc. Cập nhật realtime khi user chọn. |
| `MinDate` | `DateTime?` | `null` | Ngày nhỏ nhất có thể chọn. |
| `MaxDate` | `DateTime?` | `null` | Ngày lớn nhất có thể chọn. |
| `SelectedColor` | `Color` | `#FF0000` | Màu vòng tròn ngày đã chọn. |
| `RangeColor` | `Color` | `#FDEAEA` | Màu nền dải khoảng ngày. |
| `TextColor` | `Color` | `#1C1C1E` | Màu số ngày mặc định. |
| `MonthsToShow` | `int` | `13` | Số tháng hiển thị từ tháng hiện tại trở đi. |

> `StartDate` và `EndDate` được cập nhật **realtime** trong khi user chọn — không cần sự kiện confirm.

---

## Cách dùng

### 1. Inline (nhúng trực tiếp)

Nhúng control vào trang. `StartDate` / `EndDate` tự cập nhật qua two-way binding khi user chọn ngày.

> **Lưu ý:** Khi đặt trong `ScrollView`, bắt buộc phải set `HeightRequest` để `CollectionView` bên trong có thể scroll. Không set `HeightRequest` thì `CollectionView` sẽ expand vô hạn và không scroll được.

```xml
<controls:DateRangePicker
    HeightRequest="500"
    StartDate="{Binding StartDate}"
    EndDate="{Binding EndDate}"
    MinDate="{Binding MinDate}"
    MaxDate="{Binding MaxDate}"
    SelectedColor="#FF0000"
    RangeColor="#FDEAEA"
    MonthsToShow="13" />
```

```csharp
// ViewModel cập nhật realtime — không cần xử lý sự kiện
viewModel.PropertyChanged += (s, e) =>
{
    if (e.PropertyName is nameof(ViewModel.StartDate) or nameof(ViewModel.EndDate))
    {
        if (viewModel.StartDate.HasValue && viewModel.EndDate.HasValue)
        {
            // Dùng viewModel.StartDate.Value và viewModel.EndDate.Value
        }
    }
};
```

---

### 2. Popup (CommunityToolkit.Maui 14.x)

Dùng `DateRangePopupContent` — một `ContentView` có sẵn header, calendar, và nút **Lưu**.  
Nút Lưu chỉ enable khi user đã chọn đủ ngày bắt đầu và kết thúc.

```csharp
private async void OnOpenPickerClicked(object sender, EventArgs e)
{
    DateRangeSelectedEventArgs? result = null;

    var popup = new DateRangePopupContent(
        startDate:     viewModel.StartDate,
        endDate:       viewModel.EndDate,
        minDate:       DateTime.Today,
        maxDate:       DateTime.Today.AddYears(1),
        selectedColor: Color.FromArgb("#FF0000"),
        rangeColor:    Color.FromArgb("#FDEAEA"));

    popup.RangeSelected += async (s, args) =>
    {
        result = args;
        await this.ClosePopupAsync();
    };

    popup.Cancelled += async (s, _) =>
        await this.ClosePopupAsync();

    await this.ShowPopupAsync(popup, new PopupOptions
    {
        OnTappingOutsideOfPopup = async () => await this.ClosePopupAsync(),
    }, CancellationToken.None);

    if (result is not null)
    {
        viewModel.StartDate = result.StartDate;
        viewModel.EndDate   = result.EndDate;
    }
}
```

#### `DateRangePopupContent` — tham số constructor

| Tham số | Type | Default | Mô tả |
|---|---|---|---|
| `startDate` | `DateTime?` | `null` | Ngày bắt đầu khởi tạo |
| `endDate` | `DateTime?` | `null` | Ngày kết thúc khởi tạo |
| `minDate` | `DateTime?` | `null` | Giới hạn ngày nhỏ nhất |
| `maxDate` | `DateTime?` | `null` | Giới hạn ngày lớn nhất |
| `selectedColor` | `Color?` | `#FF0000` | Màu vòng tròn ngày chọn |
| `rangeColor` | `Color?` | `#FDEAEA` | Màu nền dải range |
| `textColor` | `Color?` | `#1C1C1E` | Màu số ngày |
| `monthsToShow` | `int` | `13` | Số tháng hiển thị |

#### Events của `DateRangePopupContent`

| Event | Khi nào | Args |
|---|---|---|
| `RangeSelected` | User nhấn **Lưu** (đã chọn đủ start + end) | `DateRangeSelectedEventArgs` |
| `Cancelled` | User tap ngoài popup (nếu đã wire `OnTappingOutsideOfPopup`) | — |

---

## `DateRangeSelectedEventArgs`

```csharp
public class DateRangeSelectedEventArgs : EventArgs
{
    public DateTime StartDate { get; }
    public DateTime EndDate   { get; }
}
```

---

## Kiến trúc

```
DateRangePicker (ContentView)
│   BindableProperties: StartDate, EndDate, MinDate, MaxDate,
│                       SelectedColor, RangeColor, TextColor, MonthsToShow
│   Internal: DateRangePickerViewModel (không expose ra ngoài)
│
└── CollectionView
      ItemTemplate → MonthModel
        ├── Label (tháng X năm YYYY)
        ├── Grid (T2 T3 T4 T5 T6 T7 CN)
        └── MonthCalendarView (ContentView)
              └── DrawingCanvas (GraphicsView, InputTransparent=true)
                    IDrawable → vẽ toàn bộ lưới ngày trên 1 canvas
```