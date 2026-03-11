using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using NodeSTM32.ViewModels;

namespace NodeSTM32.Simulation;

/// <summary>펌웨어 노드 그래프를 실행하는 시뮬레이션 엔진</summary>
public class SimulationEngine
{
    private readonly EditorViewModel _hwEditor;
    private readonly EditorViewModel _fwEditor;
    private readonly Action<string> _log;

    private DispatcherTimer? _timer;
    private CancellationTokenSource? _cts;
    private bool _running;
    private int _tickCount;

    // GPIO 핀 상태 (MCU 핀 이름 → 값)
    private readonly Dictionary<string, double> _pinState = new();
    // 변수 저장소
    private readonly Dictionary<string, double> _variables = new();
    // 주변기기 레지스터 (TIM1.CNT, USART1.BRR 등)
    private readonly Dictionary<string, double> _registers = new();

    // 하드웨어 연결 매핑 (MCU 출력 핀 → 주변기기 노드)
    private readonly Dictionary<string, List<(PeripheralNodeViewModel periph, string portName)>> _hwOutputMap = new();
    // 하드웨어 연결 매핑 (주변기기 출력 → MCU 입력 핀)
    private readonly Dictionary<string, List<(PeripheralNodeViewModel periph, string portName)>> _hwInputMap = new();

    public bool IsRunning => _running;

    /// <summary>GPIO 핀 상태 (읽기 전용 노출)</summary>
    public IReadOnlyDictionary<string, double> PinStates => _pinState;

    /// <summary>사용자 변수 (읽기 전용 노출)</summary>
    public IReadOnlyDictionary<string, double> Variables => _variables;

    /// <summary>주변기기 레지스터 (읽기 전용 노출)</summary>
    public IReadOnlyDictionary<string, double> Registers => _registers;

    /// <summary>현재 틱 카운터</summary>
    public int TickCount => _tickCount;

    private readonly Action? _onVariablesUpdated;

    public SimulationEngine(EditorViewModel hwEditor, EditorViewModel fwEditor, Action<string> log, Action? onVariablesUpdated = null)
    {
        _hwEditor = hwEditor;
        _fwEditor = fwEditor;
        _log = log;
        _onVariablesUpdated = onVariablesUpdated;
    }

    /// <summary>시뮬레이션 시작</summary>
    public void Start()
    {
        if (_running) return;
        _running = true;
        _tickCount = 0;

        _pinState.Clear();
        _variables.Clear();
        _registers.Clear();
        _hwOutputMap.Clear();
        _hwInputMap.Clear();

        BuildHardwareMap();
        ActivatePortSignals();
        RunInitSequence();

        _cts = new CancellationTokenSource();
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _timer.Tick += OnSimTick;
        _timer.Start();

        _log("[SIM] 시뮬레이션 시작");
    }

    /// <summary>시뮬레이션 중지</summary>
    public void Stop()
    {
        if (!_running) return;
        _running = false;

        _timer?.Stop();
        _timer = null;
        _cts?.Cancel();
        _cts = null;

        ResetPortSignals();
        _log("[SIM] 시뮬레이션 중지");
    }

    /// <summary>하드웨어 연결 맵 구축: MCU핀 ↔ 주변기기 포트</summary>
    private void BuildHardwareMap()
    {
        var stm32 = _hwEditor.Nodes.OfType<STM32NodeViewModel>().FirstOrDefault();
        if (stm32 == null) return;

        foreach (var conn in _hwEditor.Connections)
        {
            var srcNode = conn.Source.ParentNode;
            var tgtNode = conn.Target.ParentNode;

            // MCU 출력 → 주변기기 입력
            if (srcNode is STM32NodeViewModel && tgtNode is PeripheralNodeViewModel periph1)
            {
                var pinName = conn.Source.Title;
                if (!_hwOutputMap.ContainsKey(pinName))
                    _hwOutputMap[pinName] = new();
                _hwOutputMap[pinName].Add((periph1, conn.Target.Title));
                _pinState[pinName] = 0;
                _log($"  [HW] {pinName} → {periph1.Title}.{conn.Target.Title}");
            }

            // 주변기기 출력 → MCU 입력
            if (srcNode is PeripheralNodeViewModel periph2 && tgtNode is STM32NodeViewModel)
            {
                var pinName = conn.Target.Title;
                if (!_hwInputMap.ContainsKey(pinName))
                    _hwInputMap[pinName] = new();
                _hwInputMap[pinName].Add((periph2, conn.Source.Title));
                _pinState[pinName] = 0;
                _log($"  [HW] {periph2.Title}.{conn.Source.Title} → {pinName}");
            }
        }
    }

    /// <summary>시뮬레이션 시작 시 모든 포트를 활성 상태로 설정</summary>
    private void ActivatePortSignals()
    {
        foreach (var node in _hwEditor.Nodes)
        {
            foreach (var port in node.Input)
            {
                port.IsSimulationActive = true;
                port.SignalValue = 0; // LOW 초기값
            }
            foreach (var port in node.Output)
            {
                port.IsSimulationActive = true;
                port.SignalValue = 0;
            }
        }
    }

    /// <summary>시뮬레이션 중지 시 모든 포트 신호를 비활성화</summary>
    private void ResetPortSignals()
    {
        foreach (var node in _hwEditor.Nodes)
        {
            foreach (var port in node.Input)
            {
                port.SignalValue = -1;
                port.IsSimulationActive = false;
            }
            foreach (var port in node.Output)
            {
                port.SignalValue = -1;
                port.IsSimulationActive = false;
            }
        }
    }

    /// <summary>매 틱 끝에 GPIO 핀 상태를 포트 UI에 반영</summary>
    private void UpdateOutputPortSignals()
    {
        // STM32 노드의 출력 포트에 핀 상태 반영
        var stm32 = _hwEditor.Nodes.OfType<STM32NodeViewModel>().FirstOrDefault();
        if (stm32 == null) return;

        foreach (var port in stm32.Output)
        {
            if (_pinState.TryGetValue(port.Title, out var val))
                port.SignalValue = val;
        }

        // STM32 노드의 입력 포트에도 핀 상태 반영
        foreach (var port in stm32.Input)
        {
            if (_pinState.TryGetValue(port.Title, out var val))
                port.SignalValue = val;
        }

        // 주변기기의 포트도 연결 상태에 따라 반영
        foreach (var (pinName, mappings) in _hwOutputMap)
        {
            if (_pinState.TryGetValue(pinName, out var val))
            {
                foreach (var (periph, portName) in mappings)
                {
                    var targetPort = periph.Input.FirstOrDefault(p => p.Title == portName);
                    if (targetPort != null)
                        targetPort.SignalValue = val;
                }
            }
        }

        foreach (var (pinName, mappings) in _hwInputMap)
        {
            if (_pinState.TryGetValue(pinName, out var val))
            {
                foreach (var (periph, portName) in mappings)
                {
                    var srcPort = periph.Output.FirstOrDefault(p => p.Title == portName);
                    if (srcPort != null)
                        srcPort.SignalValue = val;
                }
            }
        }
    }

    /// <summary>펌웨어 노드의 Properties에서 GPIO 포트+핀으로 핀 이름 결정</summary>
    private string? ResolvePinName(FirmwareNodeViewModel node)
    {
        var port = node.Properties.Get<string>("port", "");
        var pin = node.Properties.Get<string>("pin", "");

        if (string.IsNullOrEmpty(port) || string.IsNullOrEmpty(pin))
            return null;

        // GPIOA + GPIO_PIN_0 → PA0
        var portLetter = port.Replace("GPIO", "");
        var pinNum = pin.Replace("GPIO_PIN_", "");
        return $"P{portLetter}{pinNum}";
    }

    /// <summary>펌웨어 초기화 시퀀스 실행 (Start → Init 노드들)</summary>
    private void RunInitSequence()
    {
        var startNode = _fwEditor.Nodes.OfType<FirmwareNodeViewModel>()
            .FirstOrDefault(n => n.FwType == FirmwareNodeType.Start);
        if (startNode == null)
        {
            _log("[SIM] Error: Start(main) 노드가 없습니다.");
            return;
        }

        _log("[SIM] === 초기화 시퀀스 ===");

        // Start → 연결된 Init 노드들을 순서대로 실행
        var current = FollowSignal(startNode, "시작");
        while (current != null)
        {
            if (current.FwType == FirmwareNodeType.WhileLoop)
            {
                _log("[SIM] while(1) 루프 진입 → 주기적 실행 시작");
                break; // while 루프는 타이머에서 처리
            }

            ExecuteInitNode(current);
            current = FollowSignal(current, "완료");
        }
    }

    /// <summary>타이머 틱: while(1) 루프 본문 실행</summary>
    private void OnSimTick(object? sender, EventArgs e)
    {
        if (!_running) return;
        _tickCount++;

        var whileNode = _fwEditor.Nodes.OfType<FirmwareNodeViewModel>()
            .FirstOrDefault(n => n.FwType == FirmwareNodeType.WhileLoop);
        if (whileNode == null) return;

        // while(1) → "본문" 출력 포트를 따라가면서 실행
        var current = FollowSignal(whileNode, "본문");
        int safetyLimit = 50; // 무한루프 방지
        while (current != null && safetyLimit-- > 0)
        {
            ExecuteRuntimeNode(current);
            current = FollowSignal(current, "완료");

            // WhileLoop의 "반복" 입력에 도달하면 루프 종료 (다음 틱에서 반복)
            if (current != null && current.FwType == FirmwareNodeType.WhileLoop)
                break;
        }

        // 매 틱 끝에 포트 신호 색상 업데이트
        UpdateOutputPortSignals();

        // 키패드 → FND 자동 업데이트
        UpdateKeypadDisplay();

        // FND 0~9 자동 카운터 (키패드 미연결 시)
        var hasKeypad = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>()
            .Any(p => p.PreviewType == "keypad");
        if (!hasKeypad) UpdateFndAutoCounter();

        // 주변기기 레지스터 런타임 업데이트
        UpdateTimerRegisters();
        UpdateAdcRegisters();
        UpdateUartRegisters();
        UpdateSpiRegisters();
        UpdateI2cRegisters();

        // 변수 모니터 갱신 콜백
        _onVariablesUpdated?.Invoke();
    }

    /// <summary>초기화 노드 실행</summary>
    private void ExecuteInitNode(FirmwareNodeViewModel node)
    {
        var typeName = node.FwType.ToString();
        _log($"  [INIT] {node.Title}");

        switch (node.FwType)
        {
            case FirmwareNodeType.HalInit:
                _log("    HAL_Init() 완료");
                break;
            case FirmwareNodeType.ClockInit:
                _log("    SystemClock_Config() 완료");
                break;
            case FirmwareNodeType.GpioInit:
                _log("    MX_GPIO_Init() 완료");
                break;
            case FirmwareNodeType.UartInit:
                InitUartRegisters(node);
                _log("    MX_USART_Init() 완료");
                break;
            case FirmwareNodeType.SpiInit:
                InitSpiRegisters(node);
                _log("    MX_SPI_Init() 완료");
                break;
            case FirmwareNodeType.I2cInit:
                InitI2cRegisters(node);
                _log("    MX_I2C_Init() 완료");
                break;
            case FirmwareNodeType.TimerInit:
                InitTimerRegisters(node);
                _log("    MX_TIM_Init() 완료");
                break;
            case FirmwareNodeType.AdcInit:
                InitAdcRegisters(node);
                _log("    MX_ADC_Init() 완료");
                break;
            case FirmwareNodeType.DacInit:
                InitDacRegisters(node);
                _log("    MX_DAC_Init() 완료");
                break;
            case FirmwareNodeType.CanInit:
                _log("    MX_CAN_Init() 완료");
                break;
            case FirmwareNodeType.DmaInit:
                _log("    MX_DMA_Init() 완료");
                break;
            case FirmwareNodeType.UsbDeviceInit:
                _log("    MX_USB_Init() 완료");
                break;
            // LCD 초기화 노드도 init 시퀀스에서 처리
            case FirmwareNodeType.LcdInit:
                SimLcdInit(node);
                break;

            // SD Card 마운트 (init 시퀀스에서 실행)
            case FirmwareNodeType.SdMount:
                SimSdMount(node);
                break;

            // 타이머/PWM 시작 (init 시퀀스에서도 실행 가능)
            case FirmwareNodeType.TimerStart:
                _log("    TIM_Start() 완료");
                break;
            case FirmwareNodeType.PwmSetDuty:
                SimPwmSetDuty(node);
                break;

            // MPU6050 초기화 (init 시퀀스에서 실행)
            case FirmwareNodeType.Mpu6050Init:
                SimMpu6050Init(node);
                break;

            default:
                _log($"    {typeName} 완료");
                break;
        }
    }

