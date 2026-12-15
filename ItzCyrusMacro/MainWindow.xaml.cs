using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace ItzCyrusMacro;

public partial class MainWindow : Window
{
    private readonly MacroEngine _engine = new();
    private readonly ObservableCollection<string> _activityEntries = new();
    private readonly OptimizerMonitor _optimizerMonitor = new();
    private CrosshairOverlayWindow? _crosshairOverlay;
    private bool _engineStarted;

    private TextBlock? _mainStatusText;
    private TextBlock? _comboCountText;
    private TextBlock? _lastRunText;
    private TextBlock? _macroButtonText;
    private Button? _macroToggleButton;
    private ListBox? _activityList;

    private ComboBox? _crosshairShapePicker;
    private ComboBox? _crosshairColorPicker;
    private TextBox? _crosshairHexInput;
    private Slider? _crosshairSizeSlider;
    private Slider? _crosshairGapSlider;
    private Slider? _crosshairThicknessSlider;
    private Slider? _crosshairOpacitySlider;
    private Slider? _crosshairXSlider;
    private Slider? _crosshairYSlider;
    private Button? _crosshairToggleButton;
    private TextBlock? _crosshairStateText;

    private TextBlock? _cpuValueText;
    private TextBlock? _ramValueText;
    private TextBlock? _ramDetailText;
    private ProgressBar? _cpuProgress;
    private ProgressBar? _ramProgress;
    private TextBlock? _optimizerCleanupStatus;

