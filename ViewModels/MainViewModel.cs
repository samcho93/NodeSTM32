using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NodeSTM32.CodeGen;
using NodeSTM32.Data;
using NodeSTM32.Models;
using NodeSTM32.Models.MCU;
using NodeSTM32.Models.Peripherals;
using NodeSTM32.Simulation;
using NodeSTM32.Themes;

namespace NodeSTM32.ViewModels;

/// <summary>메인 윈도우 ViewModel</summary>
public partial class MainViewModel : ObservableObject
{
    // === 3개 탭의 에디터 ===
    public EditorViewModel HardwareEditor { get; } = new();
    public EditorViewModel FirmwareEditor { get; } = new();

    // === 탭 관리 ===
    [ObservableProperty]
    private int _selectedTabIndex;

    /// <summary>C언어 펌웨어 탭(인덱스 2) 전환 시 자동 코드 재생성</summary>
    partial void OnSelectedTabIndexChanged(int value)
    {
        if (value == 2) // C언어 펌웨어 탭
        {
            GenerateCode();
        }
    }

    // === 코드 에디터 ===
    [ObservableProperty]
    private string _generatedCode = "// STM32 노드를 추가하고 코드를 생성하세요.";

    [ObservableProperty]
    private string _compileLog = "";

    // === 상태 ===
    [ObservableProperty]
    private string _statusText = "준비";

    [ObservableProperty]
    private bool _isSimulating;

    [ObservableProperty]
    private string _clockDisplay = "0 Hz";

    private SimulationEngine? _simEngine;

    /// <summary>시뮬레이션 변수 모니터</summary>
    public ObservableCollection<VariableEntry> RuntimeVariables { get; } = new();

    [ObservableProperty]
    private string _simTickDisplay = "";

    // === 선택된 노드 (속성 패널용) ===
    [ObservableProperty]
    private NodeViewModel? _selectedNode;

    // === 컴포넌트 라이브러리 ===
    public ObservableCollection<ComponentGroup> ComponentGroups { get; } = new();

    /// <summary>MCU/내부기기 탭 그룹</summary>
    public ObservableCollection<ComponentGroup> InternalGroups { get; } = new();
    /// <summary>외부기기 탭 그룹</summary>
    public ObservableCollection<ComponentGroup> ExternalGroups { get; } = new();
    /// <summary>펌웨어 탭 그룹</summary>
    public ObservableCollection<ComponentGroup> FirmwareGroups { get; } = new();

    [ObservableProperty]
    private int _selectedPaletteTab;

    public MainViewModel()
    {
        BuildComponentLibrary();
        LoadDefaultProject();
    }

    /// <summary>현재 선택된 MCU 정보 (펌웨어 노드 필터링용)</summary>
    private STM32Info? _currentMcuInfo;

    private void BuildComponentLibrary()
    {
        // MCU 그룹 (내부기기 탭)
        var mcuGroup = new ComponentGroup("MCU") { Category = "internal" };
        foreach (var kv in STM32Database.MCUs)
            mcuGroup.Items.Add(new ComponentItem(kv.Key, kv.Value.Name,
                $"{kv.Value.Core} | {kv.Value.FlashKB}KB", "stm32", kv.Value.Color));
        ComponentGroups.Add(mcuGroup);
        InternalGroups.Add(mcuGroup);

        // 통신 에뮬레이터 (MCU 탭)
        if (PeripheralDatabase.ByCategory.TryGetValue(PeripheralCategory.Emulator, out var emulators))
        {
            var serialGroup = new ComponentGroup("시리얼 통신") { Category = "internal" };
            var canGroup = new ComponentGroup("CAN 통신") { Category = "internal" };
            var usbGroup = new ComponentGroup("USB 통신") { Category = "internal" };
            var lanGroup = new ComponentGroup("LAN 통신") { Category = "internal" };

            foreach (var p in emulators)
            {
                var item = new ComponentItem(p.Id, p.Name, p.Description, "peripheral", p.Color);
                if (p.Id.Contains("Serial") || p.Id.Contains("Plotter"))
                    serialGroup.Items.Add(item);
                else if (p.Id.Contains("CAN"))
                    canGroup.Items.Add(item);
                else if (p.Id.Contains("USB"))
                    usbGroup.Items.Add(item);
                else
                    lanGroup.Items.Add(item);
            }

            foreach (var g in new[] { serialGroup, canGroup, usbGroup, lanGroup })
            {
                if (g.Items.Count > 0)
                {
                    ComponentGroups.Add(g);
                    InternalGroups.Add(g);
                }
            }
        }

        // 기본 펌웨어 노드 (펌웨어 탭)
        AddBaseFirmwareGroups();

        // 외부 주변기기 카테고리별 (외부기기 탭)
        foreach (var kv in PeripheralDatabase.ByCategory)
        {
            var label = kv.Key switch
            {
                PeripheralCategory.IO => "입출력 장치",
                PeripheralCategory.Display => "디스플레이",
                PeripheralCategory.Motor => "모터/액추에이터",
                PeripheralCategory.Memory => "메모리/저장장치",
                PeripheralCategory.Sensor => "센서",
                PeripheralCategory.Communication => "통신 장치",
                PeripheralCategory.Clock => "클럭 소스",
                _ => kv.Key.ToString()
            };

            var group = new ComponentGroup(label) { Category = "external" };
            foreach (var p in kv.Value)
                group.Items.Add(new ComponentItem(p.Id, p.Name, p.Description, "peripheral", p.Color));
            ComponentGroups.Add(group);
            ExternalGroups.Add(group);
        }
    }

    /// <summary>기본 펌웨어 노드 그룹 추가 (항상 사용 가능)</summary>
    private void AddBaseFirmwareGroups()
    {
        var fwFlowGroup = new ComponentGroup("흐름 제어") { Category = "firmware" };
        fwFlowGroup.Items.Add(new ComponentItem("Start", "main()", "프로그램 시작", "firmware", "#1A7A2A"));
        fwFlowGroup.Items.Add(new ComponentItem("WhileLoop", "while(1)", "무한 루프", "firmware", "#1A4A7A"));
        fwFlowGroup.Items.Add(new ComponentItem("ForLoop", "for(...)", "반복문", "firmware", "#1A5A8A"));
        fwFlowGroup.Items.Add(new ComponentItem("IfCondition", "if(...)", "조건 분기", "firmware", "#7A7A1A"));
        fwFlowGroup.Items.Add(new ComponentItem("Delay", "HAL_Delay()", "지연 함수", "firmware", "#5A3A1A"));
        fwFlowGroup.Items.Add(new ComponentItem("FunctionCall", "함수 호출", "사용자 함수", "firmware", "#2A5A2A"));
        fwFlowGroup.Items.Add(new ComponentItem("Return", "return", "함수 반환", "firmware", "#5A2A2A"));
        ComponentGroups.Add(fwFlowGroup);
        FirmwareGroups.Add(fwFlowGroup);

        var fwInitGroup = new ComponentGroup("초기화") { Category = "firmware" };
        fwInitGroup.Items.Add(new ComponentItem("HalInit", "HAL_Init()", "HAL 초기화", "firmware", "#4A1A7A"));
        fwInitGroup.Items.Add(new ComponentItem("ClockInit", "SystemClock_Config()", "클럭 설정", "firmware", "#5A5A1A"));
        fwInitGroup.Items.Add(new ComponentItem("GpioInit", "MX_GPIO_Init()", "GPIO 초기화", "firmware", "#1A7A4A"));
        ComponentGroups.Add(fwInitGroup);
        FirmwareGroups.Add(fwInitGroup);

        var fwIoGroup = new ComponentGroup("GPIO") { Category = "firmware" };
        fwIoGroup.Items.Add(new ComponentItem("GpioWrite", "GPIO_WritePin()", "GPIO 출력", "firmware", "#1A7A4A"));
        fwIoGroup.Items.Add(new ComponentItem("GpioRead", "GPIO_ReadPin()", "GPIO 읽기", "firmware", "#2A8A5A"));
        fwIoGroup.Items.Add(new ComponentItem("GpioToggle", "GPIO_TogglePin()", "GPIO 토글", "firmware", "#1A8A3A"));
        ComponentGroups.Add(fwIoGroup);
        FirmwareGroups.Add(fwIoGroup);

        var fwDataGroup = new ComponentGroup("데이터/인터럽트") { Category = "firmware" };
        fwDataGroup.Items.Add(new ComponentItem("Variable", "변수", "변수 선언/사용", "firmware", "#3A5A7A"));
        fwDataGroup.Items.Add(new ComponentItem("Math", "연산", "수학 연산", "firmware", "#5A5A3A"));
        fwDataGroup.Items.Add(new ComponentItem("InterruptHandler", "IRQ Handler", "인터럽트 핸들러", "firmware", "#7A2A2A"));
        fwDataGroup.Items.Add(new ComponentItem("NvicConfig", "NVIC_Config()", "인터럽트 우선순위", "firmware", "#7A2A3A"));
        fwDataGroup.Items.Add(new ComponentItem("ExtiConfig", "EXTI_Config()", "외부 인터럽트", "firmware", "#6A2A3A"));
        ComponentGroups.Add(fwDataGroup);
        FirmwareGroups.Add(fwDataGroup);

        var fwFlashGroup = new ComponentGroup("내부 Flash") { Category = "firmware" };
        fwFlashGroup.Items.Add(new ComponentItem("FlashRead", "Flash_Read()", "플래시 읽기", "firmware", "#5A5A1A"));
        fwFlashGroup.Items.Add(new ComponentItem("FlashWrite", "Flash_Write()", "플래시 쓰기", "firmware", "#6A6A1A"));
        fwFlashGroup.Items.Add(new ComponentItem("FlashErase", "Flash_Erase()", "플래시 삭제", "firmware", "#7A7A1A"));
        ComponentGroups.Add(fwFlashGroup);
        FirmwareGroups.Add(fwFlashGroup);

        var fwDisplayGroup = new ComponentGroup("디스플레이 드라이버") { Category = "firmware" };
        fwDisplayGroup.Items.Add(new ComponentItem("LcdInit", "LCD_Init()", "디스플레이 초기화", "firmware", "#CCAA00"));
        fwDisplayGroup.Items.Add(new ComponentItem("LcdClear", "LCD_Clear()", "화면 지우기", "firmware", "#CCAA00"));
        fwDisplayGroup.Items.Add(new ComponentItem("LcdSetCursor", "LCD_SetCursor()", "커서 이동", "firmware", "#CCAA00"));
        fwDisplayGroup.Items.Add(new ComponentItem("LcdPrint", "LCD_Print()", "텍스트 출력", "firmware", "#CCAA00"));
        fwDisplayGroup.Items.Add(new ComponentItem("LcdDrawString", "LCD_DrawString()", "문자열 그리기", "firmware", "#CCAA00"));
        fwDisplayGroup.Items.Add(new ComponentItem("LcdFillScreen", "LCD_FillScreen()", "화면 채우기", "firmware", "#CCAA00"));
        ComponentGroups.Add(fwDisplayGroup);
        FirmwareGroups.Add(fwDisplayGroup);
    }

    /// <summary>선택된 MCU에 따라 주변기기 펌웨어 노드 그룹을 동적으로 갱신</summary>
    private void UpdateFirmwareNodesForMCU(STM32Info mcuInfo)
    {
        _currentMcuInfo = mcuInfo;

        // 기존 주변기기 펌웨어 그룹 제거 (MCU 의존 펌웨어 노드)
        var toRemove = ComponentGroups.Where(g => g.IsDynamic).ToList();
        foreach (var g in toRemove) ComponentGroups.Remove(g);
        var toRemoveFw = FirmwareGroups.Where(g => g.IsDynamic).ToList();
        foreach (var g in toRemoveFw) FirmwareGroups.Remove(g);

        // MCU의 주변기기에 따라 동적 펌웨어 노드 그룹 추가
        // 주변기기 카테고리별 (외부 기기 그룹 전에 삽입)
        int insertIndex = ComponentGroups.Count;
        // 외부 주변기기 그룹들의 시작 인덱스 찾기
        for (int i = 0; i < ComponentGroups.Count; i++)
        {
            if (ComponentGroups[i].Name is "입출력 장치" or "디스플레이" or "모터/액추에이터"
                or "메모리/저장장치" or "센서" or "통신 장치" or "클럭 소스")
            {
                insertIndex = i;
                break;
            }
        }

        foreach (var kv in mcuInfo.Peripherals)
        {
            var nodes = FirmwareNodeViewModel.GetNodesForPeripheral(kv.Key);
            if (nodes.Count == 0) continue;

            var groupName = kv.Key switch
            {
                "USART" or "UART" or "LPUART" => $"UART ({string.Join(", ", kv.Value)})",
                "SPI" => $"SPI ({string.Join(", ", kv.Value)})",
                "I2C" => $"I2C ({string.Join(", ", kv.Value)})",
                "TIM" => $"Timer ({string.Join(", ", kv.Value)})",
                "ADC" => $"ADC ({string.Join(", ", kv.Value)})",
                "DAC" => $"DAC ({string.Join(", ", kv.Value)})",
                "DMA" => $"DMA ({string.Join(", ", kv.Value)})",
                "CAN" or "FDCAN" => $"CAN ({string.Join(", ", kv.Value)})",
                "USB" => $"USB ({string.Join(", ", kv.Value)})",
                "RTC" => "RTC",
                "IWDG" => "IWDG (독립 워치독)",
                "WWDG" => "WWDG (윈도우 워치독)",
                _ => kv.Key
            };

            var group = new ComponentGroup(groupName) { IsDynamic = true, Category = "firmware" };
            foreach (var (type, name, desc, color) in nodes)
                group.Items.Add(new ComponentItem(type.ToString(), name, desc, "firmware", color));

            ComponentGroups.Insert(insertIndex++, group);
            FirmwareGroups.Add(group);
        }

        StatusText = $"{mcuInfo.Name} 선택 - 펌웨어 노드 업데이트";
    }

    private void LoadDefaultProject()
    {
        // 기본 STM32F103C8 노드 추가
        AddSTM32Node("STM32F103C8", new Point(300, 200));

        // 기본 펌웨어 노드
        AddFirmwareNode(FirmwareNodeType.Start, new Point(100, 80));
        AddFirmwareNode(FirmwareNodeType.HalInit, new Point(100, 200));
        AddFirmwareNode(FirmwareNodeType.ClockInit, new Point(100, 320));
        AddFirmwareNode(FirmwareNodeType.GpioInit, new Point(100, 440));
        AddFirmwareNode(FirmwareNodeType.WhileLoop, new Point(100, 560));
    }

    // === 노드 추가 커맨드 ===

    [RelayCommand]
    private void AddComponent(ComponentItem? item)
    {
        if (item == null) return;
        var pos = new Point(400, 300);

        if (item.Type == "stm32")
            AddSTM32Node(item.Id, pos);
        else if (item.Type == "peripheral")
            AddPeripheralNode(item.Id, pos);
        else if (item.Type == "firmware")
        {
            if (Enum.TryParse<FirmwareNodeType>(item.Id, out var fwType))
                AddFirmwareNode(fwType, pos);
        }
    }

    /// <summary>예제 로드 중 자동 펌웨어 노드 생성 억제 플래그</summary>
    private bool _suppressAutoFirmwareNodes;

    /// <summary>HW↔FW 설정 동기화 중 재진입 방지 플래그</summary>
    private bool _isSyncingConfig;

    /// <summary>현재 MCU 노드 참조 (HW↔FW 동기화용)</summary>
    private STM32NodeViewModel? _currentMcuNode;

    public void AddSTM32Node(string mcuId, Point location)
    {
        if (!STM32Database.MCUs.TryGetValue(mcuId, out var info)) return;

        var node = new STM32NodeViewModel { Location = location };
        node.LoadMCU(info);
        HardwareEditor.AddNode(node);

        // MCU 주변기기 변경 이벤트 구독 → 펌웨어 Init 노드 자동 생성/제거
        node.PeripheralAdded += OnMcuPeripheralAdded;
        node.PeripheralRemoved += OnMcuPeripheralRemoved;

        // HW 주변기기 설정 변경 이벤트 구독 → FW Init 노드 동기화
        node.PeripheralConfigChanged += OnHwPeripheralConfigChanged;
        _currentMcuNode = node;

        // MCU에 따라 펌웨어 노드 라이브러리 동적 업데이트
        UpdateFirmwareNodesForMCU(info);
    }

