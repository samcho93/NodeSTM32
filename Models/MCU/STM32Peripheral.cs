namespace NodeSTM32.Models.MCU;

/// <summary>주변기기 타입</summary>
public enum PeripheralType
{
    USART, SPI, I2C, TIM, ADC, DAC, DMA, USB, CAN, RTC, IWDG, WWDG,
    SDIO, ETHERNET, QSPI, SAI, LPUART, FDCAN, CORDIC, FMAC, OPAMP, COMP
}

/// <summary>USART 설정</summary>
public class UsartConfig
{
    public int BaudRate { get; set; } = 115200;
    public int WordLength { get; set; } = 8;
    public int StopBits { get; set; } = 1;
    public string Parity { get; set; } = "None";
    public string Mode { get; set; } = "TX_RX";
    public string HwFlowCtrl { get; set; } = "None";
}

/// <summary>SPI 설정</summary>
public class SpiConfig
{
    public string Mode { get; set; } = "Master";
    public int BaudPrescaler { get; set; } = 256;
    public string CPOL { get; set; } = "Low";
    public string CPHA { get; set; } = "1Edge";
    public int DataSize { get; set; } = 8;
    public string FirstBit { get; set; } = "MSB";
}

/// <summary>I2C 설정</summary>
public class I2cConfig
{
    public int ClockSpeed { get; set; } = 100000;
    public string AddressMode { get; set; } = "7bit";
    public int OwnAddress { get; set; } = 0;
}

/// <summary>Timer 설정</summary>
public class TimerConfig
{
    public int Prescaler { get; set; } = 7199;
    public int Period { get; set; } = 999;
    public string CounterMode { get; set; } = "UP";
    public int ClockDivision { get; set; } = 1;
    public bool AutoReload { get; set; } = true;
    public string Mode { get; set; } = "Base"; // Base, PWM, InputCapture, OutputCompare
}

/// <summary>ADC 설정</summary>
public class AdcConfig
{
    public int Resolution { get; set; } = 12;
    public bool ScanMode { get; set; } = false;
    public bool ContinuousMode { get; set; } = false;
    public List<int> Channels { get; set; } = new() { 0 };
}

/// <summary>DMA 설정</summary>
public class DmaConfig
{
    public string Mode { get; set; } = "Normal";
    public string Priority { get; set; } = "Low";
    public string Direction { get; set; } = "PeriphToMemory";
}

/// <summary>MCU에 추가된 주변기기 인스턴스</summary>
public class PeripheralInstance
{
    public string Name { get; set; } = "";
    public PeripheralType Type { get; set; }
    public object? Config { get; set; }
}
