using NodeSTM32.Models.MCU;

namespace NodeSTM32.Models.Peripherals;

/// <summary>외부 주변기기 카테고리</summary>
public enum PeripheralCategory
{
    IO, Display, Motor, Memory, Sensor, Communication, Clock, Emulator
}

/// <summary>포트 방향</summary>
public enum PortDirection
{
    Input, Output
}

/// <summary>포트 신호 타입</summary>
public enum PortSignalType
{
    GPIO, UART_TX, UART_RX, SPI_SCK, SPI_MOSI, SPI_MISO, SPI_CS,
    I2C_SCL, I2C_SDA, ADC, DAC, PWM, Timer, Clock, Data, Signal, Reset
}

/// <summary>주변기기 포트 정의</summary>
public class PeripheralPort
{
    public string Name { get; set; } = "";
    public PortDirection Direction { get; set; }
    public PortSignalType SignalType { get; set; }
    public string Description { get; set; } = "";
    public ActiveLevel ActiveLevel { get; set; } = ActiveLevel.ActiveHigh;
}

/// <summary>속성 정의</summary>
public class PropertyDef
{
    public string Key { get; set; } = "";
    public string Label { get; set; } = "";
    public string Type { get; set; } = "text"; // text, number, select, boolean
    public object? DefaultValue { get; set; }
    public List<string>? Options { get; set; }
    public string Unit { get; set; } = "";
    public double Min { get; set; }
    public double Max { get; set; } = double.MaxValue;
}

/// <summary>외부 주변기기 정보 (LED, 스위치, 모터 드라이버, 디스플레이 등)</summary>
public class PeripheralInfo
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public PeripheralCategory Category { get; set; }
    public string Description { get; set; } = "";
    public string Color { get; set; } = "#4AFF4A";
    public List<PeripheralPort> Ports { get; set; } = new();
    public List<PropertyDef> Properties { get; set; } = new();
}