    /// <summary>MCU에 주변기기 추가 시 펌웨어 Init 노드 자동 생성</summary>
    private void OnMcuPeripheralAdded(STM32NodeViewModel mcu, string type, string name)
    {
        if (_suppressAutoFirmwareNodes) return;

        // 주변기기 타입 → 펌웨어 노드 타입 + 핸들 프로퍼티 키 매핑
        var (fwType, handleKey, handlePrefix) = type switch
        {
            "USART" or "UART" or "LPUART" => (FirmwareNodeType.UartInit, "uart", "huart"),
            "SPI" => (FirmwareNodeType.SpiInit, "spi", "hspi"),
            "I2C" => (FirmwareNodeType.I2cInit, "i2c", "hi2c"),
            "TIM" => (FirmwareNodeType.TimerInit, "timer", "htim"),
            "ADC" => (FirmwareNodeType.AdcInit, "adc", "hadc"),
            "DAC" => (FirmwareNodeType.DacInit, "dac", "hdac"),
            "DMA" => (FirmwareNodeType.DmaInit, (string?)null, (string?)null),
            "CAN" or "FDCAN" => (FirmwareNodeType.CanInit, (string?)null, (string?)null),
            "RTC" => (FirmwareNodeType.RtcInit, (string?)null, (string?)null),
            "USB" => (FirmwareNodeType.UsbDeviceInit, (string?)null, (string?)null),
            _ => ((FirmwareNodeType?)null, (string?)null, (string?)null)
        };

        if (fwType == null) return;

        // 펌웨어 노드 위치 계산 (기존 노드 아래에 배치)
        double maxY = 40;
        if (FirmwareEditor.Nodes.Any())
            maxY = FirmwareEditor.Nodes.Max(n => n.Location.Y) + 120;
        var node = AddFwNode(fwType.Value, new Point(50, maxY));

        // 핸들 자동 설정 (USART1 → huart1, SPI2 → hspi2 등)
        if (handleKey != null && handlePrefix != null)
        {
            // 이름에서 숫자 추출: USART1→1, SPI2→2, I2C1→1
            var numStr = new string(name.Where(char.IsDigit).ToArray());
            if (string.IsNullOrEmpty(numStr)) numStr = "1";

            // USART→huart 변환 (USART는 huart로 핸들 생성)
            var handleValue = handlePrefix + numStr;

            // 핸들 프로퍼티 옵션 목록에 있는지 확인 후 설정
            var entry = node.PropertyEntries.FirstOrDefault(e => e.Key == handleKey);
            if (entry?.Options != null && entry.Options.Contains(handleValue))
            {
                node.Properties[handleKey] = handleValue;
                entry.RefreshValue();
            }
        }

        // 노드에 태그 추가 (자동 생성 표시 + 소스 주변기기 이름)
        node.Properties["__autoGenSource"] = name;
        node.Properties["__peripheralType"] = type;

        // FW Init 노드의 PropertyChanged 구독 → FW→HW 동기화
        var capturedName = name;
        var capturedType = type;
        node.Properties.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName != null)
                OnFwInitNodePropertyChanged(node, e.PropertyName, capturedName, capturedType);
        };

        // 초기 동기화: HW Config → FW Init 노드
        SyncAllHwToFw(mcu, type, name, node);
    }

    /// <summary>MCU에서 주변기기 제거 시 자동 생성된 펌웨어 Init 노드 제거</summary>
    private void OnMcuPeripheralRemoved(STM32NodeViewModel mcu, string name)
    {
        if (_suppressAutoFirmwareNodes) return;

        // __autoGenSource 태그로 자동 생성된 노드 찾기
        var autoNode = FirmwareEditor.Nodes
            .OfType<FirmwareNodeViewModel>()
            .FirstOrDefault(n => n.Properties.Get<string>("__autoGenSource", "") == name);

        if (autoNode != null)
            FirmwareEditor.RemoveNode(autoNode);
    }

    // ========== HW ↔ FW 주변기기 설정 양방향 동기화 ==========

    /// <summary>HW 주변기기 설정 변경 → FW Init 노드 동기화</summary>
    private void OnHwPeripheralConfigChanged(STM32NodeViewModel mcu, string peripheralName, string pcfgKey, object? value)
    {
        if (_isSyncingConfig || _suppressAutoFirmwareNodes) return;

        var fwNode = FirmwareEditor.Nodes.OfType<FirmwareNodeViewModel>()
            .FirstOrDefault(n => n.Properties.Get<string>("__autoGenSource", "") == peripheralName);
        if (fwNode == null) return;

        var peripheral = mcu.EnabledPeripherals.FirstOrDefault(p => p.Name == peripheralName);
        if (peripheral?.Config == null) return;

        _isSyncingConfig = true;
        try
        {
            var strValue = value?.ToString() ?? "";
            var (fwKey, fwValue) = MapHwToFw(peripheral.Config, pcfgKey, strValue, value);
            if (fwKey != null && fwValue != null)
            {
                fwNode.Properties[fwKey] = fwValue;
                var entry = fwNode.PropertyEntries.FirstOrDefault(e => e.Key == fwKey);
                entry?.RefreshValue();
            }
        }
        finally { _isSyncingConfig = false; }
    }

    /// <summary>FW Init 노드 설정 변경 → HW 주변기기 Config 동기화</summary>
    private void OnFwInitNodePropertyChanged(FirmwareNodeViewModel fwNode, string fwKey, string peripheralName, string peripheralType)
    {
        if (_isSyncingConfig || _suppressAutoFirmwareNodes || _currentMcuNode == null) return;

        // 핸들 키, 메타 키는 동기화 제외
        if (fwKey.StartsWith("__")) return;
        if (fwKey is "uart" or "spi" or "i2c" or "timer" or "adc" or "dac" or "dma" or "can" or "rtc" or "usb") return;

        var peripheral = _currentMcuNode.EnabledPeripherals.FirstOrDefault(p => p.Name == peripheralName);
        if (peripheral?.Config == null) return;

        _isSyncingConfig = true;
        try
        {
            var fwValue = fwNode.Properties[fwKey]?.ToString() ?? "";
            var (pcfgKey, hwValue) = MapFwToHw(peripheral.Config, fwKey, fwValue);
            if (pcfgKey != null && hwValue != null)
            {
                _currentMcuNode.SetPeripheralConfigValue(peripheralName, pcfgKey, hwValue);
            }
        }
        finally { _isSyncingConfig = false; }
    }

    /// <summary>주변기기 추가 시 초기 동기화: HW Config 기본값 → FW Init 노드</summary>
    private void SyncAllHwToFw(STM32NodeViewModel mcu, string type, string name, FirmwareNodeViewModel fwNode)
    {
        var peripheral = mcu.EnabledPeripherals.FirstOrDefault(p => p.Name == name);
        if (peripheral?.Config == null) return;

        _isSyncingConfig = true;
        try
        {
            var mappings = GetAllHwToFwMappings(peripheral.Config);
            foreach (var (pcfgKey, fwKey, fwValue) in mappings)
            {
                if (fwKey != null && fwValue != null)
                {
                    fwNode.Properties[fwKey] = fwValue;
                    var entry = fwNode.PropertyEntries.FirstOrDefault(e => e.Key == fwKey);
                    entry?.RefreshValue();
                }
            }
        }
        finally { _isSyncingConfig = false; }
    }

    /// <summary>HW pcfg_ 값 → FW HAL 매크로 값 변환</summary>
    private static (string? fwKey, string? fwValue) MapHwToFw(object config, string pcfgKey, string hwValue, object? rawValue)
    {
        return config switch
        {
            UsartConfig => pcfgKey switch
            {
                "pcfg_baudRate" => ("baudRate", hwValue),
                "pcfg_wordLength" => ("wordLength", hwValue == "9" ? "UART_WORDLENGTH_9B" : "UART_WORDLENGTH_8B"),
                "pcfg_stopBits" => ("stopBits", hwValue == "2" ? "UART_STOPBITS_2" : "UART_STOPBITS_1"),
                "pcfg_parity" => ("parity", hwValue switch
                {
                    "None" => "UART_PARITY_NONE", "Even" => "UART_PARITY_EVEN", "Odd" => "UART_PARITY_ODD",
                    _ => "UART_PARITY_NONE"
                }),
                "pcfg_uartMode" => ("mode", hwValue switch
                {
                    "TX_RX" => "UART_MODE_TX_RX", "TX" => "UART_MODE_TX", "RX" => "UART_MODE_RX",
                    _ => "UART_MODE_TX_RX"
                }),
                "pcfg_hwFlowCtrl" => ("flowControl", hwValue switch
                {
                    "None" => "UART_HWCONTROL_NONE", "RTS" => "UART_HWCONTROL_RTS",
                    "CTS" => "UART_HWCONTROL_CTS", "RTS_CTS" => "UART_HWCONTROL_RTS_CTS",
                    _ => "UART_HWCONTROL_NONE"
                }),
                _ => (null, null)
            },
            SpiConfig => pcfgKey switch
            {
                "pcfg_spiMode" => ("mode", hwValue == "Slave" ? "SPI_MODE_SLAVE" : "SPI_MODE_MASTER"),
                "pcfg_baudPrescaler" => ("prescaler", $"SPI_BAUDRATEPRESCALER_{hwValue}"),
                "pcfg_cpol" => ("cpol", hwValue == "High" ? "SPI_POLARITY_HIGH" : "SPI_POLARITY_LOW"),
                "pcfg_cpha" => ("cpha", hwValue == "2Edge" ? "SPI_PHASE_2EDGE" : "SPI_PHASE_1EDGE"),
                "pcfg_dataSize" => ("dataSize", hwValue == "16" ? "SPI_DATASIZE_16BIT" : "SPI_DATASIZE_8BIT"),
                "pcfg_firstBit" => ("firstBit", hwValue == "LSB" ? "SPI_FIRSTBIT_LSB" : "SPI_FIRSTBIT_MSB"),
                _ => (null, null)
            },
            I2cConfig => pcfgKey switch
            {
                "pcfg_clockSpeed" => ("clockSpeed", hwValue),
                "pcfg_addressMode" => ("addrMode", hwValue == "10bit" ? "I2C_ADDRESSINGMODE_10BIT" : "I2C_ADDRESSINGMODE_7BIT"),
                "pcfg_ownAddress" => ("ownAddr", $"0x{(int.TryParse(hwValue, out var a) ? a : 0):X2}"),
                _ => (null, null)
            },
            TimerConfig => pcfgKey switch
            {
                "pcfg_prescaler" => ("prescaler", hwValue),
                "pcfg_period" => ("period", hwValue),
                "pcfg_counterMode" => ("counterMode", hwValue switch
                {
                    "UP" => "TIM_COUNTERMODE_UP", "DOWN" => "TIM_COUNTERMODE_DOWN",
                    "CENTER_ALIGNED1" => "TIM_COUNTERMODE_CENTERALIGNED1",
                    "CENTER_ALIGNED2" => "TIM_COUNTERMODE_CENTERALIGNED2",
                    "CENTER_ALIGNED3" => "TIM_COUNTERMODE_CENTERALIGNED3",
                    _ => "TIM_COUNTERMODE_UP"
                }),
                "pcfg_clockDivision" => ("clockDiv", hwValue switch
                {
                    "1" => "TIM_CLOCKDIVISION_DIV1", "2" => "TIM_CLOCKDIVISION_DIV2",
                    "4" => "TIM_CLOCKDIVISION_DIV4", _ => "TIM_CLOCKDIVISION_DIV1"
                }),
                "pcfg_autoReload" => ("autoReload", (rawValue is true || hwValue == "True") ? "Enable" : "Disable"),
                "pcfg_timerMode" => (null, null), // FW 노드에 해당 없음
                _ => (null, null)
            },
            AdcConfig => pcfgKey switch
            {
                "pcfg_resolution" => ("resolution", $"ADC_RESOLUTION_{hwValue}B"),
                "pcfg_scanMode" => ("scanMode", (rawValue is true || hwValue == "True") ? "ENABLE" : "DISABLE"),
                "pcfg_continuousMode" => ("contMode", (rawValue is true || hwValue == "True") ? "ENABLE" : "DISABLE"),
                _ => (null, null)
            },
            DmaConfig => pcfgKey switch
            {
                "pcfg_dmaMode" => ("mode", hwValue == "Circular" ? "DMA_CIRCULAR" : "DMA_NORMAL"),
                "pcfg_priority" => ("priority", hwValue switch
                {
                    "Low" => "DMA_PRIORITY_LOW", "Medium" => "DMA_PRIORITY_MEDIUM",
                    "High" => "DMA_PRIORITY_HIGH", "VeryHigh" => "DMA_PRIORITY_VERY_HIGH",
                    _ => "DMA_PRIORITY_LOW"
                }),
                "pcfg_direction" => ("direction", hwValue switch
                {
                    "PeriphToMemory" => "DMA_PERIPH_TO_MEMORY", "MemoryToPeriph" => "DMA_MEMORY_TO_PERIPH",
                    "MemoryToMemory" => "DMA_MEMORY_TO_MEMORY", _ => "DMA_PERIPH_TO_MEMORY"
                }),
                _ => (null, null)
            },
            _ => (null, null)
        };
    }

    /// <summary>FW HAL 매크로 값 → HW pcfg_ 값 변환</summary>
    private static (string? pcfgKey, object? hwValue) MapFwToHw(object config, string fwKey, string fwValue)
    {
        return config switch
        {
            UsartConfig => fwKey switch
            {
                "baudRate" => ("pcfg_baudRate", fwValue),
                "wordLength" => ("pcfg_wordLength", fwValue.Contains("9") ? "9" : "8"),
                "stopBits" => ("pcfg_stopBits", fwValue.Contains("2") ? "2" : "1"),
                "parity" => ("pcfg_parity", (object)(fwValue switch
                {
                    "UART_PARITY_NONE" => "None", "UART_PARITY_EVEN" => "Even", "UART_PARITY_ODD" => "Odd",
                    _ => "None"
                })),
                "mode" => ("pcfg_uartMode", (object)(fwValue switch
                {
                    "UART_MODE_TX_RX" => "TX_RX", "UART_MODE_TX" => "TX", "UART_MODE_RX" => "RX",
                    _ => "TX_RX"
                })),
                "flowControl" => ("pcfg_hwFlowCtrl", (object)(fwValue switch
                {
                    "UART_HWCONTROL_NONE" => "None", "UART_HWCONTROL_RTS" => "RTS",
                    "UART_HWCONTROL_CTS" => "CTS", "UART_HWCONTROL_RTS_CTS" => "RTS_CTS",
                    _ => "None"
                })),
                _ => (null, null)
            },
            SpiConfig => fwKey switch
            {
                "mode" => ("pcfg_spiMode", (object)(fwValue == "SPI_MODE_SLAVE" ? "Slave" : "Master")),
                "prescaler" => ("pcfg_baudPrescaler", (object)(fwValue.Replace("SPI_BAUDRATEPRESCALER_", ""))),
                "cpol" => ("pcfg_cpol", (object)(fwValue == "SPI_POLARITY_HIGH" ? "High" : "Low")),
                "cpha" => ("pcfg_cpha", (object)(fwValue == "SPI_PHASE_2EDGE" ? "2Edge" : "1Edge")),
                "dataSize" => ("pcfg_dataSize", (object)(fwValue.Contains("16") ? "16" : "8")),
                "firstBit" => ("pcfg_firstBit", (object)(fwValue == "SPI_FIRSTBIT_LSB" ? "LSB" : "MSB")),
                _ => (null, null)
            },
            I2cConfig => fwKey switch
            {
                "clockSpeed" => ("pcfg_clockSpeed", (object)fwValue),
                "addrMode" => ("pcfg_addressMode", (object)(fwValue.Contains("10") ? "10bit" : "7bit")),
                "ownAddr" => ("pcfg_ownAddress", (object)(fwValue.StartsWith("0x") && int.TryParse(fwValue[2..],
                    System.Globalization.NumberStyles.HexNumber, null, out var hex) ? hex : 0)),
                _ => (null, null)
            },
            TimerConfig => fwKey switch
            {
                "prescaler" => ("pcfg_prescaler", (object)fwValue),
                "period" => ("pcfg_period", (object)fwValue),
                "counterMode" => ("pcfg_counterMode", (object)(fwValue switch
                {
                    "TIM_COUNTERMODE_UP" => "UP", "TIM_COUNTERMODE_DOWN" => "DOWN",
                    "TIM_COUNTERMODE_CENTERALIGNED1" => "CENTER_ALIGNED1",
                    "TIM_COUNTERMODE_CENTERALIGNED2" => "CENTER_ALIGNED2",
                    "TIM_COUNTERMODE_CENTERALIGNED3" => "CENTER_ALIGNED3",
                    _ => "UP"
                })),
                "clockDiv" => ("pcfg_clockDivision", (object)(fwValue switch
                {
                    "TIM_CLOCKDIVISION_DIV1" => "1", "TIM_CLOCKDIVISION_DIV2" => "2",
                    "TIM_CLOCKDIVISION_DIV4" => "4", _ => "1"
                })),
                "autoReload" => ("pcfg_autoReload", (object)(fwValue == "Enable")),
                _ => (null, null)
            },
            AdcConfig => fwKey switch
            {
                "resolution" => ("pcfg_resolution", (object)(fwValue switch
                {
                    "ADC_RESOLUTION_12B" => "12", "ADC_RESOLUTION_10B" => "10",
                    "ADC_RESOLUTION_8B" => "8", "ADC_RESOLUTION_6B" => "6", _ => "12"
                })),
                "scanMode" => ("pcfg_scanMode", (object)(fwValue == "ENABLE")),
                "contMode" => ("pcfg_continuousMode", (object)(fwValue == "ENABLE")),
                _ => (null, null)
            },
            DmaConfig => fwKey switch
            {
                "mode" => ("pcfg_dmaMode", (object)(fwValue == "DMA_CIRCULAR" ? "Circular" : "Normal")),
                "priority" => ("pcfg_priority", (object)(fwValue switch
                {
                    "DMA_PRIORITY_LOW" => "Low", "DMA_PRIORITY_MEDIUM" => "Medium",
                    "DMA_PRIORITY_HIGH" => "High", "DMA_PRIORITY_VERY_HIGH" => "VeryHigh",
                    _ => "Low"
                })),
                "direction" => ("pcfg_direction", (object)(fwValue switch
                {
                    "DMA_PERIPH_TO_MEMORY" => "PeriphToMemory", "DMA_MEMORY_TO_PERIPH" => "MemoryToPeriph",
                    "DMA_MEMORY_TO_MEMORY" => "MemoryToMemory", _ => "PeriphToMemory"
                })),
                _ => (null, null)
            },
            _ => (null, null)
        };
    }

    /// <summary>Config 객체의 모든 값을 FW Init 노드로 전체 동기화할 매핑 생성</summary>
    private static List<(string pcfgKey, string? fwKey, string? fwValue)> GetAllHwToFwMappings(object config)
    {
        var result = new List<(string, string?, string?)>();
        switch (config)
        {
            case UsartConfig uart:
                result.Add(MapKV(config, "pcfg_baudRate", uart.BaudRate.ToString(), null));
                result.Add(MapKV(config, "pcfg_wordLength", uart.WordLength.ToString(), null));
                result.Add(MapKV(config, "pcfg_stopBits", uart.StopBits.ToString(), null));
                result.Add(MapKV(config, "pcfg_parity", uart.Parity, null));
                result.Add(MapKV(config, "pcfg_uartMode", uart.Mode, null));
                result.Add(MapKV(config, "pcfg_hwFlowCtrl", uart.HwFlowCtrl, null));
                break;
            case SpiConfig spi:
                result.Add(MapKV(config, "pcfg_spiMode", spi.Mode, null));
                result.Add(MapKV(config, "pcfg_baudPrescaler", spi.BaudPrescaler.ToString(), null));
                result.Add(MapKV(config, "pcfg_cpol", spi.CPOL, null));
                result.Add(MapKV(config, "pcfg_cpha", spi.CPHA, null));
                result.Add(MapKV(config, "pcfg_dataSize", spi.DataSize.ToString(), null));
                result.Add(MapKV(config, "pcfg_firstBit", spi.FirstBit, null));
                break;
            case I2cConfig i2c:
                result.Add(MapKV(config, "pcfg_clockSpeed", i2c.ClockSpeed.ToString(), null));
                result.Add(MapKV(config, "pcfg_addressMode", i2c.AddressMode, null));
                result.Add(MapKV(config, "pcfg_ownAddress", i2c.OwnAddress.ToString(), null));
                break;
            case TimerConfig tim:
                result.Add(MapKV(config, "pcfg_prescaler", tim.Prescaler.ToString(), null));
                result.Add(MapKV(config, "pcfg_period", tim.Period.ToString(), null));
                result.Add(MapKV(config, "pcfg_counterMode", tim.CounterMode, null));
                result.Add(MapKV(config, "pcfg_clockDivision", tim.ClockDivision.ToString(), null));
                result.Add(("pcfg_autoReload", "autoReload", tim.AutoReload ? "Enable" : "Disable"));
                break;
            case AdcConfig adc:
                result.Add(MapKV(config, "pcfg_resolution", adc.Resolution.ToString(), null));
                result.Add(("pcfg_scanMode", "scanMode", adc.ScanMode ? "ENABLE" : "DISABLE"));
                result.Add(("pcfg_continuousMode", "contMode", adc.ContinuousMode ? "ENABLE" : "DISABLE"));
                break;
            case DmaConfig dma:
                result.Add(MapKV(config, "pcfg_dmaMode", dma.Mode, null));
                result.Add(MapKV(config, "pcfg_priority", dma.Priority, null));
                result.Add(MapKV(config, "pcfg_direction", dma.Direction, null));
                break;
        }
        return result;
    }

    /// <summary>MapHwToFw 래퍼 (초기 동기화용)</summary>
    private static (string pcfgKey, string? fwKey, string? fwValue) MapKV(object config, string pcfgKey, string hwValue, object? rawValue)
    {
        var (fwKey, fwValue) = MapHwToFw(config, pcfgKey, hwValue, rawValue);
        return (pcfgKey, fwKey, fwValue);
    }

    public void AddPeripheralNode(string peripheralId, Point location)
    {
        if (!PeripheralDatabase.Peripherals.TryGetValue(peripheralId, out var info)) return;

        var node = new PeripheralNodeViewModel { Location = location };
        node.LoadPeripheral(info);

        if (SelectedTabIndex == 0)
            HardwareEditor.AddNode(node);
        else if (SelectedTabIndex == 1)
            FirmwareEditor.AddNode(node);
    }

    public void AddFirmwareNode(FirmwareNodeType type, Point location)
    {
        var node = FirmwareNodeViewModel.Create(type);
        node.Location = location;
        FirmwareEditor.AddNode(node);
    }

    /// <summary>펌웨어 노드 추가 후 참조 반환</summary>
    private FirmwareNodeViewModel AddFwNode(FirmwareNodeType type, Point location)
    {
        var node = FirmwareNodeViewModel.Create(type);
        node.Location = location;
        FirmwareEditor.AddNode(node);
        return node;
    }

    /// <summary>펌웨어 노드 간 포트 연결 (Output→Input 자동 결정)</summary>
    private void ConnectFw(NodeViewModel n1, string port1, NodeViewModel n2, string port2)
    {
        var c1 = n1.Output.FirstOrDefault(c => c.Title == port1)
              ?? n1.Input.FirstOrDefault(c => c.Title == port1);
        var c2 = n2.Input.FirstOrDefault(c => c.Title == port2)
              ?? n2.Output.FirstOrDefault(c => c.Title == port2);
        if (c1 != null && c2 != null)
            FirmwareEditor.Connect(c1, c2);
    }

    // === 프로젝트 커맨드 ===

    [RelayCommand]
    private void NewProject()
    {
        _suppressAutoFirmwareNodes = true; // 예제 로드 중 자동 생성 억제
        HardwareEditor.Clear();
        FirmwareEditor.Clear();
        GeneratedCode = "// 새 프로젝트";
        CompileLog = "";
        StatusText = "새 프로젝트";
    }

    [RelayCommand]
    private void GenerateCode()
    {
        var generator = new HalCodeGenerator();
        GeneratedCode = generator.Generate(HardwareEditor, FirmwareEditor);
        StatusText = "코드 생성 완료";
    }

    [RelayCommand]
    private void Compile()
    {
        _suppressAutoFirmwareNodes = false; // 예제 로드 완료 → 자동 생성 활성화
        GenerateCode();
        var log = "NodeSTM32 Compiler v1.0\n================================\n";

        // MCU 탐색
        var stm32 = HardwareEditor.Nodes.OfType<STM32NodeViewModel>().FirstOrDefault();
        log += $"Target: {stm32?.Title ?? "N/A"}\n";

        var lines = GeneratedCode.Split('\n').Length;
        var bytes = GeneratedCode.Length;
        log += $"파일: main.c ({lines} lines, {bytes} bytes)\n\n";

        // 간단 문법 체크
        int braces = GeneratedCode.Count(c => c == '{') - GeneratedCode.Count(c => c == '}');
        if (braces != 0)
            log += $"Error: 중괄호 불일치 ({Math.Abs(braces)}개)\n";
        else
            log += "빌드 성공: 0 error(s)\n";

        log += $"코드 크기: ~{bytes * 0.3:F0} bytes (예상)\n";
        log += "시뮬레이션 가능 상태\n";

        CompileLog = log;
        SelectedTabIndex = 2; // C 펌웨어 탭으로 전환
        StatusText = "컴파일 완료";
    }

    [RelayCommand]
    private void StartSimulation()
    {
        // 노드가 없으면 안내
        if (!FirmwareEditor.Nodes.Any())
        {
            CompileLog += "\n[SIM] Error: 펌웨어 노드가 없습니다. 예제를 먼저 불러오세요.\n";
            return;
        }

        var stm32 = HardwareEditor.Nodes.OfType<STM32NodeViewModel>().FirstOrDefault();
        if (stm32 == null)
        {
            CompileLog += "\n[SIM] Error: STM32 MCU 노드가 없습니다.\n";
            return;
        }

        // 코드 생성 + 컴파일
        GenerateCode();

        _simEngine?.Stop();
        CompileLog += "\n========================================\n";
        _simEngine = new SimulationEngine(HardwareEditor, FirmwareEditor,
            msg => CompileLog += msg + "\n",
            OnSimVariablesUpdated);
        _simEngine.Start();

        IsSimulating = true;
        StatusText = "시뮬레이션 실행 중";

        // MCU 클럭 표시
        var clockSrc = stm32.Properties.Get<string>("clockSource", "HSI");
        ClockDisplay = clockSrc switch
        {
            "HSI" => "8 MHz (HSI)",
            "HSE" => "8 MHz (HSE)",
            "PLL" => $"{stm32.Properties.Get<string>("pllMul", "9")}x (PLL)",
            _ => "8 MHz"
        };
    }

    [RelayCommand]
    private void StopSimulation()
    {
        _simEngine?.Stop();
        _simEngine = null;

        IsSimulating = false;
        RuntimeVariables.Clear();
        SimTickDisplay = "";
        StatusText = "시뮬레이션 중지";
        ClockDisplay = "0 Hz";
    }

    /// <summary>시뮬레이션 변수 모니터 갱신 (매 tick 호출)</summary>
    private void OnSimVariablesUpdated()
    {
        if (_simEngine == null) return;

        RuntimeVariables.Clear();

        // GPIO 핀 상태
        foreach (var (name, val) in _simEngine.PinStates.OrderBy(kv => kv.Key))
        {
            RuntimeVariables.Add(new VariableEntry
            {
                Name = name,
                Category = "Pin",
                Value = val,
                DisplayValue = val > 0 ? "HIGH" : "LOW",
                HexValue = $"0x{(int)val:X4}"
            });
        }

        // 사용자 변수
        foreach (var (name, val) in _simEngine.Variables.OrderBy(kv => kv.Key))
        {
            RuntimeVariables.Add(new VariableEntry
            {
                Name = name,
                Category = "Var",
                Value = val,
                DisplayValue = $"{val:F1}",
                HexValue = $"0x{(int)val:X4}"
            });
        }

        // 주변기기 레지스터
        foreach (var (name, val) in _simEngine.Registers.OrderBy(kv => kv.Key))
        {
            var intVal = (uint)(long)val;
            RuntimeVariables.Add(new VariableEntry
            {
                Name = name,
                Category = "REG",
                Value = val,
                DisplayValue = $"{intVal}",
                HexValue = $"0x{intVal:X8}"
            });
        }

        SimTickDisplay = $"Tick: {_simEngine.TickCount}";
    }

    [RelayCommand]
    private void DeleteSelectedNode()
    {
        if (SelectedNode == null) return;
        DeleteNode(SelectedNode);
    }

    /// <summary>특정 노드 삭제 (노드 [X] 버튼에서 호출)</summary>
    [RelayCommand]
    private void DeleteNode(NodeViewModel? node)
    {
        if (node == null) return;

        HardwareEditor.RemoveNode(node);
        FirmwareEditor.RemoveNode(node);

        if (SelectedNode == node)
            SelectedNode = null;
    }

    /// <summary>현재 탭의 모든 노드 선택</summary>
    [RelayCommand]
    private void SelectAllNodes()
    {
        var editor = SelectedTabIndex == 0 ? HardwareEditor : FirmwareEditor;
        foreach (var node in editor.Nodes)
            node.IsSelected = true;
    }

    /// <summary>선택된 노드 복제</summary>
    [RelayCommand]
    private void DuplicateSelectedNode()
    {
        if (SelectedNode == null) return;

        if (SelectedNode is FirmwareNodeViewModel fwNode)
        {
            var copy = FirmwareNodeViewModel.Create(fwNode.FwType);
            copy.Location = new Point(fwNode.Location.X + 40, fwNode.Location.Y + 40);
            FirmwareEditor.AddNode(copy);
        }
    }

    [RelayCommand]
    private void CopyCode()
    {
        if (!string.IsNullOrEmpty(GeneratedCode))
            Clipboard.SetText(GeneratedCode);
        StatusText = "코드 복사됨";
    }

    [RelayCommand]
    private void SaveCode()
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = "C 코드 저장",
            Filter = "C 소스 파일 (*.c)|*.c|헤더 파일 (*.h)|*.h|모든 파일 (*.*)|*.*",
            DefaultExt = ".c",
            FileName = "main.c"
        };
        if (dlg.ShowDialog() == true)
        {
            System.IO.File.WriteAllText(dlg.FileName, GeneratedCode, System.Text.Encoding.UTF8);
            StatusText = $"저장 완료: {dlg.FileName}";
        }
    }

    // === 프로젝트 저장/불러오기 ===

    /// <summary>현재 프로젝트 파일 경로</summary>
    private string? _currentProjectPath;

    [RelayCommand]
    private void SaveProject()
    {
        // 이미 저장된 적 있으면 같은 경로에 덮어쓰기
        if (_currentProjectPath != null && File.Exists(_currentProjectPath))
        {
            SaveProjectToFile(_currentProjectPath);
            return;
        }
        SaveProjectAs();
    }

    [RelayCommand]
    private void SaveProjectAs()
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = "프로젝트 저장",
            Filter = "NodeSTM32 프로젝트 (*.nstm32)|*.nstm32|모든 파일 (*.*)|*.*",
            DefaultExt = ".nstm32",
            FileName = "MyProject.nstm32"
        };
        if (dlg.ShowDialog() == true)
        {
            SaveProjectToFile(dlg.FileName);
        }
    }

    private void SaveProjectToFile(string path)
    {
        try
        {
            var project = new ProjectData();

            // MCU ID
            var stm32 = HardwareEditor.Nodes.OfType<STM32NodeViewModel>().FirstOrDefault();
            project.McuId = stm32?.ComponentId;

            // HW 노드 직렬화
            foreach (var node in HardwareEditor.Nodes)
                project.HardwareNodes.Add(SerializeNode(node));

            // FW 노드 직렬화
            foreach (var node in FirmwareEditor.Nodes)
                project.FirmwareNodes.Add(SerializeNode(node));

            // HW 연결 직렬화
            foreach (var conn in HardwareEditor.Connections)
                project.HardwareConnections.Add(SerializeConnection(conn));

            // FW 연결 직렬화
            foreach (var conn in FirmwareEditor.Connections)
                project.FirmwareConnections.Add(SerializeConnection(conn));

            // 생성된 코드
            project.GeneratedCode = GeneratedCode;

            var json = JsonSerializer.Serialize(project, new JsonSerializerOptions
            {
                WriteIndented = true,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            });
            File.WriteAllText(path, json, System.Text.Encoding.UTF8);
            _currentProjectPath = path;
            StatusText = $"프로젝트 저장: {Path.GetFileName(path)}";
        }
        catch (Exception ex)
        {
            StatusText = $"저장 오류: {ex.Message}";
            MessageBox.Show($"프로젝트 저장 중 오류:\n{ex.Message}", "오류",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private NodeData SerializeNode(NodeViewModel node)
    {
        var data = new NodeData
        {
            Id = node.GetHashCode().ToString(),
            X = node.Location.X,
            Y = node.Location.Y,
            Title = node.Title,
            ComponentId = node.ComponentId,
            BaseColorHex = node.BaseColorHex
        };

        // 속성 직렬화
        foreach (var kv in node.Properties.All)
        {
            if (kv.Value != null)
                data.Properties[kv.Key] = kv.Value.ToString() ?? "";
        }

        if (node is STM32NodeViewModel stm32)
        {
            data.NodeTypeName = "STM32";
            data.ClockSource = stm32.ClockConfig.Source.ToString();
            data.HseFrequency = stm32.ClockConfig.HSEFrequency;
            data.PllMultiplier = stm32.ClockConfig.PLLMultiplier;

            // 활성화된 주변기기
            data.EnabledPeripherals = stm32.EnabledPeripherals
                .Select(p => new PeripheralInstanceData
                {
                    Type = p.Type.ToString(),
                    Name = p.Name,
                    ConfigJson = SerializePeripheralConfig(p.Config)
                }).ToList();

            // GPIO 설정
            data.GpioPinConfigs = new();
            foreach (var kv in stm32.GpioPinConfigs)
            {
                data.GpioPinConfigs[kv.Key] = new GpioPinConfigData
                {
                    Mode = kv.Value.Mode.ToString(),
                    Pull = kv.Value.Pull.ToString(),
                    Speed = kv.Value.Speed.ToString(),
                    OutputType = kv.Value.OutputType.ToString(),
                    AlternateFunction = kv.Value.Label
                };
            }
        }
        else if (node is PeripheralNodeViewModel periph)
        {
            data.NodeTypeName = "Peripheral";
        }
        else if (node is FirmwareNodeViewModel fw)
        {
            data.NodeTypeName = "Firmware";
            data.FwType = fw.FwType.ToString();
        }

        return data;
    }

    private string? SerializePeripheralConfig(object? config)
    {
        if (config == null) return null;
        return JsonSerializer.Serialize(config, config.GetType());
    }

    private ConnectionData SerializeConnection(ConnectionViewModel conn)
    {
        return new ConnectionData
        {
            SourceNodeId = conn.Source.ParentNode?.GetHashCode().ToString() ?? "",
            SourcePortTitle = conn.Source.Title,
            SourceIsOutput = !conn.Source.IsInput,
            TargetNodeId = conn.Target.ParentNode?.GetHashCode().ToString() ?? "",
            TargetPortTitle = conn.Target.Title,
            TargetIsOutput = !conn.Target.IsInput
        };
    }

    [RelayCommand]
    private void OpenProject()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = "프로젝트 열기",
            Filter = "NodeSTM32 프로젝트 (*.nstm32)|*.nstm32|모든 파일 (*.*)|*.*",
            DefaultExt = ".nstm32"
        };
        if (dlg.ShowDialog() == true)
        {
            LoadProjectFromFile(dlg.FileName);
        }
    }

    private void LoadProjectFromFile(string path)
    {
        try
        {
            var json = File.ReadAllText(path, System.Text.Encoding.UTF8);
            var project = JsonSerializer.Deserialize<ProjectData>(json);
            if (project == null)
            {
                StatusText = "프로젝트 파일을 읽을 수 없습니다.";
                return;
            }

            // 에디터 초기화
            _suppressAutoFirmwareNodes = true;
            HardwareEditor.Clear();
            FirmwareEditor.Clear();

            // ID 매핑 (직렬화 ID → 런타임 노드)
            var hwNodeMap = new Dictionary<string, NodeViewModel>();
            var fwNodeMap = new Dictionary<string, NodeViewModel>();

            // === HW 노드 복원 ===
            foreach (var nd in project.HardwareNodes)
            {
                NodeViewModel? node = null;

                if (nd.NodeTypeName == "STM32")
                {
                    if (nd.ComponentId != null && STM32Database.MCUs.TryGetValue(nd.ComponentId, out var info))
                    {
                        var stm32Node = new STM32NodeViewModel { Location = new Point(nd.X, nd.Y) };
                        stm32Node.LoadMCU(info);

                        // 클럭 복원
                        if (nd.ClockSource != null && Enum.TryParse<ClockSource>(nd.ClockSource, out var cs))
                        {
                            stm32Node.ClockConfig.Source = cs;
                            stm32Node.Properties["clockSource"] = nd.ClockSource;
                        }
                        if (nd.HseFrequency.HasValue)
                        {
                            stm32Node.ClockConfig.HSEFrequency = (long)nd.HseFrequency.Value;
                            stm32Node.Properties["hseFreq"] = (nd.HseFrequency.Value / 1_000_000).ToString();
                        }
                        if (nd.PllMultiplier.HasValue)
                        {
                            stm32Node.ClockConfig.PLLMultiplier = nd.PllMultiplier.Value;
                            stm32Node.Properties["pllMul"] = nd.PllMultiplier.Value.ToString();
                        }

                        // GPIO 핀 설정 복원
                        if (nd.GpioPinConfigs != null)
                        {
                            foreach (var gpioKv in nd.GpioPinConfigs)
                            {
                                if (stm32Node.GpioPinConfigs.TryGetValue(gpioKv.Key, out var pinCfg))
                                {
                                    if (Enum.TryParse<PinMode>(gpioKv.Value.Mode, out var mode))
                                    {
                                        pinCfg.Mode = mode;
                                        // Input으로 변경된 핀은 포트 방향 전환
                                        if (mode == PinMode.Input)
                                        {
                                            var outPort = stm32Node.Output.FirstOrDefault(c => c.Title == gpioKv.Key);
                                            if (outPort != null)
                                            {
                                                stm32Node.Output.Remove(outPort);
                                                stm32Node.AddInput(gpioKv.Key, "GPIO");
                                            }
                                        }
                                        else if (mode == PinMode.Analog)
                                        {
                                            var outPort = stm32Node.Output.FirstOrDefault(c => c.Title == gpioKv.Key);
                                            if (outPort != null)
                                            {
                                                stm32Node.Output.Remove(outPort);
                                                stm32Node.AddInput(gpioKv.Key, "Analog");
                                            }
                                        }
                                    }
                                    if (Enum.TryParse<PinPull>(gpioKv.Value.Pull, out var pull))
                                        pinCfg.Pull = pull;
                                    if (Enum.TryParse<PinSpeed>(gpioKv.Value.Speed, out var speed))
                                        pinCfg.Speed = speed;
                                    if (Enum.TryParse<PinOutputType>(gpioKv.Value.OutputType, out var outType))
                                        pinCfg.OutputType = outType;
                                    pinCfg.Label = gpioKv.Value.AlternateFunction ?? "";
                                }
                            }
                        }

                        // 주변기기 복원
                        if (nd.EnabledPeripherals != null)
                        {
                            foreach (var ep in nd.EnabledPeripherals)
                            {
                                // Type을 MCU peripherals 키 문자열로 변환
                                var typeKey = ep.Type switch
                                {
                                    "USART" or "UART" or "LPUART" => ep.Type,
                                    "SPI" => "SPI",
                                    "I2C" => "I2C",
                                    "TIM" => "TIM",
                                    "ADC" => "ADC",
                                    "DAC" => "DAC",
                                    "DMA" => "DMA",
                                    "CAN" or "FDCAN" => ep.Type,
                                    "USB" => "USB",
                                    "RTC" => "RTC",
                                    "IWDG" => "IWDG",
                                    "WWDG" => "WWDG",
                                    _ => ep.Type
                                };
                                stm32Node.AddPeripheral(typeKey, ep.Name);

                                // 주변기기 Config 복원
                                if (ep.ConfigJson != null)
                                {
                                    var inst = stm32Node.EnabledPeripherals
                                        .FirstOrDefault(p => p.Name == ep.Name);
                                    if (inst != null)
                                        DeserializePeripheralConfig(inst, ep.ConfigJson, typeKey);
                                }
                            }
                        }

                        // 이벤트 구독
                        stm32Node.PeripheralAdded += OnMcuPeripheralAdded;
                        stm32Node.PeripheralRemoved += OnMcuPeripheralRemoved;
                        stm32Node.PeripheralConfigChanged += OnHwPeripheralConfigChanged;
                        _currentMcuNode = stm32Node;

                        HardwareEditor.AddNode(stm32Node);
                        UpdateFirmwareNodesForMCU(info);
                        node = stm32Node;
                    }
                }
                else if (nd.NodeTypeName == "Peripheral")
                {
                    if (PeripheralDatabase.Peripherals.TryGetValue(nd.ComponentId, out var pInfo))
                    {
                        var pNode = new PeripheralNodeViewModel { Location = new Point(nd.X, nd.Y) };
                        pNode.LoadPeripheral(pInfo);

                        // 속성 복원
                        foreach (var propKv in nd.Properties)
                        {
                            if (pNode.Properties.ContainsKey(propKv.Key))
                            {
                                pNode.Properties[propKv.Key] = propKv.Value;
                                var entry = pNode.PropertyEntries.FirstOrDefault(e => e.Key == propKv.Key);
                                entry?.RefreshValue();
                            }
                        }

                        HardwareEditor.AddNode(pNode);
                        node = pNode;
                    }
                }

                if (node != null)
                    hwNodeMap[nd.Id] = node;
            }

            // === FW 노드 복원 ===
            foreach (var nd in project.FirmwareNodes)
            {
                if (nd.FwType == null) continue;
                if (!Enum.TryParse<FirmwareNodeType>(nd.FwType, out var fwType)) continue;

                var fwNode = FirmwareNodeViewModel.Create(fwType);
                fwNode.Location = new Point(nd.X, nd.Y);

                // 속성 복원
                foreach (var propKv in nd.Properties)
                {
                    if (fwNode.Properties.ContainsKey(propKv.Key))
                    {
                        // number 타입 속성은 int로 변환 시도
                        var entry = fwNode.PropertyEntries.FirstOrDefault(e => e.Key == propKv.Key);
                        if (entry != null && entry.EntryType == "number" && int.TryParse(propKv.Value, out var intVal))
                            fwNode.Properties[propKv.Key] = intVal;
                        else if (entry != null && entry.EntryType == "boolean" && bool.TryParse(propKv.Value, out var boolVal))
                            fwNode.Properties[propKv.Key] = boolVal;
                        else
                            fwNode.Properties[propKv.Key] = propKv.Value;

                        entry?.RefreshValue();
                    }
                }

                FirmwareEditor.AddNode(fwNode);
                fwNodeMap[nd.Id] = fwNode;
            }

            // === HW 연결 복원 ===
            RestoreConnections(HardwareEditor, hwNodeMap, project.HardwareConnections);

            // === FW 연결 복원 ===
            RestoreConnections(FirmwareEditor, fwNodeMap, project.FirmwareConnections);

            // 코드 복원
            GeneratedCode = project.GeneratedCode;

            _suppressAutoFirmwareNodes = false;
            _currentProjectPath = path;
            SelectedTabIndex = 0;
            StatusText = $"프로젝트 로드: {Path.GetFileName(path)}";
        }
        catch (Exception ex)
        {
            StatusText = $"로드 오류: {ex.Message}";
            MessageBox.Show($"프로젝트 로드 중 오류:\n{ex.Message}", "오류",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void DeserializePeripheralConfig(PeripheralInstance inst, string configJson, string typeKey)
    {
        try
        {
            inst.Config = typeKey switch
            {
                "USART" or "UART" or "LPUART" =>
                    JsonSerializer.Deserialize<UsartConfig>(configJson) ?? new UsartConfig(),
                "SPI" =>
                    JsonSerializer.Deserialize<SpiConfig>(configJson) ?? new SpiConfig(),
                "I2C" =>
                    JsonSerializer.Deserialize<I2cConfig>(configJson) ?? new I2cConfig(),
                "TIM" =>
                    JsonSerializer.Deserialize<TimerConfig>(configJson) ?? new TimerConfig(),
                "ADC" =>
                    JsonSerializer.Deserialize<AdcConfig>(configJson) ?? new AdcConfig(),
                "DMA" =>
                    JsonSerializer.Deserialize<DmaConfig>(configJson) ?? new DmaConfig(),
                _ => inst.Config
            };
        }
        catch { /* 설정 파싱 실패 시 기본값 유지 */ }
    }

    private void RestoreConnections(EditorViewModel editor,
        Dictionary<string, NodeViewModel> nodeMap, List<ConnectionData> connections)
    {
        foreach (var cd in connections)
        {
            if (!nodeMap.TryGetValue(cd.SourceNodeId, out var srcNode)) continue;
            if (!nodeMap.TryGetValue(cd.TargetNodeId, out var tgtNode)) continue;

            ConnectorViewModel? srcConn = null;
            ConnectorViewModel? tgtConn = null;

            // Source: Output 또는 Input에서 찾기
            if (cd.SourceIsOutput)
                srcConn = srcNode.Output.FirstOrDefault(c => c.Title == cd.SourcePortTitle);
            else
                srcConn = srcNode.Input.FirstOrDefault(c => c.Title == cd.SourcePortTitle);
            srcConn ??= srcNode.Output.FirstOrDefault(c => c.Title == cd.SourcePortTitle)
                     ?? srcNode.Input.FirstOrDefault(c => c.Title == cd.SourcePortTitle);

            // Target: Input 또는 Output에서 찾기
            if (cd.TargetIsOutput)
                tgtConn = tgtNode.Output.FirstOrDefault(c => c.Title == cd.TargetPortTitle);
            else
                tgtConn = tgtNode.Input.FirstOrDefault(c => c.Title == cd.TargetPortTitle);
            tgtConn ??= tgtNode.Input.FirstOrDefault(c => c.Title == cd.TargetPortTitle)
                     ?? tgtNode.Output.FirstOrDefault(c => c.Title == cd.TargetPortTitle);

            if (srcConn != null && tgtConn != null)
                editor.Connect(srcConn, tgtConn);
        }
    }

    [RelayCommand]
    private void ExportCubeIdeProject()
    {
        var folderDialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "STM32CubeIDE 프로젝트를 내보낼 폴더를 선택하세요",
            Multiselect = false
        };

        if (folderDialog.ShowDialog() == true)
        {
            try
            {
                GenerateCode();
                var exporter = new CubeIdeProjectExporter();
                var resultPath = exporter.Export(folderDialog.FolderName, HardwareEditor, FirmwareEditor);

                if (resultPath.StartsWith("Error"))
                {
                    StatusText = resultPath;
                    MessageBox.Show(resultPath, "내보내기 실패", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                else
                {
                    StatusText = $"CubeIDE 프로젝트 내보내기 완료: {resultPath}";
                    MessageBox.Show(
                        $"프로젝트가 성공적으로 내보내졌습니다.\n\n경로: {resultPath}\n\n" +
                        "STM32CubeIDE에서 File → Import → Existing Projects into Workspace로\n불러올 수 있습니다.",
                        "내보내기 완료", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                StatusText = $"내보내기 오류: {ex.Message}";
                MessageBox.Show($"내보내기 중 오류가 발생했습니다:\n{ex.Message}",
                    "오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    // === 테마 토글 ===
    [ObservableProperty]
    private string _themeLabel = "☀ Light";

    [RelayCommand]
    private void ToggleTheme()
    {
        ThemeManager.Toggle();
        ThemeLabel = ThemeManager.Current == AppTheme.Dark ? "☀ Light" : "🌙 Dark";

        // 모든 노드의 HeaderBrush 재계산
        foreach (var node in HardwareEditor.Nodes)
            node.RefreshHeaderBrush();
        foreach (var node in FirmwareEditor.Nodes)
            node.RefreshHeaderBrush();

        StatusText = $"테마: {ThemeManager.Current}";
    }

    // === Help ===
    [RelayCommand]
    private void OpenHelp()
    {
        var helpWindow = new HelpWindow();
        helpWindow.Show();
    }

    // ============================================================
    // === 예제 프로젝트: MCU 그룹 (5개 - 61 펌웨어 노드 전체 커버) ===
    // ============================================================

    /// <summary>예제 정보 팝업 표시 (확인 시 true)</summary>
    private static bool ShowExampleInfo(string title, string mcu, string desc, string components, string learn)
    {
        var owner = Application.Current.MainWindow;
        return ExampleInfoDialog.Show(owner, title, mcu, desc, components, learn);
    }

    /// <summary>MCU 예제 1: GPIO (F103C8) - 스위치→LED 패스스루</summary>
    [RelayCommand]
    private void LoadExMcuGpio()
    {
        if (!ShowExampleInfo(
            "GPIO + Flow Control",
            "STM32F103C8",
            "가장 기본적인 GPIO 제어 예제입니다.\n스위치 입력을 읽어 LED를 켜고 끄는 동작을 구현하며,\nIF 분기와 While 반복문으로 펌웨어 흐름을 제어합니다.",
            "MCU: STM32F103C8 (Blue Pill)\nLED: 단일 LED (PA0 출력)\nSwitch: 푸시 버튼 (PA1 입력)",
            "- GPIO 출력 (LED ON/OFF)\n- GPIO 입력 (스위치 읽기)\n- IF/ELSE 조건 분기\n- While 반복 루프\n- HAL 라이브러리 초기화 흐름"))
            return;

        NewProject();

        // === HW 탭: MCU + LED(PA0 출력) + Switch(PA1 입력) ===
        AddSTM32Node("STM32F103C8", new Point(350, 200));
        var mcu = HardwareEditor.Nodes.OfType<STM32NodeViewModel>().First();
        AddPeripheralNode("LED_SINGLE", new Point(700, 150));
        var led = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        AddPeripheralNode("SWITCH_PUSH", new Point(80, 250));
        var sw = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        // MCU PA0→LED, Switch→PA1
        ConnectHw(mcu, "PA0", led, "ANODE");
        SetMcuPinInput(mcu, "PA1");
        ConnectHw(sw, "OUT", mcu, "PA1");

        // === 펌웨어 탭: 스위치 읽기→LED 직접 쓰기 (패스스루) ===
        SelectedTabIndex = 1;
        var start    = AddFwNode(FirmwareNodeType.Start, new Point(50, 40));
        var halInit  = AddFwNode(FirmwareNodeType.HalInit, new Point(50, 140));
        var clkInit  = AddFwNode(FirmwareNodeType.ClockInit, new Point(50, 240));
        var gpioInit = AddFwNode(FirmwareNodeType.GpioInit, new Point(50, 340));
        var wloop    = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 460));
        // PA1에서 스위치 상태 읽기
        var gpRead   = AddFwNode(FirmwareNodeType.GpioRead, new Point(250, 440));
        gpRead.Properties["port"] = "GPIOA"; gpRead.Properties["pin"] = "GPIO_PIN_1";
        // PA0에 스위치 상태 그대로 쓰기 (pinState 패스스루)
        var gpWrite  = AddFwNode(FirmwareNodeType.GpioWrite, new Point(250, 560));
        gpWrite.Properties["port"] = "GPIOA"; gpWrite.Properties["pin"] = "GPIO_PIN_0"; gpWrite.Properties["state"] = "pinState";
        var delay    = AddFwNode(FirmwareNodeType.Delay, new Point(250, 680));
        delay.Properties["delayMs"] = 100;

        ConnectFw(start, "시작", halInit, "실행");
        ConnectFw(halInit, "완료", clkInit, "실행");
        ConnectFw(clkInit, "완료", gpioInit, "실행");
        ConnectFw(gpioInit, "완료", wloop, "입력");
        ConnectFw(wloop, "본문", gpRead, "실행");
        ConnectFw(gpRead, "완료", gpWrite, "실행");
        ConnectFw(gpWrite, "완료", delay, "실행");
        ConnectFw(delay, "완료", wloop, "반복");

        Compile();
        SelectedTabIndex = 0;
        StatusText = "MCU 예제 1: GPIO — 스위치 클릭→LED ON/OFF (Simulate 가능)";
    }

    /// <summary>MCU 예제 2: UART + SPI (F407VG) - Serial Monitor + Flash</summary>
    [RelayCommand]
    private void LoadExMcuUartSpi()
    {
        if (!ShowExampleInfo(
            "UART + SPI 통신",
            "STM32F407VG",
            "UART 시리얼 통신과 SPI Flash 메모리 제어를 동시에 구현합니다.\nUART로 시리얼 모니터에 데이터를 송신하고,\nSPI로 W25Q Flash에 데이터를 읽고 씁니다.",
            "MCU: STM32F407VG (Discovery)\nUSART1: TX/RX 시리얼 통신\nSPI1: MOSI/MISO/SCK/CS\n시리얼 모니터: UART 에뮬레이터\nW25Q Flash: SPI Flash 메모리",
            "- UART 송수신 (HAL_UART_Transmit)\n- SPI 마스터 통신 (HAL_SPI_Transmit/Receive)\n- Flash 메모리 읽기/쓰기\n- 다중 주변기기 초기화"))
            return;

        NewProject();

        // === HW 탭: MCU(USART1+SPI1) + Serial Monitor + Flash + XTAL ===
        AddSTM32Node("STM32F407VG", new Point(350, 200));
        var mcu = HardwareEditor.Nodes.OfType<STM32NodeViewModel>().First();
        mcu.AddPeripheral("USART", "USART1");
        mcu.AddPeripheral("SPI", "SPI1");
        AddPeripheralNode("EmuSerialMonitor", new Point(700, 100));
        var serial = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        AddPeripheralNode("FLASH_W25Q", new Point(700, 350));
        var flash = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        AddPeripheralNode("XTAL", new Point(80, 250));
        var xtal = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        // 연결: UART 양방향
        ConnectHw(mcu, "USART1_TX", serial, "RX");
        ConnectHw(serial, "TX", mcu, "USART1_RX");
        // SPI Flash
        ConnectHw(mcu, "SPI1_SCK", flash, "CLK");
        ConnectHw(mcu, "SPI1_MOSI", flash, "MOSI");
        ConnectHw(flash, "MISO", mcu, "SPI1_MISO");
        ConnectHw(mcu, "PA0", flash, "CS");
        // 외부 클럭
        ConnectHw(xtal, "OSC_IN", mcu, "OSC_IN");

        // === 펌웨어 탭: ClockInit 추가 + UART 전송 + SPI Flash 읽기/쓰기 ===
        SelectedTabIndex = 1;
        var start    = AddFwNode(FirmwareNodeType.Start, new Point(50, 40));
        var halInit  = AddFwNode(FirmwareNodeType.HalInit, new Point(50, 140));
        var clkInit  = AddFwNode(FirmwareNodeType.ClockInit, new Point(50, 240));
        var uartInit = AddFwNode(FirmwareNodeType.UartInit, new Point(50, 340));
        uartInit.Properties["uart"] = "huart1"; uartInit.Properties["baudRate"] = "115200";
        var spiInit  = AddFwNode(FirmwareNodeType.SpiInit, new Point(50, 440));
        spiInit.Properties["spi"] = "hspi1";
        var wloop    = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 560));
        var uSend    = AddFwNode(FirmwareNodeType.UartSend, new Point(250, 540));
        uSend.Properties["uart"] = "huart1"; uSend.Properties["data"] = "\"Hello STM32\\r\\n\"";
        var uRecv    = AddFwNode(FirmwareNodeType.UartReceive, new Point(250, 660));
        uRecv.Properties["uart"] = "huart1";
        var sTx      = AddFwNode(FirmwareNodeType.SpiTransmit, new Point(250, 780));
        sTx.Properties["spi"] = "hspi1";
        var sRx      = AddFwNode(FirmwareNodeType.SpiReceive, new Point(250, 900));
        sRx.Properties["spi"] = "hspi1";
        var delay    = AddFwNode(FirmwareNodeType.Delay, new Point(250, 1020));
        delay.Properties["delayMs"] = 1000;

        ConnectFw(start, "시작", halInit, "실행");
        ConnectFw(halInit, "완료", clkInit, "실행");
        ConnectFw(clkInit, "완료", uartInit, "실행");
        ConnectFw(uartInit, "완료", spiInit, "실행");
        ConnectFw(spiInit, "완료", wloop, "입력");
        ConnectFw(wloop, "본문", uSend, "실행");
        ConnectFw(uSend, "완료", uRecv, "실행");
        ConnectFw(uRecv, "완료", sTx, "실행");
        ConnectFw(sTx, "완료", sRx, "실행");
        ConnectFw(sRx, "완료", delay, "실행");
        ConnectFw(delay, "완료", wloop, "반복");

        Compile();
        SelectedTabIndex = 0;
        StatusText = "MCU 예제 2: UART + SPI 통신 — Simulate 가능";
    }

    /// <summary>MCU 예제 3: I2C + Timer/PWM (F411CE) - SSD1306 OLED + Servo (LCD 드라이버 노드 사용)</summary>
    [RelayCommand]
    private void LoadExMcuI2cTimer()
    {
        if (!ShowExampleInfo(
            "I2C + Timer/PWM",
            "STM32F411CE",
            "I2C로 SSD1306 OLED 디스플레이를 제어하고,\nTimer PWM으로 서보 모터의 각도를 조절합니다.\nLCD 드라이버 노드를 활용한 텍스트 출력 예제입니다.",
            "MCU: STM32F411CE (Black Pill)\nI2C1: SDA/SCL\nTIM1: PWM 출력 (CH1)\nSSD1306: 128x64 OLED (I2C)\n서보 모터: PWM 각도 제어",
            "- I2C 마스터 통신\n- SSD1306 OLED 초기화/텍스트 출력\n- Timer PWM 설정 및 듀티비 제어\n- 서보 모터 각도 제어\n- LCD 드라이버 노드 활용"))
            return;

        NewProject();

        // === HW 탭: MCU(I2C1+TIM1) + SSD1306 OLED + Servo Motor ===
        AddSTM32Node("STM32F411CE", new Point(350, 200));
        var mcu = HardwareEditor.Nodes.OfType<STM32NodeViewModel>().First();
        mcu.AddPeripheral("I2C", "I2C1");
        mcu.AddPeripheral("TIM", "TIM1");
        AddPeripheralNode("SSD1306", new Point(700, 120));
        var oled = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        AddPeripheralNode("MOTOR_SERVO", new Point(700, 320));
        var servo = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        // I2C1 → SSD1306
        ConnectHw(mcu, "I2C1_SDA", oled, "SDA");
        ConnectHw(mcu, "I2C1_SCL", oled, "SCL");
        // TIM1 PWM → Servo
        ConnectHw(mcu, "TIM1_CH1", servo, "PWM");

        // === 펌웨어 탭: LCD 드라이버 노드 + PWM 서보 ===
        SelectedTabIndex = 1;
        var start     = AddFwNode(FirmwareNodeType.Start, new Point(50, 40));
        var halInit   = AddFwNode(FirmwareNodeType.HalInit, new Point(50, 140));
        var clkInit   = AddFwNode(FirmwareNodeType.ClockInit, new Point(50, 240));
        var i2cInit   = AddFwNode(FirmwareNodeType.I2cInit, new Point(50, 340));
        var timInit   = AddFwNode(FirmwareNodeType.TimerInit, new Point(50, 440));

        // LCD 초기화 (SSD1306)
        var lcdInit   = AddFwNode(FirmwareNodeType.LcdInit, new Point(50, 560));
        lcdInit.Properties["displayType"] = "SSD1306";
        lcdInit.Properties["interface"] = "I2C";

        var wloop     = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 680));

        // while 루프 본문: LCD Clear → Print(row0) → Print(row1) → PWM → Delay
        var lcdClear  = AddFwNode(FirmwareNodeType.LcdClear, new Point(270, 660));
        lcdClear.Properties["displayType"] = "SSD1306";

        var lcdPrint1 = AddFwNode(FirmwareNodeType.LcdPrint, new Point(270, 760));
        lcdPrint1.Properties["text"] = "Tick: %d";
        lcdPrint1.Properties["row"] = "0";
        lcdPrint1.Properties["col"] = "0";
        lcdPrint1.Properties["displayType"] = "SSD1306";

        var lcdPrint2 = AddFwNode(FirmwareNodeType.LcdPrint, new Point(270, 860));
        lcdPrint2.Properties["text"] = "Time: %t";
        lcdPrint2.Properties["row"] = "1";
        lcdPrint2.Properties["col"] = "0";
        lcdPrint2.Properties["displayType"] = "SSD1306";

        var pwmDuty   = AddFwNode(FirmwareNodeType.PwmSetDuty, new Point(270, 960));
        pwmDuty.Properties["timer"] = "htim1"; pwmDuty.Properties["channel"] = "TIM_CHANNEL_1";
        pwmDuty.Properties["dutyCycle"] = "1500";

        var delay     = AddFwNode(FirmwareNodeType.Delay, new Point(270, 1060));
        delay.Properties["delayMs"] = 500;

        // 연결: 초기화 시퀀스
        ConnectFw(start, "시작", halInit, "실행");
        ConnectFw(halInit, "완료", clkInit, "실행");
        ConnectFw(clkInit, "완료", i2cInit, "실행");
        ConnectFw(i2cInit, "완료", timInit, "실행");
        ConnectFw(timInit, "완료", lcdInit, "실행");
        ConnectFw(lcdInit, "완료", wloop, "입력");

        // 연결: while 루프 본문
        ConnectFw(wloop, "본문", lcdClear, "실행");
        ConnectFw(lcdClear, "완료", lcdPrint1, "실행");
        ConnectFw(lcdPrint1, "완료", lcdPrint2, "실행");
        ConnectFw(lcdPrint2, "완료", pwmDuty, "실행");
        ConnectFw(pwmDuty, "완료", delay, "실행");
        ConnectFw(delay, "완료", wloop, "반복");

        Compile();
        SelectedTabIndex = 0;
        StatusText = "MCU 예제 3: LCD 드라이버 (SSD1306 OLED + Servo) — Simulate 가능";
    }

    /// <summary>MCU 예제 4: ADC + DAC + Plotter (F303RE) - POT→ADC, NTC→ADC, DAC→출력, UART→Plotter</summary>
    [RelayCommand]
    private void LoadExMcuAdcDacDma()
    {
        if (!ShowExampleInfo(
            "ADC + DAC + Serial Plotter",
            "STM32F303RE",
            "2채널 ADC로 가변저항과 NTC 온도센서의 아날로그 값을 읽고,\nDAC로 아날로그 출력을 생성합니다.\nUART로 데이터를 시리얼 플로터에 전송하여 실시간 그래프를 표시합니다.",
            "MCU: STM32F303RE (Nucleo)\nADC1: 2채널 (PA0, PA1)\nDAC1: 아날로그 출력\nUSART1: 플로터 데이터 전송\n가변저항: ADC CH0 입력\nNTC 온도센서: ADC CH1 입력\n시리얼 플로터: 실시간 그래프",
            "- ADC 멀티채널 읽기\n- DAC 아날로그 출력\n- UART printf 포맷 전송\n- 시리얼 플로터 실시간 그래프\n- 아날로그 센서 인터페이스"))
            return;

        NewProject();

        // === HW 탭: MCU(ADC1+DAC1+USART1) + Potentiometer + NTC온도센서 + Serial Plotter ===
        AddSTM32Node("STM32F303RE", new Point(350, 200));
        var mcu = HardwareEditor.Nodes.OfType<STM32NodeViewModel>().First();
        mcu.AddPeripheral("ADC", "ADC1");
        mcu.AddPeripheral("DAC", "DAC1");
        mcu.AddPeripheral("USART", "USART1");

        // 외부 센서: 가변저항 (PA0 아날로그), NTC 온도센서 (PA1 아날로그)
        AddPeripheralNode("POTENTIOMETER", new Point(80, 130));
        var pot = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        AddPeripheralNode("SENSOR_NTC_TEMP", new Point(80, 310));
        var ntc = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();

        // 시리얼 플로터 (2채널: ADC값, 온도값)
        AddPeripheralNode("EmuSerialPlotter", new Point(700, 200));
        var plotter = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        plotter.Properties["channels"] = "2";
        plotter.Properties["baudRate"] = "115200";
        plotter.Properties["separator"] = ",";

        // POT → ADC1 CH0 (PA0 아날로그)
        SetMcuPinAnalog(mcu, "PA0");
        ConnectHw(pot, "OUT", mcu, "ADC1_IN");

        // NTC → ADC1 CH1 (PA1 아날로그)
        SetMcuPinAnalog(mcu, "PA1");
        ConnectHw(ntc, "OUT", mcu, "PA1");

        // USART1 TX → Plotter RX (플로터 데이터 전송)
        ConnectHw(mcu, "USART1_TX", plotter, "RX");

        // === 펌웨어 탭: ADC 읽기→DAC 출력→UART로 Plotter 전송 ===
        SelectedTabIndex = 1;
        var start   = AddFwNode(FirmwareNodeType.Start, new Point(50, 40));
        var halInit = AddFwNode(FirmwareNodeType.HalInit, new Point(50, 140));
        var clkInit = AddFwNode(FirmwareNodeType.ClockInit, new Point(50, 240));
        var adcInit = AddFwNode(FirmwareNodeType.AdcInit, new Point(50, 340));
        adcInit.Properties["adc"] = "hadc1";
        adcInit.Properties["nbrOfConv"] = "2";
        adcInit.Properties["scanMode"] = "ENABLE";
        adcInit.Properties["contMode"] = "ENABLE";
        var dacInit = AddFwNode(FirmwareNodeType.DacInit, new Point(250, 340));
        var uartInit= AddFwNode(FirmwareNodeType.UartInit, new Point(450, 340));
        uartInit.Properties["uart"] = "huart1";
        uartInit.Properties["baudRate"] = "115200";
        var wloop   = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 480));

        // ADC 값 읽기 (2채널 수집)
        var adcRd   = AddFwNode(FirmwareNodeType.AdcRead, new Point(250, 460));
        adcRd.Properties["adc"] = "hadc1";
        // DAC 출력 (ADC 채널0 값을 DAC로 바이패스)
        var dacWr   = AddFwNode(FirmwareNodeType.DacWrite, new Point(250, 600));
        dacWr.Properties["dac"] = "hdac1"; dacWr.Properties["channel"] = "DAC_CHANNEL_1";
        dacWr.Properties["value"] = "adcBuffer[0]";
        // UART로 2채널 측정값 전송 (플로터 포맷: "potVal,tempVal\r\n")
        var uSend   = AddFwNode(FirmwareNodeType.UartSend, new Point(250, 700));
        uSend.Properties["uart"] = "huart1";
        uSend.Properties["data"] = "\"%d,%d\\r\\n\", adcBuffer[0], adcBuffer[1]";
        var delay   = AddFwNode(FirmwareNodeType.Delay, new Point(250, 800));
        delay.Properties["delayMs"] = 100;

        ConnectFw(start, "시작", halInit, "실행");
        ConnectFw(halInit, "완료", clkInit, "실행");
        ConnectFw(clkInit, "완료", adcInit, "실행");
        ConnectFw(adcInit, "완료", dacInit, "실행");
        ConnectFw(dacInit, "완료", uartInit, "실행");
        ConnectFw(uartInit, "완료", wloop, "입력");
        ConnectFw(wloop, "본문", adcRd, "실행");
        ConnectFw(adcRd, "완료", dacWr, "실행");
        ConnectFw(dacWr, "완료", uSend, "실행");
        ConnectFw(uSend, "완료", delay, "실행");
        ConnectFw(delay, "완료", wloop, "반복");

        Compile();
        SelectedTabIndex = 0;
        StatusText = "MCU 예제 4: ADC(2ch) → DAC + UART Plotter — Simulate 가능";
    }

    /// <summary>MCU 예제 5: CAN + USB + RTC + WDT + Flash + IRQ (H743ZI)</summary>
    [RelayCommand]
    private void LoadExMcuAdvanced()
    {
        if (!ShowExampleInfo(
            "고급: CAN / USB / RTC / WDT / Flash / IRQ",
            "STM32H743ZI",
            "고성능 H7 시리즈에서 다양한 고급 주변기기를 동시에 활용합니다.\nFDCAN 버스 통신, USB, RTC 시계, 워치독 타이머,\nFlash 메모리 쓰기, 외부 인터럽트를 모두 포함합니다.",
            "MCU: STM32H743ZI (Nucleo-144)\nFDCAN1: CAN 버스 통신\nUSART1: 시리얼 모니터\nRTC / IWDG / Flash IRQ\nCAN 버스 모니터 에뮬레이터\nUSB 호스트 에뮬레이터",
            "- FDCAN 버스 송수신\n- USB 디바이스 초기화\n- RTC 시간 설정/읽기\n- IWDG 워치독 타이머\n- Flash 메모리 읽기/쓰기\n- 외부 인터럽트 (EXTI) 처리"))
            return;

        NewProject();

        // === HW 탭: MCU(FDCAN1+USART1) + CAN Bus + USB Host ===
        AddSTM32Node("STM32H743ZI", new Point(350, 200));
        var mcu = HardwareEditor.Nodes.OfType<STM32NodeViewModel>().First();
        mcu.AddPeripheral("FDCAN", "FDCAN1");
        mcu.AddPeripheral("USART", "USART1");
        AddPeripheralNode("EmuCANBus", new Point(700, 100));
        var canBus = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        AddPeripheralNode("EmuUSBHost", new Point(700, 300));
        var usbHost = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        // FDCAN1 → CAN Bus Monitor
        ConnectHw(mcu, "FDCAN1_TX", canBus, "CAN_RX");
        ConnectHw(canBus, "CAN_TX", mcu, "FDCAN1_RX");

        // === 펌웨어 탭: 초기화→CAN송수신→USB→RTC→IWDG ===
        SelectedTabIndex = 1;
        var start     = AddFwNode(FirmwareNodeType.Start, new Point(50, 40));
        var halInit   = AddFwNode(FirmwareNodeType.HalInit, new Point(50, 130));
        var clkInit   = AddFwNode(FirmwareNodeType.ClockInit, new Point(50, 230));
        // CAN 초기화 + 필터
        var canInit   = AddFwNode(FirmwareNodeType.CanInit, new Point(50, 330));
        var canFilt   = AddFwNode(FirmwareNodeType.CanFilterConfig, new Point(300, 330));
        canFilt.Properties["can"] = "hfdcan1"; canFilt.Properties["filterBank"] = "0";
        // USB 초기화
        var usbDInit  = AddFwNode(FirmwareNodeType.UsbDeviceInit, new Point(50, 430));
        // RTC 초기화 + 시간 설정
        var rtcInit   = AddFwNode(FirmwareNodeType.RtcInit, new Point(50, 530));
        var rtcSet    = AddFwNode(FirmwareNodeType.RtcSetTime, new Point(300, 530));
        rtcSet.Properties["rtc"] = "hrtc"; rtcSet.Properties["hours"] = "12";
        rtcSet.Properties["minutes"] = "0"; rtcSet.Properties["seconds"] = "0";
        // IWDG 초기화
        var iwdgInit  = AddFwNode(FirmwareNodeType.IwdgInit, new Point(50, 630));
        // NVIC + EXTI 인터럽트 설정
        var nvic      = AddFwNode(FirmwareNodeType.NvicConfig, new Point(300, 630));
        nvic.Properties["irqn"] = "EXTI0_IRQn";
        var exti      = AddFwNode(FirmwareNodeType.ExtiConfig, new Point(500, 630));
        exti.Properties["pin"] = "GPIO_PIN_0"; exti.Properties["port"] = "GPIOA";
        // 메인 루프
        var wloop     = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 760));
        // CAN 송신
        var canSend   = AddFwNode(FirmwareNodeType.CanSend, new Point(250, 740));
        canSend.Properties["can"] = "hfdcan1"; canSend.Properties["stdId"] = "0x321";
        canSend.Properties["dlc"] = "8";
        // RTC 시간 읽기
        var rtcGet    = AddFwNode(FirmwareNodeType.RtcGetTime, new Point(250, 840));
        rtcGet.Properties["rtc"] = "hrtc";
        // IWDG 갱신
        var iwdgRef   = AddFwNode(FirmwareNodeType.IwdgRefresh, new Point(250, 940));
        iwdgRef.Properties["iwdg"] = "hiwdg1";
        var delay     = AddFwNode(FirmwareNodeType.Delay, new Point(250, 1040));
        delay.Properties["delayMs"] = 500;

        ConnectFw(start, "시작", halInit, "실행");
        ConnectFw(halInit, "완료", clkInit, "실행");
        ConnectFw(clkInit, "완료", canInit, "실행");
        ConnectFw(canInit, "완료", canFilt, "실행");
        ConnectFw(canFilt, "완료", usbDInit, "실행");
        ConnectFw(usbDInit, "완료", rtcInit, "실행");
        ConnectFw(rtcInit, "완료", rtcSet, "실행");
        ConnectFw(rtcSet, "완료", iwdgInit, "실행");
        ConnectFw(iwdgInit, "완료", nvic, "실행");
        ConnectFw(nvic, "완료", exti, "실행");
        ConnectFw(exti, "완료", wloop, "입력");
        ConnectFw(wloop, "본문", canSend, "실행");
        ConnectFw(canSend, "완료", rtcGet, "실행");
        ConnectFw(rtcGet, "완료", iwdgRef, "실행");
        ConnectFw(iwdgRef, "완료", delay, "실행");
        ConnectFw(delay, "완료", wloop, "반복");

        Compile();
        SelectedTabIndex = 0;
        StatusText = "MCU 예제 5: CAN/USB/RTC/WDT/IRQ — Simulate 가능";
    }

    // ============================================================
    // === 예제 프로젝트: 주변기기 개별 예제 (28개 - 노드 연결 포함) ===
    // ============================================================

    /// <summary>MCU GPIO 핀을 Input 모드로 전환</summary>
    private void SetMcuPinInput(STM32NodeViewModel mcu, string pinName)
    {
        var output = mcu.Output.FirstOrDefault(c => c.Title == pinName);
        if (output != null)
        {
            mcu.Output.Remove(output);
            mcu.AddInput(pinName, "GPIO");
            if (mcu.GpioPinConfigs.TryGetValue(pinName, out var cfg))
                cfg.Mode = PinMode.Input;
        }
    }

    /// <summary>MCU GPIO 핀을 Analog Input 모드로 전환</summary>
    private void SetMcuPinAnalog(STM32NodeViewModel mcu, string pinName)
    {
        var output = mcu.Output.FirstOrDefault(c => c.Title == pinName);
        if (output != null)
        {
            mcu.Output.Remove(output);
            mcu.AddInput(pinName, "Analog");
            if (mcu.GpioPinConfigs.TryGetValue(pinName, out var cfg))
                cfg.Mode = PinMode.Analog;
        }
    }

    /// <summary>두 노드의 포트를 연결 (Output→Input 자동 결정)</summary>
    private void ConnectHw(NodeViewModel n1, string port1, NodeViewModel n2, string port2)
    {
        var c1 = n1.Output.FirstOrDefault(c => c.Title == port1)
              ?? n1.Input.FirstOrDefault(c => c.Title == port1);
        var c2 = n2.Input.FirstOrDefault(c => c.Title == port2)
              ?? n2.Output.FirstOrDefault(c => c.Title == port2);
        if (c1 != null && c2 != null)
            HardwareEditor.Connect(c1, c2);
    }

    /// <summary>주변기기 개별 예제 로드 (CommandParameter로 ID 전달)</summary>
    [RelayCommand]
    private void LoadPeripheralExample(string peripheralId)
    {
        if (!PeripheralDatabase.Peripherals.TryGetValue(peripheralId, out var info)) return;

        // 인터페이스 타입 결정
        var iface = info.Ports.Select(p => p.SignalType).FirstOrDefault();
        var ifaceStr = iface switch
        {
            PortSignalType.I2C_SDA or PortSignalType.I2C_SCL => "I2C",
            PortSignalType.SPI_MOSI or PortSignalType.SPI_MISO or PortSignalType.SPI_SCK or PortSignalType.SPI_CS => "SPI",
            PortSignalType.UART_TX or PortSignalType.UART_RX => "UART",
            PortSignalType.ADC => "ADC (아날로그)",
            _ => "GPIO"
        };
        var portsDesc = string.Join(", ", info.Ports.Select(p => $"{p.Name}({p.Direction})"));
        var propsDesc = info.Properties.Count > 0
            ? string.Join(", ", info.Properties.Select(p => p.Label))
            : "없음";

        if (!ShowExampleInfo(
            info.Name,
            "STM32F103C8",
            $"{info.Description}\n\n인터페이스: {ifaceStr}\n카테고리: {info.Category}",
            $"MCU: STM32F103C8\n포트: {portsDesc}\n설정 항목: {propsDesc}",
            $"- {info.Name} 연결 및 초기화\n- {ifaceStr} 통신 설정\n- 펌웨어 제어 흐름 구성\n- 시뮬레이션 동작 확인"))
            return;

        NewProject();
        SelectedTabIndex = 0;

        // 인터페이스에 따라 MCU 선택
        var mcuId = "STM32F103C8";

        // 주변기기가 출력 포트를 가지는지 확인 (MCU 왼쪽/오른쪽 배치 결정)
        bool hasOutputPort = info.Ports.Any(p => p.Direction == PortDirection.Output);
        bool hasInputPort = info.Ports.Any(p => p.Direction == PortDirection.Input);
        bool isOutputOnly = hasOutputPort && !hasInputPort;

        // MCU 배치
        AddSTM32Node(mcuId, new Point(400, 250));
        var mcu = HardwareEditor.Nodes.OfType<STM32NodeViewModel>().LastOrDefault();
        if (mcu == null) return;

        // 주변기기 배치 (출력 전용=왼쪽, 입력 포함=오른쪽)
        var px = isOutputOnly ? new Point(80, 250) : new Point(750, 250);
        AddPeripheralNode(peripheralId, px);
        var periph = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().LastOrDefault();
        if (periph == null) return;

        // 주변기기별 MCU 설정 및 연결
        SetupPeripheralConnections(mcu, periph, peripheralId);

        // 펌웨어 노드 추가
        SelectedTabIndex = 1;
        SetupFirmwareForPeripheral(peripheralId);

        Compile();
        SelectedTabIndex = 0;
        StatusText = $"주변기기 예제: {info.Name} — Simulate 가능";
    }

    /// <summary>주변기기별 MCU 포트 설정 및 연결</summary>
    private void SetupPeripheralConnections(STM32NodeViewModel mcu, NodeViewModel periph, string id)
    {
        switch (id)
        {
            // ── IO: GPIO Output → Peripheral Input ──
            case "LED_SINGLE":
                ConnectHw(mcu, "PA0", periph, "ANODE");
                break;
            case "LED_RGB":
                mcu.AddPeripheral("TIM", "TIM1");
                mcu.AddPeripheral("TIM", "TIM2");
                ConnectHw(mcu, "TIM1_CH1", periph, "R");
                ConnectHw(mcu, "TIM1_CH2", periph, "G");
                ConnectHw(mcu, "TIM2_CH1", periph, "B");
                break;
            case "BUZZER":
                mcu.AddPeripheral("TIM", "TIM1");
                ConnectHw(mcu, "TIM1_CH1", periph, "IN");
                break;
            case "RELAY":
                ConnectHw(mcu, "PA0", periph, "IN");
                break;
            case "KEYPAD_4X4":
                // R1-R4: 키패드 Input ← MCU GPIO Output (Row 스캔)
                ConnectHw(mcu, "PA0", periph, "R1");
                ConnectHw(mcu, "PA1", periph, "R2");
                ConnectHw(mcu, "PA2", periph, "R3");
                ConnectHw(mcu, "PA3", periph, "R4");
                // C1-C4: 키패드 Output → MCU GPIO Input (Column 읽기)
                SetMcuPinInput(mcu, "PA4");
                SetMcuPinInput(mcu, "PA5");
                SetMcuPinInput(mcu, "PA6");
                SetMcuPinInput(mcu, "PA7");
                ConnectHw(periph, "C1", mcu, "PA4");
                ConnectHw(periph, "C2", mcu, "PA5");
                ConnectHw(periph, "C3", mcu, "PA6");
                ConnectHw(periph, "C4", mcu, "PA7");
                // FND 추가 (눌린 키 표시)
                {
                    AddPeripheralNode("FND_SINGLE", new Point(750, 250));
                    var fnd = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().LastOrDefault();
                    if (fnd != null)
                    {
                        fnd.Title = "Key Display";
                        ConnectHw(mcu, "PB0", fnd, "A");
                        ConnectHw(mcu, "PB1", fnd, "B");
                        ConnectHw(mcu, "PB3", fnd, "C");
                        ConnectHw(mcu, "PB4", fnd, "D");
                    }
                }
                break;

            // ── IO: Peripheral Output → MCU GPIO Input ──
            case "SWITCH_PUSH":
                SetMcuPinInput(mcu, "PA0");
                ConnectHw(periph, "OUT", mcu, "PA0");
                break;
            case "SWITCH_TOGGLE":
                SetMcuPinInput(mcu, "PA0");
                ConnectHw(periph, "OUT", mcu, "PA0");
                break;
            case "SWITCH_DIP":
                // 입력: PA0~PA3 ← DIP D0~D3
                SetMcuPinInput(mcu, "PA0");
                SetMcuPinInput(mcu, "PA1");
                SetMcuPinInput(mcu, "PA2");
                SetMcuPinInput(mcu, "PA3");
                ConnectHw(periph, "D0", mcu, "PA0");
                ConnectHw(periph, "D1", mcu, "PA1");
                ConnectHw(periph, "D2", mcu, "PA2");
                ConnectHw(periph, "D3", mcu, "PA3");
                // 출력: PB0,PB1,PB3,PB4 → LED 4개 (PB2는 BOOT1이라 미사용)
                {
                    var ledPins = new[] { "PB0", "PB1", "PB3", "PB4" };
                    for (int i = 0; i < 4; i++)
                    {
                        AddPeripheralNode("LED_SINGLE", new Point(750, 100 + i * 120));
                        var led = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().LastOrDefault();
                        if (led != null)
                        {
                            led.Title = $"LED {i}";
                            ConnectHw(mcu, ledPins[i], led, "ANODE");
                        }
                    }
                }
                break;

            // ── Display: GPIO ──
            case "FND_SINGLE":
                ConnectHw(mcu, "PA0", periph, "A");
                ConnectHw(mcu, "PA1", periph, "B");
                ConnectHw(mcu, "PA2", periph, "C");
                ConnectHw(mcu, "PA3", periph, "D");
                ConnectHw(mcu, "PA4", periph, "E");
                ConnectHw(mcu, "PA5", periph, "F");
                ConnectHw(mcu, "PA6", periph, "G");
                ConnectHw(mcu, "PA7", periph, "DP");
                ConnectHw(mcu, "PA8", periph, "COM");
                break;
            case "LCD_1602":
                ConnectHw(mcu, "PA0", periph, "RS");
                ConnectHw(mcu, "PA1", periph, "EN");
                ConnectHw(mcu, "PA2", periph, "D4");
                ConnectHw(mcu, "PA3", periph, "D5");
                ConnectHw(mcu, "PA4", periph, "D6");
                ConnectHw(mcu, "PA5", periph, "D7");
                break;

            // ── Display: I2C ──
            case "SSD1306":
                mcu.AddPeripheral("I2C", "I2C1");
                ConnectHw(mcu, "I2C1_SDA", periph, "SDA");
                ConnectHw(mcu, "I2C1_SCL", periph, "SCL");
                break;

            // ── Display: SPI ──
            case "TFT_ST7735":
                mcu.AddPeripheral("SPI", "SPI1");
                ConnectHw(mcu, "SPI1_SCK", periph, "SCK");
                ConnectHw(mcu, "SPI1_MOSI", periph, "MOSI");
                ConnectHw(mcu, "PA0", periph, "CS");
                ConnectHw(mcu, "PA1", periph, "DC");
                ConnectHw(mcu, "PA2", periph, "RST");
                break;

            // ── Motor: PWM ──
            case "MOTOR_DC":
                mcu.AddPeripheral("TIM", "TIM1");
                ConnectHw(mcu, "TIM1_CH1", periph, "IN1");
                ConnectHw(mcu, "TIM1_CH2", periph, "IN2");
                break;
            case "MOTOR_SERVO":
                mcu.AddPeripheral("TIM", "TIM1");
                ConnectHw(mcu, "TIM1_CH1", periph, "PWM");
                break;

            // ── Motor: GPIO ──
            case "MOTOR_STEPPER":
                ConnectHw(mcu, "PA0", periph, "IN1");
                ConnectHw(mcu, "PA1", periph, "IN2");
                ConnectHw(mcu, "PA2", periph, "IN3");
                ConnectHw(mcu, "PA3", periph, "IN4");
                break;
            case "L298N":
                mcu.AddPeripheral("TIM", "TIM1");
                ConnectHw(mcu, "PA0", periph, "IN1");
                ConnectHw(mcu, "PA1", periph, "IN2");
                ConnectHw(mcu, "PA2", periph, "IN3");
                ConnectHw(mcu, "PA3", periph, "IN4");
                ConnectHw(mcu, "TIM1_CH1", periph, "ENA");
                ConnectHw(mcu, "TIM1_CH2", periph, "ENB");
                // L298N 출력 → 스텝 모터 연결
                {
                    AddPeripheralNode("MOTOR_STEPPER", new Point(1100, 250));
                    var stepper = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().LastOrDefault();
                    if (stepper != null)
                    {
                        stepper.Title = "Stepper Motor";
                        ConnectHw(periph, "OUT1", stepper, "IN1");
                        ConnectHw(periph, "OUT2", stepper, "IN2");
                        ConnectHw(periph, "OUT3", stepper, "IN3");
                        ConnectHw(periph, "OUT4", stepper, "IN4");
                    }
                }
                break;

            // ── Memory: I2C ──
            case "EEPROM_24C":
                mcu.AddPeripheral("I2C", "I2C1");
                ConnectHw(mcu, "I2C1_SDA", periph, "SDA");
                ConnectHw(mcu, "I2C1_SCL", periph, "SCL");
                ConnectHw(mcu, "PA0", periph, "WP");
                break;

            // ── Memory: SPI ──
            case "FLASH_W25Q":
                mcu.AddPeripheral("SPI", "SPI1");
                ConnectHw(mcu, "SPI1_SCK", periph, "CLK");
                ConnectHw(mcu, "SPI1_MOSI", periph, "MOSI");
                ConnectHw(periph, "MISO", mcu, "SPI1_MISO");
                ConnectHw(mcu, "PA0", periph, "CS");
                break;
            case "SD_CARD":
                mcu.AddPeripheral("SPI", "SPI1");
                ConnectHw(mcu, "SPI1_SCK", periph, "CLK");
                ConnectHw(mcu, "SPI1_MOSI", periph, "MOSI");
                ConnectHw(periph, "MISO", mcu, "SPI1_MISO");
                ConnectHw(mcu, "PA0", periph, "CS");
                break;

            // ── Sensor: GPIO ──
            case "SENSOR_DHT11":
                SetMcuPinInput(mcu, "PA0");
                ConnectHw(periph, "DATA", mcu, "PA0");
                break;
            case "SENSOR_HC_SR04":
                ConnectHw(mcu, "PA0", periph, "TRIG");
                SetMcuPinInput(mcu, "PA1");
                ConnectHw(periph, "ECHO", mcu, "PA1");
                break;

            // ── Sensor: I2C + GPIO ──
            case "SENSOR_MPU6050":
                mcu.AddPeripheral("I2C", "I2C1");
                ConnectHw(mcu, "I2C1_SDA", periph, "SDA");
                ConnectHw(mcu, "I2C1_SCL", periph, "SCL");
                SetMcuPinInput(mcu, "PA0");
                ConnectHw(periph, "INT", mcu, "PA0");
                break;

            // ── Sensor: ADC ──
            case "POTENTIOMETER":
                mcu.AddPeripheral("ADC", "ADC1");
                SetMcuPinAnalog(mcu, "PA0");
                ConnectHw(periph, "OUT", mcu, "ADC1_IN");
                break;

            // ── Communication: UART ──
            case "UART_USB":
                mcu.AddPeripheral("USART", "USART1");
                ConnectHw(mcu, "USART1_TX", periph, "RX");
                ConnectHw(periph, "TX", mcu, "USART1_RX");
                break;
            case "BLUETOOTH_HC05":
                mcu.AddPeripheral("USART", "USART1");
                ConnectHw(mcu, "USART1_TX", periph, "RX");
                ConnectHw(periph, "TX", mcu, "USART1_RX");
                break;

            // ── Clock ──
            case "XTAL":
                ConnectHw(periph, "OSC_IN", mcu, "OSC_IN");
                ConnectHw(periph, "OSC_OUT", mcu, "OSC_OUT");
                break;
            case "OSC_EXT":
                ConnectHw(periph, "OUT", mcu, "OSC_IN");
                break;
            case "XTAL_32K":
                ConnectHw(periph, "OSC32_IN", mcu, "OSC_IN");
                ConnectHw(periph, "OSC32_OUT", mcu, "OSC_OUT");
                break;
        }
    }

    /// <summary>주변기기 인터페이스에 맞는 펌웨어 노드 추가 (연결 포함)</summary>
    private void SetupFirmwareForPeripheral(string id)
    {
        // 기본 흐름: Start → HalInit
        var start   = AddFwNode(FirmwareNodeType.Start, new Point(50, 40));
        var halInit = AddFwNode(FirmwareNodeType.HalInit, new Point(50, 140));
        ConnectFw(start, "시작", halInit, "실행");

        switch (id)
        {
            // 단순 GPIO 토글 (LED, 릴레이): Init → Toggle → Delay 반복
            case "LED_SINGLE" or "RELAY":
            {
                var init   = AddFwNode(FirmwareNodeType.GpioInit, new Point(50, 240));
                var wloop  = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 360));
                var gpTgl  = AddFwNode(FirmwareNodeType.GpioToggle, new Point(250, 340));
                var delay  = AddFwNode(FirmwareNodeType.Delay, new Point(250, 440));
                ConnectFw(halInit, "완료", init, "실행");
                ConnectFw(init, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", gpTgl, "실행");
                ConnectFw(gpTgl, "완료", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // 7-Segment: FND_Display 전용 노드 사용
            case "FND_SINGLE":
            {
                var init    = AddFwNode(FirmwareNodeType.GpioInit, new Point(50, 240));
                var wloop   = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 360));
                var fndDisp = AddFwNode(FirmwareNodeType.FndDisplay, new Point(250, 340));
                var delay   = AddFwNode(FirmwareNodeType.Delay, new Point(250, 460));
                ConnectFw(halInit, "완료", init, "실행");
                ConnectFw(init, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", fndDisp, "실행");
                ConnectFw(fndDisp, "완료", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // LCD_1602: 전용 LCD 노드 사용 (LcdInit → LcdPrint × 2 → Delay)
            case "LCD_1602":
            {
                var gpioInit = AddFwNode(FirmwareNodeType.GpioInit, new Point(50, 240));
                var lcdInit  = AddFwNode(FirmwareNodeType.LcdInit, new Point(50, 360));
                lcdInit.Properties["displayType"] = "LCD1602";
                lcdInit.Properties["interface"] = "GPIO";

                var wloop    = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 500));
                var lcdClear = AddFwNode(FirmwareNodeType.LcdClear, new Point(280, 460));
                var print1   = AddFwNode(FirmwareNodeType.LcdPrint, new Point(280, 560));
                print1.Properties["text"] = "Hello World!";
                print1.Properties["row"] = "0";
                print1.Properties["col"] = "0";

                var print2   = AddFwNode(FirmwareNodeType.LcdPrint, new Point(280, 660));
                print2.Properties["text"] = "Count: %d";
                print2.Properties["row"] = "1";
                print2.Properties["col"] = "0";

                var delay    = AddFwNode(FirmwareNodeType.Delay, new Point(280, 760));
                delay.Properties["ms"] = "500";

                ConnectFw(halInit, "완료", gpioInit, "실행");
                ConnectFw(gpioInit, "완료", lcdInit, "실행");
                ConnectFw(lcdInit, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", lcdClear, "실행");
                ConnectFw(lcdClear, "완료", print1, "실행");
                ConnectFw(print1, "완료", print2, "실행");
                ConnectFw(print2, "완료", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // 스텝 모터: 전용 StepperStep 노드 (4상 순차 구동)
            case "MOTOR_STEPPER":
            {
                var gpioInit = AddFwNode(FirmwareNodeType.GpioInit, new Point(50, 240));
                var wloop    = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 380));

                var stepCW   = AddFwNode(FirmwareNodeType.StepperStep, new Point(280, 340));
                stepCW.Properties["steps"] = "200";
                stepCW.Properties["direction"] = "CW";
                stepCW.Properties["mode"] = "FullStep";
                stepCW.Properties["delayMs"] = "5";

                var delay1   = AddFwNode(FirmwareNodeType.Delay, new Point(280, 460));
                delay1.Properties["ms"] = "1000";

                var stepCCW  = AddFwNode(FirmwareNodeType.StepperStep, new Point(280, 560));
                stepCCW.Properties["steps"] = "200";
                stepCCW.Properties["direction"] = "CCW";
                stepCCW.Properties["mode"] = "FullStep";
                stepCCW.Properties["delayMs"] = "5";

                var delay2   = AddFwNode(FirmwareNodeType.Delay, new Point(280, 680));
                delay2.Properties["ms"] = "1000";

                ConnectFw(halInit, "완료", gpioInit, "실행");
                ConnectFw(gpioInit, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", stepCW, "실행");
                ConnectFw(stepCW, "완료", delay1, "실행");
                ConnectFw(delay1, "완료", stepCCW, "실행");
                ConnectFw(stepCCW, "완료", delay2, "실행");
                ConnectFw(delay2, "완료", wloop, "반복");
                break;
            }
            // L298N + 스텝 모터: PWM 속도 제어 + 4상 순차 구동
            case "L298N":
            {
                var gpioInit  = AddFwNode(FirmwareNodeType.GpioInit, new Point(50, 240));
                var timInit   = AddFwNode(FirmwareNodeType.TimerInit, new Point(50, 340));
                var timStart  = AddFwNode(FirmwareNodeType.TimerStart, new Point(50, 440));
                var pwmDuty   = AddFwNode(FirmwareNodeType.PwmSetDuty, new Point(50, 540));
                pwmDuty.Properties["dutyCycle"] = "800";  // ENA PWM 80%
                var wloop     = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 660));

                var stepCW    = AddFwNode(FirmwareNodeType.StepperStep, new Point(300, 620));
                stepCW.Properties["steps"] = "400";
                stepCW.Properties["direction"] = "CW";
                stepCW.Properties["mode"] = "HalfStep";
                stepCW.Properties["delayMs"] = "3";

                var delay1    = AddFwNode(FirmwareNodeType.Delay, new Point(300, 740));
                delay1.Properties["ms"] = "500";

                var stepCCW   = AddFwNode(FirmwareNodeType.StepperStep, new Point(300, 840));
                stepCCW.Properties["steps"] = "400";
                stepCCW.Properties["direction"] = "CCW";
                stepCCW.Properties["mode"] = "HalfStep";
                stepCCW.Properties["delayMs"] = "3";

                var delay2    = AddFwNode(FirmwareNodeType.Delay, new Point(300, 960));
                delay2.Properties["ms"] = "500";

                ConnectFw(halInit, "완료", gpioInit, "실행");
                ConnectFw(gpioInit, "완료", timInit, "실행");
                ConnectFw(timInit, "완료", timStart, "실행");
                ConnectFw(timStart, "완료", pwmDuty, "실행");
                ConnectFw(pwmDuty, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", stepCW, "실행");
                ConnectFw(stepCW, "완료", delay1, "실행");
                ConnectFw(delay1, "완료", stepCCW, "실행");
                ConnectFw(stepCCW, "완료", delay2, "실행");
                ConnectFw(delay2, "완료", wloop, "반복");
                break;
            }
            // GPIO 입력 (스위치)
            case "SWITCH_PUSH" or "SWITCH_TOGGLE":
            {
                var init    = AddFwNode(FirmwareNodeType.GpioInit, new Point(50, 240));
                var wloop   = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 360));
                var gpRead  = AddFwNode(FirmwareNodeType.GpioRead, new Point(250, 340));
                var ifCond  = AddFwNode(FirmwareNodeType.IfCondition, new Point(250, 440));
                var gpWrite = AddFwNode(FirmwareNodeType.GpioWrite, new Point(480, 440));
                var delay   = AddFwNode(FirmwareNodeType.Delay, new Point(250, 560));
                ConnectFw(halInit, "완료", init, "실행");
                ConnectFw(init, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", gpRead, "실행");
                ConnectFw(gpRead, "완료", ifCond, "실행");
                ConnectFw(gpRead, "값", ifCond, "조건값");
                ConnectFw(ifCond, "True", gpWrite, "실행");
                ConnectFw(gpWrite, "완료", delay, "실행");
                ConnectFw(ifCond, "False", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // 4x4 키패드: Row 스캔 → Column 읽기 → GpioWrite(FND 출력)
            case "KEYPAD_4X4":
            {
                var init   = AddFwNode(FirmwareNodeType.GpioInit, new Point(50, 240));
                var wloop  = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 360));

                // Row0(PA0) LOW → C1~C4 스캔
                var wrR0 = AddFwNode(FirmwareNodeType.GpioWrite, new Point(250, 340));
                wrR0.Properties["port"] = "GPIOA"; wrR0.Properties["pin"] = "GPIO_PIN_0";
                wrR0.Properties["state"] = "GPIO_PIN_RESET";
                // Column 읽기
                var rdC = AddFwNode(FirmwareNodeType.GpioRead, new Point(480, 340));
                // Row1(PA1) LOW → 스캔
                var wrR1 = AddFwNode(FirmwareNodeType.GpioWrite, new Point(250, 440));
                wrR1.Properties["port"] = "GPIOA"; wrR1.Properties["pin"] = "GPIO_PIN_1";
                wrR1.Properties["state"] = "GPIO_PIN_RESET";
                var rdC1 = AddFwNode(FirmwareNodeType.GpioRead, new Point(480, 440));
                // Row2(PA2) LOW → 스캔
                var wrR2 = AddFwNode(FirmwareNodeType.GpioWrite, new Point(250, 540));
                wrR2.Properties["port"] = "GPIOA"; wrR2.Properties["pin"] = "GPIO_PIN_2";
                wrR2.Properties["state"] = "GPIO_PIN_RESET";
                var rdC2 = AddFwNode(FirmwareNodeType.GpioRead, new Point(480, 540));
                // Row3(PA3) LOW → 스캔
                var wrR3 = AddFwNode(FirmwareNodeType.GpioWrite, new Point(250, 640));
                wrR3.Properties["port"] = "GPIOA"; wrR3.Properties["pin"] = "GPIO_PIN_3";
                wrR3.Properties["state"] = "GPIO_PIN_RESET";
                var rdC3 = AddFwNode(FirmwareNodeType.GpioRead, new Point(480, 640));

                var delay = AddFwNode(FirmwareNodeType.Delay, new Point(250, 740));

                ConnectFw(halInit, "완료", init, "실행");
                ConnectFw(init, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", wrR0, "실행");
                ConnectFw(wrR0, "완료", rdC, "실행");
                ConnectFw(rdC, "완료", wrR1, "실행");
                ConnectFw(wrR1, "완료", rdC1, "실행");
                ConnectFw(rdC1, "완료", wrR2, "실행");
                ConnectFw(wrR2, "완료", rdC2, "실행");
                ConnectFw(rdC2, "완료", wrR3, "실행");
                ConnectFw(wrR3, "완료", rdC3, "실행");
                ConnectFw(rdC3, "완료", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // DIP 스위치: 4비트 읽기 → 4개 LED 출력
            case "SWITCH_DIP":
            {
                var init   = AddFwNode(FirmwareNodeType.GpioInit, new Point(50, 240));
                var wloop  = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 360));

                // DIP D0(PA0) → LED0(PB0)
                var rd0 = AddFwNode(FirmwareNodeType.GpioRead, new Point(250, 340));
                rd0.Properties["port"] = "GPIOA"; rd0.Properties["pin"] = "GPIO_PIN_0";
                var wr0 = AddFwNode(FirmwareNodeType.GpioWrite, new Point(500, 340));
                wr0.Properties["port"] = "GPIOB"; wr0.Properties["pin"] = "GPIO_PIN_0";
                wr0.Properties["state"] = "pinState";

                // DIP D1(PA1) → LED1(PB1)
                var rd1 = AddFwNode(FirmwareNodeType.GpioRead, new Point(250, 440));
                rd1.Properties["port"] = "GPIOA"; rd1.Properties["pin"] = "GPIO_PIN_1";
                var wr1 = AddFwNode(FirmwareNodeType.GpioWrite, new Point(500, 440));
                wr1.Properties["port"] = "GPIOB"; wr1.Properties["pin"] = "GPIO_PIN_1";
                wr1.Properties["state"] = "pinState";

                // DIP D2(PA2) → LED2(PB3) — PB2는 BOOT1이므로 PB3 사용
                var rd2 = AddFwNode(FirmwareNodeType.GpioRead, new Point(250, 540));
                rd2.Properties["port"] = "GPIOA"; rd2.Properties["pin"] = "GPIO_PIN_2";
                var wr2 = AddFwNode(FirmwareNodeType.GpioWrite, new Point(500, 540));
                wr2.Properties["port"] = "GPIOB"; wr2.Properties["pin"] = "GPIO_PIN_3";
                wr2.Properties["state"] = "pinState";

                // DIP D3(PA3) → LED3(PB4)
                var rd3 = AddFwNode(FirmwareNodeType.GpioRead, new Point(250, 640));
                rd3.Properties["port"] = "GPIOA"; rd3.Properties["pin"] = "GPIO_PIN_3";
                var wr3 = AddFwNode(FirmwareNodeType.GpioWrite, new Point(500, 640));
                wr3.Properties["port"] = "GPIOB"; wr3.Properties["pin"] = "GPIO_PIN_4";
                wr3.Properties["state"] = "pinState";

                var delay = AddFwNode(FirmwareNodeType.Delay, new Point(250, 740));

                ConnectFw(halInit, "완료", init, "실행");
                ConnectFw(init, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", rd0, "실행");
                ConnectFw(rd0, "완료", wr0, "실행");
                ConnectFw(wr0, "완료", rd1, "실행");
                ConnectFw(rd1, "완료", wr1, "실행");
                ConnectFw(wr1, "완료", rd2, "실행");
                ConnectFw(rd2, "완료", wr2, "실행");
                ConnectFw(wr2, "완료", rd3, "실행");
                ConnectFw(rd3, "완료", wr3, "실행");
                ConnectFw(wr3, "완료", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // PWM (LED_RGB, Buzzer, DC Motor, Servo)
            case "LED_RGB" or "BUZZER" or "MOTOR_DC" or "MOTOR_SERVO":
            {
                var init     = AddFwNode(FirmwareNodeType.TimerInit, new Point(50, 240));
                var wloop    = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 360));
                var timStart = AddFwNode(FirmwareNodeType.TimerStart, new Point(250, 340));
                var pwmDuty  = AddFwNode(FirmwareNodeType.PwmSetDuty, new Point(250, 440));
                var delay    = AddFwNode(FirmwareNodeType.Delay, new Point(250, 540));
                ConnectFw(halInit, "완료", init, "실행");
                ConnectFw(init, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", timStart, "실행");
                ConnectFw(timStart, "완료", pwmDuty, "실행");
                ConnectFw(pwmDuty, "완료", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // SSD1306 OLED: 전용 LCD 노드 사용 (I2C + LcdInit/LcdDrawString)
            case "SSD1306":
            {
                var i2cInit  = AddFwNode(FirmwareNodeType.I2cInit, new Point(50, 240));
                var lcdInit  = AddFwNode(FirmwareNodeType.LcdInit, new Point(50, 360));
                lcdInit.Properties["displayType"] = "SSD1306";
                lcdInit.Properties["interface"] = "I2C";
                lcdInit.Properties["resolution"] = "128x64";
                lcdInit.Properties["rotation"] = "0";

                var wloop    = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 500));
                var lcdClear = AddFwNode(FirmwareNodeType.LcdClear, new Point(280, 460));
                var draw1    = AddFwNode(FirmwareNodeType.LcdDrawString, new Point(280, 560));
                draw1.Properties["text"] = "Hello OLED!";
                draw1.Properties["x"] = "0";
                draw1.Properties["y"] = "0";
                draw1.Properties["fontSize"] = "1";
                draw1.Properties["textColor"] = "WHITE";
                draw1.Properties["bgColor"] = "BLACK";

                var draw2    = AddFwNode(FirmwareNodeType.LcdDrawString, new Point(280, 660));
                draw2.Properties["text"] = "Count: %d";
                draw2.Properties["x"] = "0";
                draw2.Properties["y"] = "16";
                draw2.Properties["fontSize"] = "1";
                draw2.Properties["textColor"] = "WHITE";
                draw2.Properties["bgColor"] = "BLACK";

                var delay    = AddFwNode(FirmwareNodeType.Delay, new Point(280, 760));
                delay.Properties["ms"] = "500";

                ConnectFw(halInit, "완료", i2cInit, "실행");
                ConnectFw(i2cInit, "완료", lcdInit, "실행");
                ConnectFw(lcdInit, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", lcdClear, "실행");
                ConnectFw(lcdClear, "완료", draw1, "실행");
                ConnectFw(draw1, "완료", draw2, "실행");
                ConnectFw(draw2, "완료", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // EEPROM 24C: I2C 메모리 쓰기/읽기 전용
            case "EEPROM_24C":
            {
                var init     = AddFwNode(FirmwareNodeType.I2cInit, new Point(50, 240));
                var wloop    = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 380));

                var memWrite = AddFwNode(FirmwareNodeType.I2cMemWrite, new Point(250, 360));
                memWrite.Properties["devAddr"] = "0x50";
                memWrite.Properties["memAddr"] = "0x00";
                memWrite.Properties["memAddrSize"] = "I2C_MEMADD_SIZE_8BIT";
                memWrite.Properties["size"] = "16";
                memWrite.Properties["timeout"] = "100";

                var delay1   = AddFwNode(FirmwareNodeType.Delay, new Point(250, 480));
                delay1.Properties["ms"] = "10";

                var memRead  = AddFwNode(FirmwareNodeType.I2cMemRead, new Point(250, 580));
                memRead.Properties["devAddr"] = "0x50";
                memRead.Properties["memAddr"] = "0x00";
                memRead.Properties["memAddrSize"] = "I2C_MEMADD_SIZE_8BIT";
                memRead.Properties["size"] = "16";
                memRead.Properties["timeout"] = "100";

                var delay2   = AddFwNode(FirmwareNodeType.Delay, new Point(250, 700));
                delay2.Properties["ms"] = "500";

                ConnectFw(halInit, "완료", init, "실행");
                ConnectFw(init, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", memWrite, "실행");
                ConnectFw(memWrite, "완료", delay1, "실행");
                ConnectFw(delay1, "완료", memRead, "실행");
                ConnectFw(memRead, "완료", delay2, "실행");
                ConnectFw(delay2, "완료", wloop, "반복");
                break;
            }
            // I2C 센서 (MPU6050) - 전용 드라이버 노드
            case "SENSOR_MPU6050":
            {
                var i2cInit  = AddFwNode(FirmwareNodeType.I2cInit, new Point(50, 240));
                var mpuInit  = AddFwNode(FirmwareNodeType.Mpu6050Init, new Point(50, 360));
                mpuInit.Properties["i2c"] = "hi2c1";
                mpuInit.Properties["devAddr"] = "0x68";
                mpuInit.Properties["accelRange"] = "AFS_SEL_2G";
                mpuInit.Properties["gyroRange"] = "FS_SEL_250";

                var wloop    = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 500));
                var mpuRead  = AddFwNode(FirmwareNodeType.Mpu6050Read, new Point(280, 460));
                mpuRead.Properties["i2c"] = "hi2c1";
                mpuRead.Properties["devAddr"] = "0x68";
                mpuRead.Properties["dataType"] = "All";
                mpuRead.Properties["accelVar"] = "accel";
                mpuRead.Properties["gyroVar"] = "gyro";

                var delay    = AddFwNode(FirmwareNodeType.Delay, new Point(280, 580));
                delay.Properties["delayMs"] = "100";

                ConnectFw(halInit, "완료", i2cInit, "실행");
                ConnectFw(i2cInit, "완료", mpuInit, "실행");
                ConnectFw(mpuInit, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", mpuRead, "실행");
                ConnectFw(mpuRead, "완료", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // TFT_ST7735: 전용 LCD 노드 사용 (SPI + LcdInit/LcdDrawString)
            case "TFT_ST7735":
            {
                var spiInit  = AddFwNode(FirmwareNodeType.SpiInit, new Point(50, 240));
                var lcdInit  = AddFwNode(FirmwareNodeType.LcdInit, new Point(50, 360));
                lcdInit.Properties["displayType"] = "ST7735";
                lcdInit.Properties["interface"] = "SPI";
                lcdInit.Properties["resolution"] = "128x160";
                lcdInit.Properties["rotation"] = "0";

                var wloop    = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 500));
                var fill     = AddFwNode(FirmwareNodeType.LcdFillScreen, new Point(280, 460));
                fill.Properties["color"] = "BLACK";

                var draw1    = AddFwNode(FirmwareNodeType.LcdDrawString, new Point(280, 560));
                draw1.Properties["text"] = "Hello TFT!";
                draw1.Properties["x"] = "10";
                draw1.Properties["y"] = "20";
                draw1.Properties["fontSize"] = "1";
                draw1.Properties["textColor"] = "WHITE";
                draw1.Properties["bgColor"] = "BLACK";

                var draw2    = AddFwNode(FirmwareNodeType.LcdDrawString, new Point(280, 660));
                draw2.Properties["text"] = "Frame: %d";
                draw2.Properties["x"] = "10";
                draw2.Properties["y"] = "40";
                draw2.Properties["fontSize"] = "2";
                draw2.Properties["textColor"] = "YELLOW";
                draw2.Properties["bgColor"] = "BLACK";

                var delay    = AddFwNode(FirmwareNodeType.Delay, new Point(280, 760));
                delay.Properties["ms"] = "500";

                ConnectFw(halInit, "완료", spiInit, "실행");
                ConnectFw(spiInit, "완료", lcdInit, "실행");
                ConnectFw(lcdInit, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", fill, "실행");
                ConnectFw(fill, "완료", draw1, "실행");
                ConnectFw(draw1, "완료", draw2, "실행");
                ConnectFw(draw2, "완료", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // SPI Flash (W25Q): 전용 Flash 쓰기/읽기/소거 노드
            case "FLASH_W25Q":
            {
                var spiInit    = AddFwNode(FirmwareNodeType.SpiInit, new Point(50, 240));
                var gpioInit   = AddFwNode(FirmwareNodeType.GpioInit, new Point(50, 340));
                var wloop      = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 480));

                var flashErase = AddFwNode(FirmwareNodeType.SpiFlashErase, new Point(280, 440));
                flashErase.Properties["sectorAddr"] = "0x000000";
                flashErase.Properties["eraseType"] = "Sector";

                var delay1     = AddFwNode(FirmwareNodeType.Delay, new Point(280, 560));
                delay1.Properties["ms"] = "10";

                var flashWrite = AddFwNode(FirmwareNodeType.SpiFlashWrite, new Point(280, 660));
                flashWrite.Properties["memAddr"] = "0x000000";
                flashWrite.Properties["size"] = "256";

                var delay2     = AddFwNode(FirmwareNodeType.Delay, new Point(280, 780));
                delay2.Properties["ms"] = "10";

                var flashRead  = AddFwNode(FirmwareNodeType.SpiFlashRead, new Point(280, 880));
                flashRead.Properties["memAddr"] = "0x000000";
                flashRead.Properties["size"] = "256";

                var delay3     = AddFwNode(FirmwareNodeType.Delay, new Point(280, 1000));
                delay3.Properties["ms"] = "500";

                ConnectFw(halInit, "완료", spiInit, "실행");
                ConnectFw(spiInit, "완료", gpioInit, "실행");
                ConnectFw(gpioInit, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", flashErase, "실행");
                ConnectFw(flashErase, "완료", delay1, "실행");
                ConnectFw(delay1, "완료", flashWrite, "실행");
                ConnectFw(flashWrite, "완료", delay2, "실행");
                ConnectFw(delay2, "완료", flashRead, "실행");
                ConnectFw(flashRead, "완료", delay3, "실행");
                ConnectFw(delay3, "완료", wloop, "반복");
                break;
            }
            // SD Card (FatFS): 파일 쓰기/읽기 전용
            case "SD_CARD":
            {
                var spiInit   = AddFwNode(FirmwareNodeType.SpiInit, new Point(50, 240));
                var gpioInit  = AddFwNode(FirmwareNodeType.GpioInit, new Point(50, 340));

                var sdMount   = AddFwNode(FirmwareNodeType.SdMount, new Point(50, 460));

                var wloop     = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 600));

                // 파일 열기 (쓰기)
                var fOpen1    = AddFwNode(FirmwareNodeType.SdFileOpen, new Point(280, 560));
                fOpen1.Properties["fileName"] = "log.txt";
                fOpen1.Properties["mode"] = "FA_WRITE | FA_OPEN_APPEND";

                // 파일 쓰기
                var fWrite    = AddFwNode(FirmwareNodeType.SdFileWrite, new Point(280, 680));
                fWrite.Properties["data"] = "Hello SD Card!\\n";

                // 파일 닫기
                var fClose1   = AddFwNode(FirmwareNodeType.SdFileClose, new Point(280, 800));

                // 딜레이
                var delay     = AddFwNode(FirmwareNodeType.Delay, new Point(280, 920));
                delay.Properties["ms"] = "1000";

                ConnectFw(halInit, "완료", spiInit, "실행");
                ConnectFw(spiInit, "완료", gpioInit, "실행");
                ConnectFw(gpioInit, "완료", sdMount, "실행");
                ConnectFw(sdMount, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", fOpen1, "실행");
                ConnectFw(fOpen1, "완료", fWrite, "실행");
                ConnectFw(fWrite, "완료", fClose1, "실행");
                ConnectFw(fClose1, "완료", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // DHT11 온습도 센서 - 전용 드라이버 노드
            case "SENSOR_DHT11":
            {
                var gpioInit = AddFwNode(FirmwareNodeType.GpioInit, new Point(50, 240));
                var wloop    = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 380));

                var dhtRead  = AddFwNode(FirmwareNodeType.DhtRead, new Point(280, 340));
                dhtRead.Properties["port"] = "GPIOA";
                dhtRead.Properties["pin"] = "GPIO_PIN_0";
                dhtRead.Properties["tempVar"] = "temperature";
                dhtRead.Properties["humiVar"] = "humidity";

                var delay    = AddFwNode(FirmwareNodeType.Delay, new Point(280, 480));
                delay.Properties["delayMs"] = "2000";

                ConnectFw(halInit, "완료", gpioInit, "실행");
                ConnectFw(gpioInit, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", dhtRead, "실행");
                ConnectFw(dhtRead, "완료", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // HC-SR04 초음파 거리 센서 - 전용 드라이버 노드
            case "SENSOR_HC_SR04":
            {
                var gpioInit = AddFwNode(FirmwareNodeType.GpioInit, new Point(50, 240));
                var wloop    = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 380));

                var usRead   = AddFwNode(FirmwareNodeType.UltrasonicMeasure, new Point(280, 340));
                usRead.Properties["trigPort"] = "GPIOA";
                usRead.Properties["trigPin"] = "GPIO_PIN_0";
                usRead.Properties["echoPort"] = "GPIOA";
                usRead.Properties["echoPin"] = "GPIO_PIN_1";
                usRead.Properties["distVar"] = "distance_cm";

                var delay    = AddFwNode(FirmwareNodeType.Delay, new Point(280, 480));
                delay.Properties["delayMs"] = "500";

                ConnectFw(halInit, "완료", gpioInit, "실행");
                ConnectFw(gpioInit, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", usRead, "실행");
                ConnectFw(usRead, "완료", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // ADC 센서 (Potentiometer, NTC, LM35) - 전용 드라이버 노드
            case "POTENTIOMETER" or "SENSOR_NTC_TEMP" or "SENSOR_LM35":
            {
                var adcInit    = AddFwNode(FirmwareNodeType.AdcInit, new Point(50, 240));
                var wloop      = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 380));

                var adcSensor  = AddFwNode(FirmwareNodeType.AdcSensorRead, new Point(280, 340));
                adcSensor.Properties["adc"] = "hadc1";
                adcSensor.Properties["channel"] = "ADC_CHANNEL_0";
                adcSensor.Properties["sensorType"] = id switch
                {
                    "SENSOR_NTC_TEMP" => "NTC_Thermistor",
                    "SENSOR_LM35"    => "LM35",
                    _                => "Potentiometer"
                };
                adcSensor.Properties["resultVar"] = "adcValue";

                var delay      = AddFwNode(FirmwareNodeType.Delay, new Point(280, 480));
                delay.Properties["delayMs"] = "200";

                ConnectFw(halInit, "완료", adcInit, "실행");
                ConnectFw(adcInit, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", adcSensor, "실행");
                ConnectFw(adcSensor, "완료", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // UART 통신 (UART_USB, Bluetooth)
            case "UART_USB" or "BLUETOOTH_HC05":
            {
                var init  = AddFwNode(FirmwareNodeType.UartInit, new Point(50, 240));
                var wloop = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 360));
                var uSend = AddFwNode(FirmwareNodeType.UartSend, new Point(250, 340));
                var uRecv = AddFwNode(FirmwareNodeType.UartReceive, new Point(250, 440));
                var delay = AddFwNode(FirmwareNodeType.Delay, new Point(250, 540));
                ConnectFw(halInit, "완료", init, "실행");
                ConnectFw(init, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", uSend, "실행");
                ConnectFw(uSend, "완료", uRecv, "실행");
                ConnectFw(uRecv, "완료", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            // 클럭
            case "XTAL" or "OSC_EXT" or "XTAL_32K":
            {
                var clkInit = AddFwNode(FirmwareNodeType.ClockInit, new Point(50, 240));
                var wloop   = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 360));
                var delay   = AddFwNode(FirmwareNodeType.Delay, new Point(250, 340));
                ConnectFw(halInit, "완료", clkInit, "실행");
                ConnectFw(clkInit, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
            default:
            {
                var init  = AddFwNode(FirmwareNodeType.GpioInit, new Point(50, 240));
                var wloop = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 360));
                var delay = AddFwNode(FirmwareNodeType.Delay, new Point(250, 340));
                ConnectFw(halInit, "완료", init, "실행");
                ConnectFw(init, "완료", wloop, "입력");
                ConnectFw(wloop, "본문", delay, "실행");
                ConnectFw(delay, "완료", wloop, "반복");
                break;
            }
        }
    }

    // ============================================================
    // === 예제 프로젝트: 에뮬레이터 그룹 (3개 - 9 에뮬레이터 전체 커버) ===
    // ============================================================

    /// <summary>에뮬레이터 예제 1: 시리얼 통신 (2개 에뮬레이터)</summary>
    [RelayCommand]
    private void LoadExEmuSerial()
    {
        if (!ShowExampleInfo(
            "시리얼 에뮬레이터",
            "STM32F030F4",
            "시리얼 모니터와 시리얼 플로터를 동시에 연결하여\nUART 데이터를 텍스트 로그와 실시간 그래프로 확인합니다.",
            "MCU: STM32F030F4 (최소형)\nUSART1: TX/RX\n시리얼 모니터: 텍스트 로그 표시\n시리얼 플로터: 실시간 그래프",
            "- 시리얼 모니터 사용법\n- 시리얼 플로터 그래프 표시\n- UART 송수신 에뮬레이션\n- ASCII/HEX 데이터 모드"))
            return;

        NewProject();

        // === HW 탭: MCU(USART1) + Serial Monitor + Serial Plotter ===
        AddSTM32Node("STM32F030F4", new Point(350, 200));
        var mcu = HardwareEditor.Nodes.OfType<STM32NodeViewModel>().First();
        mcu.AddPeripheral("USART", "USART1");
        AddPeripheralNode("EmuSerialMonitor", new Point(700, 120));
        var monitor = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        AddPeripheralNode("EmuSerialPlotter", new Point(700, 320));
        var plotter = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        // USART1 TX→Monitor RX, Monitor TX→USART1 RX (양방향)
        ConnectHw(mcu, "USART1_TX", monitor, "RX");
        ConnectHw(monitor, "TX", mcu, "USART1_RX");
        // USART1 TX→Plotter RX (데이터 그래프용)
        ConnectHw(mcu, "USART1_TX", plotter, "RX");

        // === 펌웨어 탭: UART 송수신 ===
        SelectedTabIndex = 1;
        var start    = AddFwNode(FirmwareNodeType.Start, new Point(50, 40));
        var halInit  = AddFwNode(FirmwareNodeType.HalInit, new Point(50, 140));
        var clkInit  = AddFwNode(FirmwareNodeType.ClockInit, new Point(50, 240));
        var uartInit = AddFwNode(FirmwareNodeType.UartInit, new Point(50, 340));
        var wloop    = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 460));
        var uSend    = AddFwNode(FirmwareNodeType.UartSend, new Point(250, 440));
        uSend.Properties["uart"] = "huart1"; uSend.Properties["data"] = "\"Hello Serial\\r\\n\"";
        var uRecv    = AddFwNode(FirmwareNodeType.UartReceive, new Point(250, 540));
        uRecv.Properties["uart"] = "huart1"; uRecv.Properties["bufferSize"] = 32;
        var delay    = AddFwNode(FirmwareNodeType.Delay, new Point(250, 640));
        delay.Properties["delayMs"] = 1000;

        ConnectFw(start, "시작", halInit, "실행");
        ConnectFw(halInit, "완료", clkInit, "실행");
        ConnectFw(clkInit, "완료", uartInit, "실행");
        ConnectFw(uartInit, "완료", wloop, "입력");
        ConnectFw(wloop, "본문", uSend, "실행");
        ConnectFw(uSend, "완료", uRecv, "실행");
        ConnectFw(uRecv, "완료", delay, "실행");
        ConnectFw(delay, "완료", wloop, "반복");

        Compile();
        SelectedTabIndex = 0;
        StatusText = "에뮬레이터 예제 1: 시리얼 통신 — Simulate 가능";
    }

    /// <summary>에뮬레이터 예제 2: CAN + USB (4개 에뮬레이터)</summary>
    [RelayCommand]
    private void LoadExEmuCanUsb()
    {
        if (!ShowExampleInfo(
            "CAN + USB 에뮬레이터",
            "STM32G431KB",
            "FDCAN 버스와 USB 통신을 에뮬레이터로 모니터링합니다.\nCAN 버스 모니터/디바이스, USB 호스트/디바이스 4종 에뮬레이터를 사용합니다.",
            "MCU: STM32G431KB\nFDCAN1: CAN TX/RX\nCAN 버스 모니터: 패킷 캡처\nCAN 디바이스: 노드 시뮬레이션\nUSB 디바이스: USB 에뮬레이션\nUSB 호스트: 호스트 에뮬레이션",
            "- FDCAN 버스 통신\n- CAN 메시지 ID/데이터 모니터링\n- USB 디바이스/호스트 에뮬레이션\n- 다중 에뮬레이터 동시 사용"))
            return;

        NewProject();

        // === HW 탭: MCU(FDCAN1) + CAN Bus + CAN Device + USB Device + USB Host ===
        AddSTM32Node("STM32G431KB", new Point(350, 250));
        var mcu = HardwareEditor.Nodes.OfType<STM32NodeViewModel>().First();
        mcu.AddPeripheral("FDCAN", "FDCAN1");
        AddPeripheralNode("EmuCANBus", new Point(700, 80));
        var canBus = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        AddPeripheralNode("EmuCANDevice", new Point(700, 230));
        var canDev = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        AddPeripheralNode("EmuUSBDevice", new Point(700, 380));
        var usbDev = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        AddPeripheralNode("EmuUSBHost", new Point(700, 520));
        var usbHost = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        // FDCAN1 → CAN Bus
        ConnectHw(mcu, "FDCAN1_TX", canBus, "CAN_RX");
        ConnectHw(canBus, "CAN_TX", mcu, "FDCAN1_RX");
        // FDCAN1 → CAN Device (공유 버스)
        ConnectHw(mcu, "FDCAN1_TX", canDev, "CAN_RX");

        // === 펌웨어 탭: CAN 초기화→필터→송수신 루프 ===
        SelectedTabIndex = 1;
        var start    = AddFwNode(FirmwareNodeType.Start, new Point(50, 40));
        var halInit  = AddFwNode(FirmwareNodeType.HalInit, new Point(50, 140));
        var clkInit  = AddFwNode(FirmwareNodeType.ClockInit, new Point(50, 240));
        var canInit  = AddFwNode(FirmwareNodeType.CanInit, new Point(50, 340));
        var canFilt  = AddFwNode(FirmwareNodeType.CanFilterConfig, new Point(300, 340));
        canFilt.Properties["can"] = "hfdcan1";
        var usbInit  = AddFwNode(FirmwareNodeType.UsbDeviceInit, new Point(50, 440));
        var wloop    = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 560));
        var canSend  = AddFwNode(FirmwareNodeType.CanSend, new Point(250, 540));
        canSend.Properties["can"] = "hfdcan1"; canSend.Properties["stdId"] = "0x321";
        canSend.Properties["dlc"] = "8";
        var canRecv  = AddFwNode(FirmwareNodeType.CanReceive, new Point(250, 640));
        canRecv.Properties["can"] = "hfdcan1"; canRecv.Properties["fifo"] = "CAN_RX_FIFO0";
        var usbSend  = AddFwNode(FirmwareNodeType.UsbSend, new Point(250, 740));
        usbSend.Properties["txData"] = "txData"; usbSend.Properties["len"] = "8";
        var delay    = AddFwNode(FirmwareNodeType.Delay, new Point(250, 840));
        delay.Properties["delayMs"] = 500;

        ConnectFw(start, "시작", halInit, "실행");
        ConnectFw(halInit, "완료", clkInit, "실행");
        ConnectFw(clkInit, "완료", canInit, "실행");
        ConnectFw(canInit, "완료", canFilt, "실행");
        ConnectFw(canFilt, "완료", usbInit, "실행");
        ConnectFw(usbInit, "완료", wloop, "입력");
        ConnectFw(wloop, "본문", canSend, "실행");
        ConnectFw(canSend, "완료", canRecv, "실행");
        ConnectFw(canRecv, "완료", usbSend, "실행");
        ConnectFw(usbSend, "완료", delay, "실행");
        ConnectFw(delay, "완료", wloop, "반복");

        Compile();
        SelectedTabIndex = 0;
        StatusText = "에뮬레이터 예제 2: CAN + USB — Simulate 가능";
    }

    /// <summary>에뮬레이터 예제 3: LAN/TCP/MQTT (3개 에뮬레이터)</summary>
    [RelayCommand]
    private void LoadExEmuLan()
    {
        if (!ShowExampleInfo(
            "LAN / TCP / MQTT 에뮬레이터",
            "STM32L072CZ",
            "SPI 기반 Ethernet 모듈을 통해 네트워크 통신을 에뮬레이션합니다.\nTCP 클라이언트와 MQTT 브로커 연결을 시뮬레이션합니다.",
            "MCU: STM32L072CZ (저전력)\nSPI1: Ethernet 연결\nUSART1: 디버그 출력\nEthernet: W5500 에뮬레이터\nTCP Client: TCP 소켓\nMQTT: IoT 프로토콜",
            "- SPI 기반 Ethernet 모듈\n- TCP 클라이언트 소켓 통신\n- MQTT Publish/Subscribe\n- 네트워크 프로토콜 에뮬레이션"))
            return;

        NewProject();

        // === HW 탭: MCU(SPI1+USART1) + Ethernet + TCP + MQTT ===
        AddSTM32Node("STM32L072CZ", new Point(350, 200));
        var mcu = HardwareEditor.Nodes.OfType<STM32NodeViewModel>().First();
        mcu.AddPeripheral("SPI", "SPI1");
        mcu.AddPeripheral("USART", "USART1");
        AddPeripheralNode("EmuEthernet", new Point(700, 80));
        var eth = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        AddPeripheralNode("EmuTCPClient", new Point(700, 280));
        var tcp = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        AddPeripheralNode("EmuMQTT", new Point(700, 460));
        var mqtt = HardwareEditor.Nodes.OfType<PeripheralNodeViewModel>().Last();
        // SPI1 → Ethernet (W5500)
        ConnectHw(mcu, "SPI1_SCK", eth, "SPI_SCK");
        ConnectHw(mcu, "SPI1_MOSI", eth, "SPI_MOSI");
        ConnectHw(eth, "SPI_MISO", mcu, "SPI1_MISO");
        ConnectHw(mcu, "PA0", eth, "SPI_CS");
        // Ethernet INT → MCU GPIO 입력
        SetMcuPinInput(mcu, "PA1");
        ConnectHw(eth, "INT", mcu, "PA1");

        // === 펌웨어 탭: SPI 초기화→이더넷 통신 ===
        SelectedTabIndex = 1;
        var start   = AddFwNode(FirmwareNodeType.Start, new Point(50, 40));
        var halInit = AddFwNode(FirmwareNodeType.HalInit, new Point(50, 140));
        var clkInit = AddFwNode(FirmwareNodeType.ClockInit, new Point(50, 240));
        var spiInit = AddFwNode(FirmwareNodeType.SpiInit, new Point(50, 340));
        var uartInit= AddFwNode(FirmwareNodeType.UartInit, new Point(250, 340));
        var wloop   = AddFwNode(FirmwareNodeType.WhileLoop, new Point(50, 480));
        // SPI 이더넷 송수신
        var sTxRx   = AddFwNode(FirmwareNodeType.SpiTransmitReceive, new Point(250, 460));
        sTxRx.Properties["spi"] = "hspi1";
        // UART 디버그 메시지
        var uSend   = AddFwNode(FirmwareNodeType.UartSend, new Point(250, 560));
        uSend.Properties["uart"] = "huart1"; uSend.Properties["data"] = "\"ETH OK\\r\\n\"";
        var delay   = AddFwNode(FirmwareNodeType.Delay, new Point(250, 660));
        delay.Properties["delayMs"] = 500;

        ConnectFw(start, "시작", halInit, "실행");
        ConnectFw(halInit, "완료", clkInit, "실행");
        ConnectFw(clkInit, "완료", spiInit, "실행");
        ConnectFw(spiInit, "완료", uartInit, "실행");
        ConnectFw(uartInit, "완료", wloop, "입력");
        ConnectFw(wloop, "본문", sTxRx, "실행");
        ConnectFw(sTxRx, "완료", uSend, "실행");
        ConnectFw(uSend, "완료", delay, "실행");
        ConnectFw(delay, "완료", wloop, "반복");

        Compile();
        SelectedTabIndex = 0;
        StatusText = "에뮬레이터 예제 3: LAN/TCP/MQTT — Simulate 가능";
    }
}

// === 컴포넌트 라이브러리 모델 ===

public class ComponentGroup
{
    public string Name { get; }
    public ObservableCollection<ComponentItem> Items { get; } = new();
    public bool IsExpanded { get; set; } = true;
    /// <summary>MCU에 따라 동적으로 추가된 그룹 여부</summary>
    public bool IsDynamic { get; set; }
    /// <summary>카테고리: "mcu", "internal", "external", "firmware"</summary>
    public string Category { get; set; } = "";

    public ComponentGroup(string name) => Name = name;
}

public class ComponentItem
{
    public string Id { get; }
    public string Name { get; }
    public string Description { get; }
    public string Type { get; } // "stm32" or "peripheral"
    public string Color { get; }

    public ComponentItem(string id, string name, string description, string type, string color)
    {
        Id = id; Name = name; Description = description; Type = type; Color = color;
    }
}
