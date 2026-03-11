using CommunityToolkit.Mvvm.ComponentModel;

namespace NodeSTM32.Models.MCU;

/// <summary>개별 GPIO 핀 런타임 설정</summary>
public partial class GpioPinConfig : ObservableObject
{
    public string PinName { get; set; } = "";

    [ObservableProperty]
    private PinMode _mode = PinMode.Output;

    [ObservableProperty]
    private PinOutputType _outputType = PinOutputType.PushPull;

    [ObservableProperty]
    private PinPull _pull = PinPull.NoPull;

    [ObservableProperty]
    private PinSpeed _speed = PinSpeed.Low;

    [ObservableProperty]
    private ActiveLevel _activeLevel = ActiveLevel.ActiveHigh;

    [ObservableProperty]
    private string _label = "";
}
