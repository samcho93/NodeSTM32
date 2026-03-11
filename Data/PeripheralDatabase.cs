using NodeSTM32.Models.MCU;
using NodeSTM32.Models.Peripherals;

namespace NodeSTM32.Data;

/// <summary>외부 주변기기 컴포넌트 데이터베이스</summary>
public static class PeripheralDatabase
{
    public static Dictionary<string, PeripheralInfo> Peripherals { get; }
    public static Dictionary<PeripheralCategory, List<PeripheralInfo>> ByCategory { get; }

    static PeripheralDatabase()
    {
        var all = CreateAllPeripherals();
        Peripherals = all.ToDictionary(p => p.Id);
        ByCategory = all.GroupBy(p => p.Category)
                        .ToDictionary(g => g.Key, g => g.ToList());
    }

    private static List<PeripheralInfo> CreateAllPeripherals()
    {
        var list = new List<PeripheralInfo>();

        // ── IO Category ──────────────────────────────────────────────
        list.AddRange(CreateIOPeripherals());

        // ── Display Category ─────────────────────────────────────────
        list.AddRange(CreateDisplayPeripherals());

        // ── Motor Category ───────────────────────────────────────────
        list.AddRange(CreateMotorPeripherals());

        // ── Memory Category ──────────────────────────────────────────
        list.AddRange(CreateMemoryPeripherals());

        // ── Sensor Category ──────────────────────────────────────────
        list.AddRange(CreateSensorPeripherals());

        // ── Communication Category ───────────────────────────────────
        list.AddRange(CreateCommunicationPeripherals());

        // ── Clock Category ───────────────────────────────────────────
        list.AddRange(CreateClockPeripherals());

        // ── Emulator Category ─────────────────────────────────────────
        list.AddRange(CreateEmulatorPeripherals());

        return list;
    }

    // ═══════════════════════════════════════════════════════════════════
    //  IO Category
    // ═══════════════════════════════════════════════════════════════════

