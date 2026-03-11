namespace NodeSTM32.Models.MCU;

/// <summary>핀 모드</summary>
public enum PinMode
{
    Input, Output, AlternateFunction, Analog
}

/// <summary>핀 출력 타입</summary>
public enum PinOutputType
{
    PushPull, OpenDrain
}

/// <summary>핀 풀업/다운</summary>
public enum PinPull
{
    NoPull, PullUp, PullDown
}

/// <summary>핀 속도</summary>
public enum PinSpeed
{
    Low, Medium, High, VeryHigh
}

/// <summary>Active 레벨</summary>
public enum ActiveLevel
{
    ActiveHigh, ActiveLow
}

/// <summary>STM32 핀 정보</summary>
public class STM32Pin
{
    public string Name { get; set; } = "";
    public char Port { get; set; }
    public int PinNumber { get; set; }
    public List<string> Functions { get; set; } = new();
    public string CurrentFunction { get; set; } = "GPIO";
    public PinMode Mode { get; set; } = PinMode.Input;
    public PinOutputType OutputType { get; set; } = PinOutputType.PushPull;
    public PinPull Pull { get; set; } = PinPull.NoPull;
    public PinSpeed Speed { get; set; } = PinSpeed.Low;
    public ActiveLevel ActiveLevel { get; set; } = ActiveLevel.ActiveHigh;
    public bool IsGPIOOnly => Functions.Count == 1 && Functions[0] == "GPIO";
}
