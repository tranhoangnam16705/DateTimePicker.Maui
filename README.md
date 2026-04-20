# DateTimePickerControl

A collection of custom date and date-range pickers for **.NET MAUI 10**, built from
scratch with canvas-based rendering for high performance and consistent visuals
across Android, iOS, and Windows.

All controls avoid the native MAUI `DatePicker` and draw their own cells using
`GraphicsView`, giving full control over colors, typography, selection states,
today rings, overflow days, and animations.

---

## Controls overview

| Control                | Use case                                                 |
|------------------------|----------------------------------------------------------|
| `DateRangePicker`      | Pick a start / end date range with a popup calendar.     |
| `GridDatePicker`       | Single date selection in a monthly grid.                 |
| `GridMonthPicker`      | Standalone 4×3 month chooser.                            |
| `GridYearPicker`       | Standalone 3×3 year chooser with decade navigation.      |
| `HorizontalDatePicker` | Horizontal day strip with tap-title month/year pickers.  |

Namespace (all controls):

```xml
xmlns:dtp="clr-namespace:DateTimePickerControl.Controls.GridDatePicker;assembly=DateTimePickerControl"
xmlns:hdp="clr-namespace:DateTimePickerControl.Controls.HorizontalDatePicker;assembly=DateTimePickerControl"
xmlns:drp="clr-namespace:DateTimePickerControl.Controls.DateRangePicker;assembly=DateTimePickerControl"
xmlns:gmp="clr-namespace:DateTimePickerControl.Controls.GridMonthPicker;assembly=DateTimePickerControl"
xmlns:gyp="clr-namespace:DateTimePickerControl.Controls.GridYearPicker;assembly=DateTimePickerControl"
```

---

## 1. `DateRangePicker`

Popup-driven range picker. Tap the field to open a scrollable month calendar
where the user picks a start date, then an end date. Shows range highlight
between the two.

### Properties

| Property        | Type        | Description                                |
|-----------------|-------------|--------------------------------------------|
| `StartDate`     | `DateTime?` | Selected range start (two-way bindable).   |
| `EndDate`       | `DateTime?` | Selected range end (two-way bindable).     |
| `MinDate`       | `DateTime?` | Earliest selectable date.                  |
| `MaxDate`       | `DateTime?` | Latest selectable date.                    |
| `SelectedColor` | `Color`     | Highlight / range color.                   |
| `TextColor`     | `Color`     | Default text color.                        |
| `Placeholder`   | `string`    | Field placeholder when no range is picked. |

### XAML

```xml
<drp:DateRangePicker
    StartDate="{Binding From}"
    EndDate="{Binding To}"
    SelectedColor="#FF3B30"
    TextColor="#1C1C1E"
    Placeholder="Chọn khoảng ngày" />
```

---

## 2. `GridDatePicker`

Single-date picker rendered as a monthly grid. Tap the header to switch to an
animated month / year picker overlay.

### Properties

| Property        | Type        | Description                          |
|-----------------|-------------|--------------------------------------|
| `SelectedDate`  | `DateTime?` | Currently selected date.             |
| `MinDate`       | `DateTime?` | Earliest selectable date.            |
| `MaxDate`       | `DateTime?` | Latest selectable date.              |
| `SelectedColor` | `Color`     | Accent / selected-circle color.      |
| `TextColor`     | `Color`     | Default day-number color.            |

### XAML

```xml
<dtp:GridDatePicker
    SelectedDate="{Binding Date}"
    MinDate="2020-01-01"
    MaxDate="2030-12-31"
    SelectedColor="#FF3B30"
    TextColor="#1C1C1E" />
```

### Behavior

- Always renders **6 rows (42 cells)** so total height does not change when
  navigating months.
- Leading/trailing cells show **overflow days** from the previous / next month
  in a gray color (`#C0C0C0`).
- Tapping the month/year title opens a month picker; tapping a month opens a
  year picker; selecting a year navigates back to the grid.

---

## 3. `GridMonthPicker`

A standalone 4×3 grid of months for a given year. Often used inside other
controls but can be embedded on its own.

### Properties

| Property        | Type        | Description                                 |
|-----------------|-------------|---------------------------------------------|
| `DisplayYear`   | `int`       | The year whose months are displayed.        |
| `SelectedMonth` | `int?`      | Currently selected month (1–12).            |
| `MinDate`       | `DateTime?` | Used to disable out-of-range months.        |
| `MaxDate`       | `DateTime?` | Used to disable out-of-range months.        |
| `SelectedColor` | `Color`     | Pill fill when a month is selected.         |
| `TextColor`     | `Color`     | Default label color.                        |

### XAML

```xml
<gmp:GridMonthPicker
    DisplayYear="{Binding Year}"
    SelectedMonth="{Binding Month}"
    SelectedColor="#FF3B30" />
```