    /// <summary>런타임(while 루프) 노드 실행</summary>
    private void ExecuteRuntimeNode(FirmwareNodeViewModel node)
    {
        switch (node.FwType)
        {
            case FirmwareNodeType.GpioToggle:
                SimGpioToggle(node);
                break;
            case FirmwareNodeType.GpioWrite:
                SimGpioWrite(node);
                break;
            case FirmwareNodeType.GpioRead:
                SimGpioRead(node);
                break;
            case FirmwareNodeType.AdcRead:
                SimAdcRead(node);
                break;
            case FirmwareNodeType.UartSend:
                SimUartSend(node);
                break;
            case FirmwareNodeType.UartReceive:
                SimUartReceive(node);
                break;
            case FirmwareNodeType.I2cWrite:
                SimI2cWrite(node);
                break;
            case FirmwareNodeType.I2cRead:
                SimI2cRead(node);
                break;
            case FirmwareNodeType.I2cMemWrite:
                SimI2cMemWrite(node);
                break;
            case FirmwareNodeType.I2cMemRead:
                SimI2cMemRead(node);
                break;
            case FirmwareNodeType.SpiTransmit:
                SimSpiTransmit(node);
                break;
            case FirmwareNodeType.SpiReceive:
                SimSpiReceive(node);
                break;
            case FirmwareNodeType.SpiFlashWrite:
                SimSpiFlashWrite(node);
                break;
            case FirmwareNodeType.SpiFlashRead:
                SimSpiFlashRead(node);
                break;
            case FirmwareNodeType.SpiFlashErase:
                SimSpiFlashErase(node);
                break;
            case FirmwareNodeType.PwmSetDuty:
                SimPwmSetDuty(node);
                break;
            case FirmwareNodeType.TimerStart:
            case FirmwareNodeType.TimerStop:
                break; // 타이머 단순 로그
            case FirmwareNodeType.Delay:
                break; // 시뮬레이션에서는 타이머 간격으로 대체
            case FirmwareNodeType.IfCondition:
                // 조건 분기 처리는 간단히 True 경로로
                break;
            case FirmwareNodeType.CanSend:
                SimCanSend(node);
                break;
            case FirmwareNodeType.UsbSend:
                SimUsbSend(node);
                break;

            // === LCD/Display ===
            case FirmwareNodeType.LcdInit:
                SimLcdInit(node);
                break;
            case FirmwareNodeType.LcdClear:
                SimLcdClear(node);
                break;
            case FirmwareNodeType.LcdPrint:
                SimLcdPrint(node);
                break;
            case FirmwareNodeType.LcdSetCursor:
                SimLcdSetCursor(node);
                break;
            case FirmwareNodeType.LcdDrawString:
                SimLcdDrawString(node);
                break;
            case FirmwareNodeType.LcdFillScreen:
                SimLcdFillScreen(node);
                break;

            // === 7-Segment (FND) ===
            case FirmwareNodeType.FndDisplay:
                SimFndDisplay(node);
                break;

            // === 스텝 모터 ===
            case FirmwareNodeType.StepperStep:
                SimStepperStep(node);
                break;

            // === SD Card (FatFS) ===
            case FirmwareNodeType.SdMount:
                SimSdMount(node);
                break;
            case FirmwareNodeType.SdFileOpen:
                SimSdFileOpen(node);
                break;
            case FirmwareNodeType.SdFileWrite:
                SimSdFileWrite(node);
                break;
            case FirmwareNodeType.SdFileRead:
                SimSdFileRead(node);
                break;
            case FirmwareNodeType.SdFileClose:
                // 파일 닫기는 로그만
                _log("[SIM] f_close()");
                break;

            // === 센서 드라이버 ===
            case FirmwareNodeType.DhtRead:
                SimDhtRead(node);
                break;
            case FirmwareNodeType.UltrasonicMeasure:
                SimUltrasonicMeasure(node);
                break;
            case FirmwareNodeType.Mpu6050Read:
                SimMpu6050Read(node);
                break;
            case FirmwareNodeType.AdcSensorRead:
                SimAdcSensorRead(node);
                break;

            default:
                break;
        }
    }

    // ===== GPIO 시뮬레이션 =====

    private void SimGpioToggle(FirmwareNodeViewModel node)
    {
        var pinName = ResolvePinName(node);

        if (pinName != null && _hwOutputMap.ContainsKey(pinName))
        {
            // 핀 특정 토글
            var val = _pinState.GetValueOrDefault(pinName, 0);
            val = val > 0 ? 0 : 1;
            _pinState[pinName] = val;

            foreach (var (periph, portName) in _hwOutputMap[pinName])
                UpdatePeripheralFromGpio(periph, val);
        }
        else
        {
            // 핀 미지정 → 모든 GPIO Output 핀 토글 (하위 호환)
            foreach (var (pn, mappings) in _hwOutputMap)
            {
                if (!pn.StartsWith("P")) continue;
                if (pn.Contains("_")) continue;

                var val = _pinState.GetValueOrDefault(pn, 0);
                val = val > 0 ? 0 : 1;
                _pinState[pn] = val;

                foreach (var (periph, portName) in mappings)
                    UpdatePeripheralFromGpio(periph, val);
            }
        }
    }

    private void SimGpioWrite(FirmwareNodeViewModel node)
    {
        var pinName = ResolvePinName(node);
        var stateStr = node.Properties.Get<string>("state", "GPIO_PIN_SET") ?? "GPIO_PIN_SET";

        // state 결정: pinState 변수 참조 or 고정값
        double writeVal;
        if (stateStr == "pinState")
        {
            // 스위치 상태 패스스루 — 입력에서 읽은 값 사용
            writeVal = _variables.GetValueOrDefault("pinState", 0);
        }
        else
        {
            writeVal = stateStr.Contains("SET") || stateStr == "1" ? 1.0 : 0.0;
        }

        if (pinName != null && _hwOutputMap.ContainsKey(pinName))
        {
            // 핀 특정 쓰기
            _pinState[pinName] = writeVal;
            foreach (var (periph, portName) in _hwOutputMap[pinName])
                UpdatePeripheralFromGpio(periph, writeVal);
        }
        else
        {
            // 핀 미지정 → 모든 GPIO 출력 핀 (하위 호환)
            foreach (var (pn, mappings) in _hwOutputMap)
            {
                if (!pn.StartsWith("P")) continue;
                if (pn.Contains("_")) continue;

                _pinState[pn] = writeVal;
                foreach (var (periph, portName) in mappings)
                    UpdatePeripheralFromGpio(periph, writeVal);
            }
        }
    }

    private void SimGpioRead(FirmwareNodeViewModel node)
    {
        var pinName = ResolvePinName(node);

        if (pinName != null && _hwInputMap.ContainsKey(pinName))
        {
            // 핀 특정 읽기: 연결된 주변기기에서 값 읽기
            foreach (var (periph, portName) in _hwInputMap[pinName])
            {
                double readVal = 0;
                switch (periph.PreviewType)
                {
                    case "switch":
                        // 사용자가 설정한 SwitchState 사용 (자동 토글 제거!)
                        readVal = periph.SwitchState ? 1.0 : 0.0;
                        break;
                    case "dip_switch":
                        // DIP 스위치: 포트 이름(D0~D3)에 따라 개별 비트 읽기
                        readVal = portName switch
                        {
                            "D0" => periph.DipBit0 ? 1.0 : 0.0,
                            "D1" => periph.DipBit1 ? 1.0 : 0.0,
                            "D2" => periph.DipBit2 ? 1.0 : 0.0,
                            "D3" => periph.DipBit3 ? 1.0 : 0.0,
                            _ => 0.0
                        };
                        break;
                    case "keypad":
                        // 키패드: 컬럼 출력(C1~C4)에서 눌린 키의 열 매칭
                        {
                            int colIdx = portName switch
                            {
                                "C1" => 0, "C2" => 1, "C3" => 2, "C4" => 3, _ => -1
                            };
                            // 눌린 키의 열과 이 포트의 열이 일치하면 HIGH
                            readVal = (periph.KeypadRow >= 0 && colIdx == periph.KeypadCol) ? 1.0 : 0.0;
                        }
                        break;
                    case "sensor":
                        if (periph.IsUserInputMode)
                            readVal = periph.UserTemperature > 30 ? 1.0 : 0.0;
                        else
                            SimulateSensorReading(periph);
                        break;
                }
                _pinState[pinName] = readVal;
                _variables["pinState"] = readVal;
            }
        }
        else
        {
            // 핀 미지정 → 모든 주변기기에서 읽기 (하위 호환)
            var peripherals = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>();
            foreach (var p in peripherals)
            {
                switch (p.PreviewType)
                {
                    case "switch":
                        // 사용자가 설정한 SwitchState만 사용 (자동 토글 완전 제거)
                        _variables["pinState"] = p.SwitchState ? 1.0 : 0.0;
                        break;
                    case "keypad":
                        // 키패드: 눌린 키 정보를 변수로 저장
                        _variables["keypadKey"] = p.KeypadPressedKey.Length > 0 ? p.KeypadPressedKey[0] : 0;
                        _variables["keypadRow"] = p.KeypadRow;
                        _variables["keypadCol"] = p.KeypadCol;
                        // 연결된 컬럼 핀 상태 업데이트
                        foreach (var (pinN, mappings) in _hwInputMap)
                        {
                            foreach (var (periph, pName) in mappings)
                            {
                                if (periph != p) continue;
                                int colIdx = pName switch
                                {
                                    "C1" => 0, "C2" => 1, "C3" => 2, "C4" => 3, _ => -1
                                };
                                var kVal = (p.KeypadRow >= 0 && colIdx == p.KeypadCol) ? 1.0 : 0.0;
                                _pinState[pinN] = kVal;
                            }
                        }
                        break;
                    case "dip_switch":
                        // DIP 스위치: 4비트 값 + 개별 비트를 모두 변수로 저장
                        _variables["dipValue"] = p.DipValue;
                        _variables["dipBit0"] = p.DipBit0 ? 1.0 : 0.0;
                        _variables["dipBit1"] = p.DipBit1 ? 1.0 : 0.0;
                        _variables["dipBit2"] = p.DipBit2 ? 1.0 : 0.0;
                        _variables["dipBit3"] = p.DipBit3 ? 1.0 : 0.0;
                        // _hwInputMap에서 이 DIP 스위치에 연결된 모든 핀 상태 업데이트
                        foreach (var (pinN, mappings) in _hwInputMap)
                        {
                            foreach (var (periph, pName) in mappings)
                            {
                                if (periph != p) continue;
                                var bitVal = pName switch
                                {
                                    "D0" => p.DipBit0 ? 1.0 : 0.0,
                                    "D1" => p.DipBit1 ? 1.0 : 0.0,
                                    "D2" => p.DipBit2 ? 1.0 : 0.0,
                                    "D3" => p.DipBit3 ? 1.0 : 0.0,
                                    _ => 0.0
                                };
                                _pinState[pinN] = bitVal;
                            }
                        }
                        break;
                    case "sensor":
                        if (p.IsUserInputMode)
                            p.SensorValue = $"{p.UserTemperature:F1}";
                        else
                            SimulateSensorReading(p);
                        break;
                }
            }
        }
    }

