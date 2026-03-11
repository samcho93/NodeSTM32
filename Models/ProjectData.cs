using System.Text.Json.Serialization;

namespace NodeSTM32.Models;

/// <summary>프로젝트 저장/불러오기 직렬화 모델</summary>
public class ProjectData
{
    public string Version { get; set; } = "1.0";
    public string? McuId { get; set; }
    public List<NodeData> HardwareNodes { get; set; } = new();
    public List<NodeData> FirmwareNodes { get; set; } = new();
    public List<ConnectionData> HardwareConnections { get; set; } = new();
    public List<ConnectionData> FirmwareConnections { get; set; } = new();
    public string GeneratedCode { get; set; } = "";
}

public class NodeData
{
    public string Id { get; set; } = "";
    public string NodeTypeName { get; set; } = "";  // "STM32", "Peripheral", "Firmware"
    public string ComponentId { get; set; } = "";
    public string? FwType { get; set; }              // FirmwareNodeType enum name
    public double X { get; set; }
    public double Y { get; set; }
    public string Title { get; set; } = "";
    public string BaseColorHex { get; set; } = "#2A5A8A";
    public Dictionary<string, string> Properties { get; set; } = new();

    // STM32 전용
    public string? ClockSource { get; set; }
    public double? HseFrequency { get; set; }
    public int? PllMultiplier { get; set; }
    public List<PeripheralInstanceData>? EnabledPeripherals { get; set; }
    public Dictionary<string, GpioPinConfigData>? GpioPinConfigs { get; set; }
}

public class ConnectionData
{
    public string SourceNodeId { get; set; } = "";
    public string SourcePortTitle { get; set; } = "";
    public bool SourceIsOutput { get; set; } = true;
    public string TargetNodeId { get; set; } = "";
    public string TargetPortTitle { get; set; } = "";
    public bool TargetIsOutput { get; set; } = false;
}

public class PeripheralInstanceData
{
    public string Type { get; set; } = "";
    public string Name { get; set; } = "";
    public string? ConfigJson { get; set; }
}

public class GpioPinConfigData
{
    public string Mode { get; set; } = "Input";
    public string Pull { get; set; } = "NoPull";
    public string Speed { get; set; } = "Low";
    public string OutputType { get; set; } = "PushPull";
    public string? AlternateFunction { get; set; }
}