---

## 4. `GridYearPicker`

A 3×3 grid of years with prev/next navigation for paging the decade.

### Properties

| Property           | Type        | Description                              |
|--------------------|-------------|------------------------------------------|
| `SelectedYear`     | `int?`      | Currently selected year.                 |
| `DisplayDecade`    | `int`       | Start year of the decade shown.          |
| `MinDate`          | `DateTime?` | Earliest selectable year.                |
| `MaxDate`          | `DateTime?` | Latest selectable year.                  |
| `SelectedColor`    | `Color`     | Pill fill for the selected year.         |
| `TextColor`        | `Color`     | Default label color.                     |

### XAML

```xml
<gyp:GridYearPicker
    SelectedYear="{Binding Year}"
    DisplayDecade="2020"
    SelectedColor="#FF3B30" />
```

---

## 5. `HorizontalDatePicker`

A horizontal scrolling day strip with a tappable header. Tapping the header
opens an animated horizontal month picker, then a horizontal year picker.

### Properties

| Property        | Type        | Default | Description                                        |
|-----------------|-------------|---------|----------------------------------------------------|
| `SelectedDate`  | `DateTime?` |         | Currently selected date.                           |
| `MinDate`       | `DateTime?` |         | Earliest selectable date.                          |
| `MaxDate`       | `DateTime?` |         | Latest selectable date.                            |
| `SelectedColor` | `Color`     | `#FF0000` | Accent / selected-circle color.                  |
| `TextColor`     | `Color`     | `#1C1C1E` | Default text color.                              |
| `DaysBefore`    | `int`       | `30`    | Days generated before the pivot date.              |
| `DaysAfter`     | `int`       | `365`   | Days generated after the pivot date.               |

### XAML

```xml
<hdp:HorizontalDatePicker
    SelectedDate="{Binding Date}"
    SelectedColor="#FF3B30"
    TextColor="#1C1C1E"
    DaysBefore="30"
    DaysAfter="365" />
```

### Behavior

- Each day cell displays: month label (`T.4`), day-of-week abbreviation
  (`T2`–`T7`, `CN`), and day number inside a bordered circle.
- **Sunday (`CN`) text is rendered in red** (`#C0392B`).
- Header title shows the centered month/year and **updates live while scrolling**.
- Tap the header to open a horizontal month picker → year picker. Selecting a
  year rebuilds the day strip around the chosen month and scrolls to its first
  day.

---

## Architecture notes

### Canvas rendering pattern

All day/month/year cells are drawn with `GraphicsView` inside a `ContentView`
that hosts the tap gesture recognizer:

```
ContentView (hosts TapGestureRecognizer)
 └─ GraphicsView { InputTransparent = true }    ← draw only
```

`InputTransparent = true` on the `GraphicsView` is critical on Android — it
prevents a `PlatformTouchGraphicsView` crash when the hosting view receives
touch events.

### 42-cell calendar grid

`GridDatePicker` and `DateRangePicker` always produce **6 rows × 7 columns = 42
cells**. The leading cells are filled with the tail days of the previous month
and the trailing cells with the head days of the next month. This keeps total
calendar height constant across all months.

- `GridDatePicker` renders overflow days in gray so the grid is visually
  continuous.
- `DateRangePicker` renders overflow days as blank (not drawn) so the range
  highlight never spills outside the current month.

### Mode transitions

`GridDatePicker` and `HorizontalDatePicker` use the same pattern to animate
between Calendar / Month / Year modes:

- A shared enum (`PickerMode` / `HorizontalPickerMode`) drives `Opacity` and
  `InputTransparent` of overlaid views in a single `Grid` cell.
- `view.CancelAnimations()` is called on both outgoing and incoming views
  before starting a transition, so rapid taps never leave a view in a stale
  state.

### Height equalization (`GridDatePicker`)

The calendar, month picker, and year picker live in the same `Grid` cell. The
calendar uses `VerticalOptions="Start"` and drives the overall height; the
pickers use `VerticalOptions="Fill"` to stretch to match.

---

## Project layout

```
DateTimePickerControl/
├── Controls/
│   ├── DateRangePicker/         # Popup range picker (canvas)
│   ├── GridDatePicker/          # Single-date grid
│   ├── GridMonthPicker/         # Month grid
│   ├── GridYearPicker/          # Year grid with nav
│   └── HorizontalDatePicker/    # Horizontal day strip
└── DateTimePickerControl.csproj
```

Each control folder contains its XAML / code-behind, a private ViewModel (for
stateful ones), and a `Models/` subfolder with the day/month/year item types
that implement `INotifyPropertyChanged` so the canvas redraws incrementally.

---

## Requirements

- .NET 10
- .NET MAUI 10
- Supported platforms: Android, iOS, Windows

---

## License

Internal / project-private. Adjust as needed.