    public MainWindow()
    {
        InitializeComponent();
        SelectNavigation("Macro");
        PageHost.Content = BuildMacroPage();
        AnimatePageTransition();
        _engine.EnabledChanged += OnEngineEnabledChanged;
        _engine.MacroExecuted += OnMacroExecuted;
        _engine.ErrorOccurred += OnEngineError;
        _optimizerMonitor.Updated += OnOptimizerUpdated;
        _optimizerMonitor.Start();
        SourceInitialized += OnSourceInitialized;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        try
        {
            _engine.Start();
            _engineStarted = true;
            EngineStatusText.Text = "INPUT HOOK ACTIVE";
            EngineStatusDot.Fill = Brush("#49D8A1");
            AddActivity("Engine started · global mouse and keyboard hooks ready");
        }
        catch (Exception ex)
        {
            _engineStarted = false;
            EngineStatusText.Text = "ENGINE ERROR";
            EngineStatusDot.Fill = Brush("#FB7185");
            AddActivity("Engine error · " + ex.Message);
            MessageBox.Show(this,
                "موتور ورودی ویندوز راه‌اندازی نشد.\n\n" + ex.Message,
                "ItzCyrus Macro · Engine Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        RefreshMacroPage();
    }

    private void OnEngineEnabledChanged(bool enabled)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            RefreshMacroPage();
            AddActivity(enabled ? "Macro enabled · DELETE hotkey" : "Macro disabled · DELETE hotkey");
        }));
    }

    private void OnMacroExecuted(int count, DateTime time)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (_comboCountText != null) _comboCountText.Text = count.ToString("N0");
            if (_lastRunText != null) _lastRunText.Text = time.ToString("HH:mm:ss");
            AddActivity($"Combo #{count:N0} · right mouse released · {time:HH:mm:ss.fff}");
        }));
    }

    private void OnEngineError(string message)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            AddActivity("ERROR · " + message);
            EngineStatusText.Text = "INPUT ERROR";
            EngineStatusDot.Fill = Brush("#FB7185");
        }));
    }

    private void Navigation_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string page) return;
        SelectNavigation(page);
        PageHost.Content = page switch
        {
            "Macro" => BuildMacroPage(),
            "Settings" => BuildSettingsPage(),
            "Crosshair" => BuildCrosshairPage(),
            "Optimizer" => BuildOptimizerPage(),
            "Activity" => BuildActivityPage(),
            "About" => BuildAboutPage(),
            _ => BuildMacroPage()
        };
        AnimatePageTransition();
    }

    private void AnimatePageTransition()
    {
        PageHost.Opacity = 0;
        var translate = new TranslateTransform(0, 9);
        PageHost.RenderTransform = translate;
        PageHost.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280))
        { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
        translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(9, 0, TimeSpan.FromMilliseconds(320))
        { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
    }

    private void SelectNavigation(string selected)
    {
        foreach (var pair in new (Button Button, string Key)[]
        {
            (MacroNav, "Macro"), (SettingsNav, "Settings"), (CrosshairNav, "Crosshair"),
            (OptimizerNav, "Optimizer"), (ActivityNav, "Activity"), (AboutNav, "About")
        })
        {
            bool active = pair.Button.Tag as string == selected;
            pair.Button.Background = active ? Brush("#362D2B56") : Brushes.Transparent;
            pair.Button.BorderBrush = active ? Brush("#6B5A91") : Brushes.Transparent;
            pair.Button.Foreground = active ? Brush("#F1EAFE") : Brush("#9EACC9");
        }
    }

    private UIElement BuildMacroPage()
    {
        var root = PageScroll();
        var body = new StackPanel();
        root.Content = body;
        body.Children.Add(PageHeading("Macro Control", "کنترل موتور اصلی و وضعیت لحظه‌ای ورودی‌ها"));

        var top = new Grid { Margin = new Thickness(0, 0, 0, 14) };
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.35, GridUnitType.Star) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var controlCard = Card(BuildPrimaryControlCard(), new Thickness(0, 0, 8, 0));
        var statsCard = Card(BuildStatsCard(), new Thickness(8, 0, 0, 0));
        Grid.SetColumn(statsCard, 1);
        top.Children.Add(controlCard);
        top.Children.Add(statsCard);
        body.Children.Add(top);

        var bottom = new Grid();
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var sequenceCard = Card(BuildSequenceCard(), new Thickness(0, 0, 8, 0));
        var triggerCard = Card(BuildTriggerCard(), new Thickness(8, 0, 0, 0));
        Grid.SetColumn(triggerCard, 1);
        bottom.Children.Add(sequenceCard);
        bottom.Children.Add(triggerCard);
        body.Children.Add(bottom);
        RefreshMacroPage();
        return root;
    }

    private UIElement BuildPrimaryControlCard()
    {
        var panel = new StackPanel();
        panel.Children.Add(SectionLabel("GLOBAL INPUT ENGINE"));
        _mainStatusText = new TextBlock
        {
            Text = _engine.IsEnabled ? "MACRO ENABLED" : "MACRO DISABLED",
            FontSize = 25,
            FontWeight = FontWeights.Bold,
            Foreground = Brush(_engine.IsEnabled ? "#75E6BD" : "#F59EAB"),
            Margin = new Thickness(0, 15, 0, 8)
        };
        panel.Children.Add(_mainStatusText);
        panel.Children.Add(new TextBlock
        {
            Text = "موتور اصلی آمادهٔ دریافت رویداد رها شدن کلیک راست است.",
            Foreground = Brush("#A3B1CF"), FontSize = 12, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 20)
        });

        _macroToggleButton = new Button
        {
            Style = (Style)FindResource("AccentButtonStyle"),
            HorizontalAlignment = HorizontalAlignment.Left,
            MinWidth = 175,
            Margin = new Thickness(0, 0, 0, 18),
            ClickMode = ClickMode.Release
        };
        _macroButtonText = new TextBlock { Text = _engine.IsEnabled ? "DISABLE MACRO" : "ENABLE MACRO", FontWeight = FontWeights.Bold };
        _macroToggleButton.Content = _macroButtonText;
        _macroToggleButton.Click += (_, _) => _engine.Toggle();
        panel.Children.Add(_macroToggleButton);

        panel.Children.Add(new Border { Height = 1, Background = Brush("#2B3D5A"), Margin = new Thickness(0, 0, 0, 13) });
        var hotkeyRow = new Grid();
        hotkeyRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        hotkeyRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        hotkeyRow.Children.Add(new TextBlock { Text = "GLOBAL TOGGLE HOTKEY", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brush("#8292B3"), VerticalAlignment = VerticalAlignment.Center });
        var deletePill = Pill("DELETE", "#24213D", "#C6B3FF");
        Grid.SetColumn(deletePill, 1);
        hotkeyRow.Children.Add(deletePill);
        panel.Children.Add(hotkeyRow);
        return panel;
    }

    private UIElement BuildStatsCard()
    {
        var panel = new StackPanel();
        panel.Children.Add(SectionLabel("SESSION STATISTICS"));
        panel.Children.Add(new TextBlock { Text = "TOTAL COMBOS", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brush("#8292B3"), Margin = new Thickness(0, 20, 0, 5) });
        _comboCountText = new TextBlock { Text = _engine.ComboCount.ToString("N0"), FontSize = 36, FontWeight = FontWeights.Bold, Foreground = Brush("#F1ECFF") };
        panel.Children.Add(_comboCountText);
        panel.Children.Add(new TextBlock { Text = "تعداد اجراهای ثبت‌شده", FontSize = 10, Foreground = Brush("#8392B2"), Margin = new Thickness(0, 0, 0, 18) });
        panel.Children.Add(new Border { Height = 1, Background = Brush("#2B3D5A") });
        panel.Children.Add(new TextBlock { Text = "LAST TRIGGER", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brush("#8292B3"), Margin = new Thickness(0, 15, 0, 6) });
        _lastRunText = new TextBlock { Text = "--:--:--", FontSize = 21, FontWeight = FontWeights.SemiBold, Foreground = Brush("#8DDDF6") };
        panel.Children.Add(_lastRunText);
        return panel;
    }

    private UIElement BuildSequenceCard()
    {
        var panel = new StackPanel();
        panel.Children.Add(SectionLabel("ORIGINAL KEY SEQUENCE"));
        panel.Children.Add(new TextBlock { Text = "ورودی‌های موتور اصلی", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Brush("#E3E9FB"), Margin = new Thickness(0, 8, 0, 15) });
        var keys = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (string key in new[] { "Q", "E", "Q", "=" })
        {
            keys.Children.Add(new Border
            {
                Width = 43, Height = 42, CornerRadius = new CornerRadius(10),
                Background = Brush("#24213E"), BorderBrush = Brush("#685A91"), BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 9, 0),
                Child = new TextBlock { Text = key, FontSize = 17, FontWeight = FontWeights.Bold, Foreground = Brush("#D6C8FF"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            });
        }
        panel.Children.Add(keys);
        panel.Children.Add(new TextBlock { Text = "فاصلهٔ نگه‌داشتن هر کلید: ۳۰ میلی‌ثانیه", FontSize = 10, Foreground = Brush("#8E9DBB"), Margin = new Thickness(0, 14, 0, 0) });
        return panel;
    }

    private UIElement BuildTriggerCard()
    {
        var panel = new StackPanel();
        panel.Children.Add(SectionLabel("TRIGGER CONFIGURATION"));
        AddInfoRow(panel, "Mouse event", "Right button release");
        AddInfoRow(panel, "Toggle key", "DELETE");
        AddInfoRow(panel, "Key hold", "30 ms");
        AddInfoRow(panel, "Execution", "One combo at a time");
        return panel;
    }

    private UIElement BuildSettingsPage()
    {
        var root = PageScroll();
        var body = new StackPanel();
        root.Content = body;
        body.Children.Add(PageHeading("Settings", "تنظیمات رابط کاربری و مشخصات ثابت موتور اصلی"));

        var enginePanel = new StackPanel();
        enginePanel.Children.Add(SectionLabel("ORIGINAL ENGINE PROFILE"));
        AddInfoRow(enginePanel, "Trigger", "Right mouse button release");
        AddInfoRow(enginePanel, "Key sequence", "Q → E → Q → =");
        AddInfoRow(enginePanel, "Key hold duration", "30 milliseconds");
        AddInfoRow(enginePanel, "Global toggle", "DELETE");
        body.Children.Add(Card(enginePanel, new Thickness(0, 0, 0, 14)));

        var visualPanel = new StackPanel();
        visualPanel.Children.Add(SectionLabel("VISUAL PREFERENCES"));
        var animationButton = new Button
        {
            Content = GalaxyLayer.AnimationEnabled ? "ANIMATIONS: ON" : "ANIMATIONS: OFF",
            Style = (Style)FindResource("AccentButtonStyle"), HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 14, 0, 13)
        };
        animationButton.Click += (_, _) =>
        {
            GalaxyLayer.AnimationEnabled = !GalaxyLayer.AnimationEnabled;
            animationButton.Content = GalaxyLayer.AnimationEnabled ? "ANIMATIONS: ON" : "ANIMATIONS: OFF";
            AddActivity(GalaxyLayer.AnimationEnabled ? "Galaxy animations enabled" : "Galaxy animations disabled");
        };
        visualPanel.Children.Add(animationButton);
        visualPanel.Children.Add(new TextBlock { Text = "STAR FIELD DENSITY", Foreground = Brush("#A7B4D0"), FontSize = 10, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 2, 0, 7) });
        var densityValue = new TextBlock { Text = GalaxyLayer.StarCount.ToString(), Foreground = Brush("#D8DDF0"), FontSize = 11, Margin = new Thickness(0, 0, 0, 5) };
        visualPanel.Children.Add(densityValue);
        var slider = new Slider { Minimum = 20, Maximum = 260, Value = GalaxyLayer.StarCount, TickFrequency = 20, IsSnapToTickEnabled = false, Margin = new Thickness(0, 0, 0, 3) };
        slider.ValueChanged += (_, e) =>
        {
            GalaxyLayer.StarCount = (int)e.NewValue;
            densityValue.Text = GalaxyLayer.StarCount.ToString();
        };
        visualPanel.Children.Add(slider);
        visualPanel.Children.Add(new TextBlock { Text = "این گزینه‌ها فقط ظاهر برنامه را تغییر می‌دهند و منطق ماکرو را دست‌کاری نمی‌کنند.", Foreground = Brush("#7F8EAE"), FontSize = 10, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) });
        body.Children.Add(Card(visualPanel));
        return root;
    }

    private UIElement BuildActivityPage()
    {
        var root = PageScroll();
        var body = new StackPanel();
        root.Content = body;
        var heading = new Grid { Margin = new Thickness(0, 0, 0, 19) };
        heading.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        heading.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        heading.Children.Add(PageHeading("Activity Log", "گزارش اجرای ماکرو، تغییر وضعیت و خطاها"));
        var clear = new Button { Content = "CLEAR LOG", Style = (Style)FindResource("AccentButtonStyle"), VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(14, 10, 14, 10) };
        clear.Click += (_, _) => _activityEntries.Clear();
        Grid.SetColumn(clear, 1);
        heading.Children.Add(clear);
        body.Children.Add(heading);

        var logPanel = new StackPanel();
        logPanel.Children.Add(SectionLabel("RECENT EVENTS"));
        _activityList = new ListBox
        {
            ItemsSource = _activityEntries,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = Brush("#D3DDF3"),
            FontFamily = new FontFamily("Consolas"),
            FontSize = 11,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 12, 0, 0),
            MaxHeight = 440
        };
        logPanel.Children.Add(_activityList);
        logPanel.Children.Add(new TextBlock { Text = "گزارش‌ها فقط تا زمان بسته بودن برنامه در حافظه نگهداری می‌شوند.", FontSize = 10, Foreground = Brush("#7F8EAE"), Margin = new Thickness(0, 10, 0, 0) });
        body.Children.Add(Card(logPanel));
        return root;
    }

    private UIElement BuildCrosshairPage()
    {
        var root = PageScroll();
        var body = new StackPanel();
        root.Content = body;
        body.Children.Add(PageHeading("Crosshair Overlay", "نشانه‌گر شناور، شفاف و قابل تنظیم روی دسکتاپ"));

        var overlayPanel = new StackPanel();
        overlayPanel.Children.Add(SectionLabel("GLOBAL OVERLAY"));
        _crosshairStateText = new TextBlock
        {
            Text = _crosshairOverlay != null ? "OVERLAY ACTIVE · ALWAYS ON TOP" : "OVERLAY DISABLED",
            FontSize = 19,
            FontWeight = FontWeights.Bold,
            Foreground = Brush(_crosshairOverlay != null ? "#75E6BD" : "#B9C4DD"),
            Margin = new Thickness(0, 13, 0, 5)
        };
        overlayPanel.Children.Add(_crosshairStateText);
        overlayPanel.Children.Add(new TextBlock
        {
            Text = "لایهٔ شفاف ویندوز روی پنجره‌ها قرار می‌گیرد و کلیک‌های ماوس را عبور می‌دهد؛ نیازی به تزریق داخل بازی ندارد.",
            Foreground = Brush("#98A8C7"), FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14)
        });
        _crosshairToggleButton = new Button
        {
            Style = (Style)FindResource("AccentButtonStyle"),
            Content = _crosshairOverlay == null ? "ENABLE CROSSHAIR" : "DISABLE CROSSHAIR",
            HorizontalAlignment = HorizontalAlignment.Left,
            MinWidth = 190
        };
        _crosshairToggleButton.Click += (_, _) => ToggleCrosshairOverlay();
        overlayPanel.Children.Add(_crosshairToggleButton);
        body.Children.Add(Card(overlayPanel, new Thickness(0, 0, 0, 14)));

        var designGrid = new Grid();
        designGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        designGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var shapePanel = new StackPanel();
        shapePanel.Children.Add(SectionLabel("RETICLE DESIGN"));
        shapePanel.Children.Add(new TextBlock { Text = "Shape", FontSize = 10, Foreground = Brush("#A7B4D0"), Margin = new Thickness(0, 12, 0, 6) });
        _crosshairShapePicker = CreatePicker(new[] { "Classic Plus", "Dot", "Circle", "Circle + Dot", "Diamond", "Square", "Diagonal Cross", "T-Shape", "Tactical Ring" });
        shapePanel.Children.Add(_crosshairShapePicker);
        shapePanel.Children.Add(new TextBlock { Text = "Color preset", FontSize = 10, Foreground = Brush("#A7B4D0"), Margin = new Thickness(0, 15, 0, 6) });
        _crosshairColorPicker = new ComboBox
        {
            Background = Brush("#1A2340"), Foreground = Brush("#E7ECFA"), BorderBrush = Brush("#53658B"),
            BorderThickness = new Thickness(1), Padding = new Thickness(8), MinHeight = 35
        };
        foreach (var color in new (string Name, string Hex)[]
        {
            ("Nebula Purple", "#A78BFA"), ("Cosmic Cyan", "#55D8F2"), ("Laser Red", "#FF586B"),
            ("Aurora Green", "#5CE1A6"), ("Pure White", "#FFFFFF"), ("Solar Yellow", "#FACC15"),
            ("Tangerine", "#FB923C"), ("Electric Blue", "#478BFF")
        })
            _crosshairColorPicker.Items.Add(new ComboBoxItem { Content = color.Name, Tag = color.Hex });
        _crosshairColorPicker.SelectedIndex = 0;
        shapePanel.Children.Add(_crosshairColorPicker);

        shapePanel.Children.Add(new TextBlock { Text = "Custom HEX color", FontSize = 10, Foreground = Brush("#A7B4D0"), Margin = new Thickness(0, 15, 0, 6) });
        var hexRow = new Grid();
        hexRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        hexRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _crosshairHexInput = new TextBox
        {
            Text = "#A78BFA", Background = Brush("#151E36"), Foreground = Brush("#E7ECFA"),
            BorderBrush = Brush("#53658B"), BorderThickness = new Thickness(1), Padding = new Thickness(9, 7, 9, 7),
            VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0)
        };
        hexRow.Children.Add(_crosshairHexInput);
        var applyHex = new Button
        {
            Content = "APPLY", Style = (Style)FindResource("AccentButtonStyle"),
            Padding = new Thickness(13, 8, 13, 8)
        };
        applyHex.Click += (_, _) => ApplyCustomCrosshairColor();
        Grid.SetColumn(applyHex, 1);
        hexRow.Children.Add(applyHex);
        shapePanel.Children.Add(hexRow);

        var dimensionsPanel = new StackPanel { Margin = new Thickness(17, 0, 0, 0) };
        dimensionsPanel.Children.Add(SectionLabel("SIZE & POSITION"));
        _crosshairSizeSlider = AddCrosshairSlider(dimensionsPanel, "Arm / radius size", 4, 36, 12);
        _crosshairGapSlider = AddCrosshairSlider(dimensionsPanel, "Center gap", 0, 22, 5);
        _crosshairThicknessSlider = AddCrosshairSlider(dimensionsPanel, "Line thickness", 1, 6, 2);
        _crosshairOpacitySlider = AddCrosshairSlider(dimensionsPanel, "Opacity", 10, 100, 95, "%");
        _crosshairXSlider = AddCrosshairSlider(dimensionsPanel, "Horizontal position (left / right)", -500, 500, 0, " px");
        _crosshairYSlider = AddCrosshairSlider(dimensionsPanel, "Vertical position (up / down)", -350, 350, 0, " px");

        var reset = new Button
        {
            Content = "RESET POSITION", Style = (Style)FindResource("AccentButtonStyle"),
            HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(14, 9, 14, 9),
            Margin = new Thickness(0, 10, 0, 0)
        };
        reset.Click += (_, _) =>
        {
            if (_crosshairXSlider != null) _crosshairXSlider.Value = 0;
            if (_crosshairYSlider != null) _crosshairYSlider.Value = 0;
            ApplyCrosshairSettings();
        };
        dimensionsPanel.Children.Add(reset);

        Grid.SetColumn(dimensionsPanel, 1);
        designGrid.Children.Add(shapePanel);
        designGrid.Children.Add(dimensionsPanel);
        body.Children.Add(Card(designGrid));

        body.Children.Add(new TextBlock
        {
            Text = "نکته: بعضی بازی‌ها در حالت تمام‌صفحهٔ انحصاری یا طبق قوانین ضدتقلب خود، نمایش Overlayهای شخص ثالث را محدود می‌کنند. این برنامه هیچ روشی برای دور زدن Anti-Cheat ندارد؛ قوانین بازی را بررسی کن.",
            FontSize = 10, Foreground = Brush("#E3C78C"), TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(5, 14, 5, 0)
        });

        _crosshairShapePicker.SelectionChanged += (_, _) => ApplyCrosshairSettings();
        _crosshairColorPicker.SelectionChanged += (_, _) =>
        {
            if (_crosshairColorPicker.SelectedItem is ComboBoxItem item && item.Tag is string hex && _crosshairHexInput != null)
                _crosshairHexInput.Text = hex;
            ApplyCrosshairSettings();
        };
        return root;
    }

    private ComboBox CreatePicker(IEnumerable<string> values)
    {
        var picker = new ComboBox
        {
            Background = Brush("#1A2340"), Foreground = Brush("#E7ECFA"),
            BorderBrush = Brush("#53658B"), BorderThickness = new Thickness(1),
            Padding = new Thickness(8), MinHeight = 35
        };
        foreach (string value in values) picker.Items.Add(value);
        picker.SelectedIndex = 0;
        return picker;
    }

    private Slider AddCrosshairSlider(Panel parent, string title, double minimum, double maximum, double initial, string suffix = "")
    {
        var container = new StackPanel { Margin = new Thickness(0, 11, 0, 0) };
        var line = new Grid();
        line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        line.Children.Add(new TextBlock { Text = title, FontSize = 10, Foreground = Brush("#A7B4D0") });
        var valueText = new TextBlock { Text = initial.ToString("0") + suffix, FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Brush("#D8C9FF") };
        Grid.SetColumn(valueText, 1);
        line.Children.Add(valueText);
        container.Children.Add(line);

        var slider = new Slider
        {
            Minimum = minimum, Maximum = maximum, Value = initial, TickFrequency = 1,
            IsSnapToTickEnabled = false, Margin = new Thickness(0, 1, 0, 0),
            Foreground = Brush("#A78BFA"), Background = Brush("#35425E")
        };
        slider.ValueChanged += (_, e) =>
        {
            valueText.Text = e.NewValue.ToString("0") + suffix;
            ApplyCrosshairSettings();
        };
        container.Children.Add(slider);
        parent.Children.Add(container);
        return slider;
    }

    private void ToggleCrosshairOverlay()
    {
        if (_crosshairOverlay == null)
        {
            try
            {
                _crosshairOverlay = new CrosshairOverlayWindow();
                ApplyCrosshairSettings();
                _crosshairOverlay.Show();
                _crosshairOverlay.ApplySettings(
                    GetCrosshairShape(), GetCrosshairColor(),
                    _crosshairSizeSlider?.Value ?? 12, _crosshairGapSlider?.Value ?? 5,
                    _crosshairThicknessSlider?.Value ?? 2, (_crosshairOpacitySlider?.Value ?? 95) / 100,
                    _crosshairXSlider?.Value ?? 0, _crosshairYSlider?.Value ?? 0);
                AddActivity("Crosshair overlay enabled · transparent topmost window");
            }
            catch (Exception ex)
            {
                _crosshairOverlay = null;
                MessageBox.Show(this, "فعال‌کردن Crosshair انجام نشد.\n" + ex.Message,
                    "ItzCyrus Macro", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        else
        {
            var old = _crosshairOverlay;
            _crosshairOverlay = null;
            old.Close();
            AddActivity("Crosshair overlay disabled");
        }
        UpdateCrosshairState();
    }

    private string GetCrosshairShape() => _crosshairShapePicker?.SelectedItem?.ToString() ?? "Classic Plus";

    private Color GetCrosshairColor()
    {
        if (_crosshairHexInput != null)
        {
            try { return (Color)ColorConverter.ConvertFromString(_crosshairHexInput.Text.Trim()); }
            catch { }
        }
        if (_crosshairColorPicker?.SelectedItem is ComboBoxItem item && item.Tag is string hex)
            return (Color)ColorConverter.ConvertFromString(hex);
        return Color.FromRgb(167, 139, 250);
    }

    private void ApplyCustomCrosshairColor()
    {
        try
        {
            var color = (Color)ColorConverter.ConvertFromString(_crosshairHexInput?.Text.Trim() ?? "#A78BFA");
            if (_crosshairHexInput != null) _crosshairHexInput.Text = color.ToString();
            ApplyCrosshairSettings();
        }
        catch
        {
            MessageBox.Show(this, "کد رنگ معتبر نیست. نمونه: #A78BFA", "Custom color",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void ApplyCrosshairSettings()
    {
        if (_crosshairOverlay == null) return;
        _crosshairOverlay.ApplySettings(
            GetCrosshairShape(), GetCrosshairColor(),
            _crosshairSizeSlider?.Value ?? 12, _crosshairGapSlider?.Value ?? 5,
            _crosshairThicknessSlider?.Value ?? 2, (_crosshairOpacitySlider?.Value ?? 95) / 100,
            _crosshairXSlider?.Value ?? 0, _crosshairYSlider?.Value ?? 0);
    }

    private void UpdateCrosshairState()
    {
        bool enabled = _crosshairOverlay != null;
        if (_crosshairStateText != null)
        {
            _crosshairStateText.Text = enabled ? "OVERLAY ACTIVE · ALWAYS ON TOP" : "OVERLAY DISABLED";
            _crosshairStateText.Foreground = Brush(enabled ? "#75E6BD" : "#B9C4DD");
        }
        if (_crosshairToggleButton != null)
            _crosshairToggleButton.Content = enabled ? "DISABLE CROSSHAIR" : "ENABLE CROSSHAIR";
    }

    private UIElement BuildOptimizerPage()
    {
        var root = PageScroll();
        var body = new StackPanel();
        root.Content = body;
        body.Children.Add(PageHeading("Optimizer", "Game Booster امن؛ پایش لحظه‌ای و میانبرهای بهینه‌سازی ویندوز"));

        var stats = new Grid { Margin = new Thickness(0, 0, 0, 14) };
        stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var cpuPanel = new StackPanel();
        cpuPanel.Children.Add(SectionLabel("PROCESSOR LOAD"));
        _cpuValueText = new TextBlock { Text = "—%", FontSize = 32, FontWeight = FontWeights.Bold, Foreground = Brush("#8DDDF6"), Margin = new Thickness(0, 12, 0, 5) };
        cpuPanel.Children.Add(_cpuValueText);
        _cpuProgress = new ProgressBar { Minimum = 0, Maximum = 100, Height = 9, Background = Brush("#263450"), Foreground = Brush("#55C8F5"), BorderThickness = new Thickness(0) };
        cpuPanel.Children.Add(_cpuProgress);
        cpuPanel.Children.Add(new TextBlock { Text = "Live system CPU utilization", FontSize = 9, Foreground = Brush("#7F8EAE"), Margin = new Thickness(0, 9, 0, 0) });

        var ramPanel = new StackPanel();
        ramPanel.Children.Add(SectionLabel("PHYSICAL MEMORY"));
        _ramValueText = new TextBlock { Text = "—%", FontSize = 32, FontWeight = FontWeights.Bold, Foreground = Brush("#75E6BD"), Margin = new Thickness(0, 12, 0, 5) };
        ramPanel.Children.Add(_ramValueText);
        _ramProgress = new ProgressBar { Minimum = 0, Maximum = 100, Height = 9, Background = Brush("#263450"), Foreground = Brush("#75E6BD"), BorderThickness = new Thickness(0) };
        ramPanel.Children.Add(_ramProgress);
        _ramDetailText = new TextBlock { Text = "Reading memory…", FontSize = 9, Foreground = Brush("#7F8EAE"), Margin = new Thickness(0, 9, 0, 0) };
        ramPanel.Children.Add(_ramDetailText);

        var cpuCard = Card(cpuPanel, new Thickness(0, 0, 8, 0));
        var ramCard = Card(ramPanel, new Thickness(8, 0, 0, 0));
        stats.Children.Add(cpuCard);
        Grid.SetColumn(ramCard, 1);
        stats.Children.Add(ramCard);
        body.Children.Add(stats);

        var actions = new StackPanel();
        actions.Children.Add(SectionLabel("SAFE WINDOWS GAME TUNING"));
        actions.Children.Add(new TextBlock { Text = "میانبرهای رسمی ویندوز", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Brush("#E3E9FB"), Margin = new Thickness(0, 7, 0, 13) });
        var actionGrid = new Grid();
        actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        actionGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        actionGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        actionGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        AddOptimizerAction(actionGrid, "GAME MODE", "تنظیمات رسمی Game Mode ویندوز", "ms-settings:gaming-gamemode", 0, 0);
        AddOptimizerAction(actionGrid, "GRAPHICS SETTINGS", "انتخاب GPU برای هر بازی", "ms-settings:display-graphics", 0, 1);
        AddOptimizerAction(actionGrid, "POWER MODE", "تنظیمات برق و عملکرد", "ms-settings:powersleep", 1, 0);
        AddOptimizerAction(actionGrid, "STARTUP APPS", "مدیریت برنامه‌های شروع ویندوز", "ms-settings:startupapps", 1, 1);
        AddOptimizerAction(actionGrid, "STORAGE", "تنظیمات مدیریت فضای ذخیره‌سازی", "ms-settings:storage", 2, 0);
        actions.Children.Add(actionGrid);
        body.Children.Add(Card(actions, new Thickness(0, 0, 0, 14)));

        var cleanupPanel = new StackPanel();
        cleanupPanel.Children.Add(SectionLabel("TEMPORARY FILE CLEANUP"));
        cleanupPanel.Children.Add(new TextBlock
        {
            Text = "فقط پوشهٔ موقت حساب کاربری فعلی بررسی می‌شود. فایل‌های قفل‌شده و مسیرهای پیوندی نادیده گرفته می‌شوند.",
            FontSize = 10, Foreground = Brush("#A0AECA"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 13)
        });
        var cleanButton = new Button
        {
            Content = "CLEAN USER TEMP FILES",
            Style = (Style)FindResource("AccentButtonStyle"),
            HorizontalAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(17, 10, 17, 10)
        };
        cleanButton.Click += async (_, _) => await CleanUserTempAsync(cleanButton);
        cleanupPanel.Children.Add(cleanButton);
        _optimizerCleanupStatus = new TextBlock { Text = "هیچ تغییری در سرویس‌ها، رجیستری یا تنظیمات امنیتی انجام نمی‌شود.", FontSize = 10, Foreground = Brush("#8C9BBA"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };
        cleanupPanel.Children.Add(_optimizerCleanupStatus);
        body.Children.Add(Card(cleanupPanel));

        body.Children.Add(new TextBlock
        {
            Text = "توجه: این ابزار FPS بیشتر را تضمین نمی‌کند. نتیجه به سخت‌افزار، بازی و تنظیمات بستگی دارد؛ تغییرات پیشنهادی از صفحات رسمی Windows انجام می‌شوند.",
            FontSize = 10, Foreground = Brush("#E3C78C"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(5, 13, 5, 0)
        });
        return root;
    }

    private void AddOptimizerAction(Grid grid, string title, string subtitle, string uri, int row, int column)
    {
        var panel = new StackPanel { Margin = new Thickness(column == 0 ? 0 : 7, row == 0 ? 0 : 9, column == 0 ? 7 : 0, 0) };
        var button = new Button
        {
            Content = title,
            Style = (Style)FindResource("AccentButtonStyle"),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Padding = new Thickness(12, 10, 12, 10)
        };
        button.Click += (_, _) => OpenWindowsSettings(uri);
        panel.Children.Add(button);
        panel.Children.Add(new TextBlock { Text = subtitle, FontSize = 9, Foreground = Brush("#8494B3"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 5, 2, 0) });
        Grid.SetRow(panel, row);
        Grid.SetColumn(panel, column);
        grid.Children.Add(panel);
    }

    private void OnOptimizerUpdated(SystemSnapshot snapshot)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(new Action(() => OnOptimizerUpdated(snapshot)));
            return;
        }
        if (_cpuValueText != null) _cpuValueText.Text = $"{snapshot.CpuPercent:0}%";
        if (_cpuProgress != null) _cpuProgress.Value = snapshot.CpuPercent;
        if (snapshot.TotalMemory > 0)
        {
            double percent = 100d * snapshot.UsedMemory / snapshot.TotalMemory;
            if (_ramValueText != null) _ramValueText.Text = $"{percent:0}%";
            if (_ramProgress != null) _ramProgress.Value = percent;
            if (_ramDetailText != null)
                _ramDetailText.Text = $"{FormatBytes(snapshot.UsedMemory)} used / {FormatBytes(snapshot.TotalMemory)} total";
        }
    }

    private async Task CleanUserTempAsync(Button button)
    {
        var answer = MessageBox.Show(this,
            "فقط محتویات پوشهٔ TEMP حساب کاربری فعلی پاک می‌شود. فایل‌های در حال استفاده حذف نمی‌شوند. ادامه می‌دهی؟",
            "Safe temporary cleanup", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        button.IsEnabled = false;
        button.Content = "CLEANING…";
        if (_optimizerCleanupStatus != null) _optimizerCleanupStatus.Text = "در حال بررسی فایل‌های موقت حساب کاربری…";
        try
        {
            TempCleanupResult result = await Task.Run(() => SafeTempCleaner.CleanCurrentUserTemp());
            string summary = $"حذف‌شده: {result.DeletedFiles:N0} فایل · آزادشده: {FormatBytes((ulong)Math.Max(0, result.ReclaimedBytes))} · ردشده: {result.SkippedItems:N0}";
            if (_optimizerCleanupStatus != null) _optimizerCleanupStatus.Text = summary;
            AddActivity("Safe TEMP cleanup · " + summary);
        }
        catch (Exception ex)
        {
            if (_optimizerCleanupStatus != null) _optimizerCleanupStatus.Text = "پاک‌سازی کامل نشد: " + ex.Message;
            AddActivity("TEMP cleanup error · " + ex.Message);
        }
        finally
        {
            button.IsEnabled = true;
            button.Content = "CLEAN USER TEMP FILES";
        }
    }

    private static string FormatBytes(ulong bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double value = bytes;
        int index = 0;
        while (value >= 1024 && index < units.Length - 1) { value /= 1024; index++; }
        return $"{value:0.0} {units[index]}";
    }

    private static void OpenWindowsSettings(string uri)
    {
        try
        {
            Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show("باز کردن تنظیمات ویندوز انجام نشد.\n" + ex.Message,
                "ItzCyrus Optimizer", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private UIElement BuildAboutPage()
    {
        var root = PageScroll();
        var body = new StackPanel { HorizontalAlignment = HorizontalAlignment.Stretch };
        root.Content = body;
        body.Children.Add(PageHeading("About", "دربارهٔ برنامه و راه‌های ارتباط با سازنده"));

        var hero = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 5, 0, 22) };
        hero.Children.Add(BuildBrandLogo(112));
        hero.Children.Add(new TextBlock { Text = "ITZCYRUS MACRO", FontSize = 23, FontWeight = FontWeights.Bold, Foreground = Brush("#F1EDFF"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 3) });
        hero.Children.Add(new TextBlock { Text = "GALAXY EDITION  •  v1.0.0", FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Brush("#9C8FE4"), HorizontalAlignment = HorizontalAlignment.Center });
        hero.Children.Add(new TextBlock { Text = "Made with ♥ by ItzCyrus", FontSize = 12, Foreground = Brush("#A8B6D2"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 11, 0, 0) });
        body.Children.Add(Card(hero, new Thickness(0, 0, 0, 14)));

        var links = new StackPanel();
        links.Children.Add(SectionLabel("OFFICIAL CHANNELS"));
        links.Children.Add(BuildSocialRow("APARAT", "aparat.com/ItzCyrus", "OPEN APARAT", "https://aparat.com/ItzCyrus"));
        links.Children.Add(BuildSocialRow("RUBIKA", "@ItzCyrus", "OPEN RUBIKA", "https://rubika.ir/ItzCyrus"));
        body.Children.Add(Card(links));
        body.Children.Add(new TextBlock { Text = "این برنامه یک نسخهٔ بومی ویندوزی است و برای اجرا به Python نیاز ندارد.", FontSize = 10, Foreground = Brush("#7787A8"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 15, 4, 0), HorizontalAlignment = HorizontalAlignment.Center });
        return root;
    }

    private UIElement BuildBrandLogo(double size)
    {
        var shell = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size * 0.24),
            BorderThickness = new Thickness(1.2),
            BorderBrush = Brush("#9A8068D8"),
            Effect = new DropShadowEffect { Color = Color.FromRgb(139, 112, 255), BlurRadius = 28, ShadowDepth = 0, Opacity = 0.55 }
        };
        shell.Background = new LinearGradientBrush(BrushColor("#30275D"), BrushColor("#0B1935"), 35);
        var mark = new Grid();
        mark.Children.Add(new Ellipse { Width = size * 0.68, Height = size * 0.68, Stroke = Brush("#A78BFA"), StrokeThickness = Math.Max(1.2, size * 0.012) });
        var inner = new Ellipse { Width = size * 0.44, Height = size * 0.44, Stroke = Brush("#55C8F5"), StrokeThickness = Math.Max(1, size * 0.01), RenderTransform = new RotateTransform(-35) };
        mark.Children.Add(inner);
        mark.Children.Add(new TextBlock { Text = "✦", FontSize = size * 0.38, FontWeight = FontWeights.Bold, Foreground = Brush("#F0E9FF"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        shell.Child = mark;
        return shell;
    }

    private static Color BrushColor(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    private UIElement BuildSocialRow(string title, string address, string action, string url)
    {
        var row = new Grid { Margin = new Thickness(0, 10, 0, 3) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        textStack.Children.Add(new TextBlock { Text = title, FontSize = 12, FontWeight = FontWeights.Bold, Foreground = Brush("#E8EDFC") });
        textStack.Children.Add(new TextBlock { Text = address, FontSize = 10, Foreground = Brush("#8999B9"), Margin = new Thickness(0, 3, 0, 0) });
        row.Children.Add(textStack);
        var button = new Button { Content = action, Style = (Style)FindResource("AccentButtonStyle"), Padding = new Thickness(15, 9, 15, 9), VerticalAlignment = VerticalAlignment.Center };
        button.Click += (_, _) => OpenUrl(url);
        Grid.SetColumn(button, 1);
        row.Children.Add(button);
        return row;
    }

    private void RefreshMacroPage()
    {
        if (_mainStatusText != null)
        {
            _mainStatusText.Text = !_engineStarted ? "ENGINE OFFLINE" : (_engine.IsEnabled ? "MACRO ENABLED" : "MACRO DISABLED");
            _mainStatusText.Foreground = Brush(!_engineStarted ? "#FB7185" : (_engine.IsEnabled ? "#75E6BD" : "#F59EAB"));
        }
        if (_macroButtonText != null)
            _macroButtonText.Text = !_engineStarted ? "ENGINE UNAVAILABLE" : (_engine.IsEnabled ? "DISABLE MACRO" : "ENABLE MACRO");
        if (_comboCountText != null)
            _comboCountText.Text = _engine.ComboCount.ToString("N0");
        if (_macroToggleButton != null)
            _macroToggleButton.IsEnabled = _engineStarted;
        if (!_engineStarted && IsLoaded)
        {
            EngineStatusText.Text = "ENGINE OFFLINE";
            EngineStatusDot.Fill = Brush("#FB7185");
        }
    }

    private void AddActivity(string message)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(new Action(() => AddActivity(message)));
            return;
        }
        _activityEntries.Insert(0, $"{DateTime.Now:HH:mm:ss}  {message}");
        while (_activityEntries.Count > 250)
            _activityEntries.RemoveAt(_activityEntries.Count - 1);
        if (_activityList != null && _activityEntries.Count > 0)
            _activityList.ScrollIntoView(_activityEntries[0]);
    }

    private ScrollViewer PageScroll() => new()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        Padding = new Thickness(28, 25, 28, 28),
        Content = new StackPanel()
    };

    private UIElement PageHeading(string title, string subtitle)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 22) };
        panel.Children.Add(new TextBlock { Text = title, FontSize = 27, FontWeight = FontWeights.Bold, Foreground = Brush("#F1F3FF") });
        panel.Children.Add(new TextBlock { Text = subtitle, FontSize = 11, Foreground = Brush("#8E9DBB"), Margin = new Thickness(1, 5, 0, 0) });
        return panel;
    }

    private Border Card(UIElement content, Thickness? margin = null) => new()
    {
        Background = Brush("#D10D152B"),
        BorderBrush = Brush("#344968"),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(16),
        Padding = new Thickness(20),
        Margin = margin ?? new Thickness(0),
        Child = content,
        Effect = new DropShadowEffect { Color = Color.FromRgb(0, 0, 0), BlurRadius = 18, ShadowDepth = 3, Opacity = 0.18 }
    };

    private TextBlock SectionLabel(string text) => new()
    {
        Text = text,
        FontSize = 9,
        FontWeight = FontWeights.Bold,
        Foreground = Brush("#8B9BBC")
    };

    private Border Pill(string text, string background, string foreground) => new()
    {
        Background = Brush(background),
        BorderBrush = Brush("#554D80"),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(7),
        Padding = new Thickness(9, 5, 9, 5),
        Child = new TextBlock { Text = text, FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brush(foreground) }
    };

    private void AddInfoRow(Panel panel, string label, string value)
    {
        var row = new Grid { Margin = new Thickness(0, 11, 0, 0) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.Children.Add(new TextBlock { Text = label, FontSize = 10, Foreground = Brush("#8C9BBA"), VerticalAlignment = VerticalAlignment.Center });
        var valueText = new TextBlock { Text = value, FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Brush("#D9E3F8"), VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(valueText, 1);
        row.Children.Add(valueText);
        panel.Children.Add(row);
    }

    private static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show("باز کردن لینک انجام نشد.\n" + ex.Message, "ItzCyrus Macro", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void BrandHeader_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosed(EventArgs e)
    {
        _engine.Dispose();
        _optimizerMonitor.Dispose();
        _crosshairOverlay?.Close();
        _crosshairOverlay = null;
        GalaxyLayer.AnimationEnabled = false;
        base.OnClosed(e);
    }
}
