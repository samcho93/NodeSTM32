using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NodeSTM32.Models.MCU;
using NodeSTM32.Models.Peripherals;
using NodeSTM32.Themes;

namespace NodeSTM32.ViewModels;

/// <summary>SD Card 파일 엔트리 (파일 시스템 UI 표시용)</summary>
public class SdFileEntry
{
    public string FileName { get; set; } = "";
    public string FileSize { get; set; } = "";
    public long SizeBytes { get; set; }
    public string ModifiedTime { get; set; } = "";
    public string Icon { get; set; } = "📄";

    public override string ToString() => $"{Icon} {FileName}  ({FileSize})";
}

/// <summary>외부 주변기기 노드 ViewModel</summary>
public partial class PeripheralNodeViewModel : NodeViewModel
{
    [ObservableProperty]
    private PeripheralInfo? _peripheralInfo;

    [ObservableProperty]
    private PeripheralCategory _category;

    // === 시뮬레이션 프리뷰 상태 ===

    /// <summary>LED 색상 (LED 노드용)</summary>
    [ObservableProperty]
    private Brush _ledBrush = Brushes.Gray;

    [ObservableProperty]
    private bool _isLedOn;

    /// <summary>LCD/디스플레이 텍스트 출력 (줄별)</summary>
    [ObservableProperty]
    private string _displayLine1 = "";

    [ObservableProperty]
    private string _displayLine2 = "";

    [ObservableProperty]
    private string _displayLine3 = "";

    [ObservableProperty]
    private string _displayLine4 = "";

    /// <summary>LCD 해상도 표시</summary>
    [ObservableProperty]
    private string _displayResolution = "";

    /// <summary>모터 회전 상태 (RPM 또는 각도)</summary>
    [ObservableProperty]
    private double _motorAngle;

    [ObservableProperty]
    private string _motorStatus = "정지";

    /// <summary>서보 모터 각도</summary>
    [ObservableProperty]
    private double _servoAngle;

    /// <summary>센서 읽기 값</summary>
    [ObservableProperty]
    private string _sensorValue = "---";

    [ObservableProperty]
    private string _sensorUnit = "";

    /// <summary>통신 상태</summary>
    [ObservableProperty]
    private string _commStatus = "대기";

    /// <summary>에뮬레이터 수신 로그</summary>
    [ObservableProperty]
    private string _emuLog = "";

    /// <summary>에뮬레이터 연결 상태</summary>
    [ObservableProperty]
    private string _emuConnectionState = "Disconnected";

    /// <summary>에뮬레이터 프로토콜 표시</summary>
    [ObservableProperty]
    private string _emuProtocol = "";

    /// <summary>메모리 사용량 표시</summary>
    [ObservableProperty]
    private string _memoryUsage = "";

    /// <summary>메모리 전체 HEX 덤프 (Address | HEX 16bytes | ASCII)</summary>
    [ObservableProperty]
    private string _fullMemoryDump = "";

    // === 시리얼 플로터 ===

    /// <summary>플로터 채널별 Polyline 포인트 (최대 4채널)</summary>
    [ObservableProperty]
    private PointCollection _plotCh1 = new();

    [ObservableProperty]
    private PointCollection _plotCh2 = new();

    [ObservableProperty]
    private PointCollection _plotCh3 = new();

    [ObservableProperty]
    private PointCollection _plotCh4 = new();

    /// <summary>플로터 마지막 수신값 표시</summary>
    [ObservableProperty]
    private string _plotterLastValues = "";

    /// <summary>플로터 수신 카운트</summary>
    [ObservableProperty]
    private string _plotterSampleCount = "0";

    /// <summary>시리얼 송신 입력 텍스트 (멀티라인)</summary>
    [ObservableProperty]
    private string _sendInputText = "";

    /// <summary>프리뷰 타입 (UI 표시 결정용)</summary>
    [ObservableProperty]
    private string _previewType = "none";

    /// <summary>7세그먼트/FND 값</summary>
    [ObservableProperty]
    private string _fndValue = "0000";

    /// <summary>스위치 상태</summary>
    [ObservableProperty]
    private bool _switchState;

    // === DIP 스위치 개별 비트 ===
    [ObservableProperty]
    private bool _dipBit0;
    [ObservableProperty]
    private bool _dipBit1;
    [ObservableProperty]
    private bool _dipBit2;
    [ObservableProperty]
    private bool _dipBit3;

    /// <summary>DIP 스위치 4비트 정수 값 (0~15)</summary>
    public int DipValue => (DipBit0 ? 1 : 0) | (DipBit1 ? 2 : 0) | (DipBit2 ? 4 : 0) | (DipBit3 ? 8 : 0);

    // === 4x4 키패드 ===
    /// <summary>현재 눌린 키 문자 (없으면 빈 문자열)</summary>
    [ObservableProperty]
    private string _keypadPressedKey = "";

    /// <summary>눌린 키의 행 (0~3, -1=없음)</summary>
    [ObservableProperty]
    private int _keypadRow = -1;

    /// <summary>눌린 키의 열 (0~3, -1=없음)</summary>
    [ObservableProperty]
    private int _keypadCol = -1;

    /// <summary>키패드 키 맵 (4x4)</summary>
    public static readonly string[,] KeypadMap =
    {
        { "1", "2", "3", "A" },
        { "4", "5", "6", "B" },
        { "7", "8", "9", "C" },
        { "*", "0", "#", "D" }
    };

    /// <summary>버저 상태</summary>
    [ObservableProperty]
    private bool _buzzerOn;

    [ObservableProperty]
    private string _buzzerFreq = "1000 Hz";

    // === 인터랙티브 입력 속성 ===

    /// <summary>사용자 입력 모드 여부 (센서: 슬라이더 표시)</summary>
    [ObservableProperty]
    private bool _isUserInputMode;

    /// <summary>사용자가 설정한 온도값 (DHT11 등)</summary>
    [ObservableProperty]
    private double _userTemperature = 25.0;