    private static List<PeripheralInfo> CreateIOPeripherals() => new()
    {
        // ── LED_SINGLE ───────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "LED_SINGLE",
            Name = "Single LED",
            Category = PeripheralCategory.IO,
            Description = "단색 LED (Active High/Low 선택 가능)",
            Color = "#FF4444",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "ANODE",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "LED 제어 핀",
                    ActiveLevel = ActiveLevel.ActiveHigh
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "color",
                    Label = "LED Color",
                    Type = "select",
                    DefaultValue = "Red",
                    Options = new List<string> { "Red", "Green", "Blue", "Yellow", "White" }
                },
                new()
                {
                    Key = "activeLevel",
                    Label = "Active Level",
                    Type = "select",
                    DefaultValue = "ActiveHigh",
                    Options = new List<string> { "ActiveHigh", "ActiveLow" }
                }
            }
        },

        // ── LED_RGB ──────────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "LED_RGB",
            Name = "RGB LED",
            Category = PeripheralCategory.IO,
            Description = "RGB 풀컬러 LED (PWM 제어)",
            Color = "#FF44FF",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "R",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.PWM,
                    Description = "Red 채널 (PWM)"
                },
                new()
                {
                    Name = "G",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.PWM,
                    Description = "Green 채널 (PWM)"
                },
                new()
                {
                    Name = "B",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.PWM,
                    Description = "Blue 채널 (PWM)"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "type",
                    Label = "Type",
                    Type = "select",
                    DefaultValue = "CommonCathode",
                    Options = new List<string> { "CommonCathode", "CommonAnode" }
                }
            }
        },

        // ── SWITCH_PUSH ─────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "SWITCH_PUSH",
            Name = "Push Button",
            Category = PeripheralCategory.IO,
            Description = "푸시 버튼 스위치 (디바운스 설정 가능)",
            Color = "#44AA44",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "OUT",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.GPIO,
                    Description = "스위치 출력"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "activeLevel",
                    Label = "Active Level",
                    Type = "select",
                    DefaultValue = "ActiveLow",
                    Options = new List<string> { "ActiveHigh", "ActiveLow" }
                },
                new()
                {
                    Key = "debounceMs",
                    Label = "Debounce Time",
                    Type = "number",
                    DefaultValue = 20,
                    Unit = "ms",
                    Min = 0,
                    Max = 500
                }
            }
        },

        // ── SWITCH_TOGGLE ───────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "SWITCH_TOGGLE",
            Name = "Toggle Switch",
            Category = PeripheralCategory.IO,
            Description = "토글 스위치",
            Color = "#44AA44",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "OUT",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.GPIO,
                    Description = "스위치 출력"
                }
            },
            Properties = new List<PropertyDef>()
        },

        // ── SWITCH_DIP ──────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "SWITCH_DIP",
            Name = "4-bit DIP Switch",
            Category = PeripheralCategory.IO,
            Description = "4비트 DIP 스위치",
            Color = "#44AA44",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "D0",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.GPIO,
                    Description = "Bit 0"
                },
                new()
                {
                    Name = "D1",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.GPIO,
                    Description = "Bit 1"
                },
                new()
                {
                    Name = "D2",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.GPIO,
                    Description = "Bit 2"
                },
                new()
                {
                    Name = "D3",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.GPIO,
                    Description = "Bit 3"
                }
            },
            Properties = new List<PropertyDef>()
        },

        // ── BUZZER ──────────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "BUZZER",
            Name = "Buzzer",
            Category = PeripheralCategory.IO,
            Description = "부저 (Active / Passive)",
            Color = "#FFAA44",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "IN",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.PWM,
                    Description = "부저 입력 (PWM)"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "type",
                    Label = "Type",
                    Type = "select",
                    DefaultValue = "Active",
                    Options = new List<string> { "Active", "Passive" }
                },
                new()
                {
                    Key = "frequency",
                    Label = "Frequency",
                    Type = "number",
                    DefaultValue = 2700,
                    Unit = "Hz",
                    Min = 20,
                    Max = 20000
                }
            }
        },

        // ── RELAY ───────────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "RELAY",
            Name = "Relay Module",
            Category = PeripheralCategory.IO,
            Description = "릴레이 모듈",
            Color = "#4488FF",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "IN",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "릴레이 제어 입력"
                },
                new()
                {
                    Name = "COM",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.Signal,
                    Description = "Common 접점"
                },
                new()
                {
                    Name = "NO",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.Signal,
                    Description = "Normally Open 접점"
                },
                new()
                {
                    Name = "NC",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.Signal,
                    Description = "Normally Closed 접점"
                }
            },
            Properties = new List<PropertyDef>()
        },

        // ── KEYPAD_4X4 ─────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "KEYPAD_4X4",
            Name = "4x4 Matrix Keypad",
            Category = PeripheralCategory.IO,
            Description = "4x4 매트릭스 키패드",
            Color = "#44AA88",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "R1",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Row 1"
                },
                new()
                {
                    Name = "R2",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Row 2"
                },
                new()
                {
                    Name = "R3",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Row 3"
                },
                new()
                {
                    Name = "R4",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Row 4"
                },
                new()
                {
                    Name = "C1",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.GPIO,
                    Description = "Column 1"
                },
                new()
                {
                    Name = "C2",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.GPIO,
                    Description = "Column 2"
                },
                new()
                {
                    Name = "C3",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.GPIO,
                    Description = "Column 3"
                },
                new()
                {
                    Name = "C4",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.GPIO,
                    Description = "Column 4"
                }
            },
            Properties = new List<PropertyDef>()
        }
    };

    // ═══════════════════════════════════════════════════════════════════
    //  Display Category
    // ═══════════════════════════════════════════════════════════════════

    private static List<PeripheralInfo> CreateDisplayPeripherals() => new()
    {
        // ── FND_SINGLE ──────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "FND_SINGLE",
            Name = "7-Segment Display",
            Category = PeripheralCategory.Display,
            Description = "7세그먼트 디스플레이 (단일)",
            Color = "#FF6644",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "A",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Segment A"
                },
                new()
                {
                    Name = "B",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Segment B"
                },
                new()
                {
                    Name = "C",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Segment C"
                },
                new()
                {
                    Name = "D",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Segment D"
                },
                new()
                {
                    Name = "E",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Segment E"
                },
                new()
                {
                    Name = "F",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Segment F"
                },
                new()
                {
                    Name = "G",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Segment G"
                },
                new()
                {
                    Name = "DP",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Decimal Point"
                },
                new()
                {
                    Name = "COM",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Common 핀"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "type",
                    Label = "Type",
                    Type = "select",
                    DefaultValue = "CommonCathode",
                    Options = new List<string> { "CommonCathode", "CommonAnode" }
                },
                new()
                {
                    Key = "color",
                    Label = "Display Color",
                    Type = "select",
                    DefaultValue = "Red",
                    Options = new List<string> { "Red", "Green", "Blue", "Yellow" }
                }
            }
        },

        // ── LCD_1602 ────────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "LCD_1602",
            Name = "16x2 Character LCD",
            Category = PeripheralCategory.Display,
            Description = "16x2 캐릭터 LCD (HD44780 호환)",
            Color = "#22AAFF",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "RS",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Register Select"
                },
                new()
                {
                    Name = "EN",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Enable"
                },
                new()
                {
                    Name = "D4",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Data Bit 4"
                },
                new()
                {
                    Name = "D5",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Data Bit 5"
                },
                new()
                {
                    Name = "D6",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Data Bit 6"
                },
                new()
                {
                    Name = "D7",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Data Bit 7"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "mode",
                    Label = "Data Mode",
                    Type = "select",
                    DefaultValue = "4bit",
                    Options = new List<string> { "4bit", "8bit" }
                }
            }
        },

        // ── SSD1306 ─────────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "SSD1306",
            Name = "0.96\" OLED (SSD1306)",
            Category = PeripheralCategory.Display,
            Description = "0.96인치 I2C OLED 디스플레이 (SSD1306)",
            Color = "#FFCC00",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "SDA",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.I2C_SDA,
                    Description = "I2C Data"
                },
                new()
                {
                    Name = "SCL",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.I2C_SCL,
                    Description = "I2C Clock"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "address",
                    Label = "I2C Address",
                    Type = "text",
                    DefaultValue = "0x3C"
                },
                new()
                {
                    Key = "resolution",
                    Label = "Resolution",
                    Type = "select",
                    DefaultValue = "128x64",
                    Options = new List<string> { "128x64", "128x32" }
                }
            }
        },

        // ── TFT_ST7735 ─────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "TFT_ST7735",
            Name = "1.8\" TFT LCD (ST7735)",
            Category = PeripheralCategory.Display,
            Description = "1.8인치 SPI TFT 컬러 LCD (ST7735)",
            Color = "#FF8800",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "SCK",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.SPI_SCK,
                    Description = "SPI Clock"
                },
                new()
                {
                    Name = "MOSI",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.SPI_MOSI,
                    Description = "SPI Master Out"
                },
                new()
                {
                    Name = "CS",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Chip Select"
                },
                new()
                {
                    Name = "DC",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Data/Command"
                },
                new()
                {
                    Name = "RST",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Reset"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "resolution",
                    Label = "해상도",
                    Type = "select",
                    DefaultValue = "128x160",
                    Options = new List<string> { "128x160", "128x128", "80x160" }
                },
                new()
                {
                    Key = "rotation",
                    Label = "회전",
                    Type = "select",
                    DefaultValue = "0",
                    Options = new List<string> { "0", "90", "180", "270" }
                },
                new()
                {
                    Key = "colorOrder",
                    Label = "색상 순서",
                    Type = "select",
                    DefaultValue = "RGB",
                    Options = new List<string> { "RGB", "BGR" }
                },
                new()
                {
                    Key = "tabColor",
                    Label = "Tab 유형",
                    Type = "select",
                    DefaultValue = "GreenTab",
                    Options = new List<string> { "GreenTab", "RedTab", "BlackTab" }
                }
            }
        }
    };

    // ═══════════════════════════════════════════════════════════════════
    //  Motor Category
    // ═══════════════════════════════════════════════════════════════════

    private static List<PeripheralInfo> CreateMotorPeripherals() => new()
    {
        // ── MOTOR_DC ────────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "MOTOR_DC",
            Name = "DC Motor",
            Category = PeripheralCategory.Motor,
            Description = "DC 모터",
            Color = "#8844FF",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "IN1",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.PWM,
                    Description = "Motor Input 1 (PWM)"
                },
                new()
                {
                    Name = "IN2",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.PWM,
                    Description = "Motor Input 2 (PWM)"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "voltage",
                    Label = "Rated Voltage",
                    Type = "number",
                    DefaultValue = 12.0,
                    Unit = "V",
                    Min = 1.5,
                    Max = 48.0
                },
                new()
                {
                    Key = "maxRPM",
                    Label = "Max RPM",
                    Type = "number",
                    DefaultValue = 3000,
                    Unit = "RPM",
                    Min = 100,
                    Max = 50000
                }
            }
        },

        // ── MOTOR_SERVO ─────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "MOTOR_SERVO",
            Name = "Servo Motor",
            Category = PeripheralCategory.Motor,
            Description = "서보 모터 (PWM 제어)",
            Color = "#AA44FF",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "PWM",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.PWM,
                    Description = "PWM 제어 신호"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "minAngle",
                    Label = "Min Angle",
                    Type = "number",
                    DefaultValue = 0,
                    Unit = "\u00B0",
                    Min = -180,
                    Max = 0
                },
                new()
                {
                    Key = "maxAngle",
                    Label = "Max Angle",
                    Type = "number",
                    DefaultValue = 180,
                    Unit = "\u00B0",
                    Min = 0,
                    Max = 360
                }
            }
        },

        // ── MOTOR_STEPPER ───────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "MOTOR_STEPPER",
            Name = "Stepper Motor",
            Category = PeripheralCategory.Motor,
            Description = "스텝 모터 (4상)",
            Color = "#CC44AA",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "IN1",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Phase 1"
                },
                new()
                {
                    Name = "IN2",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Phase 2"
                },
                new()
                {
                    Name = "IN3",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Phase 3"
                },
                new()
                {
                    Name = "IN4",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Phase 4"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "stepsPerRevolution",
                    Label = "Steps per Revolution",
                    Type = "number",
                    DefaultValue = 200,
                    Unit = "steps",
                    Min = 20,
                    Max = 6400
                }
            }
        },

        // ── L298N ───────────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "L298N",
            Name = "L298N Motor Driver",
            Category = PeripheralCategory.Motor,
            Description = "L298N 듀얼 H-브릿지 모터 드라이버",
            Color = "#6644CC",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "IN1",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Motor A 입력 1"
                },
                new()
                {
                    Name = "IN2",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Motor A 입력 2"
                },
                new()
                {
                    Name = "IN3",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Motor B 입력 1"
                },
                new()
                {
                    Name = "IN4",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Motor B 입력 2"
                },
                new()
                {
                    Name = "ENA",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.PWM,
                    Description = "Motor A Enable (PWM)"
                },
                new()
                {
                    Name = "ENB",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.PWM,
                    Description = "Motor B Enable (PWM)"
                },
                new()
                {
                    Name = "OUT1",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.Signal,
                    Description = "Motor A 출력 1"
                },
                new()
                {
                    Name = "OUT2",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.Signal,
                    Description = "Motor A 출력 2"
                },
                new()
                {
                    Name = "OUT3",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.Signal,
                    Description = "Motor B 출력 1"
                },
                new()
                {
                    Name = "OUT4",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.Signal,
                    Description = "Motor B 출력 2"
                }
            },
            Properties = new List<PropertyDef>()
        }
    };

    // ═══════════════════════════════════════════════════════════════════
    //  Memory Category
    // ═══════════════════════════════════════════════════════════════════

    private static List<PeripheralInfo> CreateMemoryPeripherals() => new()
    {
        // ── EEPROM_24C ──────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "EEPROM_24C",
            Name = "I2C EEPROM (24Cxx)",
            Category = PeripheralCategory.Memory,
            Description = "I2C 인터페이스 EEPROM (24C 시리즈)",
            Color = "#44CCAA",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "SDA",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.I2C_SDA,
                    Description = "I2C Data"
                },
                new()
                {
                    Name = "SCL",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.I2C_SCL,
                    Description = "I2C Clock"
                },
                new()
                {
                    Name = "WP",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Write Protect"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "size",
                    Label = "Capacity",
                    Type = "select",
                    DefaultValue = "256",
                    Options = new List<string> { "2", "4", "8", "16", "32", "64", "128", "256", "512" },
                    Unit = "Kbit"
                },
                new()
                {
                    Key = "address",
                    Label = "I2C Address",
                    Type = "text",
                    DefaultValue = "0x50"
                },
                new() { Key = "chipModel",   Label = "칩 모델",       Type = "text", DefaultValue = "24C256" },
                new() { Key = "totalBytes",  Label = "총 용량",       Type = "text", DefaultValue = "32768 Bytes" },
                new() { Key = "pageSize",    Label = "페이지 크기",   Type = "text", DefaultValue = "64 Bytes" },
                new() { Key = "pageCount",   Label = "페이지 수",     Type = "text", DefaultValue = "512" },
                new() { Key = "addrBytes",   Label = "주소 바이트",   Type = "text", DefaultValue = "2" },
                new() { Key = "memAddr",     Label = "메모리 주소",   Type = "text", DefaultValue = "0x0000" },
                new() { Key = "memView",     Label = "메모리 내용",   Type = "text", DefaultValue = "FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF" }
            }
        },

        // ── FLASH_W25Q ──────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "FLASH_W25Q",
            Name = "SPI Flash (W25Qxx)",
            Category = PeripheralCategory.Memory,
            Description = "SPI NOR Flash (W25Q 시리즈)",
            Color = "#44AACC",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "CLK",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.SPI_SCK,
                    Description = "SPI Clock"
                },
                new()
                {
                    Name = "MOSI",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.SPI_MOSI,
                    Description = "SPI Master Out"
                },
                new()
                {
                    Name = "MISO",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.SPI_MISO,
                    Description = "SPI Master In"
                },
                new()
                {
                    Name = "CS",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Chip Select",
                    ActiveLevel = ActiveLevel.ActiveLow
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "size",
                    Label = "Capacity",
                    Type = "select",
                    DefaultValue = "32",
                    Options = new List<string> { "8", "16", "32", "64", "128" },
                    Unit = "Mbit"
                },
                new() { Key = "chipModel", Label = "칩 모델", Type = "text", DefaultValue = "W25Q32" },
                new() { Key = "totalKB", Label = "총 용량 (KB)", Type = "text", DefaultValue = "4096" },
                new() { Key = "sectorCount", Label = "섹터 수 (4KB)", Type = "text", DefaultValue = "1024" },
                new() { Key = "blockCount", Label = "블록 수 (64KB)", Type = "text", DefaultValue = "64" },
                new() { Key = "pageSize", Label = "페이지 크기", Type = "text", DefaultValue = "256 Bytes" },
                new() { Key = "memAddr", Label = "메모리 주소", Type = "text", DefaultValue = "0x000000" },
                new() { Key = "memView", Label = "메모리 내용", Type = "text", DefaultValue = "FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF FF" }
            }
        },

        // ── SD_CARD ─────────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "SD_CARD",
            Name = "SD Card Module",
            Category = PeripheralCategory.Memory,
            Description = "SPI 기반 SD 카드 모듈",
            Color = "#6688CC",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "CLK",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.SPI_SCK,
                    Description = "SPI Clock"
                },
                new()
                {
                    Name = "MOSI",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.SPI_MOSI,
                    Description = "SPI Master Out"
                },
                new()
                {
                    Name = "MISO",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.SPI_MISO,
                    Description = "SPI Master In"
                },
                new()
                {
                    Name = "CS",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Chip Select",
                    ActiveLevel = ActiveLevel.ActiveLow
                }
            },
            Properties = new List<PropertyDef>
            {
                new() { Key = "capacity", Label = "용량", Type = "select", DefaultValue = "4GB",
                    Options = new List<string> { "512MB", "1GB", "2GB", "4GB", "8GB", "16GB", "32GB" } },
                new() { Key = "filesystem", Label = "파일 시스템", Type = "select", DefaultValue = "FAT32",
                    Options = new List<string> { "FAT16", "FAT32" } },
                new() { Key = "spiSpeed", Label = "SPI 속도", Type = "select", DefaultValue = "18MHz",
                    Options = new List<string> { "4.5MHz", "9MHz", "18MHz", "36MHz" } },
                new() { Key = "fileCount", Label = "파일 수", Type = "text", DefaultValue = "0" },
                new() { Key = "usedSpace", Label = "사용 공간", Type = "text", DefaultValue = "0 KB" },
                new() { Key = "sdStatus", Label = "상태", Type = "text", DefaultValue = "미삽입" },
                new() { Key = "fileList", Label = "파일 목록", Type = "text", DefaultValue = "" }
            }
        }
    };

    // ═══════════════════════════════════════════════════════════════════
    //  Sensor Category
    // ═══════════════════════════════════════════════════════════════════

    private static List<PeripheralInfo> CreateSensorPeripherals() => new()
    {
        // ── SENSOR_DHT11 ────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "SENSOR_DHT11",
            Name = "DHT11 Temp/Humidity Sensor",
            Category = PeripheralCategory.Sensor,
            Description = "DHT11 온습도 센서",
            Color = "#44CC44",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "DATA",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.GPIO,
                    Description = "Data 출력"
                }
            },
            Properties = new List<PropertyDef>()
        },

        // ── SENSOR_NTC_TEMP ─────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "SENSOR_NTC_TEMP",
            Name = "NTC Thermistor",
            Category = PeripheralCategory.Sensor,
            Description = "NTC 온도센서 (아날로그 출력, ADC 읽기용)",
            Color = "#FF6644",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "OUT",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.ADC,
                    Description = "아날로그 온도 출력"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "resistance",
                    Label = "공칭 저항",
                    Type = "select",
                    DefaultValue = "10K",
                    Options = new List<string> { "1K", "5K", "10K", "47K", "100K" }
                },
                new()
                {
                    Key = "beta",
                    Label = "B 상수",
                    Type = "number",
                    DefaultValue = 3950,
                    Unit = "K"
                },
                new()
                {
                    Key = "unit",
                    Label = "단위",
                    Type = "select",
                    DefaultValue = "°C",
                    Options = new List<string> { "°C", "°F", "K" }
                }
            }
        },

        // ── SENSOR_LM35 ───────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "SENSOR_LM35",
            Name = "LM35 Temperature Sensor",
            Category = PeripheralCategory.Sensor,
            Description = "LM35 정밀 아날로그 온도센서 (10mV/°C)",
            Color = "#FF8844",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "VOUT",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.ADC,
                    Description = "아날로그 전압 출력 (10mV/°C)"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "range",
                    Label = "측정 범위",
                    Type = "select",
                    DefaultValue = "0~100°C",
                    Options = new List<string> { "-55~150°C", "0~100°C", "0~70°C" }
                },
                new()
                {
                    Key = "unit",
                    Label = "단위",
                    Type = "select",
                    DefaultValue = "°C",
                    Options = new List<string> { "°C", "°F" }
                }
            }
        },

        // ── SENSOR_HC_SR04 ──────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "SENSOR_HC_SR04",
            Name = "HC-SR04 Ultrasonic Sensor",
            Category = PeripheralCategory.Sensor,
            Description = "HC-SR04 초음파 거리 센서",
            Color = "#44CCCC",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "TRIG",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.GPIO,
                    Description = "Trigger 입력"
                },
                new()
                {
                    Name = "ECHO",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.GPIO,
                    Description = "Echo 출력"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "maxDistance",
                    Label = "Max Distance",
                    Type = "number",
                    DefaultValue = 400,
                    Unit = "cm",
                    Min = 2,
                    Max = 450
                }
            }
        },

        // ── SENSOR_MPU6050 ──────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "SENSOR_MPU6050",
            Name = "MPU6050 IMU Sensor",
            Category = PeripheralCategory.Sensor,
            Description = "MPU6050 6축 가속도/자이로 센서",
            Color = "#AACC44",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "SDA",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.I2C_SDA,
                    Description = "I2C Data"
                },
                new()
                {
                    Name = "SCL",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.I2C_SCL,
                    Description = "I2C Clock"
                },
                new()
                {
                    Name = "INT",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.GPIO,
                    Description = "Interrupt 출력",
                    ActiveLevel = ActiveLevel.ActiveLow
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "address",
                    Label = "I2C Address",
                    Type = "select",
                    DefaultValue = "0x68",
                    Options = new List<string> { "0x68", "0x69" }
                }
            }
        },

        // ── POTENTIOMETER ───────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "POTENTIOMETER",
            Name = "Potentiometer",
            Category = PeripheralCategory.Sensor,
            Description = "가변저항 (아날로그 입력)",
            Color = "#CC8844",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "OUT",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.ADC,
                    Description = "아날로그 출력 (가변)"
                }
            },
            Properties = new List<PropertyDef>()
        }
    };

    // ═══════════════════════════════════════════════════════════════════
    //  Communication Category
    // ═══════════════════════════════════════════════════════════════════

    private static List<PeripheralInfo> CreateCommunicationPeripherals() => new()
    {
        // ── UART_USB ────────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "UART_USB",
            Name = "USB-UART Converter",
            Category = PeripheralCategory.Communication,
            Description = "USB to UART 변환 모듈",
            Color = "#FF8844",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "TX",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.UART_TX,
                    Description = "UART 송신 (MCU의 RX에 연결)"
                },
                new()
                {
                    Name = "RX",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.UART_RX,
                    Description = "UART 수신 (MCU의 TX에 연결)"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "baudRate",
                    Label = "Baud Rate",
                    Type = "select",
                    DefaultValue = "115200",
                    Options = new List<string>
                    {
                        "9600", "19200", "38400", "57600",
                        "115200", "230400", "460800", "921600"
                    }
                },
                new()
                {
                    Key = "chip",
                    Label = "Converter Chip",
                    Type = "select",
                    DefaultValue = "CH340",
                    Options = new List<string> { "CH340", "CP2102", "FT232RL", "PL2303" }
                }
            }
        },

        // ── BLUETOOTH_HC05 ──────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "BLUETOOTH_HC05",
            Name = "HC-05 Bluetooth Module",
            Category = PeripheralCategory.Communication,
            Description = "HC-05 블루투스 시리얼 모듈",
            Color = "#4488FF",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "TX",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.UART_TX,
                    Description = "UART 송신 (MCU의 RX에 연결)"
                },
                new()
                {
                    Name = "RX",
                    Direction = PortDirection.Input,
                    SignalType = PortSignalType.UART_RX,
                    Description = "UART 수신 (MCU의 TX에 연결)"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "baudRate",
                    Label = "Baud Rate",
                    Type = "select",
                    DefaultValue = "9600",
                    Options = new List<string>
                    {
                        "9600", "19200", "38400", "57600", "115200"
                    }
                }
            }
        }
    };

    // ═══════════════════════════════════════════════════════════════════
    //  Clock Category
    // ═══════════════════════════════════════════════════════════════════

    private static List<PeripheralInfo> CreateClockPeripherals() => new()
    {
        // ── XTAL ────────────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "XTAL",
            Name = "Crystal Oscillator (HSE)",
            Category = PeripheralCategory.Clock,
            Description = "외부 크리스탈 오실레이터 (HSE)",
            Color = "#CCCC44",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "OSC_IN",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.Clock,
                    Description = "OSC Input (MCU OSC_IN에 연결)"
                },
                new()
                {
                    Name = "OSC_OUT",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.Clock,
                    Description = "OSC Output (MCU OSC_OUT에 연결)"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "frequency",
                    Label = "Frequency",
                    Type = "number",
                    DefaultValue = 8.0,
                    Unit = "MHz",
                    Min = 1.0,
                    Max = 50.0
                }
            }
        },

        // ── OSC_EXT ─────────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "OSC_EXT",
            Name = "External Oscillator",
            Category = PeripheralCategory.Clock,
            Description = "외부 오실레이터 (클럭 출력 전용)",
            Color = "#AAAA44",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "OUT",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.Clock,
                    Description = "Clock 출력"
                }
            },
            Properties = new List<PropertyDef>
            {
                new()
                {
                    Key = "frequency",
                    Label = "Frequency",
                    Type = "number",
                    DefaultValue = 8.0,
                    Unit = "MHz",
                    Min = 1.0,
                    Max = 100.0
                }
            }
        },

        // ── XTAL_32K ────────────────────────────────────────────────
        new PeripheralInfo
        {
            Id = "XTAL_32K",
            Name = "32.768KHz Crystal (LSE)",
            Category = PeripheralCategory.Clock,
            Description = "32.768KHz 크리스탈 (LSE, RTC용)",
            Color = "#BBBB44",
            Ports = new List<PeripheralPort>
            {
                new()
                {
                    Name = "OSC32_IN",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.Clock,
                    Description = "OSC32 Input (MCU OSC32_IN에 연결)"
                },
                new()
                {
                    Name = "OSC32_OUT",
                    Direction = PortDirection.Output,
                    SignalType = PortSignalType.Clock,
                    Description = "OSC32 Output (MCU OSC32_OUT에 연결)"
                }
            },
            Properties = new List<PropertyDef>()
        }
    };

    // ═══════════════════════════════════════════════════════════════════
    //  Emulator Category (통신 에뮬레이터)
    // ═══════════════════════════════════════════════════════════════════

    private static List<PeripheralInfo> CreateEmulatorPeripherals() => new()
    {
        // ── 시리얼 통신 에뮬레이터 ──
        new()
        {
            Id = "EmuSerialMonitor",
            Name = "시리얼 모니터",
            Category = PeripheralCategory.Emulator,
            Description = "UART 시리얼 터미널 에뮬레이터",
            Color = "#4A9AFF",
            Ports = new()
            {
                new() { Name = "TX", Direction = PortDirection.Output, SignalType = PortSignalType.UART_TX, Description = "송신 (MCU RX에 연결)" },
                new() { Name = "RX", Direction = PortDirection.Input, SignalType = PortSignalType.UART_RX, Description = "수신 (MCU TX에 연결)" }
            },
            Properties = new()
            {
                new() { Key = "baudRate", Label = "보드레이트", Type = "select", DefaultValue = "115200",
                    Options = new() { "9600", "19200", "38400", "57600", "115200", "230400", "460800", "921600" } },
                new() { Key = "dataBits", Label = "데이터 비트", Type = "select", DefaultValue = "8",
                    Options = new() { "7", "8", "9" } },
                new() { Key = "parity", Label = "패리티", Type = "select", DefaultValue = "None",
                    Options = new() { "None", "Even", "Odd" } },
                new() { Key = "stopBits", Label = "정지 비트", Type = "select", DefaultValue = "1",
                    Options = new() { "1", "1.5", "2" } },
                new() { Key = "encoding", Label = "인코딩", Type = "select", DefaultValue = "ASCII",
                    Options = new() { "ASCII", "UTF-8", "HEX" } },
                new() { Key = "newLine", Label = "줄 끝", Type = "select", DefaultValue = "CR+LF",
                    Options = new() { "None", "CR", "LF", "CR+LF" } },
                new() { Key = "echo", Label = "로컬 에코", Type = "boolean", DefaultValue = false },
                new() { Key = "sendMode", Label = "송신 모드", Type = "select", DefaultValue = "ASCII",
                    Options = new() { "ASCII", "HEX" } },
                new() { Key = "sendData", Label = "송신 데이터", Type = "text", DefaultValue = "" }
            }
        },
        new()
        {
            Id = "EmuSerialPlotter",
            Name = "시리얼 플로터",
            Category = PeripheralCategory.Emulator,
            Description = "UART 데이터 그래프 표시",
            Color = "#4AAAFF",
            Ports = new()
            {
                new() { Name = "TX", Direction = PortDirection.Output, SignalType = PortSignalType.UART_TX, Description = "송신" },
                new() { Name = "RX", Direction = PortDirection.Input, SignalType = PortSignalType.UART_RX, Description = "수신 (그래프 데이터)" }
            },
            Properties = new()
            {
                new() { Key = "baudRate", Label = "보드레이트", Type = "select", DefaultValue = "115200",
                    Options = new() { "9600", "19200", "38400", "57600", "115200", "230400" } },
                new() { Key = "channels", Label = "채널 수", Type = "select", DefaultValue = "1",
                    Options = new() { "1", "2", "3", "4" } },
                new() { Key = "separator", Label = "구분자", Type = "select", DefaultValue = ",",
                    Options = new() { ",", " ", "\t" } },
                new() { Key = "rangeMin", Label = "Y축 최소", Type = "number", DefaultValue = 0 },
                new() { Key = "rangeMax", Label = "Y축 최대", Type = "number", DefaultValue = 4095 }
            }
        },

        // ── CAN 통신 에뮬레이터 ──
        new()
        {
            Id = "EmuCANBus",
            Name = "CAN 버스 모니터",
            Category = PeripheralCategory.Emulator,
            Description = "CAN 2.0A/B 버스 에뮬레이터",
            Color = "#FF8C4A",
            Ports = new()
            {
                new() { Name = "CAN_TX", Direction = PortDirection.Output, SignalType = PortSignalType.Data, Description = "CAN TX" },
                new() { Name = "CAN_RX", Direction = PortDirection.Input, SignalType = PortSignalType.Data, Description = "CAN RX" }
            },
            Properties = new()
            {
                new() { Key = "bitRate", Label = "비트레이트", Type = "select", DefaultValue = "500 kbps",
                    Options = new() { "125 kbps", "250 kbps", "500 kbps", "1 Mbps" } },
                new() { Key = "mode", Label = "모드", Type = "select", DefaultValue = "모니터",
                    Options = new() { "모니터", "송수신", "루프백" } },
                new() { Key = "idFormat", Label = "ID 형식", Type = "select", DefaultValue = "Standard (11-bit)",
                    Options = new() { "Standard (11-bit)", "Extended (29-bit)" } },
                new() { Key = "filterEnabled", Label = "필터 사용", Type = "boolean", DefaultValue = false },
                new() { Key = "filterId", Label = "필터 ID (HEX)", Type = "text", DefaultValue = "000" },
                new() { Key = "filterMask", Label = "필터 마스크", Type = "text", DefaultValue = "7FF" }
            }
        },
        new()
        {
            Id = "EmuCANDevice",
            Name = "CAN 디바이스",
            Category = PeripheralCategory.Emulator,
            Description = "CAN 노드 시뮬레이터 (자동 응답)",
            Color = "#FF9A5A",
            Ports = new()
            {
                new() { Name = "CAN_TX", Direction = PortDirection.Output, SignalType = PortSignalType.Data, Description = "CAN TX" },
                new() { Name = "CAN_RX", Direction = PortDirection.Input, SignalType = PortSignalType.Data, Description = "CAN RX" }
            },
            Properties = new()
            {
                new() { Key = "bitRate", Label = "비트레이트", Type = "select", DefaultValue = "500 kbps",
                    Options = new() { "125 kbps", "250 kbps", "500 kbps", "1 Mbps" } },
                new() { Key = "nodeId", Label = "노드 ID (HEX)", Type = "text", DefaultValue = "010" },
                new() { Key = "responseMode", Label = "응답 모드", Type = "select", DefaultValue = "에코",
                    Options = new() { "에코", "고정 데이터", "카운터", "랜덤" } },
                new() { Key = "responseData", Label = "응답 데이터 (HEX)", Type = "text", DefaultValue = "00 11 22 33" },
                new() { Key = "autoSend", Label = "자동 전송", Type = "boolean", DefaultValue = false },
                new() { Key = "autoInterval", Label = "전송 주기", Type = "number", DefaultValue = 100, Unit = "ms" }
            }
        },

        // ── USB 에뮬레이터 ──
        new()
        {
            Id = "EmuUSBDevice",
            Name = "USB 디바이스 모니터",
            Category = PeripheralCategory.Emulator,
            Description = "USB CDC/HID 에뮬레이터",
            Color = "#B84AFF",
            Ports = new()
            {
                new() { Name = "USB_DP", Direction = PortDirection.Output, SignalType = PortSignalType.Data, Description = "USB D+" },
                new() { Name = "USB_DM", Direction = PortDirection.Output, SignalType = PortSignalType.Data, Description = "USB D-" }
            },
            Properties = new()
            {
                new() { Key = "usbClass", Label = "USB 클래스", Type = "select", DefaultValue = "CDC (Virtual COM)",
                    Options = new() { "CDC (Virtual COM)", "HID (키보드/마우스)", "MSC (저장장치)", "Custom" } },
                new() { Key = "usbSpeed", Label = "USB 속도", Type = "select", DefaultValue = "Full Speed (12 Mbps)",
                    Options = new() { "Low Speed (1.5 Mbps)", "Full Speed (12 Mbps)" } },
                new() { Key = "vid", Label = "Vendor ID", Type = "text", DefaultValue = "0x0483" },
                new() { Key = "pid", Label = "Product ID", Type = "text", DefaultValue = "0x5740" },
                new() { Key = "encoding", Label = "데이터 인코딩", Type = "select", DefaultValue = "ASCII",
                    Options = new() { "ASCII", "UTF-8", "HEX" } }
            }
        },
        new()
        {
            Id = "EmuUSBHost",
            Name = "USB 호스트",
            Category = PeripheralCategory.Emulator,
            Description = "USB 호스트 에뮬레이터 (키보드/마우스 입력)",
            Color = "#A040E0",
            Ports = new()
            {
                new() { Name = "USB_DP", Direction = PortDirection.Output, SignalType = PortSignalType.Data, Description = "USB D+" },
                new() { Name = "USB_DM", Direction = PortDirection.Output, SignalType = PortSignalType.Data, Description = "USB D-" }
            },
            Properties = new()
            {
                new() { Key = "deviceType", Label = "디바이스 타입", Type = "select", DefaultValue = "키보드",
                    Options = new() { "키보드", "마우스", "게임패드", "저장장치" } },
                new() { Key = "autoInput", Label = "자동 입력", Type = "boolean", DefaultValue = false },
                new() { Key = "inputData", Label = "입력 데이터", Type = "text", DefaultValue = "Hello STM32" }
            }
        },

        // ── LAN 통신 에뮬레이터 ──
        new()
        {
            Id = "EmuEthernet",
            Name = "이더넷 모니터",
            Category = PeripheralCategory.Emulator,
            Description = "Ethernet/TCP/IP 에뮬레이터",
            Color = "#4AE0A0",
            Ports = new()
            {
                new() { Name = "SPI_SCK", Direction = PortDirection.Input, SignalType = PortSignalType.SPI_SCK, Description = "SPI Clock (W5500 등)" },
                new() { Name = "SPI_MOSI", Direction = PortDirection.Input, SignalType = PortSignalType.SPI_MOSI, Description = "SPI MOSI" },
                new() { Name = "SPI_MISO", Direction = PortDirection.Output, SignalType = PortSignalType.SPI_MISO, Description = "SPI MISO" },
                new() { Name = "SPI_CS", Direction = PortDirection.Input, SignalType = PortSignalType.SPI_CS, Description = "SPI Chip Select" },
                new() { Name = "INT", Direction = PortDirection.Output, SignalType = PortSignalType.GPIO, Description = "인터럽트 출력" },
                new() { Name = "RST", Direction = PortDirection.Input, SignalType = PortSignalType.Reset, Description = "리셋" }
            },
            Properties = new()
            {
                new() { Key = "chip", Label = "이더넷 칩", Type = "select", DefaultValue = "W5500",
                    Options = new() { "W5500", "W5100", "ENC28J60", "LAN8720" } },
                new() { Key = "protocol", Label = "프로토콜", Type = "select", DefaultValue = "TCP Server",
                    Options = new() { "TCP Server", "TCP Client", "UDP", "DHCP", "HTTP Server" } },
                new() { Key = "ipAddress", Label = "IP 주소", Type = "text", DefaultValue = "192.168.1.100" },
                new() { Key = "subnetMask", Label = "서브넷 마스크", Type = "text", DefaultValue = "255.255.255.0" },
                new() { Key = "gateway", Label = "게이트웨이", Type = "text", DefaultValue = "192.168.1.1" },
                new() { Key = "port", Label = "포트", Type = "number", DefaultValue = 5000 },
                new() { Key = "macAddress", Label = "MAC 주소", Type = "text", DefaultValue = "00:08:DC:01:02:03" }
            }
        },
        new()
        {
            Id = "EmuTCPClient",
            Name = "TCP 클라이언트",
            Category = PeripheralCategory.Emulator,
            Description = "TCP 소켓 클라이언트 에뮬레이터",
            Color = "#3AD090",
            Ports = new()
            {
                new() { Name = "SPI_SCK", Direction = PortDirection.Input, SignalType = PortSignalType.SPI_SCK, Description = "SPI Clock" },
                new() { Name = "SPI_MOSI", Direction = PortDirection.Input, SignalType = PortSignalType.SPI_MOSI, Description = "SPI MOSI" },
                new() { Name = "SPI_MISO", Direction = PortDirection.Output, SignalType = PortSignalType.SPI_MISO, Description = "SPI MISO" },
                new() { Name = "SPI_CS", Direction = PortDirection.Input, SignalType = PortSignalType.SPI_CS, Description = "SPI CS" }
            },
            Properties = new()
            {
                new() { Key = "serverIp", Label = "서버 IP", Type = "text", DefaultValue = "192.168.1.1" },
                new() { Key = "serverPort", Label = "서버 포트", Type = "number", DefaultValue = 8080 },
                new() { Key = "protocol", Label = "프로토콜", Type = "select", DefaultValue = "TCP",
                    Options = new() { "TCP", "UDP" } },
                new() { Key = "encoding", Label = "인코딩", Type = "select", DefaultValue = "ASCII",
                    Options = new() { "ASCII", "UTF-8", "HEX" } },
                new() { Key = "autoConnect", Label = "자동 연결", Type = "boolean", DefaultValue = true },
                new() { Key = "keepAlive", Label = "Keep-Alive", Type = "boolean", DefaultValue = true }
            }
        },
        new()
        {
            Id = "EmuMQTT",
            Name = "MQTT 클라이언트",
            Category = PeripheralCategory.Emulator,
            Description = "MQTT 프로토콜 에뮬레이터 (IoT)",
            Color = "#40C880",
            Ports = new()
            {
                new() { Name = "SPI_SCK", Direction = PortDirection.Input, SignalType = PortSignalType.SPI_SCK, Description = "SPI Clock" },
                new() { Name = "SPI_MOSI", Direction = PortDirection.Input, SignalType = PortSignalType.SPI_MOSI, Description = "SPI MOSI" },
                new() { Name = "SPI_MISO", Direction = PortDirection.Output, SignalType = PortSignalType.SPI_MISO, Description = "SPI MISO" },
                new() { Name = "SPI_CS", Direction = PortDirection.Input, SignalType = PortSignalType.SPI_CS, Description = "SPI CS" }
            },
            Properties = new()
            {
                new() { Key = "broker", Label = "브로커 주소", Type = "text", DefaultValue = "192.168.1.1" },
                new() { Key = "brokerPort", Label = "브로커 포트", Type = "number", DefaultValue = 1883 },
                new() { Key = "clientId", Label = "클라이언트 ID", Type = "text", DefaultValue = "stm32_client" },
                new() { Key = "subTopic", Label = "구독 토픽", Type = "text", DefaultValue = "sensor/data" },
                new() { Key = "pubTopic", Label = "발행 토픽", Type = "text", DefaultValue = "device/status" },
                new() { Key = "qos", Label = "QoS", Type = "select", DefaultValue = "0",
                    Options = new() { "0", "1", "2" } }
            }
        }
    };
}
