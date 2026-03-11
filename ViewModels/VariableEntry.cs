using CommunityToolkit.Mvvm.ComponentModel;

namespace NodeSTM32.ViewModels;

/// <summary>시뮬레이션 변수 모니터용 데이터 모델</summary>
public partial class VariableEntry : ObservableObject
{
    /// <summary>변수 이름 (PA0, pinState 등)</summary>
    [ObservableProperty]
    private string _name = "";

    /// <summary>카테고리: Pin / Var</summary>
    [ObservableProperty]
    private string _category = "";

    /// <summary>실제 값 (double)</summary>
    [ObservableProperty]
    private double _value;

    /// <summary>표시 값 (HIGH/LOW 또는 숫자)</summary>
    [ObservableProperty]
    private string _displayValue = "";

    /// <summary>16진수 표시</summary>
    [ObservableProperty]
    private string _hexValue = "";
}