    /// <summary>사용자가 설정한 아날로그 값 (가변저항, 0-4095)</summary>
    [ObservableProperty]
    private double _userAnalogValue = 2048;

    // === SD Card 파일 시스템 ===

    /// <summary>SD Card 파일 목록 (UI 바인딩용)</summary>
    [ObservableProperty]
    private ObservableCollection<SdFileEntry> _sdFileEntries = new();

    /// <summary>SD Card 선택된 파일</summary>
    [ObservableProperty]
    private SdFileEntry? _selectedSdFile;

    /// <summary>SD Card 선택된 파일 내용 표시 (텍스트/HEX)</summary>
    [ObservableProperty]
    private string _sdFileContent = "";

    /// <summary>SD Card 상태 표시</summary>
    [ObservableProperty]
    private string _sdStatusText = "미삽입";

    /// <summary>SD Card 파일 수 표시</summary>
    [ObservableProperty]
    private string _sdFileCountText = "0 files";

    /// <summary>선택된 파일 변경 시 내용 표시</summary>
    partial void OnSelectedSdFileChanged(SdFileEntry? value)
    {
        if (value == null)
        {
            SdFileContent = "";
            return;
        }

        if (_sdFiles.TryGetValue(value.FileName, out var data))
        {
            // 텍스트로 표시 가능한지 확인
            var isText = data.All(b => b == 0x0A || b == 0x0D || b == 0x09 || (b >= 0x20 && b < 0x7F));
            if (isText && data.Length > 0)
            {
                SdFileContent = System.Text.Encoding.UTF8.GetString(data);
            }
            else
            {
                // HEX 덤프
                var sb = new System.Text.StringBuilder();
                for (int row = 0; row < data.Length; row += 16)
                {
                    sb.Append($"{row:X6}  ");
                    for (int col = 0; col < 16; col++)
                    {
                        if (row + col < data.Length)
                            sb.Append($"{data[row + col]:X2} ");
                        else
                            sb.Append("   ");
                        if (col == 7) sb.Append(' ');
                    }
                    sb.Append(" ");
                    for (int col = 0; col < 16 && (row + col) < data.Length; col++)
                    {
                        var b = data[row + col];
                        sb.Append(b >= 0x20 && b < 0x7F ? (char)b : '.');
                    }
                    sb.AppendLine();
                }
                SdFileContent = sb.ToString();
            }
        }
    }

    public PeripheralNodeViewModel()
    {
        NodeType = NodeType.Peripheral;
    }

    // === 인터랙티브 커맨드 ===

    /// <summary>스위치 토글 (사용자 클릭)</summary>
    [RelayCommand]
    private void ToggleSwitch() => SwitchState = !SwitchState;

    /// <summary>DIP 스위치 개별 비트 토글</summary>
    [RelayCommand]
    private void ToggleDip0() { DipBit0 = !DipBit0; OnPropertyChanged(nameof(DipValue)); }
    [RelayCommand]
    private void ToggleDip1() { DipBit1 = !DipBit1; OnPropertyChanged(nameof(DipValue)); }
    [RelayCommand]
    private void ToggleDip2() { DipBit2 = !DipBit2; OnPropertyChanged(nameof(DipValue)); }
    [RelayCommand]
    private void ToggleDip3() { DipBit3 = !DipBit3; OnPropertyChanged(nameof(DipValue)); }

    /// <summary>키패드 키 누름 (row,col 파라미터: "r,c")</summary>
    [RelayCommand]
    private void KeypadPress(string? param)
    {
        if (string.IsNullOrEmpty(param)) return;
        var parts = param.Split(',');
        if (parts.Length != 2) return;
        var r = int.Parse(parts[0]);
        var c = int.Parse(parts[1]);
        KeypadRow = r;
        KeypadCol = c;
        KeypadPressedKey = KeypadMap[r, c];
    }

    /// <summary>키패드 키 떼기</summary>
    [RelayCommand]
    private void KeypadRelease()
    {
        KeypadRow = -1;
        KeypadCol = -1;
        KeypadPressedKey = "";
    }

    /// <summary>시리얼 데이터 전송 (Send 버튼 클릭)</summary>
    [RelayCommand]
    private void SendSerialData()
    {
        var data = SendInputText;
        if (string.IsNullOrEmpty(data)) return;

        var mode = Properties.Get<string>("sendMode", "ASCII") ?? "ASCII";
        var newLine = Properties.Get<string>("newLine", "CR+LF") ?? "CR+LF";

        if (mode == "HEX")
        {
            var hexParts = data.Split(new[] { ' ', ',', '-' }, StringSplitOptions.RemoveEmptyEntries);
            var bytes = new List<byte>();
            foreach (var hex in hexParts)
            {
                if (byte.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out var b))
                    bytes.Add(b);
            }
            if (bytes.Count > 0)
            {
                SerialSendBuffer.AddRange(bytes);
                var hexStr = string.Join(" ", bytes.Select(b => b.ToString("X2")));
                AppendEmuLog($"TX [HEX]> {hexStr}");
            }
        }
        else
        {
            var suffix = newLine switch
            {
                "CR" => "\r",
                "LF" => "\n",
                "CR+LF" => "\r\n",
                _ => ""
            };
            var fullText = data + suffix;
            var bytes = System.Text.Encoding.ASCII.GetBytes(fullText);
            SerialSendBuffer.AddRange(bytes);
            AppendEmuLog($"TX> {data}");
        }

        var echo = Properties["echo"] is true;
        if (echo) AppendEmuLog($"ECHO> {data}");

