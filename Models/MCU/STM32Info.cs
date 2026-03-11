namespace NodeSTM32.Models.MCU;

/// <summary>STM32 MCU 기본 정보</summary>
public class STM32Info
{
    public string Name { get; set; } = "";
    public string Series { get; set; } = "";
    public string Core { get; set; } = "";
    public long MaxClock { get; set; }
    public int FlashKB { get; set; }
    public int RamKB { get; set; }
    public string Package { get; set; } = "";
    public string Color { get; set; } = "#2A5A8A";
    public Dictionary<string, List<string>> Peripherals { get; set; } = new();
    public List<STM32Pin> Pins { get; set; } = new();
    public ClockTree ClockTree { get; set; } = new();
}
