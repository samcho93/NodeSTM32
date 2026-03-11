namespace NodeSTM32.Models.MCU;

/// <summary>클럭 소스</summary>
public enum ClockSource
{
    HSI, HSE, PLL, MSI
}

/// <summary>클럭 트리 정보</summary>
public class ClockTree
{
    public long HSI { get; set; }
    public long HSEDefault { get; set; }
    public long HSEMin { get; set; }
    public long HSEMax { get; set; }
    public long LSI { get; set; }
    public long LSE { get; set; } = 32768;
    public long MaxSysClk { get; set; }
    public long MaxAPB1 { get; set; }
    public long MaxAPB2 { get; set; }
    public long MaxAHB { get; set; }
}

/// <summary>현재 클럭 설정 상태</summary>
public class ClockConfig
{
    public ClockSource Source { get; set; } = ClockSource.HSI;
    public long HSEFrequency { get; set; } = 8_000_000;
    public bool PLLEnabled { get; set; }
    public int PLLMultiplier { get; set; } = 9;
    public long SystemClock { get; set; } = 8_000_000;
    public long AHBClock { get; set; } = 8_000_000;
    public long APB1Clock { get; set; } = 8_000_000;
    public long APB2Clock { get; set; } = 8_000_000;
}