        SendInputText = "";
    }

    /// <summary>UserTemperature 변경 시 SensorValue 자동 업데이트</summary>
    partial void OnUserTemperatureChanged(double value)
    {
        if (IsUserInputMode && PreviewType == "sensor")
            SensorValue = $"{value:F1}";
    }

    /// <summary>UserAnalogValue 변경 시 SensorValue 자동 업데이트</summary>
    partial void OnUserAnalogValueChanged(double value)
    {
        if (PreviewType == "potentiometer")
            SensorValue = $"{value:F0}";
    }

    public void LoadPeripheral(PeripheralInfo info)
    {
        PeripheralInfo = info;
        Title = info.Name;
        Subtitle = info.Description;
        Category = info.Category;
        ComponentId = info.Id;

        // 색상 설정 (테마 대응)
        BaseColorHex = info.Color;

        // 포트 생성 (VCC/GND 제외)
        foreach (var port in info.Ports)
        {
            var portTypeStr = port.SignalType.ToString();

            if (port.Direction == PortDirection.Input)
                AddInput(port.Name, portTypeStr);
            else
                AddOutput(port.Name, portTypeStr);
        }

        // 속성 기본값 설정
        foreach (var prop in info.Properties)
        {
            AddProperty(prop.Key, prop.Label, prop.Type, prop.DefaultValue,
                options: prop.Options, unit: prop.Unit ?? "");
        }

        // 도움말 텍스트
        HelpText = $"{info.Name}\n{info.Description}\n\n" +
            (Input.Count > 0 ? $"입력: {string.Join(", ", Input.Select(c => $"{c.Title}({c.PortType})"))}\n" : "") +
            (Output.Count > 0 ? $"출력: {string.Join(", ", Output.Select(c => $"{c.Title}({c.PortType})"))}\n" : "") +
            (PropertyEntries.Count > 0 ? $"\nProperties: {string.Join(", ", PropertyEntries.Select(p => p.Label))}" : "");

        // 프리뷰 타입 결정 및 초기 상태 설정
        DeterminePreviewType(info);

        // Properties 변경 시 즉시 반영
        Properties.PropertyChanged += (s, e) => OnPropertyValueChanged(e.PropertyName ?? "");
    }

    /// <summary>Properties 값 변경 시 프리뷰 즉시 업데이트</summary>
    private void OnPropertyValueChanged(string key)
    {
        // LED 색상 변경
        if (key == "color" && PreviewType == "led")
            UpdateLedColor();

        // LCD 디스플레이 속성 변경 (해상도, 회전, 색상순서, 탭유형)
        if (PreviewType == "display" &&
            (key == "i2cAddress" || key == "resolution" || key == "rotation" ||
             key == "colorOrder" || key == "tabColor"))
        {
            var res = Properties.Get<string>("resolution", "");
            if (!string.IsNullOrEmpty(res)) DisplayResolution = res;

            // 현재 설정 요약 표시
            var rot = Properties.Get<string>("rotation", "");
            var colorOrd = Properties.Get<string>("colorOrder", "");
            var tab = Properties.Get<string>("tabColor", "");

            var info = new System.Text.StringBuilder();
            info.Append(Title);
            if (!string.IsNullOrEmpty(res)) info.Append($" [{res}]");
            DisplayLine1 = info.ToString();

            var details = new System.Text.StringBuilder();
            if (!string.IsNullOrEmpty(rot) && rot != "0") details.Append($"Rot:{rot}° ");
            if (!string.IsNullOrEmpty(colorOrd)) details.Append($"{colorOrd} ");
            if (!string.IsNullOrEmpty(tab)) details.Append($"{tab}");
            DisplayLine2 = details.Length > 0 ? details.ToString().Trim() : "Ready";
        }

        // 서보 각도 초기값
        if (key == "minAngle" || key == "maxAngle")
        {
            if (PreviewType == "servo")
            {
                var min = int.TryParse(Properties.Get<string>("minAngle", "0"), out var mn) ? mn : 0;
                var max = int.TryParse(Properties.Get<string>("maxAngle", "180"), out var mx) ? mx : 180;
                ServoAngle = (min + max) / 2.0;
            }
        }

        // 버저 주파수
        if (key == "frequency" && PreviewType == "buzzer")
        {
            var freq = Properties.Get<string>("frequency", "1000");
            BuzzerFreq = $"{freq} Hz";
        }

        // FND 자릿수
        if (key == "digits" && PreviewType == "fnd")
        {
            var digits = int.TryParse(Properties.Get<string>("digits", "4"), out var d) ? d : 4;
            FndValue = new string('0', digits);
        }

        // 센서 단위
        if (key == "unit" && PreviewType == "sensor")
        {
            var unit = Properties.Get<string>("unit", "");
            if (!string.IsNullOrEmpty(unit)) SensorUnit = unit;
        }

        // 통신 보드레이트
        if (key == "baudRate")
            CommStatus = $"설정됨 ({Properties.Get<string>("baudRate", "9600")} bps)";

        // 에뮬레이터 프로토콜
        if (key == "protocol")
            EmuProtocol = Properties.Get<string>("protocol", "") ?? "";

        // === 시리얼 모니터: 송신 데이터 처리 ===
        if (key == "sendData" && PreviewType == "emu_serial" && !_suppressSendClear)
            OnSerialSendDataChanged();

        // === 메모리: 용량 변경 시 메모리 맵 재계산 ===
        if (key == "size" && PreviewType == "memory")
        {
            var cid = ComponentId.ToLower();
            if (cid.Contains("eeprom") || cid.Contains("24c"))
                UpdateEepromMemoryMap();
            else if (cid.Contains("sd_card") || cid.Contains("sdcard"))
                UpdateSdCardMemoryMap();
            else
                UpdateFlashMemoryMap();
        }

        if (key == "capacity" && PreviewType == "sd_card")
            UpdateSdCardMemoryMap();

        // === 메모리: 메모리 주소 변경 시 메모리 뷰 업데이트 ===
        if (key == "memAddr" && PreviewType == "memory")
            UpdateFlashMemoryView();
    }

    private void DeterminePreviewType(PeripheralInfo info)
    {
        var id = info.Id.ToLower();

        // LED
        if (id.Contains("led"))
        {
            PreviewType = "led";
            UpdateLedColor();
            return;
        }

        // 7세그먼트 FND
        if (id.Contains("fnd") || id.Contains("7seg"))
        {
            PreviewType = "fnd";
            FndValue = "0000";
            return;
        }

        // LCD 디스플레이
        if (id.Contains("lcd") || id.Contains("ssd1306") || id.Contains("st7735") ||
            id.Contains("ili9") || id.Contains("display") || id.Contains("tft"))
        {
            PreviewType = "display";
            DisplayLine1 = info.Name;
            DisplayLine2 = "Ready";

            // 해상도 추출
            if (id.Contains("ssd1306")) DisplayResolution = "128x64";
            else if (id.Contains("st7735")) DisplayResolution = "128x160";
            else if (id.Contains("ili9341")) DisplayResolution = "240x320";
            else if (id.Contains("1602") || id.Contains("lcd16")) DisplayResolution = "16x2 char";
            else if (id.Contains("2004") || id.Contains("lcd20")) DisplayResolution = "20x4 char";
            else DisplayResolution = "LCD";
            return;
        }

        // 가변저항 (Potentiometer) — 센서 카테고리보다 먼저 체크
        if (id.Contains("potentiometer") || id.Contains("pot_"))
        {
            PreviewType = "potentiometer";
            SensorValue = "2048";
            UserAnalogValue = 2048;
            return;
        }

        // 아날로그 온도센서 (NTC, LM35) — 센서 카테고리보다 먼저 체크
        if (id.Contains("ntc") || id.Contains("lm35"))
        {
            PreviewType = "sensor";
            SensorUnit = "°C";
            IsUserInputMode = true;
            UserTemperature = 25.0;
            SensorValue = "25.0";
            return;
        }

        // 모터 드라이버 (L298N 등) — DC 모터보다 먼저 체크
        if (id.Contains("l298") || id.Contains("drv8825") || id.Contains("a4988") || id.Contains("uln2003"))
        {
            PreviewType = "motor_driver";
            MotorStatus = "대기";
            MotorAngle = 0;
            return;
        }

        // DC 모터
        if (id.Contains("motor") && !id.Contains("servo") && !id.Contains("step"))
        {
            PreviewType = "motor";
            MotorStatus = "정지";
            MotorAngle = 0;
            return;
        }

        // 서보 모터
        if (id.Contains("servo"))
        {
            PreviewType = "servo";
            ServoAngle = 90;
            return;
        }

        // 스테퍼 모터
        if (id.Contains("step"))
        {
            PreviewType = "stepper";
            MotorStatus = "정지";
            MotorAngle = 0;
            return;
        }

        // 4x4 키패드 (switch/key보다 먼저 체크)
        if (id.Contains("keypad") || id.Contains("matrix_key"))
        {
            PreviewType = "keypad";
            KeypadPressedKey = "";
            KeypadRow = -1;
            KeypadCol = -1;
            return;
        }

        // DIP 스위치 (4-bit 개별 토글)
        if (id.Contains("dip"))
        {
            PreviewType = "dip_switch";
            DipBit0 = false; DipBit1 = false; DipBit2 = false; DipBit3 = false;
            return;
        }

        // 스위치/버튼
        if (id.Contains("switch") || id.Contains("button") || id.Contains("key") || id.Contains("tact"))
        {
            PreviewType = "switch";
            SwitchState = false;
            return;
        }

        // 버저
        if (id.Contains("buzzer") || id.Contains("speaker"))
        {
            PreviewType = "buzzer";
            BuzzerOn = false;
            BuzzerFreq = "1000 Hz";
            return;
        }

        // 센서
        if (info.Category == PeripheralCategory.Sensor)
        {
            PreviewType = "sensor";
            SensorValue = "---";

            // DHT11/DHT22 온습도 센서 — 사용자 입력 모드 활성화
            if (id.Contains("dht"))
            {
                SensorUnit = "C";
                IsUserInputMode = true;
                SensorValue = $"{UserTemperature:F1}";
            }
            else if (id.Contains("temp")) SensorUnit = "C";
            else if (id.Contains("humid")) SensorUnit = "%";
            else if (id.Contains("pressure") || id.Contains("baro")) SensorUnit = "hPa";
            else if (id.Contains("distance") || id.Contains("ultra")) SensorUnit = "cm";
            else if (id.Contains("light") || id.Contains("lux")) SensorUnit = "lux";
            else if (id.Contains("accel")) SensorUnit = "g";
            else if (id.Contains("gyro")) SensorUnit = "dps";
            else SensorUnit = "";
            return;
        }

        // SD Card (메모리 카테고리이지만 전용 PreviewType 사용)
        if (info.Category == PeripheralCategory.Memory && (id.Contains("sd_card") || id.Contains("sdcard")))
        {
            PreviewType = "sd_card";
            UpdateSdCardMemoryMap();
            return;
        }

        // 메모리 (Flash, EEPROM)
        if (info.Category == PeripheralCategory.Memory)
        {
            PreviewType = "memory";
            MemoryUsage = "0 / ? KB";

            if (id.Contains("flash") || id.Contains("w25q"))
                UpdateFlashMemoryMap();
            else if (id.Contains("eeprom") || id.Contains("24c"))
                UpdateEepromMemoryMap();

            return;
        }

        // 에뮬레이터
        if (info.Category == PeripheralCategory.Emulator)
        {
            if (id.Contains("plotter"))
            {
                PreviewType = "emu_plotter";
                EmuProtocol = "UART Plotter";
                EmuConnectionState = "대기";
                ClearPlotterData();
                return;
            }
            if (id.Contains("serial"))
            {
                PreviewType = "emu_serial";
                EmuProtocol = "UART";
                EmuConnectionState = "대기";
                EmuLog = "";
            }
            else if (id.Contains("can"))
            {
                PreviewType = "emu_can";
                EmuProtocol = "CAN";
                EmuConnectionState = "대기";
                EmuLog = "";
            }
            else if (id.Contains("usb"))
            {
                PreviewType = "emu_usb";
                EmuProtocol = "USB";
                EmuConnectionState = "대기";
                EmuLog = "";
            }
            else
            {
                PreviewType = "emu_lan";
                EmuProtocol = "Ethernet";
                EmuConnectionState = "대기";
                EmuLog = "";
            }
            return;
        }

        // 통신 모듈 (Wi-Fi, BT, etc.)
        if (info.Category == PeripheralCategory.Communication)
        {
            PreviewType = "comm";
            CommStatus = "미연결";
            return;
        }

        // 클럭 소스
        if (info.Category == PeripheralCategory.Clock)
        {
            PreviewType = "clock";
            SensorValue = "0";
            SensorUnit = "MHz";
            return;
        }

        PreviewType = "none";
    }

    // === 시뮬레이션 업데이트 메서드 ===

    public void SetLedState(bool on)
    {
        IsLedOn = on;
    }

    public void SetDisplayText(string line1, string line2 = "")
    {
        DisplayLine1 = line1;
        DisplayLine2 = line2;
    }

    public void SetMotorRPM(double rpm)
    {
        MotorAngle = (MotorAngle + rpm * 0.1) % 360;
        MotorStatus = rpm > 0 ? $"CW {rpm:F0} RPM" : rpm < 0 ? $"CCW {Math.Abs(rpm):F0} RPM" : "정지";
    }

    public void SetServoAngle(double angle)
    {
        ServoAngle = Math.Clamp(angle, 0, 180);
    }

    public void SetSensorValue(string value, string? unit = null)
    {
        SensorValue = value;
        if (unit != null) SensorUnit = unit;
    }

    public void SetFndValue(string value)
    {
        FndValue = value.PadLeft(4, ' ');
    }

    public void SetSwitchState(bool pressed)
    {
        SwitchState = pressed;
    }

    public void SetBuzzerState(bool on, string? freq = null)
    {
        BuzzerOn = on;
        if (freq != null) BuzzerFreq = freq;
    }

    public void UpdateLedColor()
    {
        var colorStr = Properties.Get<string>("color", "Red");
        LedBrush = colorStr switch
        {
            "Red" => new SolidColorBrush(Color.FromRgb(255, 0, 0)),
            "Green" => new SolidColorBrush(Color.FromRgb(0, 255, 0)),
            "Blue" => new SolidColorBrush(Color.FromRgb(0, 0, 255)),
            "Yellow" => new SolidColorBrush(Color.FromRgb(255, 255, 0)),
            "White" => new SolidColorBrush(Color.FromRgb(255, 255, 255)),
            "Orange" => new SolidColorBrush(Color.FromRgb(255, 165, 0)),
            _ => new SolidColorBrush(Color.FromRgb(255, 0, 0))
        };
    }

    // ========== 시리얼 모니터 송신 기능 ==========

    /// <summary>송신 대기 버퍼 (시뮬레이션에서 소비)</summary>
    public List<byte> SerialSendBuffer { get; } = new();

    /// <summary>송신 데이터 입력 시 처리 — 버퍼에 추가 + 로그 표시</summary>
    private void OnSerialSendDataChanged()
    {
        var data = Properties.Get<string>("sendData", "") ?? "";
        if (string.IsNullOrEmpty(data)) return;

        var mode = Properties.Get<string>("sendMode", "ASCII") ?? "ASCII";
        var newLine = Properties.Get<string>("newLine", "CR+LF") ?? "CR+LF";

        if (mode == "HEX")
        {
            // HEX 모드: "48 65 6C 6C 6F" 형식 파싱
            var hexParts = data.Split(new[] { ' ', ',', '-' }, StringSplitOptions.RemoveEmptyEntries);
            var bytes = new List<byte>();
            foreach (var hex in hexParts)
            {
                if (byte.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out var b))
                    bytes.Add(b);
            }
            if (bytes.Count > 0)
            {
                SerialSendBuffer.AddRange(bytes);
                var hexStr = string.Join(" ", bytes.Select(b => b.ToString("X2")));
                AppendEmuLog($"TX [HEX]> {hexStr}");
            }
        }
        else
        {
            // ASCII 모드: 문자열 그대로 + 줄 끝 문자 추가
            var textToSend = data;
            var suffix = newLine switch
            {
                "CR" => "\r",
                "LF" => "\n",
                "CR+LF" => "\r\n",
                _ => ""
            };
            var fullText = textToSend + suffix;
            var bytes = System.Text.Encoding.ASCII.GetBytes(fullText);
            SerialSendBuffer.AddRange(bytes);
            AppendEmuLog($"TX> {data}");
        }

        // 로컬 에코
        var echo = Properties["echo"] is true;
        if (echo)
        {
            AppendEmuLog($"ECHO> {data}");
        }

        // 입력 필드 초기화
        _suppressSendClear = true;
        Properties["sendData"] = "";
        var entry = PropertyEntries.FirstOrDefault(e => e.Key == "sendData");
        entry?.RefreshValue();
        _suppressSendClear = false;
    }

    private bool _suppressSendClear;

    /// <summary>에뮬레이터 로그에 줄 추가 (최대 50줄 유지)</summary>
    private void AppendEmuLog(string line)
    {
        var lines = string.IsNullOrEmpty(EmuLog) ? new List<string>() : EmuLog.Split('\n').ToList();
        lines.Add(line);
        if (lines.Count > 50)
            lines = lines.Skip(lines.Count - 50).ToList();
        EmuLog = string.Join("\n", lines);
    }

    /// <summary>외부에서 수신 데이터 추가 (시뮬레이션 엔진에서 호출)</summary>
    public void AppendSerialRxData(string data, bool isHex = false)
    {
        if (isHex)
            AppendEmuLog($"RX [HEX]< {data}");
        else
            AppendEmuLog($"RX< {data}");
    }

    // ========== SPI Flash W25Q 메모리 맵 ==========

    /// <summary>Flash 메모리 시뮬레이션 데이터 (기본 0xFF)</summary>
    public byte[] FlashMemory { get; private set; } = Array.Empty<byte>();

    /// <summary>용량 변경 시 메모리 맵 재계산</summary>
    private void UpdateFlashMemoryMap()
    {
        var sizeStr = Properties.Get<string>("size", "32") ?? "32";
        if (!int.TryParse(sizeStr, out var sizeMbit)) sizeMbit = 32;

        var totalKB = sizeMbit * 1024 / 8; // Mbit → KB
        var sectorCount = totalKB / 4;      // 4KB per sector
        var blockCount = totalKB / 64;      // 64KB per block

        // 칩 모델명 결정
        var model = sizeMbit switch
        {
            8 => "W25Q80",
            16 => "W25Q16",
            32 => "W25Q32",
            64 => "W25Q64",
            128 => "W25Q128",
            _ => $"W25Q{sizeMbit}"
        };

        // Properties 업데이트
        Properties["chipModel"] = model;
        Properties["totalKB"] = $"{totalKB}";
        Properties["sectorCount"] = $"{sectorCount}";
        Properties["blockCount"] = $"{blockCount}";
        Properties["pageSize"] = "256 Bytes";

        // UI 갱신
        foreach (var key in new[] { "chipModel", "totalKB", "sectorCount", "blockCount", "pageSize" })
        {
            var entry = PropertyEntries.FirstOrDefault(e => e.Key == key);
            entry?.RefreshValue();
        }

        // 메모리 뷰 표시 업데이트
        MemoryUsage = $"0 / {totalKB} KB";

        // 시뮬레이션용 메모리 할당 (최대 64KB만 실제 할당, 나머지는 가상)
        var allocSize = Math.Min(totalKB * 1024, 65536);
        if (FlashMemory.Length != allocSize)
        {
            FlashMemory = new byte[allocSize];
            Array.Fill(FlashMemory, (byte)0xFF); // 소거 상태
        }

        GenerateFullMemoryDump();
        UpdateFlashMemoryView();
    }

    /// <summary>전체 메모리 HEX 덤프 문자열 생성 (Address | HEX 16B | ASCII)</summary>
    private void GenerateFullMemoryDump()
    {
        if (FlashMemory.Length == 0)
        {
            FullMemoryDump = "(메모리 미할당)";
            return;
        }

        var sb = new System.Text.StringBuilder(FlashMemory.Length * 5);
        for (int offset = 0; offset < FlashMemory.Length; offset += 16)
        {
            // Address
            sb.Append($"0x{offset:X6}  ");

            // HEX data (16 bytes)
            for (int i = 0; i < 16; i++)
            {
                var idx = offset + i;
                if (idx < FlashMemory.Length)
                    sb.Append($"{FlashMemory[idx]:X2} ");
                else
                    sb.Append("   ");

                // 8바이트 구분 여백
                if (i == 7) sb.Append(' ');
            }

            sb.Append(' ');

            // ASCII representation
            for (int i = 0; i < 16; i++)
            {
                var idx = offset + i;
                if (idx < FlashMemory.Length)
                {
                    var b = FlashMemory[idx];
                    sb.Append(b >= 0x20 && b <= 0x7E ? (char)b : '.');
                }
            }

            if (offset + 16 < FlashMemory.Length)
                sb.AppendLine();
        }

        FullMemoryDump = sb.ToString();
    }

    /// <summary>메모리 주소 입력 시 해당 영역의 HEX 뷰 업데이트</summary>
    private void UpdateFlashMemoryView()
    {
        var addrStr = Properties.Get<string>("memAddr", "0x000000") ?? "0x000000";
        addrStr = addrStr.Replace("0x", "").Replace("0X", "");
        if (!int.TryParse(addrStr, System.Globalization.NumberStyles.HexNumber, null, out var addr))
            addr = 0;

        // 16바이트 표시
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 16; i++)
        {
            var offset = addr + i;
            if (offset >= 0 && offset < FlashMemory.Length)
                sb.Append(FlashMemory[offset].ToString("X2"));
            else
                sb.Append("FF"); // 미할당 영역은 0xFF
            if (i < 15) sb.Append(' ');
        }

        Properties["memView"] = sb.ToString();
        var entry = PropertyEntries.FirstOrDefault(e => e.Key == "memView");
        entry?.RefreshValue();
    }

    /// <summary>Flash 메모리에 데이터 쓰기 (시뮬레이션 엔진에서 호출)</summary>
    public void WriteFlashMemory(int address, byte[] data)
    {
        for (int i = 0; i < data.Length && (address + i) < FlashMemory.Length; i++)
            FlashMemory[address + i] = data[i];

        // 사용량 업데이트
        var usedBytes = FlashMemory.Count(b => b != 0xFF);
        var totalKB = FlashMemory.Length / 1024;
        MemoryUsage = $"{usedBytes / 1024} / {totalKB} KB";

        // 현재 뷰 영역에 해당하면 갱신
        GenerateFullMemoryDump();
        UpdateFlashMemoryView();
    }

    /// <summary>Flash 섹터 소거 (4KB, 시뮬레이션 엔진에서 호출)</summary>
    public void EraseFlashSector(int sectorIndex)
    {
        var start = sectorIndex * 4096;
        var end = Math.Min(start + 4096, FlashMemory.Length);
        for (int i = start; i < end; i++)
            FlashMemory[i] = 0xFF;
        GenerateFullMemoryDump();
        UpdateFlashMemoryView();
    }

    // ========== I2C EEPROM (24C) 메모리 맵 ==========

    /// <summary>EEPROM 용량 변경 시 메모리 맵 재계산</summary>
    private void UpdateEepromMemoryMap()
    {
        var sizeStr = Properties.Get<string>("size", "256") ?? "256";
        if (!int.TryParse(sizeStr, out var sizeKbit)) sizeKbit = 256;

        var totalBytes = sizeKbit * 1024 / 8; // Kbit → Bytes
        var pageSize = sizeKbit switch
        {
            2 => 8, 4 => 16, 8 => 16, 16 => 16,
            32 => 32, 64 => 32, 128 => 64, 256 => 64, 512 => 128,
            _ => 64
        };
        var pageCount = totalBytes / pageSize;
        var addrBytes = sizeKbit > 16 ? 2 : 1; // 24C32 이상: 2바이트 주소

        // 칩 모델명 결정
        var model = $"24C{sizeKbit / 8:D02}";
        if (sizeKbit >= 8) model = $"24C{sizeKbit / 8}";

        // Properties 업데이트
        Properties["chipModel"] = model;
        Properties["totalBytes"] = $"{totalBytes} Bytes";
        Properties["pageSize"] = $"{pageSize} Bytes";
        Properties["pageCount"] = $"{pageCount}";
        Properties["addrBytes"] = $"{addrBytes}";

        // UI 갱신
        foreach (var key in new[] { "chipModel", "totalBytes", "pageSize", "pageCount", "addrBytes" })
        {
            var entry = PropertyEntries.FirstOrDefault(e => e.Key == key);
            entry?.RefreshValue();
        }

        // 메모리 뷰 표시 업데이트
        if (totalBytes >= 1024)
            MemoryUsage = $"0 / {totalBytes / 1024} KB";
        else
            MemoryUsage = $"0 / {totalBytes} B";

        // 시뮬레이션용 메모리 할당 (전체 할당 — EEPROM은 소용량)
        var allocSize = Math.Min(totalBytes, 65536);
        if (FlashMemory.Length != allocSize)
        {
            FlashMemory = new byte[allocSize];
            Array.Fill(FlashMemory, (byte)0xFF); // 소거 상태
        }

        GenerateFullMemoryDump();
        UpdateFlashMemoryView();
    }

    /// <summary>EEPROM 메모리에 데이터 쓰기 (시뮬레이션 엔진에서 호출)</summary>
    public void WriteEepromMemory(int address, byte[] data)
    {
        for (int i = 0; i < data.Length && (address + i) < FlashMemory.Length; i++)
            FlashMemory[address + i] = data[i];

        var usedBytes = FlashMemory.Count(b => b != 0xFF);
        var total = FlashMemory.Length;
        if (total >= 1024)
            MemoryUsage = $"{usedBytes} / {total / 1024} KB";
        else
            MemoryUsage = $"{usedBytes} / {total} B";

        GenerateFullMemoryDump();
        UpdateFlashMemoryView();
    }

    /// <summary>EEPROM 메모리 읽기 (시뮬레이션 엔진에서 호출)</summary>
    public byte[] ReadEepromMemory(int address, int length)
    {
        var result = new byte[length];
        for (int i = 0; i < length; i++)
        {
            var addr = address + i;
            result[i] = addr >= 0 && addr < FlashMemory.Length ? FlashMemory[addr] : (byte)0xFF;
        }
        return result;
    }

    // ========== SD Card 파일 시스템 시뮬레이션 ==========

    /// <summary>SD Card 가상 파일 시스템 (파일명 → 내용)</summary>
    private Dictionary<string, byte[]> _sdFiles = new();

    /// <summary>SD Card 마운트 상태</summary>
    public bool SdMounted { get; set; }

    /// <summary>SD Card 메모리 맵 초기화</summary>
    private void UpdateSdCardMemoryMap()
    {
        var capacityStr = Properties.Get<string>("capacity", "4GB") ?? "4GB";
        var fs = Properties.Get<string>("filesystem", "FAT32") ?? "FAT32";

        // 시뮬레이션용으로 작은 FlashMemory 할당 (최대 64KB)
        var simSize = 65536;
        if (FlashMemory.Length != simSize)
            FlashMemory = new byte[simSize];
        for (int i = 0; i < FlashMemory.Length; i++)
            FlashMemory[i] = 0x00;

        _sdFiles.Clear();
        SdMounted = false;

        Properties["sdStatus"] = "삽입됨";
        Properties["fileCount"] = "0";
        Properties["usedSpace"] = "0 KB";
        Properties["fileList"] = "";

        MemoryUsage = $"0 / {capacityStr}";
        SdStatusText = "삽입됨";
        SdFileCountText = "0 files";
        SdFileEntries.Clear();
        SdFileContent = "";
        SelectedSdFile = null;
    }

    /// <summary>SD Card 마운트</summary>
    public void SdMountFs()
    {
        SdMounted = true;
        Properties["sdStatus"] = "마운트됨";
        SdStatusText = "마운트됨 (FAT32)";
    }

    /// <summary>SD Card에 파일 쓰기</summary>
    /// <summary>SD Card 파일 UI 갱신 쓰로틀링 카운터</summary>
    private int _sdWriteThrottle;

    public void SdWriteFile(string fileName, byte[] data)
    {
        // 파일 크기 제한 (시뮬레이션: 최대 32KB per file)
        if (data.Length > 32768)
        {
            var trimmed = new byte[32768];
            Array.Copy(data, data.Length - 32768, trimmed, 0, 32768);
            data = trimmed;
        }

        _sdFiles[fileName] = data;

        // 매 5회 쓰기마다 UI 갱신 (성능 최적화)
        _sdWriteThrottle++;
        if (_sdWriteThrottle % 5 == 0 || _sdWriteThrottle <= 3)
            UpdateSdFileProperties();
    }

    /// <summary>SD Card에서 파일 읽기</summary>
    public byte[] SdReadFile(string fileName, int maxSize)
    {
        if (_sdFiles.TryGetValue(fileName, out var data))
        {
            var readLen = Math.Min(data.Length, maxSize);
            var result = new byte[readLen];
            Array.Copy(data, result, readLen);
            return result;
        }
        return Array.Empty<byte>();
    }

    /// <summary>SD Card 파일 프로퍼티 업데이트</summary>
    private void UpdateSdFileProperties()
    {
        var totalBytes = _sdFiles.Values.Sum(v => v.Length);
        Properties["fileCount"] = _sdFiles.Count.ToString();
        Properties["usedSpace"] = totalBytes < 1024
            ? $"{totalBytes} B"
            : $"{totalBytes / 1024} KB";
        Properties["fileList"] = string.Join("\n",
            _sdFiles.Select(kv => $"{kv.Key} ({kv.Value.Length}B)"));

        var cap = Properties.Get<string>("capacity", "4GB") ?? "4GB";
        MemoryUsage = totalBytes < 1024
            ? $"{totalBytes} B / {cap}"
            : $"{totalBytes / 1024} KB / {cap}";

        // UI 프로퍼티 업데이트
        SdFileCountText = $"{_sdFiles.Count} files";

        // 파일 목록 갱신 (기존 목록과 비교하여 변경 시에만 업데이트)
        var currentFiles = _sdFiles.Keys.ToHashSet();
        var existingFiles = SdFileEntries.Select(e => e.FileName).ToHashSet();
        if (!currentFiles.SetEquals(existingFiles) || SdFileEntries.Any(e => e.SizeBytes != (_sdFiles.ContainsKey(e.FileName) ? _sdFiles[e.FileName].Length : -1)))
        {
            var selectedName = SelectedSdFile?.FileName;
            SdFileEntries.Clear();
            foreach (var kvp in _sdFiles.OrderBy(k => k.Key))
            {
                var ext = System.IO.Path.GetExtension(kvp.Key).ToLower();
                var icon = ext switch
                {
                    ".txt" or ".log" or ".csv" => "📝",
                    ".bin" or ".dat" or ".raw" => "💾",
                    ".cfg" or ".ini" or ".json" => "⚙️",
                    _ => "📄"
                };
                var sizeStr = kvp.Value.Length < 1024
                    ? $"{kvp.Value.Length} B"
                    : $"{kvp.Value.Length / 1024.0:F1} KB";

                SdFileEntries.Add(new SdFileEntry
                {
                    FileName = kvp.Key,
                    FileSize = sizeStr,
                    SizeBytes = kvp.Value.Length,
                    ModifiedTime = DateTime.Now.ToString("HH:mm:ss"),
                    Icon = icon
                });
            }

            // 이전 선택 파일 복원
            if (selectedName != null)
                SelectedSdFile = SdFileEntries.FirstOrDefault(e => e.FileName == selectedName);
        }

        // 선택된 파일 내용 실시간 갱신
        if (SelectedSdFile != null)
            OnSelectedSdFileChanged(SelectedSdFile);
    }

    // ========== 시리얼 플로터 (그래프) ==========

    private const int PlotMaxPoints = 200;
    private readonly List<double>[] _plotData = { new(), new(), new(), new() };
    private int _plotSampleTotal;

    /// <summary>플로터 데이터 초기화</summary>
    public void ClearPlotterData()
    {
        for (int i = 0; i < 4; i++) _plotData[i].Clear();
        _plotSampleTotal = 0;
        PlotCh1 = new PointCollection();
        PlotCh2 = new PointCollection();
        PlotCh3 = new PointCollection();
        PlotCh4 = new PointCollection();
        PlotterLastValues = "";
        PlotterSampleCount = "0";
    }

    /// <summary>플로터에 수신된 텍스트 라인을 파싱하여 그래프 데이터 추가</summary>
    public void FeedPlotterLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return;

        var sep = Properties.Get<string>("separator", ",") ?? ",";
        var maxCh = int.TryParse(Properties.Get<string>("channels", "1"), out var c) ? Math.Min(c, 4) : 1;

        // "ADC:1234" 같은 레이블 제거 → 숫자만 추출
        var cleaned = line.Trim();
        var parts = cleaned.Split(sep[0], StringSplitOptions.RemoveEmptyEntries);

        var parsed = new List<double>();
        foreach (var part in parts)
        {
            var s = part.Trim();
            // "Label:value" 형식 처리
            var colonIdx = s.LastIndexOf(':');
            if (colonIdx >= 0) s = s[(colonIdx + 1)..].Trim();
            if (double.TryParse(s, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var val))
                parsed.Add(val);
        }

        if (parsed.Count == 0) return;

        for (int i = 0; i < Math.Min(parsed.Count, maxCh); i++)
        {
            _plotData[i].Add(parsed[i]);
            if (_plotData[i].Count > PlotMaxPoints)
                _plotData[i].RemoveAt(0);
        }

        _plotSampleTotal++;
        UpdatePlotterVisual(maxCh);
    }

    /// <summary>채널별 Polyline 포인트 재계산</summary>
    private void UpdatePlotterVisual(int maxCh)
    {
        var rMin = double.TryParse(Properties.Get<string>("rangeMin", "0"), out var mn) ? mn : 0;
        var rMax = double.TryParse(Properties.Get<string>("rangeMax", "4095"), out var mx) ? mx : 4095;
        var range = rMax - rMin;
        if (range <= 0) range = 1;

        const double W = 220;  // 캔버스 폭
        const double H = 70;   // 캔버스 높이

        var lastVals = new List<string>();

        for (int ch = 0; ch < 4; ch++)
        {
            var data = _plotData[ch];
            if (data.Count == 0)
            {
                SetPlotChannel(ch, new PointCollection());
                continue;
            }

            var pts = new PointCollection(data.Count);
            var step = data.Count > 1 ? W / (data.Count - 1) : 0;
            for (int i = 0; i < data.Count; i++)
            {
                var x = i * step;
                var y = H - ((data[i] - rMin) / range * H);
                y = Math.Clamp(y, 0, H);
                pts.Add(new Point(x, y));
            }
            SetPlotChannel(ch, pts);

            if (ch < maxCh)
                lastVals.Add($"CH{ch + 1}:{data[^1]:F0}");
        }

        PlotterLastValues = string.Join("  ", lastVals);
        PlotterSampleCount = _plotSampleTotal.ToString();
    }

    private void SetPlotChannel(int ch, PointCollection pts)
    {
        switch (ch)
        {
            case 0: PlotCh1 = pts; break;
            case 1: PlotCh2 = pts; break;
            case 2: PlotCh3 = pts; break;
            case 3: PlotCh4 = pts; break;
        }
    }
}
