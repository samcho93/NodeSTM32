using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;

namespace NodeSTM32.ViewModels;

/// <summary>포트/커넥터 ViewModel (Nodify NodeInput/NodeOutput 바인딩)</summary>
public partial class ConnectorViewModel : ObservableObject
{
    [ObservableProperty]
    private Point _anchor;

    [ObservableProperty]
    private bool _isConnected;

    [ObservableProperty]
    private string _title = "";

    [ObservableProperty]
    private string _portType = "GPIO"; // GPIO, UART_TX, SPI, I2C 등

    [ObservableProperty]
    private bool _isInput;

    /// <summary>이 커넥터가 속한 노드</summary>
    public NodeViewModel? ParentNode { get; set; }

    /// <summary>시뮬레이션 시 현재 신호 값 (-1=비활성, 0=LOW, 1=HIGH, analog)</summary>
    [ObservableProperty]
    private double _signalValue = -1.0;

    /// <summary>시뮬레이션 활성 상태</summary>
    [ObservableProperty]
    private bool _isSimulationActive;
}
