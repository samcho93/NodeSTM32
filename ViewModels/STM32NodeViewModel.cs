using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using NodeSTM32.Models.MCU;
using NodeSTM32.Themes;

namespace NodeSTM32.ViewModels;

/// <summary>STM32 MCU 전용 노드 ViewModel</summary>
public partial class STM32NodeViewModel : NodeViewModel
{
    [ObservableProperty]
    private STM32Info? _mcuInfo;

    [ObservableProperty]
    private ClockConfig _clockConfig = new();

    [ObservableProperty]
    private string _clockDisplay = "8 MHz (HSI)";

    [ObservableProperty]
    private string _memoryDisplay = "";

    public ObservableCollection<PeripheralInstance> EnabledPeripherals { get; } = new();
    public ObservableCollection<string> PeripheralBadges { get; } = new();

    /// <summary>GPIO 핀별 설정 (핀 이름 → 설정)</summary>
    public Dictionary<string, GpioPinConfig> GpioPinConfigs { get; } = new();

    /// <summary>현재 선택된 GPIO 핀 이름 (Properties 패널용)</summary>
    [ObservableProperty]
    private string _selectedGpioPin = "";

    private bool _isLoadingGpioConfig;

    /// <summary>현재 선택된 주변기기 이름 (설정 패널용)</summary>
    [ObservableProperty]
    private string _selectedPeripheralConfig = "";

    /// <summary>주변기기 설정 로딩 중 플래그 (재진입 방지)</summary>
    private bool _isLoadingPeripheralConfig;

    /// <summary>현재 표시 중인 주변기기 설정 PropertyEntry 키 목록 (동적 제거용)</summary>
    private readonly List<string> _peripheralConfigKeys = new();

    /// <summary>주변기기 설정 선택 드롭다운 참조</summary>
    private PropertyEntry? _peripheralSelectEntry;

    /// <summary>주변기기 추가 시 이벤트 (type, name) — 펌웨어 Init 노드 자동 생성용</summary>
    public event Action<STM32NodeViewModel, string, string>? PeripheralAdded;

    /// <summary>주변기기 제거 시 이벤트 (name)</summary>
    public event Action<STM32NodeViewModel, string>? PeripheralRemoved;

    /// <summary>주변기기 설정 변경 시 이벤트 (peripheralName, pcfgKey, value) — FW Init 노드 동기화용</summary>
    public event Action<STM32NodeViewModel, string, string, object?>? PeripheralConfigChanged;

    public STM32NodeViewModel()
    {
        NodeType = NodeType.STM32;
    }