    // ===== ADC 시뮬레이션 =====

    private void SimAdcRead(FirmwareNodeViewModel node)
    {
        // ADC 레지스터 업데이트
        var adcHandle = node.Properties.Get<string>("adc", "hadc1") ?? "hadc1";
        var adcNum = adcHandle.Replace("hadc", "");
        var adcInst = $"ADC{adcNum}";

        var peripherals = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>();
        int chIdx = 0;
        foreach (var p in peripherals)
        {
            if (p.PreviewType == "potentiometer")
            {
                // 가변저항: 사용자가 설정한 UserAnalogValue 직접 사용
                p.SensorValue = $"{p.UserAnalogValue:F0}";
                _variables["adcValue"] = p.UserAnalogValue;
                _variables[$"adcBuffer[{chIdx}]"] = p.UserAnalogValue;
                chIdx++;
            }
            else if (p.PreviewType == "sensor")
            {
                double sensorVal;
                if (p.IsUserInputMode)
                {
                    p.SensorValue = $"{p.UserTemperature:F1}";
                    // 온도를 ADC 값으로 변환 (0~100°C → 0~4095)
                    sensorVal = Math.Clamp(p.UserTemperature / 100.0 * 4095.0, 0, 4095);
                }
                else
                {
                    SimulateSensorReading(p);
                    sensorVal = double.TryParse(p.SensorValue, out var sv) ? sv : 0;
                }
                _variables[$"adcBuffer[{chIdx}]"] = sensorVal;
                chIdx++;
            }
        }

        // ADC DR에 마지막 읽은 값 반영, SR에 EOC 플래그
        var lastAdcVal = _variables.GetValueOrDefault("adcValue", 0);
        if (_registers.ContainsKey($"{adcInst}.DR"))
        {
            _registers[$"{adcInst}.DR"] = lastAdcVal;
            _registers[$"{adcInst}.SR"] = 0x0002; // EOC=1
        }
    }

    // ===== UART 시뮬레이션 =====

    private void SimUartSend(FirmwareNodeViewModel node)
    {
        // 펌웨어 노드의 data 프로퍼티에서 전송 포맷 추출
        var dataFmt = node.Properties.Get<string>("data", "") ?? "";

        // printf 포맷 문자열 처리: "%d,%d\r\n", adcBuffer[0], adcBuffer[1] 등
        var formattedMsg = FormatUartMessage(dataFmt);

        // USART DR 레지스터에 마지막 전송 바이트 반영
        var uartHandle = node.Properties.Get<string>("uart", "huart1") ?? "huart1";
        var uartNum = uartHandle.Replace("huart", "");
        var uartInst = $"USART{uartNum}";
        if (!string.IsNullOrEmpty(formattedMsg) && formattedMsg.Length > 0)
            _registers[$"{uartInst}.DR"] = (byte)formattedMsg[^1];
        _registers[$"{uartInst}.SR"] = 0x00C0; // TXE=1, TC=1

        var emulators = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>()
            .Where(p => p.PreviewType.StartsWith("emu_"));

        foreach (var emu in emulators)
        {
            if (emu.PreviewType == "emu_serial")
            {
                emu.EmuConnectionState = "Connected";
                var msg = string.IsNullOrEmpty(formattedMsg)
                    ? $"[{_tickCount:D4}] Hello STM32! Tick={_tickCount}\n"
                    : formattedMsg + "\n";
                emu.EmuLog = (emu.EmuLog.Length > 500 ? emu.EmuLog[^300..] : emu.EmuLog) + msg;
            }
            else if (emu.PreviewType == "emu_plotter")
            {
                emu.EmuConnectionState = "Connected";
                // 플로터에 포맷된 데이터 라인 전달 → 그래프 업데이트
                if (!string.IsNullOrEmpty(formattedMsg))
                    emu.FeedPlotterLine(formattedMsg);
                else
                {
                    // 데이터 포맷 없으면 기본 adcValue 전달
                    var adcVal = _variables.GetValueOrDefault("adcValue", 0);
                    emu.FeedPlotterLine($"{adcVal:F0}");
                }
            }
        }
    }

    /// <summary>printf 스타일 포맷 문자열을 실제 값으로 치환</summary>
    private string FormatUartMessage(string dataFmt)
    {
        if (string.IsNullOrEmpty(dataFmt)) return "";

        // "format", arg1, arg2 형태 파싱
        // 예: "\"%d,%d\\r\\n\", adcBuffer[0], adcBuffer[1]"
        var parts = SplitFormatArgs(dataFmt);
        if (parts.Count == 0) return dataFmt;

        var fmt = parts[0].Trim().Trim('"');
        // 이스케이프 시퀀스 처리
        fmt = fmt.Replace("\\r\\n", "").Replace("\\r", "").Replace("\\n", "").Replace("\\t", "\t");

        // %d, %f, %s 치환
        var result = fmt;
        for (int i = 1; i < parts.Count; i++)
        {
            var argName = parts[i].Trim();
            var val = ResolveVariable(argName);

            // 첫 번째 %d 또는 %f를 치환
            if (result.Contains("%d"))
                result = ReplaceFirst(result, "%d", $"{val:F0}");
            else if (result.Contains("%f"))
                result = ReplaceFirst(result, "%f", $"{val:F2}");
            else if (result.Contains("%s"))
                result = ReplaceFirst(result, "%s", $"{val:F0}");
        }

        return result;
    }

    private List<string> SplitFormatArgs(string input)
    {
        var result = new List<string>();
        int depth = 0;
        int start = 0;
        bool inQuote = false;

        for (int i = 0; i < input.Length; i++)
        {
            var ch = input[i];
            if (ch == '"' && (i == 0 || input[i - 1] != '\\')) inQuote = !inQuote;
            if (!inQuote)
            {
                if (ch == '(' || ch == '[') depth++;
                else if (ch == ')' || ch == ']') depth--;
                else if (ch == ',' && depth == 0)
                {
                    result.Add(input[start..i]);
                    start = i + 1;
                }
            }
        }
        if (start < input.Length)
            result.Add(input[start..]);
        return result;
    }

    private double ResolveVariable(string name)
    {
        name = name.Trim();
        if (_variables.TryGetValue(name, out var val)) return val;
        if (double.TryParse(name, out var literal)) return literal;
        // adcBuffer[0] 형태
        if (name.StartsWith("adcBuffer"))
        {
            if (_variables.TryGetValue(name, out var bufVal)) return bufVal;
        }
        return _variables.GetValueOrDefault("adcValue", 0);
    }

    private static string ReplaceFirst(string text, string search, string replace)
    {
        var idx = text.IndexOf(search, StringComparison.Ordinal);
        if (idx < 0) return text;
        return text[..idx] + replace + text[(idx + search.Length)..];
    }

    private void SimUartReceive(FirmwareNodeViewModel node)
    {
        // UART 수신 시뮬레이션
        var emulators = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>()
            .Where(p => p.PreviewType == "emu_serial");

        foreach (var emu in emulators)
        {
            emu.EmuConnectionState = "Connected";
            emu.EmuLog = (emu.EmuLog.Length > 500 ? emu.EmuLog[^300..] : emu.EmuLog)
                + $"[RX] Data received\n";
        }
    }

    // ===== I2C 시뮬레이션 =====

    private void SimI2cWrite(FirmwareNodeViewModel node)
    {
        // I2C 레지스터 업데이트: DR에 마지막 전송 바이트, SR1에 BTF
        var i2cHandle = node.Properties.Get<string>("i2c", "hi2c1") ?? "hi2c1";
        var i2cNum = i2cHandle.Replace("hi2c", "");
        var i2cInst = $"I2C{i2cNum}";
        if (_registers.ContainsKey($"{i2cInst}.DR"))
        {
            _registers[$"{i2cInst}.DR"] = _tickCount & 0xFF;
            _registers[$"{i2cInst}.SR1"] = 0x0004; // BTF=1
        }

        var peripherals = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>();
        foreach (var p in peripherals)
        {
            if (p.PreviewType == "display")
            {
                p.DisplayLine1 = $"Tick: {_tickCount}";
                p.DisplayLine2 = $"T={DateTime.Now:HH:mm:ss}";
            }
            else if (p.PreviewType == "memory")
            {
                SimEepromWrite(p, node);
            }
        }
    }

    private void SimI2cRead(FirmwareNodeViewModel node)
    {
        var peripherals = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>();
        foreach (var p in peripherals)
        {
            if (p.PreviewType == "sensor")
            {
                if (p.IsUserInputMode)
                    p.SensorValue = $"{p.UserTemperature:F1}";
                else
                    SimulateSensorReading(p);
            }
            else if (p.PreviewType == "memory")
            {
                SimEepromRead(p, node);
            }
        }
    }

    /// <summary>EEPROM 쓰기 시뮬레이션: 순차적 주소에 데이터 쓰기</summary>
    private void SimEepromWrite(PeripheralNodeViewModel eeprom, FirmwareNodeViewModel node)
    {
        if (eeprom.FlashMemory.Length == 0) return;

        // 매 틱마다 16바이트씩 순차 쓰기 시뮬레이션
        var addr = (_tickCount * 16) % eeprom.FlashMemory.Length;
        var data = new byte[16];
        for (int i = 0; i < 16; i++)
            data[i] = (byte)((_tickCount + i) & 0xFF);

        eeprom.WriteEepromMemory(addr, data);
        _log($"[SIM] EEPROM Write: addr=0x{addr:X4}, {data.Length} bytes");
    }

    /// <summary>EEPROM 읽기 시뮬레이션: 순차적 주소에서 데이터 읽기</summary>
    private void SimEepromRead(PeripheralNodeViewModel eeprom, FirmwareNodeViewModel node)
    {
        if (eeprom.FlashMemory.Length == 0) return;

        var addr = (_tickCount * 16) % eeprom.FlashMemory.Length;
        var data = eeprom.ReadEepromMemory(addr, 16);
        _log($"[SIM] EEPROM Read: addr=0x{addr:X4}, data={string.Join(" ", data.Select(b => b.ToString("X2")))}");
    }

