using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using NodeSTM32.Themes;

namespace NodeSTM32.ViewModels;

/// <summary>노드 타입</summary>
public enum NodeType
{
    STM32, Peripheral, FirmwareFlow, FirmwareFunction
}

/// <summary>노드 ViewModel 기본 클래스</summary>
public partial class NodeViewModel : ObservableObject
{
    [ObservableProperty]
    private Point _location;

    [ObservableProperty]
    private string _title = "";

    [ObservableProperty]
    private string _subtitle = "";

    [ObservableProperty]
    private NodeType _nodeType;

    [ObservableProperty]
    private Brush _headerBrush = new SolidColorBrush(Color.FromRgb(42, 90, 138));

    /// <summary>원본 헤더 색상 Hex (테마 전환 시 재계산용)</summary>
    private string _baseColorHex = "#2A5A8A";

    public string BaseColorHex
    {
        get => _baseColorHex;
        set
        {
            _baseColorHex = value;
            HeaderBrush = ThemeManager.MakeHeaderBrush(value);
        }
    }

    /// <summary>테마 변경 시 HeaderBrush 재적용</summary>
    public void RefreshHeaderBrush()
    {
        HeaderBrush = ThemeManager.MakeHeaderBrush(_baseColorHex);
    }

    [ObservableProperty]
    private bool _isSelected;

    public ObservableCollection<ConnectorViewModel> Input { get; } = new();
    public ObservableCollection<ConnectorViewModel> Output { get; } = new();

    /// <summary>속성 딕셔너리 (런타임 속성 편집용)</summary>
    public ObservableDictionary Properties { get; } = new();

    /// <summary>UI 바인딩용 속성 항목 리스트</summary>
    public ObservableCollection<PropertyEntry> PropertyEntries { get; } = new();

    /// <summary>컴포넌트 ID (MCU ID 또는 Peripheral ID)</summary>
    public string ComponentId { get; set; } = "";

    /// <summary>노드 사용법 도움말 텍스트</summary>
    [ObservableProperty]
    private string _helpText = "";

    /// <summary>속성 항목 추가 헬퍼</summary>
    protected PropertyEntry AddProperty(string key, string label, string type = "text",
        object? defaultValue = null, List<string>? options = null, string unit = "")
    {
        Properties[key] = defaultValue;
        var entry = new PropertyEntry(Properties, key, label, type, options, unit);
        PropertyEntries.Add(entry);
        return entry;
    }

    public ConnectorViewModel AddInput(string title, string portType = "GPIO")
    {
        var connector = new ConnectorViewModel
        {
            Title = title,
            PortType = portType,
            IsInput = true,
            ParentNode = this
        };
        Input.Add(connector);
        return connector;
    }

    public ConnectorViewModel AddOutput(string title, string portType = "GPIO")
    {
        var connector = new ConnectorViewModel
        {
            Title = title,
            PortType = portType,
            IsInput = false,
            ParentNode = this
        };
        Output.Add(connector);
        return connector;
    }
}

/// <summary>간단한 Observable Dictionary (속성 패널용)</summary>
public class ObservableDictionary : ObservableObject
{
    private readonly Dictionary<string, object?> _dict = new();

    public object? this[string key]
    {
        get => _dict.TryGetValue(key, out var v) ? v : null;
        set
        {
            _dict[key] = value;
            OnPropertyChanged(key);
        }
    }

    public bool ContainsKey(string key) => _dict.ContainsKey(key);
    public IEnumerable<string> Keys => _dict.Keys;
    public IEnumerable<KeyValuePair<string, object?>> All => _dict;

    public T? Get<T>(string key, T? defaultValue = default)
    {
        if (_dict.TryGetValue(key, out var v) && v is T typed)
            return typed;
        return defaultValue;
    }
}

/// <summary>속성 패널 바인딩용 속성 항목</summary>
public class PropertyEntry : ObservableObject
{
    private readonly ObservableDictionary _dict;

    public string Key { get; }
    public string Label { get; }
    public string EntryType { get; } // "text", "number", "select", "boolean"
    public string Unit { get; }

    private ObservableCollection<string>? _options;
    public ObservableCollection<string>? Options
    {
        get => _options;
        set { _options = value; OnPropertyChanged(); }
    }

    public PropertyEntry(ObservableDictionary dict, string key, string label,
        string entryType = "text", List<string>? options = null, string unit = "")
    {
        _dict = dict;
        Key = key;
        Label = label;
        EntryType = entryType;
        _options = options != null ? new ObservableCollection<string>(options) : null;
        Unit = unit;
    }

    public string Value
    {
        get => _dict[Key]?.ToString() ?? "";
        set
        {
            _dict[Key] = EntryType switch
            {
                "number" => int.TryParse(value, out var n) ? n : (object)value,
                "boolean" => bool.TryParse(value, out var b) && b,
                _ => value
            };
            OnPropertyChanged();
        }
    }

    public bool BoolValue
    {
        get => _dict[Key] is true;
        set { _dict[Key] = value; OnPropertyChanged(); OnPropertyChanged(nameof(Value)); }
    }

    public bool IsSelect => EntryType == "select";
    public bool IsBoolean => EntryType == "boolean";
    public bool IsText => EntryType is "text" or "number";

    /// <summary>외부에서 값 변경 알림을 트리거 (Properties 딕셔너리 직접 변경 후 호출)</summary>
    public void RefreshValue()
    {
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(BoolValue));
    }
}