    public void LoadMCU(STM32Info info)
    {
        McuInfo = info;
        Title = info.Name;
        Subtitle = $"{info.Core} | {info.Package}";
        MemoryDisplay = $"Flash {FormatMemory(info.FlashKB)} / RAM {FormatMemory(info.RamKB)}";
        ComponentId = info.Name;
        HelpText = $"{info.Name} ({info.Core})\n" +
            $"Flash: {info.FlashKB}KB, RAM: {info.RamKB}KB\n" +
            $"최대 클럭: {info.MaxClock / 1_000_000}MHz\n" +
            $"패키지: {info.Package}\n\n" +
            "Properties에서 클럭/전원/리셋 설정 가능.\n" +
            "주변기기 추가로 UART, SPI 등 활성화.";

        // 색상 설정 (테마 대응)
        BaseColorHex = info.Color;

        // 기본 포트: 클럭/리셋 입력
        AddInput("NRST", "Reset");
        AddInput("OSC_IN", "Clock");
        AddInput("OSC_OUT", "Clock");

        // GPIO 핀 포트 (GPIO 전용 핀 - 기본 Output, 방향 전환 가능)
        var gpioPins = info.Pins.Where(p => p.Functions.Contains("GPIO")).Take(20).ToList();
        foreach (var pin in gpioPins)
        {
            var config = new GpioPinConfig
            {
                PinName = pin.Name,
                Mode = PinMode.Output,
                Label = ""
            };
            GpioPinConfigs[pin.Name] = config;
            AddOutput(pin.Name, "GPIO");
        }

        // 초기 클럭 설정
        ClockConfig.Source = ClockSource.HSI;
        ClockConfig.SystemClock = info.ClockTree.HSI;
        UpdateClockDisplay();

        // === 편집 가능한 Properties 추가 ===

        // 클럭 설정
        var clockSourceEntry = AddProperty("clockSource", "클럭 소스", "select", "HSI",
            options: new() { "HSI", "HSE", "PLL" });
        AddProperty("hseFreq", "HSE 주파수", "number", info.ClockTree.HSEDefault / 1_000_000, unit: "MHz");
        AddProperty("pllMul", "PLL 배수", "select", "9",
            options: new() { "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14", "15", "16" });
        AddProperty("sysClkTarget", "목표 클럭", "number", info.MaxClock / 1_000_000, unit: "MHz");

        // 리셋 설정
        AddProperty("resetMode", "리셋 방식", "select", "NRST Pin",
            options: new() { "NRST Pin", "Software Reset", "IWDG Reset", "Power-On Reset" });

        // 전원 설정
        AddProperty("vddVoltage", "VDD 전압", "select", "3.3V",
            options: new() { "1.8V", "2.5V", "3.0V", "3.3V" });

        // 주변기기 추가 (select로 추가할 수 있는 목록 제공)
        var availablePeripherals = new List<string> { "(선택)" };
        foreach (var kv in info.Peripherals)
            foreach (var name in kv.Value)
                availablePeripherals.Add($"{kv.Key}:{name}");
        AddProperty("addPeripheral", "주변기기 추가", "select", "(선택)",
            options: availablePeripherals);

        // === GPIO 핀 설정 ===
        var gpioPinNames = new List<string> { "(핀 선택)" };
        gpioPinNames.AddRange(gpioPins.Select(p => p.Name));
        AddProperty("gpioSelectPin", "GPIO 핀 선택", "select", "(핀 선택)",
            options: gpioPinNames);
        AddProperty("gpioMode", "핀 모드", "select", "Output",
            options: new() { "Input", "Output", "Analog" });
        AddProperty("gpioPull", "풀업/풀다운", "select", "No Pull",
            options: new() { "No Pull", "Pull-Up", "Pull-Down" });
        AddProperty("gpioSpeed", "핀 속도", "select", "Low",
            options: new() { "Low", "Medium", "High", "Very High" });
        AddProperty("gpioOutputType", "출력 타입", "select", "Push-Pull",
            options: new() { "Push-Pull", "Open-Drain" });
        AddProperty("gpioLabel", "핀 라벨", "text", "");

        // === 주변기기 설정 ===
        _peripheralSelectEntry = AddProperty("peripheralSelectConfig", "주변기기 설정", "select", "(선택)",
            options: new() { "(선택)" });

        // Properties 변경 시 자동 적용
        Properties.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName is "clockSource" or "hseFreq" or "pllMul" or "sysClkTarget"
                or "addPeripheral")
                ApplyClockSettings();
            else if (e.PropertyName is "gpioSelectPin" or "gpioMode" or "gpioPull"
                or "gpioSpeed" or "gpioOutputType" or "gpioLabel")
                ApplyGpioSettings();
            else if (e.PropertyName == "peripheralSelectConfig")
                OnPeripheralConfigSelected();
            else if (e.PropertyName != null && e.PropertyName.StartsWith("pcfg_"))
                ApplyPeripheralConfigChange(e.PropertyName);
        };
    }

    /// <summary>Properties 패널에서 값 변경 시 클럭 재계산</summary>
    public void ApplyClockSettings()
    {
        if (McuInfo == null) return;

        var src = Properties.Get<string>("clockSource", "HSI");
        ClockConfig.Source = src switch
        {
            "HSE" => ClockSource.HSE,
            "PLL" => ClockSource.PLL,
            _ => ClockSource.HSI
        };

        var hseStr = Properties.Get<string>("hseFreq", "8");
        if (long.TryParse(hseStr, out var hseMhz))
            ClockConfig.HSEFrequency = hseMhz * 1_000_000;

        ClockConfig.PLLEnabled = src == "PLL";
        var mulStr = Properties.Get<string>("pllMul", "9");
        if (int.TryParse(mulStr, out var mul))
            ClockConfig.PLLMultiplier = mul;

        // 시스템 클럭 계산
        ClockConfig.SystemClock = ClockConfig.Source switch
        {
            ClockSource.HSI => McuInfo.ClockTree.HSI,
            ClockSource.HSE => ClockConfig.HSEFrequency,
            ClockSource.PLL => (ClockConfig.Source == ClockSource.HSE
                ? ClockConfig.HSEFrequency : McuInfo.ClockTree.HSI) * ClockConfig.PLLMultiplier,
            _ => McuInfo.ClockTree.HSI
        };

        // 최대 클럭 제한
        if (ClockConfig.SystemClock > McuInfo.MaxClock)
            ClockConfig.SystemClock = McuInfo.MaxClock;

        ClockConfig.AHBClock = ClockConfig.SystemClock;
        ClockConfig.APB1Clock = Math.Min(ClockConfig.SystemClock, McuInfo.ClockTree.MaxAPB1);
        ClockConfig.APB2Clock = Math.Min(ClockConfig.SystemClock, McuInfo.ClockTree.MaxAPB2);

        UpdateClockDisplay();

        // 주변기기 추가 처리
        var addPeriph = Properties.Get<string>("addPeripheral", "(선택)");
        if (addPeriph != null && addPeriph != "(선택)" && addPeriph.Contains(':'))
        {
            var parts = addPeriph.Split(':');
            AddPeripheral(parts[0], parts[1]);
            Properties["addPeripheral"] = "(선택)"; // reset
        }
    }

    /// <summary>GPIO 핀 설정 적용 (Properties 패널에서 호출)</summary>
    public void ApplyGpioSettings()
    {
        if (_isLoadingGpioConfig) return;

        var pinName = Properties.Get<string>("gpioSelectPin", "(핀 선택)");
        if (pinName == null || pinName == "(핀 선택)") return;
        if (!GpioPinConfigs.TryGetValue(pinName, out var config)) return;

        // 선택된 핀이 바뀌면 현재 설정을 UI에 반영
        if (SelectedGpioPin != pinName)
        {
            SelectedGpioPin = pinName;
            _isLoadingGpioConfig = true;
            try
            {
                // 현재 핀의 설정값을 Properties에 로드
                Properties["gpioMode"] = config.Mode switch
                {
                    PinMode.Input => "Input",
                    PinMode.Output => "Output",
                    PinMode.Analog => "Analog",
                    _ => "Output"
                };
                Properties["gpioPull"] = config.Pull switch
                {
                    PinPull.PullUp => "Pull-Up",
                    PinPull.PullDown => "Pull-Down",
                    _ => "No Pull"
                };
                Properties["gpioSpeed"] = config.Speed switch
                {
                    PinSpeed.Medium => "Medium",
                    PinSpeed.High => "High",
                    PinSpeed.VeryHigh => "Very High",
                    _ => "Low"
                };
                Properties["gpioOutputType"] = config.OutputType switch
                {
                    PinOutputType.OpenDrain => "Open-Drain",
                    _ => "Push-Pull"
                };
                Properties["gpioLabel"] = config.Label;

                // PropertyEntry UI 갱신
                foreach (var entry in PropertyEntries)
                {
                    if (entry.Key is "gpioMode" or "gpioPull" or "gpioSpeed" or "gpioOutputType" or "gpioLabel")
                        entry.RefreshValue();
                }
            }
            finally { _isLoadingGpioConfig = false; }
            return;
        }

        // 값 적용
        var modeStr = Properties.Get<string>("gpioMode", "Output");
        var newMode = modeStr switch
        {
            "Input" => PinMode.Input,
            "Analog" => PinMode.Analog,
            _ => PinMode.Output
        };

        var pullStr = Properties.Get<string>("gpioPull", "No Pull");
        config.Pull = pullStr switch
        {
            "Pull-Up" => PinPull.PullUp,
            "Pull-Down" => PinPull.PullDown,
            _ => PinPull.NoPull
        };

        var speedStr = Properties.Get<string>("gpioSpeed", "Low");
        config.Speed = speedStr switch
        {
            "Medium" => PinSpeed.Medium,
            "High" => PinSpeed.High,
            "Very High" => PinSpeed.VeryHigh,
            _ => PinSpeed.Low
        };

        var outTypeStr = Properties.Get<string>("gpioOutputType", "Push-Pull");
        config.OutputType = outTypeStr switch
        {
            "Open-Drain" => PinOutputType.OpenDrain,
            _ => PinOutputType.PushPull
        };

        config.Label = Properties.Get<string>("gpioLabel", "") ?? "";

        // 모드가 변경되었으면 Input↔Output 전환
        if (newMode != config.Mode)
        {
            SwitchGpioPinDirection(pinName, config.Mode, newMode);
            config.Mode = newMode;
        }
    }

    /// <summary>GPIO 핀을 Input↔Output 간 이동</summary>
    private void SwitchGpioPinDirection(string pinName, PinMode oldMode, PinMode newMode)
    {
        // 기존 커넥터 찾기 및 제거
        ConnectorViewModel? existing = null;

        if (oldMode == PinMode.Input || oldMode == PinMode.Analog)
        {
            existing = Input.FirstOrDefault(c => c.Title == pinName);
            if (existing != null) Input.Remove(existing);
        }
        else // Output
        {
            existing = Output.FirstOrDefault(c => c.Title == pinName);
            if (existing != null) Output.Remove(existing);
        }

        // 새 방향으로 커넥터 추가
        var portType = newMode == PinMode.Analog ? "Analog" : "GPIO";
        if (newMode == PinMode.Input || newMode == PinMode.Analog)
        {
            AddInput(pinName, portType);
        }
        else // Output
        {
            AddOutput(pinName, portType);
        }
    }

    /// <summary>주변기기 추가</summary>
    public bool AddPeripheral(string type, string name)
    {
        if (McuInfo == null) return false;
        if (!McuInfo.Peripherals.TryGetValue(type, out var available)) return false;
        if (!available.Contains(name)) return false;
        if (EnabledPeripherals.Any(p => p.Name == name)) return false;

        var instance = new PeripheralInstance { Name = name, Type = ParsePeripheralType(type) };

        // 설정 객체 생성
        instance.Config = type switch
        {
            "USART" or "UART" or "LPUART" => new UsartConfig(),
            "SPI" => new SpiConfig(),
            "I2C" => new I2cConfig(),
            "TIM" => new TimerConfig(),
            "ADC" => new AdcConfig(),
            "DMA" => new DmaConfig(),
            _ => null
        };

        EnabledPeripherals.Add(instance);
        PeripheralBadges.Add(name);

        // 해당 포트 추가
        AddPeripheralPorts(type, name);

        // 주변기기 설정 드롭다운에 항목 추가
        _peripheralSelectEntry?.Options?.Add(name);

        // 이벤트 발생 → MainViewModel이 펌웨어 Init 노드 자동 생성
        PeripheralAdded?.Invoke(this, type, name);

        return true;
    }

    /// <summary>주변기기 제거</summary>
    public void RemovePeripheral(string name)
    {
        var inst = EnabledPeripherals.FirstOrDefault(p => p.Name == name);
        if (inst == null) return;

        EnabledPeripherals.Remove(inst);
        PeripheralBadges.Remove(name);

        // 이벤트 발생 → MainViewModel이 펌웨어 Init 노드 제거
        PeripheralRemoved?.Invoke(this, name);

        // 포트 제거 (peripheral 이름이 붙은 포트)
        var toRemove = Output.Where(c => c.Title.StartsWith(name + "_")).ToList();
        foreach (var c in toRemove) Output.Remove(c);
        toRemove = Input.Where(c => c.Title.StartsWith(name + "_")).ToList();
        foreach (var c in toRemove) Input.Remove(c);

        // 주변기기 설정 드롭다운에서 제거
        _peripheralSelectEntry?.Options?.Remove(name);

        // 현재 설정 중인 주변기기가 제거되면 설정 UI 초기화
        if (SelectedPeripheralConfig == name)
        {
            SelectedPeripheralConfig = "";
            ClearPeripheralConfigEntries();
            Properties["peripheralSelectConfig"] = "(선택)";
            _peripheralSelectEntry?.RefreshValue();
        }
    }

    private void AddPeripheralPorts(string type, string name)
    {
        switch (type)
        {
            case "USART" or "UART" or "LPUART":
                AddOutput($"{name}_TX", "UART_TX");
                AddInput($"{name}_RX", "UART_RX");
                break;
            case "SPI":
                AddOutput($"{name}_SCK", "SPI");
                AddOutput($"{name}_MOSI", "SPI");
                AddInput($"{name}_MISO", "SPI");
                AddOutput($"{name}_NSS", "GPIO");
                break;
            case "I2C":
                AddOutput($"{name}_SCL", "I2C");
                AddOutput($"{name}_SDA", "I2C");
                break;
            case "TIM":
                AddOutput($"{name}_CH1", "Timer");
                AddOutput($"{name}_CH2", "Timer");
                break;
            case "ADC":
                AddInput($"{name}_IN", "ADC");
                break;
            case "DAC":
                AddOutput($"{name}_OUT", "DAC");
                break;
            case "CAN" or "FDCAN":
                AddOutput($"{name}_TX", "Data");
                AddInput($"{name}_RX", "Data");
                break;
        }
    }

    public void UpdateClockDisplay()
    {
        var freq = ClockConfig.SystemClock;
        ClockDisplay = $"{FormatFreq(freq)} ({ClockConfig.Source})";
    }

    private static PeripheralType ParsePeripheralType(string s) => s switch
    {
        "USART" => PeripheralType.USART,
        "UART" => PeripheralType.USART,
        "LPUART" => PeripheralType.LPUART,
        "SPI" => PeripheralType.SPI,
        "I2C" => PeripheralType.I2C,
        "TIM" => PeripheralType.TIM,
        "ADC" => PeripheralType.ADC,
        "DAC" => PeripheralType.DAC,
        "DMA" => PeripheralType.DMA,
        "CAN" => PeripheralType.CAN,
        "FDCAN" => PeripheralType.FDCAN,
        "USB" => PeripheralType.USB,
        "RTC" => PeripheralType.RTC,
        _ => PeripheralType.USART
    };

    private static string FormatFreq(long hz)
    {
        if (hz >= 1_000_000) return $"{hz / 1_000_000.0:F0} MHz";
        if (hz >= 1_000) return $"{hz / 1_000.0:F0} KHz";
        return $"{hz} Hz";
    }

    private static string FormatMemory(int kb)
    {
        if (kb >= 1024) return $"{kb / 1024.0:F0} MB";
        return $"{kb} KB";
    }

    // ========== 주변기기 설정 시스템 ==========

    /// <summary>주변기기 설정 선택 변경 시 처리</summary>
    private void OnPeripheralConfigSelected()
    {
        if (_isLoadingPeripheralConfig) return;

        var selectedName = Properties.Get<string>("peripheralSelectConfig", "(선택)");
        if (selectedName == null || selectedName == "(선택)")
        {
            if (_peripheralConfigKeys.Count > 0)
            {
                SelectedPeripheralConfig = "";
                ClearPeripheralConfigEntries();
            }
            return;
        }

        var peripheral = EnabledPeripherals.FirstOrDefault(p => p.Name == selectedName);
        if (peripheral == null) return;

        SelectedPeripheralConfig = selectedName;

        _isLoadingPeripheralConfig = true;
        try
        {
            ClearPeripheralConfigEntries();
            BuildPeripheralConfigEntries(peripheral);
            LoadPeripheralConfigValues(peripheral);
        }
        finally { _isLoadingPeripheralConfig = false; }
    }

    /// <summary>동적으로 추가된 주변기기 설정 PropertyEntry 제거</summary>
    private void ClearPeripheralConfigEntries()
    {
        foreach (var key in _peripheralConfigKeys)
        {
            var entry = PropertyEntries.FirstOrDefault(e => e.Key == key);
            if (entry != null)
                PropertyEntries.Remove(entry);
        }
        _peripheralConfigKeys.Clear();
    }

    /// <summary>주변기기 타입별 설정 PropertyEntry 동적 생성</summary>
    private void BuildPeripheralConfigEntries(PeripheralInstance peripheral)
    {
        switch (peripheral.Config)
        {
            case UsartConfig:
                AddPeripheralProp("pcfg_baudRate", "Baud Rate", "select", "115200",
                    new() { "9600", "19200", "38400", "57600", "115200", "230400", "460800", "921600" });
                AddPeripheralProp("pcfg_wordLength", "Word Length", "select", "8",
                    new() { "8", "9" });
                AddPeripheralProp("pcfg_stopBits", "Stop Bits", "select", "1",
                    new() { "1", "2" });
                AddPeripheralProp("pcfg_parity", "Parity", "select", "None",
                    new() { "None", "Even", "Odd" });
                AddPeripheralProp("pcfg_uartMode", "Mode", "select", "TX_RX",
                    new() { "TX_RX", "TX", "RX" });
                AddPeripheralProp("pcfg_hwFlowCtrl", "Flow Control", "select", "None",
                    new() { "None", "RTS", "CTS", "RTS_CTS" });
                break;

            case SpiConfig:
                AddPeripheralProp("pcfg_spiMode", "SPI Mode", "select", "Master",
                    new() { "Master", "Slave" });
                AddPeripheralProp("pcfg_baudPrescaler", "Prescaler", "select", "256",
                    new() { "2", "4", "8", "16", "32", "64", "128", "256" });
                AddPeripheralProp("pcfg_cpol", "CPOL", "select", "Low",
                    new() { "Low", "High" });
                AddPeripheralProp("pcfg_cpha", "CPHA", "select", "1Edge",
                    new() { "1Edge", "2Edge" });
                AddPeripheralProp("pcfg_dataSize", "Data Size", "select", "8",
                    new() { "8", "16" });
                AddPeripheralProp("pcfg_firstBit", "First Bit", "select", "MSB",
                    new() { "MSB", "LSB" });
                break;

            case I2cConfig:
                AddPeripheralProp("pcfg_clockSpeed", "Clock Speed", "select", "100000",
                    new() { "100000", "400000" }, "Hz");
                AddPeripheralProp("pcfg_addressMode", "Address Mode", "select", "7bit",
                    new() { "7bit", "10bit" });
                AddPeripheralProp("pcfg_ownAddress", "Own Address", "number", "0");
                break;

            case TimerConfig:
                AddPeripheralProp("pcfg_prescaler", "Prescaler", "number", "7199");
                AddPeripheralProp("pcfg_period", "Period", "number", "999");
                AddPeripheralProp("pcfg_counterMode", "Counter Mode", "select", "UP",
                    new() { "UP", "DOWN", "CENTER_ALIGNED1", "CENTER_ALIGNED2", "CENTER_ALIGNED3" });
                AddPeripheralProp("pcfg_clockDivision", "Clock Division", "select", "1",
                    new() { "1", "2", "4" });
                AddPeripheralProp("pcfg_autoReload", "Auto Reload", "boolean", "True");
                AddPeripheralProp("pcfg_timerMode", "Timer Mode", "select", "Base",
                    new() { "Base", "PWM", "InputCapture", "OutputCompare" });
                break;

            case AdcConfig:
                AddPeripheralProp("pcfg_resolution", "Resolution", "select", "12",
                    new() { "6", "8", "10", "12" }, "bit");
                AddPeripheralProp("pcfg_scanMode", "Scan Mode", "boolean", "False");
                AddPeripheralProp("pcfg_continuousMode", "Continuous Mode", "boolean", "False");
                break;

            case DmaConfig:
                AddPeripheralProp("pcfg_dmaMode", "DMA Mode", "select", "Normal",
                    new() { "Normal", "Circular" });
                AddPeripheralProp("pcfg_priority", "Priority", "select", "Low",
                    new() { "Low", "Medium", "High", "VeryHigh" });
                AddPeripheralProp("pcfg_direction", "Direction", "select", "PeriphToMemory",
                    new() { "PeriphToMemory", "MemoryToPeriph", "MemoryToMemory" });
                break;
        }
    }

    /// <summary>주변기기 설정 PropertyEntry 추가 (pcfg_ 접두사 키)</summary>
    private void AddPeripheralProp(string key, string label, string type, string defaultValue,
        List<string>? options = null, string unit = "")
    {
        Properties[key] = type switch
        {
            "number" => int.TryParse(defaultValue, out var n) ? (object)n : defaultValue,
            "boolean" => bool.TryParse(defaultValue, out var b) && b,
            _ => defaultValue
        };
        var entry = new PropertyEntry(Properties, key, label, type, options, unit);
        PropertyEntries.Add(entry);
        _peripheralConfigKeys.Add(key);
    }

    /// <summary>주변기기 Config 객체의 현재 값을 Properties에 로드</summary>
    private void LoadPeripheralConfigValues(PeripheralInstance peripheral)
    {
        switch (peripheral.Config)
        {
            case UsartConfig uart:
                Properties["pcfg_baudRate"] = uart.BaudRate.ToString();
                Properties["pcfg_wordLength"] = uart.WordLength.ToString();
                Properties["pcfg_stopBits"] = uart.StopBits.ToString();
                Properties["pcfg_parity"] = uart.Parity;
                Properties["pcfg_uartMode"] = uart.Mode;
                Properties["pcfg_hwFlowCtrl"] = uart.HwFlowCtrl;
                break;

            case SpiConfig spi:
                Properties["pcfg_spiMode"] = spi.Mode;
                Properties["pcfg_baudPrescaler"] = spi.BaudPrescaler.ToString();
                Properties["pcfg_cpol"] = spi.CPOL;
                Properties["pcfg_cpha"] = spi.CPHA;
                Properties["pcfg_dataSize"] = spi.DataSize.ToString();
                Properties["pcfg_firstBit"] = spi.FirstBit;
                break;

            case I2cConfig i2c:
                Properties["pcfg_clockSpeed"] = i2c.ClockSpeed.ToString();
                Properties["pcfg_addressMode"] = i2c.AddressMode;
                Properties["pcfg_ownAddress"] = i2c.OwnAddress;
                break;

            case TimerConfig tim:
                Properties["pcfg_prescaler"] = tim.Prescaler;
                Properties["pcfg_period"] = tim.Period;
                Properties["pcfg_counterMode"] = tim.CounterMode;
                Properties["pcfg_clockDivision"] = tim.ClockDivision.ToString();
                Properties["pcfg_autoReload"] = tim.AutoReload;
                Properties["pcfg_timerMode"] = tim.Mode;
                break;

            case AdcConfig adc:
                Properties["pcfg_resolution"] = adc.Resolution.ToString();
                Properties["pcfg_scanMode"] = adc.ScanMode;
                Properties["pcfg_continuousMode"] = adc.ContinuousMode;
                break;

            case DmaConfig dma:
                Properties["pcfg_dmaMode"] = dma.Mode;
                Properties["pcfg_priority"] = dma.Priority;
                Properties["pcfg_direction"] = dma.Direction;
                break;
        }

        // UI 갱신
        foreach (var key in _peripheralConfigKeys)
        {
            var entry = PropertyEntries.FirstOrDefault(e => e.Key == key);
            entry?.RefreshValue();
        }
    }

    /// <summary>주변기기 설정 값 변경 시 Config 객체에 반영 + 동기화 이벤트 발생</summary>
    private void ApplyPeripheralConfigChange(string propertyName)
    {
        if (_isLoadingPeripheralConfig) return;
        if (string.IsNullOrEmpty(SelectedPeripheralConfig)) return;

        var peripheral = EnabledPeripherals.FirstOrDefault(p => p.Name == SelectedPeripheralConfig);
        if (peripheral?.Config == null) return;

        ApplyConfigValue(peripheral, propertyName);

        // 설정 변경에 따른 포트 동적 업데이트
        UpdatePeripheralPortsForConfig(peripheral, propertyName);

        // FW Init 노드 동기화 이벤트 발생
        PeripheralConfigChanged?.Invoke(this, SelectedPeripheralConfig, propertyName, Properties[propertyName]);
    }

    /// <summary>외부에서 주변기기 설정값 직접 변경 (FW→HW 동기화용, 이벤트 미발생)</summary>
    public void SetPeripheralConfigValue(string peripheralName, string pcfgKey, object? value)
    {
        var peripheral = EnabledPeripherals.FirstOrDefault(p => p.Name == peripheralName);
        if (peripheral?.Config == null) return;

        _isLoadingPeripheralConfig = true;
        try
        {
            Properties[pcfgKey] = value;
            ApplyConfigValue(peripheral, pcfgKey);

            // 설정 변경에 따른 포트 동적 업데이트
            UpdatePeripheralPortsForConfig(peripheral, pcfgKey);

            // 현재 선택된 주변기기의 UI 갱신
            if (SelectedPeripheralConfig == peripheralName)
            {
                var entry = PropertyEntries.FirstOrDefault(e => e.Key == pcfgKey);
                entry?.RefreshValue();
            }
        }
        finally { _isLoadingPeripheralConfig = false; }
    }

    /// <summary>주변기기 설정 변경에 따른 포트 동적 추가/제거</summary>
    private void UpdatePeripheralPortsForConfig(PeripheralInstance peripheral, string propertyName)
    {
        var name = peripheral.Name;

        switch (peripheral.Config)
        {
            // === UART: 모드에 따라 TX/RX 포트 동적 관리 ===
            case UsartConfig when propertyName == "pcfg_uartMode":
                var uartMode = Properties.Get<string>("pcfg_uartMode", "TX_RX") ?? "TX_RX";
                var txName = $"{name}_TX";
                var rxName = $"{name}_RX";
                var hasTx = Output.Any(c => c.Title == txName);
                var hasRx = Input.Any(c => c.Title == rxName);

                switch (uartMode)
                {
                    case "TX_RX":
                        if (!hasTx) AddOutput(txName, "UART_TX");
                        if (!hasRx) AddInput(rxName, "UART_RX");
                        break;
                    case "TX":
                        if (!hasTx) AddOutput(txName, "UART_TX");
                        if (hasRx)
                        {
                            var rxPort = Input.FirstOrDefault(c => c.Title == rxName);
                            if (rxPort != null) Input.Remove(rxPort);
                        }
                        break;
                    case "RX":
                        if (hasTx)
                        {
                            var txPort = Output.FirstOrDefault(c => c.Title == txName);
                            if (txPort != null) Output.Remove(txPort);
                        }
                        if (!hasRx) AddInput(rxName, "UART_RX");
                        break;
                }
                break;

            // === SPI: 마스터/슬레이브에 따라 MOSI/MISO 방향 전환 ===
            case SpiConfig when propertyName == "pcfg_spiMode":
                var spiMode = Properties.Get<string>("pcfg_spiMode", "Master") ?? "Master";
                var mosiName = $"{name}_MOSI";
                var misoName = $"{name}_MISO";

                // 기존 MOSI/MISO 포트 제거
                var existMosiOut = Output.FirstOrDefault(c => c.Title == mosiName);
                var existMosiIn = Input.FirstOrDefault(c => c.Title == mosiName);
                var existMisoOut = Output.FirstOrDefault(c => c.Title == misoName);
                var existMisoIn = Input.FirstOrDefault(c => c.Title == misoName);
                if (existMosiOut != null) Output.Remove(existMosiOut);
                if (existMosiIn != null) Input.Remove(existMosiIn);
                if (existMisoOut != null) Output.Remove(existMisoOut);
                if (existMisoIn != null) Input.Remove(existMisoIn);

                if (spiMode == "Master")
                {
                    // Master: MOSI=출력, MISO=입력
                    AddOutput(mosiName, "SPI");
                    AddInput(misoName, "SPI");
                }
                else
                {
                    // Slave: MOSI=입력, MISO=출력
                    AddInput(mosiName, "SPI");
                    AddOutput(misoName, "SPI");
                }
                break;

            // === CAN: UART와 동일 구조 (TX/RX) ===
            case UsartConfig when false: // CAN은 별도 Config 타입이 없으므로 패스
                break;
        }
    }

    /// <summary>Properties 값을 Config 객체에 적용 (내부 공통 로직)</summary>
    private void ApplyConfigValue(PeripheralInstance peripheral, string propertyName)
    {
        switch (peripheral.Config)
        {
            case UsartConfig uart:
                switch (propertyName)
                {
                    case "pcfg_baudRate":
                        if (int.TryParse(Properties.Get<string>("pcfg_baudRate", "115200"), out var baud))
                            uart.BaudRate = baud;
                        break;
                    case "pcfg_wordLength":
                        if (int.TryParse(Properties.Get<string>("pcfg_wordLength", "8"), out var wl))
                            uart.WordLength = wl;
                        break;
                    case "pcfg_stopBits":
                        if (int.TryParse(Properties.Get<string>("pcfg_stopBits", "1"), out var sb))
                            uart.StopBits = sb;
                        break;
                    case "pcfg_parity":
                        uart.Parity = Properties.Get<string>("pcfg_parity", "None") ?? "None";
                        break;
                    case "pcfg_uartMode":
                        uart.Mode = Properties.Get<string>("pcfg_uartMode", "TX_RX") ?? "TX_RX";
                        break;
                    case "pcfg_hwFlowCtrl":
                        uart.HwFlowCtrl = Properties.Get<string>("pcfg_hwFlowCtrl", "None") ?? "None";
                        break;
                }
                break;

            case SpiConfig spi:
                switch (propertyName)
                {
                    case "pcfg_spiMode":
                        spi.Mode = Properties.Get<string>("pcfg_spiMode", "Master") ?? "Master";
                        break;
                    case "pcfg_baudPrescaler":
                        if (int.TryParse(Properties.Get<string>("pcfg_baudPrescaler", "256"), out var bp))
                            spi.BaudPrescaler = bp;
                        break;
                    case "pcfg_cpol":
                        spi.CPOL = Properties.Get<string>("pcfg_cpol", "Low") ?? "Low";
                        break;
                    case "pcfg_cpha":
                        spi.CPHA = Properties.Get<string>("pcfg_cpha", "1Edge") ?? "1Edge";
                        break;
                    case "pcfg_dataSize":
                        if (int.TryParse(Properties.Get<string>("pcfg_dataSize", "8"), out var ds))
                            spi.DataSize = ds;
                        break;
                    case "pcfg_firstBit":
                        spi.FirstBit = Properties.Get<string>("pcfg_firstBit", "MSB") ?? "MSB";
                        break;
                }
                break;

            case I2cConfig i2c:
                switch (propertyName)
                {
                    case "pcfg_clockSpeed":
                        if (int.TryParse(Properties.Get<string>("pcfg_clockSpeed", "100000"), out var cs))
                            i2c.ClockSpeed = cs;
                        break;
                    case "pcfg_addressMode":
                        i2c.AddressMode = Properties.Get<string>("pcfg_addressMode", "7bit") ?? "7bit";
                        break;
                    case "pcfg_ownAddress":
                        var ownAddrStr = Properties.Get<string>("pcfg_ownAddress", "0");
                        if (ownAddrStr != null && int.TryParse(ownAddrStr, out var oa))
                            i2c.OwnAddress = oa;
                        break;
                }
                break;

            case TimerConfig tim:
                switch (propertyName)
                {
                    case "pcfg_prescaler":
                        var pscStr = Properties.Get<string>("pcfg_prescaler", "7199");
                        if (pscStr != null && int.TryParse(pscStr, out var psc))
                            tim.Prescaler = psc;
                        break;
                    case "pcfg_period":
                        var perStr = Properties.Get<string>("pcfg_period", "999");
                        if (perStr != null && int.TryParse(perStr, out var per))
                            tim.Period = per;
                        break;
                    case "pcfg_counterMode":
                        tim.CounterMode = Properties.Get<string>("pcfg_counterMode", "UP") ?? "UP";
                        break;
                    case "pcfg_clockDivision":
                        if (int.TryParse(Properties.Get<string>("pcfg_clockDivision", "1"), out var cd))
                            tim.ClockDivision = cd;
                        break;
                    case "pcfg_autoReload":
                        tim.AutoReload = Properties["pcfg_autoReload"] is true;
                        break;
                    case "pcfg_timerMode":
                        tim.Mode = Properties.Get<string>("pcfg_timerMode", "Base") ?? "Base";
                        break;
                }
                break;

            case AdcConfig adc:
                switch (propertyName)
                {
                    case "pcfg_resolution":
                        if (int.TryParse(Properties.Get<string>("pcfg_resolution", "12"), out var res))
                            adc.Resolution = res;
                        break;
                    case "pcfg_scanMode":
                        adc.ScanMode = Properties["pcfg_scanMode"] is true;
                        break;
                    case "pcfg_continuousMode":
                        adc.ContinuousMode = Properties["pcfg_continuousMode"] is true;
                        break;
                }
                break;

            case DmaConfig dma:
                switch (propertyName)
                {
                    case "pcfg_dmaMode":
                        dma.Mode = Properties.Get<string>("pcfg_dmaMode", "Normal") ?? "Normal";
                        break;
                    case "pcfg_priority":
                        dma.Priority = Properties.Get<string>("pcfg_priority", "Low") ?? "Low";
                        break;
                    case "pcfg_direction":
                        dma.Direction = Properties.Get<string>("pcfg_direction", "PeriphToMemory") ?? "PeriphToMemory";
                        break;
                }
                break;
        }
    }
}