    /// <summary>I2C 메모리 쓰기 시뮬레이션 (I2cMemWrite 노드 전용)</summary>
    private void SimI2cMemWrite(FirmwareNodeViewModel node)
    {
        var devAddr = node.Properties.Get<string>("devAddr", "0x50") ?? "0x50";
        var memAddrStr = node.Properties.Get<string>("memAddr", "0x00") ?? "0x00";
        var sizeStr = node.Properties.Get<string>("size", "1") ?? "1";
        if (!int.TryParse(sizeStr, out var size)) size = 1;

        // 메모리 주소 파싱
        int memAddr = 0;
        if (memAddrStr.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            int.TryParse(memAddrStr[2..], System.Globalization.NumberStyles.HexNumber, null, out memAddr);
        else
            int.TryParse(memAddrStr, out memAddr);

        // I2C 레지스터 업데이트
        var i2cHandle = node.Properties.Get<string>("i2c", "hi2c1") ?? "hi2c1";
        var i2cNum = i2cHandle.Replace("hi2c", "");
        var i2cInst = $"I2C{i2cNum}";
        if (_registers.ContainsKey($"{i2cInst}.DR"))
        {
            _registers[$"{i2cInst}.DR"] = _tickCount & 0xFF;
            _registers[$"{i2cInst}.SR1"] = 0x0004;
        }

        // EEPROM 주변기기에 실제 메모리 쓰기
        var peripherals = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>();
        foreach (var p in peripherals)
        {
            if (p.PreviewType == "memory")
            {
                var cid = p.ComponentId.ToLower();
                if (cid.Contains("eeprom") || cid.Contains("24c"))
                {
                    if (p.FlashMemory.Length == 0) continue;
                    var data = new byte[Math.Min(size, 16)];
                    for (int i = 0; i < data.Length; i++)
                        data[i] = (byte)((_tickCount + i) & 0xFF);
                    var writeAddr = memAddr % p.FlashMemory.Length;
                    p.WriteEepromMemory(writeAddr, data);
                    _log($"[SIM] I2C_Mem_Write: dev={devAddr}, addr=0x{writeAddr:X4}, {data.Length} bytes");
                }
            }
        }
    }

    /// <summary>I2C 메모리 읽기 시뮬레이션 (I2cMemRead 노드 전용)</summary>
    private void SimI2cMemRead(FirmwareNodeViewModel node)
    {
        var devAddr = node.Properties.Get<string>("devAddr", "0x50") ?? "0x50";
        var memAddrStr = node.Properties.Get<string>("memAddr", "0x00") ?? "0x00";
        var sizeStr = node.Properties.Get<string>("size", "1") ?? "1";
        if (!int.TryParse(sizeStr, out var size)) size = 1;

        int memAddr = 0;
        if (memAddrStr.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            int.TryParse(memAddrStr[2..], System.Globalization.NumberStyles.HexNumber, null, out memAddr);
        else
            int.TryParse(memAddrStr, out memAddr);

        // I2C 레지스터 업데이트
        var i2cHandle = node.Properties.Get<string>("i2c", "hi2c1") ?? "hi2c1";
        var i2cNum = i2cHandle.Replace("hi2c", "");
        var i2cInst = $"I2C{i2cNum}";
        if (_registers.ContainsKey($"{i2cInst}.DR"))
        {
            _registers[$"{i2cInst}.SR1"] = 0x0004;
        }

        var peripherals = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>();
        foreach (var p in peripherals)
        {
            if (p.PreviewType == "memory")
            {
                var cid = p.ComponentId.ToLower();
                if (cid.Contains("eeprom") || cid.Contains("24c"))
                {
                    if (p.FlashMemory.Length == 0) continue;
                    var readAddr = memAddr % p.FlashMemory.Length;
                    var data = p.ReadEepromMemory(readAddr, Math.Min(size, 16));
                    _log($"[SIM] I2C_Mem_Read: dev={devAddr}, addr=0x{readAddr:X4}, data={string.Join(" ", data.Select(b => b.ToString("X2")))}");
                }
            }
        }
    }

    // ===== SPI 시뮬레이션 =====

    private void SimSpiTransmit(FirmwareNodeViewModel node)
    {
        // SPI 레지스터 업데이트
        var spiHandle = node.Properties.Get<string>("spi", "hspi1") ?? "hspi1";
        var spiNum = spiHandle.Replace("hspi", "");
        var spiInst = $"SPI{spiNum}";
        if (_registers.ContainsKey($"{spiInst}.DR"))
        {
            _registers[$"{spiInst}.DR"] = _tickCount & 0xFF;
            _registers[$"{spiInst}.SR"] = 0x0003; // TXE=1, RXNE=1
        }

        var peripherals = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>();
        foreach (var p in peripherals)
        {
            if (p.PreviewType == "display")
            {
                p.DisplayLine1 = $"SPI Display";
                p.DisplayLine2 = $"Frame: {_tickCount}";
            }
            else if (p.PreviewType == "memory")
            {
                var usage = (_tickCount * 32) % 4096;
                p.MemoryUsage = $"{usage} / 16384 KB";
            }
        }
    }

    private void SimSpiReceive(FirmwareNodeViewModel node)
    {
        SimSpiTransmit(node); // 유사 처리
    }

    // ===== SPI Flash (W25Q) 시뮬레이션 =====

    /// <summary>주소 문자열 파싱 헬퍼 (0x... or decimal)</summary>
    private int ParseHexOrDec(string s)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            int.TryParse(s[2..], System.Globalization.NumberStyles.HexNumber, null, out var v);
            return v;
        }
        int.TryParse(s, out var d);
        return d;
    }

    /// <summary>W25Q Flash 주변기기 찾기</summary>
    private PeripheralNodeViewModel? FindFlashPeripheral()
    {
        return _hwEditor.Nodes.OfType<PeripheralNodeViewModel>()
            .FirstOrDefault(p => p.PreviewType == "memory"
                && (p.ComponentId.ToLower().Contains("w25q") || p.ComponentId.ToLower().Contains("flash")));
    }

    /// <summary>SPI Flash 쓰기 시뮬레이션</summary>
    private void SimSpiFlashWrite(FirmwareNodeViewModel node)
    {
        var memAddrStr = node.Properties.Get<string>("memAddr", "0x000000") ?? "0x000000";
        var sizeStr = node.Properties.Get<string>("size", "256") ?? "256";
        if (!int.TryParse(sizeStr, out var size)) size = 256;
        var memAddr = ParseHexOrDec(memAddrStr);

        // SPI 레지스터 업데이트
        var spiHandle = node.Properties.Get<string>("spi", "hspi1") ?? "hspi1";
        var spiNum = spiHandle.Replace("hspi", "");
        var spiInst = $"SPI{spiNum}";
        if (_registers.ContainsKey($"{spiInst}.DR"))
        {
            _registers[$"{spiInst}.DR"] = _tickCount & 0xFF;
            _registers[$"{spiInst}.SR"] = 0x0003;
        }

        var flash = FindFlashPeripheral();
        if (flash != null && flash.FlashMemory.Length > 0)
        {
            var writeSize = Math.Min(size, 256); // W25Q page size = 256 bytes
            var data = new byte[writeSize];
            for (int i = 0; i < writeSize; i++)
                data[i] = (byte)((_tickCount + i) & 0xFF);
            var writeAddr = memAddr % flash.FlashMemory.Length;
            flash.WriteFlashMemory(writeAddr, data);
            _log($"[SIM] W25Q Write: addr=0x{writeAddr:X6}, {writeSize} bytes");
        }
    }

    /// <summary>SPI Flash 읽기 시뮬레이션</summary>
    private void SimSpiFlashRead(FirmwareNodeViewModel node)
    {
        var memAddrStr = node.Properties.Get<string>("memAddr", "0x000000") ?? "0x000000";
        var sizeStr = node.Properties.Get<string>("size", "256") ?? "256";
        if (!int.TryParse(sizeStr, out var size)) size = 256;
        var memAddr = ParseHexOrDec(memAddrStr);

        var flash = FindFlashPeripheral();
        if (flash != null && flash.FlashMemory.Length > 0)
        {
            var readAddr = memAddr % flash.FlashMemory.Length;
            var readSize = Math.Min(size, flash.FlashMemory.Length - readAddr);
            var data = new byte[readSize];
            Array.Copy(flash.FlashMemory, readAddr, data, 0, readSize);

            var preview = data.Length > 16
                ? string.Join(" ", data.Take(16).Select(b => b.ToString("X2"))) + "..."
                : string.Join(" ", data.Select(b => b.ToString("X2")));
            _log($"[SIM] W25Q Read: addr=0x{readAddr:X6}, {readSize} bytes: {preview}");
        }
    }

    /// <summary>SPI Flash 섹터 소거 시뮬레이션</summary>
    private void SimSpiFlashErase(FirmwareNodeViewModel node)
    {
        var eraseType = node.Properties.Get<string>("eraseType", "Sector") ?? "Sector";
        var sectorAddrStr = node.Properties.Get<string>("sectorAddr", "0x000000") ?? "0x000000";
        var sectorAddr = ParseHexOrDec(sectorAddrStr);

        var flash = FindFlashPeripheral();
        if (flash != null && flash.FlashMemory.Length > 0)
        {
            int eraseSize = eraseType switch
            {
                "Block32" => 32768,
                "Block64" => 65536,
                "Chip" => flash.FlashMemory.Length,
                _ => 4096 // Sector = 4KB
            };

            if (eraseType == "Chip")
            {
                for (int i = 0; i < flash.FlashMemory.Length; i++)
                    flash.FlashMemory[i] = 0xFF;
                flash.WriteFlashMemory(0, Array.Empty<byte>()); // 갱신 트리거
                _log($"[SIM] W25Q Chip Erase: {flash.FlashMemory.Length / 1024} KB");
            }
            else
            {
                var alignedAddr = (sectorAddr / eraseSize) * eraseSize;
                var sectorIndex = alignedAddr / 4096;
                var sectorsToErase = eraseSize / 4096;
                for (int s = 0; s < sectorsToErase; s++)
                    flash.EraseFlashSector(sectorIndex + s);
                _log($"[SIM] W25Q {eraseType} Erase: addr=0x{alignedAddr:X6}, {eraseSize} bytes");
            }
        }
    }

    // ===== SD Card (FatFS) 시뮬레이션 =====

    /// <summary>SD Card 주변기기 찾기</summary>
    private PeripheralNodeViewModel? FindSdCardPeripheral()
    {
        return _hwEditor.Nodes.OfType<PeripheralNodeViewModel>()
            .FirstOrDefault(p => p.PreviewType == "sd_card");
    }

    /// <summary>현재 열린 파일명 추적</summary>
    private string _sdOpenFileName = "";

    /// <summary>SD 마운트 시뮬레이션</summary>
    private void SimSdMount(FirmwareNodeViewModel node)
    {
        var sd = FindSdCardPeripheral();
        if (sd != null)
        {
            sd.SdMountFs();
            _log("[SIM] f_mount() → FR_OK");
        }
    }

    /// <summary>SD 파일 열기 시뮬레이션</summary>
    private void SimSdFileOpen(FirmwareNodeViewModel node)
    {
        _sdOpenFileName = node.Properties.Get<string>("fileName", "data.txt") ?? "data.txt";
        var mode = node.Properties.Get<string>("mode", "FA_WRITE | FA_CREATE_ALWAYS") ?? "";
        _log($"[SIM] f_open(\"{_sdOpenFileName}\", {mode}) → FR_OK");
    }

    /// <summary>SD 파일 쓰기 시뮬레이션</summary>
    private void SimSdFileWrite(FirmwareNodeViewModel node)
    {
        var sd = FindSdCardPeripheral();
        if (sd == null)
        {
            _log("[SIM] f_write() 실패: SD Card 미연결");
            return;
        }
        if (!sd.SdMounted)
        {
            _log("[SIM] f_write() 실패: SD Card 미마운트");
            return;
        }

        var dataStr = node.Properties.Get<string>("data", "Hello SD Card!\\n") ?? "";
        // 이스케이프 문자 처리
        dataStr = dataStr.Replace("\\n", "\n").Replace("\\r", "\r").Replace("\\t", "\t");

        // 틱마다 다른 데이터 추가 (타임스탬프 포함)
        var lineData = $"[{_tickCount:D4}] {dataStr}";
        var bytes = System.Text.Encoding.UTF8.GetBytes(lineData);

        // 기존 파일에 append (최대 32KB 제한은 SdWriteFile에서 처리)
        var existing = sd.SdReadFile(_sdOpenFileName, 32768);
        var combined = new byte[existing.Length + bytes.Length];
        if (existing.Length > 0)
            Array.Copy(existing, combined, existing.Length);
        Array.Copy(bytes, 0, combined, existing.Length, bytes.Length);

        sd.SdWriteFile(_sdOpenFileName, combined);

        // 로그는 10틱마다 출력 (과도한 로그 방지)
        if (_tickCount % 10 == 0)
            _log($"[SIM] f_write(\"{_sdOpenFileName}\", total={combined.Length} bytes)");
    }

    /// <summary>SD 파일 읽기 시뮬레이션</summary>
    private void SimSdFileRead(FirmwareNodeViewModel node)
    {
        var sd = FindSdCardPeripheral();
        if (sd == null || !sd.SdMounted) return;

        var sizeStr = node.Properties.Get<string>("size", "256") ?? "256";
        if (!int.TryParse(sizeStr, out var size)) size = 256;

        var data = sd.SdReadFile(_sdOpenFileName, size);
        if (data.Length > 0)
        {
            var preview = data.Length > 32
                ? System.Text.Encoding.UTF8.GetString(data, 0, 32) + "..."
                : System.Text.Encoding.UTF8.GetString(data);
            preview = preview.Replace("\n", "\\n").Replace("\r", "\\r");
            _log($"[SIM] f_read(\"{_sdOpenFileName}\", {data.Length} bytes): \"{preview}\"");
        }
    }

    // ===== PWM 시뮬레이션 =====

    private void SimPwmSetDuty(FirmwareNodeViewModel node)
    {
        // PWM 듀티 값을 타이머 CCR1에 반영
        var timerHandle = node.Properties.Get<string>("timer", "htim1") ?? "htim1";
        var timNum = timerHandle.Replace("htim", "");
        var timInst = $"TIM{timNum}";
        var duty = node.Properties.Get<double>("duty", 50);
        var arr = _registers.GetValueOrDefault($"{timInst}.ARR", 999);
        _registers[$"{timInst}.CCR1"] = Math.Round(arr * duty / 100.0);

        var peripherals = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>();
        foreach (var p in peripherals)
        {
            switch (p.PreviewType)
            {
                case "led":
                    // RGB LED: PWM 듀티에 따라 색상 변화 시뮬레이션
                    var phase = _tickCount * 0.15;
                    var r = (byte)(127 + 127 * System.Math.Sin(phase));
                    var g = (byte)(127 + 127 * System.Math.Sin(phase + 2.09));
                    var b = (byte)(127 + 127 * System.Math.Sin(phase + 4.19));
                    p.LedBrush = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(r, g, b));
                    p.IsLedOn = true;
                    break;
                case "servo":
                    // 서보 각도를 사인파로 시뮬레이션
                    p.ServoAngle = 90 + 80 * System.Math.Sin(_tickCount * 0.3);
                    break;
                case "motor":
                    // DC 모터 RPM
                    var rpm = 500 + 300 * System.Math.Sin(_tickCount * 0.2);
                    p.MotorAngle = (p.MotorAngle + rpm * 0.1) % 360;
                    p.MotorStatus = $"CW {rpm:F0} RPM";
                    break;
                case "buzzer":
                    // 버저 ON/OFF 토글
                    p.BuzzerOn = (_tickCount % 4) < 2;
                    break;
            }
        }
    }

    // ===== CAN 시뮬레이션 =====

    private void SimCanSend(FirmwareNodeViewModel node)
    {
        var emulators = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>()
            .Where(p => p.PreviewType == "emu_can");

        foreach (var emu in emulators)
        {
            emu.EmuConnectionState = "Bus Active";
            emu.EmuLog = (emu.EmuLog.Length > 500 ? emu.EmuLog[^300..] : emu.EmuLog)
                + $"[CAN] ID:0x{_tickCount * 0x10:X3} DLC:8 Data:AA BB CC\n";
        }
    }

    // ===== USB 시뮬레이션 =====

    private void SimUsbSend(FirmwareNodeViewModel node)
    {
        var emulators = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>()
            .Where(p => p.PreviewType == "emu_usb");

        foreach (var emu in emulators)
        {
            emu.EmuConnectionState = "Enumerated";
            emu.EmuLog = (emu.EmuLog.Length > 500 ? emu.EmuLog[^300..] : emu.EmuLog)
                + $"[USB] EP1 TX: {8} bytes\n";
        }
    }

    // ===== LCD/Display 시뮬레이션 =====

    /// <summary>LCD 디스플레이 주변기기 찾기 (HW 에디터에서 PreviewType=display)</summary>
    private List<PeripheralNodeViewModel> FindDisplayPeripherals()
    {
        return _hwEditor.Nodes.OfType<PeripheralNodeViewModel>()
            .Where(p => p.PreviewType == "display")
            .ToList();
    }

    private void SimLcdInit(FirmwareNodeViewModel node)
    {
        var displays = FindDisplayPeripherals();
        var displayType = node.Properties.Get<string>("displayType", "SSD1306");

        foreach (var disp in displays)
        {
            disp.DisplayLine1 = $"{displayType} Init OK";
            disp.DisplayLine2 = "Ready";
            disp.DisplayLine3 = "";
            disp.DisplayLine4 = "";
            _log($"  [LCD] {displayType} 초기화 완료");
        }
    }

    private void SimLcdClear(FirmwareNodeViewModel node)
    {
        var displays = FindDisplayPeripherals();
        foreach (var disp in displays)
        {
            disp.DisplayLine1 = "";
            disp.DisplayLine2 = "";
            disp.DisplayLine3 = "";
            disp.DisplayLine4 = "";
        }
    }

    private void SimLcdSetCursor(FirmwareNodeViewModel node)
    {
        // 커서 위치는 내부 상태로만 관리 (다음 Print에 반영)
        var row = int.TryParse(node.Properties.Get<string>("row", "0"), out var r) ? r : 0;
        var col = int.TryParse(node.Properties.Get<string>("col", "0"), out var c) ? c : 0;
        _variables["lcd_cursor_row"] = row;
        _variables["lcd_cursor_col"] = col;
    }

    private void SimLcdPrint(FirmwareNodeViewModel node)
    {
        var text = node.Properties.Get<string>("text", "Hello") ?? "Hello";
        var row = int.TryParse(node.Properties.Get<string>("row", "0"), out var r) ? r : 0;
        var col = int.TryParse(node.Properties.Get<string>("col", "0"), out var c) ? c : 0;

        // 변수 치환: %d → tickCount, %s → 문자열
        text = text.Replace("%d", _tickCount.ToString())
                   .Replace("%s", $"T{_tickCount}")
                   .Replace("%t", DateTime.Now.ToString("HH:mm:ss"));

        var displays = FindDisplayPeripherals();
        foreach (var disp in displays)
        {
            SetDisplayLineAt(disp, row, col, text);
        }
    }

    private void SimLcdDrawString(FirmwareNodeViewModel node)
    {
        var text = node.Properties.Get<string>("text", "Hello") ?? "Hello";
        var x = int.TryParse(node.Properties.Get<string>("x", "0"), out var xv) ? xv : 0;
        var y = int.TryParse(node.Properties.Get<string>("y", "0"), out var yv) ? yv : 0;

        // 변수 치환
        text = text.Replace("%d", _tickCount.ToString())
                   .Replace("%s", $"T{_tickCount}")
                   .Replace("%t", DateTime.Now.ToString("HH:mm:ss"));

        // 그래픽 LCD: y좌표를 줄번호로 매핑 (8px per row for SSD1306)
        var row = y / 8;
        var col = x / 6;

        var displays = FindDisplayPeripherals();
        foreach (var disp in displays)
        {
            SetDisplayLineAt(disp, row, col, text);
        }
    }

    private void SimLcdFillScreen(FirmwareNodeViewModel node)
    {
        var color = node.Properties.Get<string>("color", "BLACK") ?? "BLACK";
        var displays = FindDisplayPeripherals();
        foreach (var disp in displays)
        {
            if (color == "BLACK")
            {
                disp.DisplayLine1 = "";
                disp.DisplayLine2 = "";
                disp.DisplayLine3 = "";
                disp.DisplayLine4 = "";
            }
            else
            {
                disp.DisplayLine1 = $"[Fill: {color}]";
                disp.DisplayLine2 = "";
                disp.DisplayLine3 = "";
                disp.DisplayLine4 = "";
            }
        }
    }

    /// <summary>디스플레이의 특정 줄에 텍스트 배치</summary>
    private void SetDisplayLineAt(PeripheralNodeViewModel disp, int row, int col, string text)
    {
        // col 위치에 텍스트 삽입 (기존 텍스트 유지)
        string GetPaddedText(string existing, int startCol, string newText)
        {
            if (string.IsNullOrEmpty(existing)) existing = "";
            var padded = existing.PadRight(startCol);
            if (startCol + newText.Length <= padded.Length)
                return padded.Substring(0, startCol) + newText + padded.Substring(startCol + newText.Length);
            return padded.Substring(0, startCol) + newText;
        }

        switch (row)
        {
            case 0: disp.DisplayLine1 = GetPaddedText(disp.DisplayLine1, col, text); break;
            case 1: disp.DisplayLine2 = GetPaddedText(disp.DisplayLine2, col, text); break;
            case 2: disp.DisplayLine3 = GetPaddedText(disp.DisplayLine3, col, text); break;
            case 3: disp.DisplayLine4 = GetPaddedText(disp.DisplayLine4, col, text); break;
            default:
                // row > 3 → wrap to line 1
                disp.DisplayLine1 = GetPaddedText(disp.DisplayLine1, col, text);
                break;
        }
    }

    // ===== 레지스터 초기화 (Init 시퀀스에서 호출) =====

    /// <summary>UART 인스턴스 이름 추출 (huart1 → USART1)</summary>
    private static string UartInstanceName(FirmwareNodeViewModel node)
    {
        var handle = node.Properties.Get<string>("uart", "huart1") ?? "huart1";
        var num = handle.Replace("huart", "");
        return $"USART{num}";
    }

    private void InitUartRegisters(FirmwareNodeViewModel node)
    {
        var inst = UartInstanceName(node);
        var baud = double.TryParse(node.Properties.Get<string>("baudRate", "115200"), out var br) ? br : 115200;
        // BRR = fPCLK / BaudRate (approx, simplified for 72MHz)
        var brr = Math.Round(72000000.0 / baud);
        _registers[$"{inst}.CR1"] = 0x200C; // UE=1, TE=1, RE=1
        _registers[$"{inst}.CR2"] = 0x0000;
        _registers[$"{inst}.CR3"] = 0x0000;
        _registers[$"{inst}.BRR"] = brr;
        _registers[$"{inst}.SR"]  = 0x00C0; // TXE=1, TC=1 (ready)
        _registers[$"{inst}.DR"]  = 0x0000;
    }

    private static string SpiInstanceName(FirmwareNodeViewModel node)
    {
        var handle = node.Properties.Get<string>("spi", "hspi1") ?? "hspi1";
        var num = handle.Replace("hspi", "");
        return $"SPI{num}";
    }

    private void InitSpiRegisters(FirmwareNodeViewModel node)
    {
        var inst = SpiInstanceName(node);
        var mode = node.Properties.Get<string>("mode", "SPI_MODE_MASTER") ?? "";
        var cpol = node.Properties.Get<string>("cpol", "SPI_POLARITY_LOW") ?? "";
        var cpha = node.Properties.Get<string>("cpha", "SPI_PHASE_1EDGE") ?? "";
        var prescStr = node.Properties.Get<string>("prescaler", "SPI_BAUDRATEPRESCALER_16") ?? "";

        // CR1 비트 구성
        uint cr1 = 0x0040; // SPE=1
        if (mode.Contains("MASTER")) cr1 |= 0x0104; // MSTR=1, SSI=1
        if (cpol.Contains("HIGH")) cr1 |= 0x0002; // CPOL=1
        if (cpha.Contains("2EDGE")) cr1 |= 0x0001; // CPHA=1
        // BR[2:0] from prescaler
        var prescIdx = prescStr switch
        {
            var s when s.Contains("_2") => 0,
            var s when s.Contains("_4") => 1,
            var s when s.Contains("_8") => 2,
            var s when s.Contains("_16") => 3,
            var s when s.Contains("_32") => 4,
            var s when s.Contains("_64") => 5,
            var s when s.Contains("_128") => 6,
            var s when s.Contains("_256") => 7,
            _ => 3
        };
        cr1 |= (uint)(prescIdx << 3);

        _registers[$"{inst}.CR1"] = cr1;
        _registers[$"{inst}.CR2"] = 0x0000;
        _registers[$"{inst}.SR"]  = 0x0002; // TXE=1 (transmit buffer empty)
        _registers[$"{inst}.DR"]  = 0x0000;
    }

    private static string I2cInstanceName(FirmwareNodeViewModel node)
    {
        var handle = node.Properties.Get<string>("i2c", "hi2c1") ?? "hi2c1";
        var num = handle.Replace("hi2c", "");
        return $"I2C{num}";
    }

    private void InitI2cRegisters(FirmwareNodeViewModel node)
    {
        var inst = I2cInstanceName(node);
        var clockStr = node.Properties.Get<string>("clockSpeed", "100000") ?? "100000";
        var clock = double.TryParse(clockStr, out var clk) ? clk : 100000;
        var ownAddr = node.Properties.Get<string>("ownAddr", "0x00") ?? "0x00";
        var ownAddrVal = ownAddr.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? Convert.ToInt32(ownAddr, 16) : 0;

        _registers[$"{inst}.CR1"]  = 0x0001; // PE=1
        _registers[$"{inst}.CR2"]  = 36;     // FREQ = 36MHz (APB1)
        _registers[$"{inst}.OAR1"] = ownAddrVal;
        _registers[$"{inst}.OAR2"] = 0x0000;
        _registers[$"{inst}.SR1"]  = 0x0000;
        _registers[$"{inst}.SR2"]  = 0x0000;
        _registers[$"{inst}.DR"]   = 0x0000;
        // CCR: Tscl = CCR * Tpclk1, for 100kHz standard mode: CCR=180
        _registers[$"{inst}.CCR"]  = clock == 400000 ? 30 : 180;
    }

    private static string TimerInstanceName(FirmwareNodeViewModel node)
    {
        var handle = node.Properties.Get<string>("timer", "htim1") ?? "htim1";
        var num = handle.Replace("htim", "");
        return $"TIM{num}";
    }

    private void InitTimerRegisters(FirmwareNodeViewModel node)
    {
        var inst = TimerInstanceName(node);
        var psc = node.Properties.Get<double>("prescaler", 71);
        var arr = node.Properties.Get<double>("period", 999);
        var counterMode = node.Properties.Get<string>("counterMode", "TIM_COUNTERMODE_UP") ?? "";
        var autoReload = node.Properties.Get<string>("autoReload", "Enable") ?? "Enable";

        uint cr1 = 0x0001; // CEN=1
        if (autoReload == "Enable") cr1 |= 0x0080; // ARPE=1
        if (counterMode.Contains("DOWN")) cr1 |= 0x0010; // DIR=1
        else if (counterMode.Contains("CENTER")) cr1 |= 0x0060; // CMS=11

        _registers[$"{inst}.CR1"]  = cr1;
        _registers[$"{inst}.CR2"]  = 0x0000;
        _registers[$"{inst}.PSC"]  = psc;
        _registers[$"{inst}.ARR"]  = arr;
        _registers[$"{inst}.CNT"]  = 0;
        _registers[$"{inst}.CCR1"] = 0;
        _registers[$"{inst}.CCR2"] = 0;
        _registers[$"{inst}.SR"]   = 0x0000;
        _registers[$"{inst}.DIER"] = 0x0000;
    }

    private static string AdcInstanceName(FirmwareNodeViewModel node)
    {
        var handle = node.Properties.Get<string>("adc", "hadc1") ?? "hadc1";
        var num = handle.Replace("hadc", "");
        return $"ADC{num}";
    }

    private void InitAdcRegisters(FirmwareNodeViewModel node)
    {
        var inst = AdcInstanceName(node);
        var resolution = node.Properties.Get<string>("resolution", "ADC_RESOLUTION_12B") ?? "";
        var scanMode = node.Properties.Get<string>("scanMode", "DISABLE") ?? "";
        var contMode = node.Properties.Get<string>("contMode", "DISABLE") ?? "";
        var nbrOfConv = node.Properties.Get<double>("nbrOfConv", 1);

        uint cr1 = 0;
        if (scanMode == "ENABLE") cr1 |= 0x0100; // SCAN=1
        // Resolution bits (for STM32F4 style, bits 25:24)
        uint resVal = resolution switch
        {
            var s when s.Contains("10B") => 1,
            var s when s.Contains("8B") => 2,
            var s when s.Contains("6B") => 3,
            _ => 0 // 12-bit
        };
        cr1 |= resVal << 24;

        uint cr2 = 0x0001; // ADON=1
        if (contMode == "ENABLE") cr2 |= 0x0002; // CONT=1

        _registers[$"{inst}.CR1"]  = cr1;
        _registers[$"{inst}.CR2"]  = cr2;
        _registers[$"{inst}.SR"]   = 0x0000;
        _registers[$"{inst}.DR"]   = 0;
        _registers[$"{inst}.SQR1"] = (nbrOfConv - 1) * 0x100000; // L[3:0] bits 23:20
        _registers[$"{inst}.SMPR"] = 0;
    }

    private static string DacInstanceName(FirmwareNodeViewModel node)
    {
        var handle = node.Properties.Get<string>("dac", "hdac1") ?? "hdac1";
        var num = handle.Replace("hdac", "");
        return $"DAC{num}";
    }

    private void InitDacRegisters(FirmwareNodeViewModel node)
    {
        var inst = DacInstanceName(node);
        var channel = node.Properties.Get<string>("channel", "DAC_CHANNEL_1") ?? "";

        uint cr = 0x0001; // EN1=1
        if (channel.Contains("2")) cr = 0x00010000; // EN2=1

        _registers[$"{inst}.CR"]      = cr;
        _registers[$"{inst}.SWTRIGR"] = 0;
        _registers[$"{inst}.DHR12R1"] = 0;
        _registers[$"{inst}.DHR12R2"] = 0;
        _registers[$"{inst}.DOR1"]    = 0;
        _registers[$"{inst}.DOR2"]    = 0;
    }

    // ===== 런타임 레지스터 업데이트 =====

    /// <summary>타이머 레지스터 런타임 업데이트 (CNT 증가, SR 플래그)</summary>
    private void UpdateTimerRegisters()
    {
        // 활성화된 모든 TIMx 레지스터 업데이트
        var timerInstances = _registers.Keys
            .Where(k => k.StartsWith("TIM") && k.EndsWith(".ARR"))
            .Select(k => k.Split('.')[0])
            .ToList();

        foreach (var inst in timerInstances)
        {
            var arr = _registers.GetValueOrDefault($"{inst}.ARR", 999);
            var cnt = _registers.GetValueOrDefault($"{inst}.CNT", 0);
            var cr1 = (uint)_registers.GetValueOrDefault($"{inst}.CR1", 0);
            var isDown = (cr1 & 0x0010) != 0;

            if (isDown)
            {
                cnt--;
                if (cnt < 0) { cnt = arr; _registers[$"{inst}.SR"] = 1; } // UIF
            }
            else
            {
                cnt++;
                if (cnt > arr) { cnt = 0; _registers[$"{inst}.SR"] = 1; } // UIF
                else _registers[$"{inst}.SR"] = 0;
            }
            _registers[$"{inst}.CNT"] = cnt;
        }
    }

    /// <summary>ADC 레지스터 런타임 업데이트</summary>
    private void UpdateAdcRegisters()
    {
        var adcInstances = _registers.Keys
            .Where(k => k.StartsWith("ADC") && k.EndsWith(".DR"))
            .Select(k => k.Split('.')[0])
            .ToList();

        foreach (var inst in adcInstances)
        {
            // DR에 가장 최근 ADC 값 반영
            var adcVal = _variables.GetValueOrDefault("adcValue", 0);
            _registers[$"{inst}.DR"] = adcVal;
            _registers[$"{inst}.SR"] = 0x0002; // EOC=1
        }
    }

    /// <summary>UART 레지스터 런타임 업데이트</summary>
    private void UpdateUartRegisters()
    {
        var uartInstances = _registers.Keys
            .Where(k => k.StartsWith("USART") && k.EndsWith(".SR"))
            .Select(k => k.Split('.')[0])
            .ToList();

        foreach (var inst in uartInstances)
        {
            // SR: TXE=1(bit6), TC=1(bit7), RXNE 주기적 토글
            _registers[$"{inst}.SR"] = 0x00C0 | ((_tickCount % 3 == 0) ? 0x0020u : 0); // RXNE toggle
        }
    }

    /// <summary>SPI 레지스터 런타임 업데이트</summary>
    private void UpdateSpiRegisters()
    {
        var spiInstances = _registers.Keys
            .Where(k => k.StartsWith("SPI") && k.EndsWith(".SR"))
            .Select(k => k.Split('.')[0])
            .ToList();

        foreach (var inst in spiInstances)
        {
            _registers[$"{inst}.SR"] = 0x0002; // TXE=1
        }
    }

    /// <summary>I2C 레지스터 런타임 업데이트</summary>
    private void UpdateI2cRegisters()
    {
        var i2cInstances = _registers.Keys
            .Where(k => k.StartsWith("I2C") && k.EndsWith(".SR1"))
            .Select(k => k.Split('.')[0])
            .ToList();

        foreach (var inst in i2cInstances)
        {
            // SR2: BUSY=0 (idle), MSL=1 (master mode)
            _registers[$"{inst}.SR1"] = 0x0000;
            _registers[$"{inst}.SR2"] = 0x0001; // MSL=1
        }
    }

    /// <summary>키패드에서 눌린 키를 FND에 표시</summary>
    private void UpdateKeypadDisplay()
    {
        var keypad = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>()
            .FirstOrDefault(p => p.PreviewType == "keypad");
        if (keypad == null || keypad.KeypadRow < 0) return;

        var key = keypad.KeypadPressedKey;
        if (string.IsNullOrEmpty(key)) return;

        // FND에 눌린 키 표시
        var fnds = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>()
            .Where(p => p.PreviewType == "fnd");
        foreach (var fnd in fnds)
            fnd.FndValue = $"  {key} ";

        // 변수로도 저장
        _variables["keypadKey"] = key.Length > 0 ? key[0] : 0;
        _variables["keypadRow"] = keypad.KeypadRow;
        _variables["keypadCol"] = keypad.KeypadCol;
    }

    // ===== 7-Segment 디코딩 =====

    /// <summary>7-Segment 디스플레이 패턴 (0~F), bit0=A ... bit6=G</summary>
    private static readonly byte[] SevenSegPatterns =
    {
        0x3F, // 0: A B C D E F
        0x06, // 1: B C
        0x5B, // 2: A B D E G
        0x4F, // 3: A B C D G
        0x66, // 4: B C F G
        0x6D, // 5: A C D F G
        0x7D, // 6: A C D E F G
        0x07, // 7: A B C
        0x7F, // 8: A B C D E F G
        0x6F, // 9: A B C D F G
        0x77, // A: A B C E F G
        0x7C, // b: C D E F G
        0x39, // C: A D E F
        0x5E, // d: B C D E G
        0x79, // E: A D E F G
        0x71, // F: A E F G
    };

    /// <summary>세그먼트 비트마스크 → 문자 디코딩</summary>
    private static char DecodeSevenSegment(int segBits)
    {
        for (int i = 0; i < SevenSegPatterns.Length; i++)
        {
            if (SevenSegPatterns[i] == (segBits & 0x7F))
                return i < 10 ? (char)('0' + i) : (char)('A' + i - 10);
        }

        return segBits == 0 ? ' ' : '?';
    }

    /// <summary>FND 디스플레이 — 연결된 GPIO 핀 상태에서 세그먼트 디코딩</summary>
    private void UpdateFndDisplay(PeripheralNodeViewModel fnd)
    {
        string[] segNames = { "A", "B", "C", "D", "E", "F", "G", "DP" };
        bool[] segments = new bool[8];

        foreach (var (pinName, mappings) in _hwOutputMap)
        {
            foreach (var (periph, portName) in mappings)
            {
                if (periph != fnd) continue;
                var idx = Array.IndexOf(segNames, portName);
                if (idx >= 0)
                    segments[idx] = _pinState.GetValueOrDefault(pinName, 0) > 0;
            }
        }

        // Common Anode: 신호 반전
        bool isCommonAnode = fnd.Properties.Get<string>("type", "CommonCathode") == "CommonAnode";
        if (isCommonAnode)
            for (int i = 0; i < 8; i++) segments[i] = !segments[i];

        // 세그먼트 → 문자 디코딩
        int segBits = 0;
        for (int i = 0; i < 7; i++)
            if (segments[i]) segBits |= (1 << i);

        char ch = DecodeSevenSegment(segBits);
        string dp = segments[7] ? "." : "";
        fnd.FndValue = $" {ch}{dp} ";
    }

    /// <summary>FND 카운터 자동 업데이트 — 기본 펌웨어 사용 시 0~9 자동 순환</summary>
    private void UpdateFndAutoCounter()
    {
        var fnds = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>()
            .Where(p => p.PreviewType == "fnd");

        foreach (var fnd in fnds)
        {
            // 5틱마다 숫자 변경 (0~9 순환)
            int digit = (_tickCount / 5) % 10;
            byte pattern = SevenSegPatterns[digit];
            string[] segNames = { "A", "B", "C", "D", "E", "F", "G" };

            // Common Anode 확인
            bool isCommonAnode = fnd.Properties.Get<string>("type", "CommonCathode") == "CommonAnode";

            // 세그먼트 핀 상태를 패턴에 맞게 설정
            foreach (var (pinName, mappings) in _hwOutputMap)
            {
                foreach (var (periph, portName) in mappings)
                {
                    if (periph != fnd) continue;
                    var idx = Array.IndexOf(segNames, portName);
                    if (idx >= 0)
                    {
                        bool on = (pattern & (1 << idx)) != 0;
                        if (isCommonAnode) on = !on;
                        _pinState[pinName] = on ? 1 : 0;
                    }
                }
            }

            // 디코딩하여 표시 업데이트
            UpdateFndDisplay(fnd);
        }
    }

    /// <summary>FndDisplay 펌웨어 노드 실행 — 세그먼트 패턴 출력</summary>
    private void SimFndDisplay(FirmwareNodeViewModel node)
    {
        var mode = node.Properties.Get<string>("mode", "Counter") ?? "Counter";
        int digit;

        if (mode == "Counter")
        {
            // 카운터 모드: _tickCount 기반 자동 순환 (5틱마다 변경)
            digit = (_tickCount / 5) % 10;
        }
        else
        {
            // 고정 모드: 지정된 숫자
            digit = node.Properties.Get<int>("digit", 0);
            digit = System.Math.Clamp(digit, 0, 15);
        }

        // 변수에 현재 숫자 저장
        _variables["fndDigit"] = digit;

        byte pattern = SevenSegPatterns[digit];
        string[] segNames = { "A", "B", "C", "D", "E", "F", "G" };

        // FND 타입 확인
        var fndType = node.Properties.Get<string>("fndType", "CommonCathode") ?? "CommonCathode";
        bool isCommonAnode = fndType == "CommonAnode";

        // 연결된 FND 주변기기 찾기 + 세그먼트 핀에 패턴 출력
        var fnds = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>()
            .Where(p => p.PreviewType == "fnd");

        foreach (var fnd in fnds)
        {
            foreach (var (pinName, mappings) in _hwOutputMap)
            {
                foreach (var (periph, portName) in mappings)
                {
                    if (periph != fnd) continue;
                    var idx = Array.IndexOf(segNames, portName);
                    if (idx >= 0)
                    {
                        bool on = (pattern & (1 << idx)) != 0;
                        if (isCommonAnode) on = !on;
                        _pinState[pinName] = on ? 1 : 0;
                    }
                }
            }

            UpdateFndDisplay(fnd);
        }

        _log($"[SIM] FND_Display({digit}) → pattern=0x{pattern:X2}");
    }

    // ===== 스텝 모터 시뮬레이션 =====

    // 4상 Full-Step 패턴: IN1, IN2, IN3, IN4
    private static readonly int[][] FullStepPattern =
    {
        new[] { 1, 1, 0, 0 }, // Step 0
        new[] { 0, 1, 1, 0 }, // Step 1
        new[] { 0, 0, 1, 1 }, // Step 2
        new[] { 1, 0, 0, 1 }, // Step 3
    };

    private static readonly int[][] HalfStepPattern =
    {
        new[] { 1, 0, 0, 0 }, new[] { 1, 1, 0, 0 },
        new[] { 0, 1, 0, 0 }, new[] { 0, 1, 1, 0 },
        new[] { 0, 0, 1, 0 }, new[] { 0, 0, 1, 1 },
        new[] { 0, 0, 0, 1 }, new[] { 1, 0, 0, 1 },
    };

    private static readonly int[][] WaveDrivePattern =
    {
        new[] { 1, 0, 0, 0 },
        new[] { 0, 1, 0, 0 },
        new[] { 0, 0, 1, 0 },
        new[] { 0, 0, 0, 1 },
    };

    private int _stepperPhaseIndex;

    private void SimStepperStep(FirmwareNodeViewModel node)
    {
        var steps = int.TryParse(node.Properties.Get<string>("steps", "200"), out var s) ? s : 200;
        var direction = node.Properties.Get<string>("direction", "CW") ?? "CW";
        var mode = node.Properties.Get<string>("mode", "FullStep") ?? "FullStep";

        var pattern = mode switch
        {
            "HalfStep" => HalfStepPattern,
            "WaveDrive" => WaveDrivePattern,
            _ => FullStepPattern
        };

        var phaseCount = pattern.Length;
        var stepAngle = 360.0 / (mode == "HalfStep" ? 400 : 200); // Half-step = 0.9°, Full = 1.8°
        var simSteps = Math.Min(steps, 10); // 시뮬레이션에서는 최대 10스텝만 시각적 반영

        // 스테퍼 주변기기 + 모터 드라이버 찾기
        var steppers = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>()
            .Where(p => p.PreviewType == "stepper").ToList();
        var drivers = _hwEditor.Nodes.OfType<PeripheralNodeViewModel>()
            .Where(p => p.PreviewType == "motor_driver").ToList();

        for (int i = 0; i < simSteps; i++)
        {
            if (direction == "CW")
                _stepperPhaseIndex = (_stepperPhaseIndex + 1) % phaseCount;
            else
                _stepperPhaseIndex = (_stepperPhaseIndex - 1 + phaseCount) % phaseCount;

            var phase = pattern[_stepperPhaseIndex];

            // GPIO 핀 상태 업데이트 (PA0~PA3 → IN1~IN4)
            string[] pins = { "PA0", "PA1", "PA2", "PA3" };
            for (int p = 0; p < 4; p++)
            {
                _pinState[pins[p]] = phase[p];
            }

            // 스테퍼 모터 프리뷰 업데이트
            var angleChange = direction == "CW" ? stepAngle : -stepAngle;
            foreach (var stepper in steppers)
            {
                stepper.MotorAngle = (stepper.MotorAngle + angleChange) % 360;
                if (stepper.MotorAngle < 0) stepper.MotorAngle += 360;
                stepper.MotorStatus = $"{direction} Step {_stepperPhaseIndex} ({stepper.MotorAngle:F1}°)";
            }

            // 모터 드라이버 프리뷰 업데이트 (L298N → stepper 신호 전달)
            foreach (var driver in drivers)
            {
                driver.MotorAngle = (driver.MotorAngle + angleChange) % 360;
                if (driver.MotorAngle < 0) driver.MotorAngle += 360;
                driver.MotorStatus = $"{direction} Phase {_stepperPhaseIndex}";
            }
        }

        // 총 스텝 수에 대한 최종 각도 반영
        if (steps > simSteps)
        {
            var sign = direction == "CW" ? 1 : -1;
            var remaining = (steps - simSteps) * stepAngle;
            foreach (var stepper in steppers)
            {
                stepper.MotorAngle = (stepper.MotorAngle + sign * remaining) % 360;
                if (stepper.MotorAngle < 0) stepper.MotorAngle += 360;
                stepper.MotorStatus = $"{direction} {steps} steps ({stepper.MotorAngle:F1}°)";
            }
            foreach (var driver in drivers)
            {
                driver.MotorAngle = (driver.MotorAngle + sign * remaining) % 360;
                if (driver.MotorAngle < 0) driver.MotorAngle += 360;
                driver.MotorStatus = $"완료 {steps} steps";
            }
        }

        _log($"[SIM] Stepper: {steps} steps {direction} ({mode}), phase={_stepperPhaseIndex}");
    }

    // ===== 주변기기 업데이트 헬퍼 =====

    private void UpdatePeripheralFromGpio(PeripheralNodeViewModel periph, double gpioValue)
    {
        switch (periph.PreviewType)
        {
            case "led":
                periph.IsLedOn = gpioValue > 0;
                break;
            case "buzzer":
                periph.BuzzerOn = gpioValue > 0;
                break;
            case "fnd":
                UpdateFndDisplay(periph);
                break;
            case "display":
                // LCD는 전용 SimLcd* 함수로 제어, GPIO 개별 핀 변경으로 ON/OFF 덮어쓰지 않음
                break;
            case "motor":
                if (gpioValue > 0)
                {
                    periph.MotorAngle = (periph.MotorAngle + 30) % 360;
                    periph.MotorStatus = "CW 500 RPM";
                }
                else
                {
                    periph.MotorStatus = "정지";
                }
                break;
            case "stepper":
                // StepperStep 노드가 있으면 SimStepperStep에서 직접 제어하므로 여기선 무시
                // StepperStep 노드가 없으면 GPIO 개별 핀 변경으로 간접 제어
                var hasStepperNode = _fwEditor.Nodes.OfType<FirmwareNodeViewModel>()
                    .Any(n => n.FwType == FirmwareNodeType.StepperStep);
                if (!hasStepperNode && gpioValue > 0)
                {
                    periph.MotorAngle = (periph.MotorAngle + 1.8) % 360;
                    periph.MotorStatus = $"Step {_tickCount}";
                }
                break;
            case "motor_driver":
                // 모터 드라이버는 StepperStep 시뮬레이션에서 직접 업데이트
                break;
            case "servo":
                periph.ServoAngle = gpioValue > 0 ? 90 : 0;
                break;
        }
    }

    private void SimulateSensorReading(PeripheralNodeViewModel sensor)
    {
        // 사용자 입력 모드인 경우 자동 시뮬레이션 하지 않음
        if (sensor.IsUserInputMode)
        {
            sensor.SensorValue = $"{sensor.UserTemperature:F1}";
            return;
        }

        var rng = new Random(_tickCount);
        var unit = sensor.SensorUnit;

        sensor.SensorValue = unit switch
        {
            "C" => $"{20.0 + 5.0 * System.Math.Sin(_tickCount * 0.2):F1}",      // 온도
            "%" => $"{50.0 + 20.0 * System.Math.Sin(_tickCount * 0.15):F1}",     // 습도
            "hPa" => $"{1013.0 + 5.0 * System.Math.Sin(_tickCount * 0.1):F0}",   // 기압
            "cm" => $"{10.0 + 90.0 * System.Math.Abs(System.Math.Sin(_tickCount * 0.25)):F1}", // 거리
            "lux" => $"{rng.Next(100, 2000)}",                                     // 조도
            "g" => $"{System.Math.Sin(_tickCount * 0.3):F2}",                     // 가속도
            "dps" => $"{100.0 * System.Math.Sin(_tickCount * 0.4):F1}",           // 자이로
            "MHz" => $"{8 * (_tickCount % 3 == 0 ? 1 : (_tickCount % 3 == 1 ? 9 : 21))}", // 클럭
            _ => $"{rng.Next(0, 1024)}"                                            // ADC
        };
    }

    // ===== 센서 전용 시뮬레이션 =====

    /// <summary>DHT11 온습도 센서 시뮬레이션</summary>
    private void SimDhtRead(FirmwareNodeViewModel node)
    {
        var tempVar = node.Properties.Get<string>("tempVar", "temperature") ?? "temperature";
        var humiVar = node.Properties.Get<string>("humiVar", "humidity") ?? "humidity";

        // 연결된 DHT11 주변기기 찾기
        var dht = FindConnectedSensorPeripheral("dht");

        double temperature, humidity;
        if (dht != null && dht.IsUserInputMode)
        {
            temperature = dht.UserTemperature;
            humidity = 50.0 + 20.0 * System.Math.Sin(_tickCount * 0.15);
        }
        else
        {
            temperature = 20.0 + 5.0 * System.Math.Sin(_tickCount * 0.2);
            humidity = 50.0 + 20.0 * System.Math.Sin(_tickCount * 0.15);
        }

        _variables[tempVar] = temperature;
        _variables[humiVar] = humidity;

        if (dht != null)
        {
            dht.SensorValue = $"{temperature:F1}";
            dht.SensorUnit = "C";
            // 습도도 표시 (디스플레이에 함께)
            dht.Properties["humidity_display"] = $"{humidity:F1}";
        }

        if (_tickCount % 10 == 0)
            _log($"[DHT11] Temp={temperature:F1}°C, Humi={humidity:F1}%");
    }

    /// <summary>HC-SR04 초음파 거리 센서 시뮬레이션</summary>
    private void SimUltrasonicMeasure(FirmwareNodeViewModel node)
    {
        var distVar = node.Properties.Get<string>("distVar", "distance_cm") ?? "distance_cm";

        var hcsr04 = FindConnectedSensorPeripheral("hc_sr04") ?? FindConnectedSensorPeripheral("ultra");

        // 거리값 시뮬레이션: 2~400cm 사이 사인파
        double distance = 10.0 + 90.0 * System.Math.Abs(System.Math.Sin(_tickCount * 0.25));

        if (hcsr04 != null && hcsr04.IsUserInputMode)
        {
            // 사용자 입력 모드: UserTemperature를 거리값으로 사용 (0~450cm)
            distance = System.Math.Clamp(hcsr04.UserTemperature * 10.0, 2.0, 450.0);
        }

        _variables[distVar] = distance;

        if (hcsr04 != null)
        {
            hcsr04.SensorValue = $"{distance:F1}";
            hcsr04.SensorUnit = "cm";
        }

        if (_tickCount % 10 == 0)
            _log($"[HC-SR04] Distance={distance:F1}cm");
    }

    /// <summary>MPU6050 초기화 시뮬레이션</summary>
    private void SimMpu6050Init(FirmwareNodeViewModel node)
    {
        var devAddr = node.Properties.Get<string>("devAddr", "0x68") ?? "0x68";
        var accelRange = node.Properties.Get<string>("accelRange", "AFS_SEL_2G") ?? "AFS_SEL_2G";
        var gyroRange = node.Properties.Get<string>("gyroRange", "FS_SEL_250") ?? "FS_SEL_250";

        _variables["mpu6050_initialized"] = 1;
        _variables["mpu6050_accelRange"] = accelRange switch
        {
            "AFS_SEL_2G" => 2.0,
            "AFS_SEL_4G" => 4.0,
            "AFS_SEL_8G" => 8.0,
            "AFS_SEL_16G" => 16.0,
            _ => 2.0
        };
        _variables["mpu6050_gyroRange"] = gyroRange switch
        {
            "FS_SEL_250" => 250.0,
            "FS_SEL_500" => 500.0,
            "FS_SEL_1000" => 1000.0,
            "FS_SEL_2000" => 2000.0,
            _ => 250.0
        };

        _log($"    MPU6050_Init(addr={devAddr}, accel={accelRange}, gyro={gyroRange}) 완료");
    }

    /// <summary>MPU6050 데이터 읽기 시뮬레이션</summary>
    private void SimMpu6050Read(FirmwareNodeViewModel node)
    {
        var dataType = node.Properties.Get<string>("dataType", "All") ?? "All";
        var accelVar = node.Properties.Get<string>("accelVar", "accel") ?? "accel";
        var gyroVar = node.Properties.Get<string>("gyroVar", "gyro") ?? "gyro";

        var mpu = FindConnectedSensorPeripheral("mpu6050");

        double accelRange = _variables.GetValueOrDefault("mpu6050_accelRange", 2.0);
        double gyroRange = _variables.GetValueOrDefault("mpu6050_gyroRange", 250.0);

        // 가속도 시뮬레이션 (g 단위)
        double ax = System.Math.Sin(_tickCount * 0.3) * 0.5;
        double ay = System.Math.Cos(_tickCount * 0.25) * 0.3;
        double az = 1.0 + System.Math.Sin(_tickCount * 0.1) * 0.05; // 중력

        // 자이로 시뮬레이션 (dps 단위)
        double gx = 100.0 * System.Math.Sin(_tickCount * 0.4);
        double gy = 80.0 * System.Math.Cos(_tickCount * 0.35);
        double gz = 50.0 * System.Math.Sin(_tickCount * 0.2);

        if (dataType == "All" || dataType == "Accel")
        {
            _variables[$"{accelVar}.x"] = ax;
            _variables[$"{accelVar}.y"] = ay;
            _variables[$"{accelVar}.z"] = az;
        }

        if (dataType == "All" || dataType == "Gyro")
        {
            _variables[$"{gyroVar}.x"] = gx;
            _variables[$"{gyroVar}.y"] = gy;
            _variables[$"{gyroVar}.z"] = gz;
        }

        if (mpu != null)
        {
            mpu.SensorValue = $"Ax:{ax:F2} Ay:{ay:F2} Az:{az:F2}";
            mpu.SensorUnit = "g";
        }

        if (_tickCount % 10 == 0)
            _log($"[MPU6050] Accel=({ax:F2},{ay:F2},{az:F2})g Gyro=({gx:F1},{gy:F1},{gz:F1})dps");
    }

    /// <summary>ADC 센서 읽기 시뮬레이션 (Potentiometer, NTC, LM35, Photoresistor)</summary>
    private void SimAdcSensorRead(FirmwareNodeViewModel node)
    {
        var sensorType = node.Properties.Get<string>("sensorType", "Potentiometer") ?? "Potentiometer";
        var resultVar = node.Properties.Get<string>("resultVar", "adcValue") ?? "adcValue";

        var sensor = FindConnectedSensorPeripheral("pot") ?? FindConnectedSensorPeripheral("ntc")
                    ?? FindConnectedSensorPeripheral("lm35") ?? FindConnectedSensorPeripheral("photo");

        double adcRaw;
        double displayValue;
        string displayUnit;

        switch (sensorType)
        {
            case "NTC_Thermistor":
            {
                double temp;
                if (sensor != null && sensor.IsUserInputMode)
                    temp = sensor.UserTemperature;
                else
                    temp = 20.0 + 5.0 * System.Math.Sin(_tickCount * 0.2);

                // NTC 베타 방정식 역변환: 온도 → ADC
                double resistance = 10000.0 * System.Math.Exp(3950.0 * (1.0 / (temp + 273.15) - 1.0 / 298.15));
                adcRaw = 4095.0 * resistance / (resistance + 10000.0);
                displayValue = temp;
                displayUnit = "C";
                _variables[resultVar] = displayValue;
                break;
            }
            case "LM35":
            {
                double temp;
                if (sensor != null && sensor.IsUserInputMode)
                    temp = sensor.UserTemperature;
                else
                    temp = 20.0 + 5.0 * System.Math.Sin(_tickCount * 0.2);

                // LM35: 10mV/°C → 전압 → ADC
                double voltage = temp * 0.01;
                adcRaw = voltage / 3.3 * 4095.0;
                displayValue = temp;
                displayUnit = "C";
                _variables[resultVar] = displayValue;
                break;
            }
            case "Photoresistor":
            {
                var rng = new Random(_tickCount);
                double lux = rng.Next(100, 2000);
                adcRaw = lux / 2500.0 * 4095.0;
                displayValue = lux;
                displayUnit = "lux";
                _variables[resultVar] = displayValue;
                break;
            }
            default: // Potentiometer
            {
                if (sensor != null && sensor.IsUserInputMode)
                    adcRaw = sensor.UserAnalogValue;
                else
                    adcRaw = 2048.0 + 2000.0 * System.Math.Sin(_tickCount * 0.15);

                displayValue = adcRaw;
                displayUnit = "";
                _variables[resultVar] = adcRaw;
                break;
            }
        }

        if (sensor != null)
        {
            sensor.SensorValue = $"{displayValue:F1}";
            if (!string.IsNullOrEmpty(displayUnit))
                sensor.SensorUnit = displayUnit;
        }

        if (_tickCount % 10 == 0)
            _log($"[ADC Sensor] {sensorType}: {resultVar}={displayValue:F1}{displayUnit}");
    }

    /// <summary>연결된 센서 주변기기 찾기 (ID에 keyword 포함)</summary>
    private PeripheralNodeViewModel? FindConnectedSensorPeripheral(string keyword)
    {
        foreach (var periph in _hwEditor.Nodes.OfType<PeripheralNodeViewModel>())
        {
            if (periph.PreviewType == "sensor" || periph.PreviewType == "potentiometer")
            {
                var id = periph.ComponentId?.ToLowerInvariant() ?? "";
                if (id.Contains(keyword.ToLowerInvariant()))
                    return periph;
            }
        }
        return null;
    }

    // ===== 펌웨어 노드 그래프 순회 =====

    /// <summary>노드의 특정 출력 포트를 따라 다음 연결된 FirmwareNode를 찾음</summary>
    private FirmwareNodeViewModel? FollowSignal(FirmwareNodeViewModel node, string outputPortName)
    {
        // 해당 출력 포트 찾기
        var outputPort = node.Output.FirstOrDefault(c => c.Title == outputPortName);
        if (outputPort == null) return null;

        // 이 포트에서 나가는 연결 찾기
        var connection = _fwEditor.Connections.FirstOrDefault(c => c.Source == outputPort);
        if (connection == null) return null;

        // 연결된 타겟 노드 반환
        return connection.Target.ParentNode as FirmwareNodeViewModel;
    }
}
