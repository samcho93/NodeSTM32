using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace NodeSTM32.ViewModels;

/// <summary>Nodify 에디터 ViewModel (하드웨어 탭 / 펌웨어 탭 공용)</summary>
public partial class EditorViewModel : ObservableObject
{
    public ObservableCollection<NodeViewModel> Nodes { get; } = new();
    public ObservableCollection<ConnectionViewModel> Connections { get; } = new();
    public PendingConnectionViewModel PendingConnection { get; }

    public EditorViewModel()
    {
        PendingConnection = new PendingConnectionViewModel(this);
    }

    [RelayCommand]
    private void DisconnectConnector(ConnectorViewModel? connector)
    {
        if (connector == null) return;

        var connection = Connections.FirstOrDefault(
            x => x.Source == connector || x.Target == connector);
        if (connection != null)
        {
            connection.Source.IsConnected = false;
            connection.Target.IsConnected = false;
            Connections.Remove(connection);
        }
    }

    public void Connect(ConnectorViewModel source, ConnectorViewModel target)
    {
        // 이미 연결된 경우 방지
        if (Connections.Any(c =>
            (c.Source == source && c.Target == target) ||
            (c.Source == target && c.Target == source)))
            return;

        // input -> output 순서 보장
        if (source.IsInput)
            (source, target) = (target, source);

        Connections.Add(new ConnectionViewModel(source, target));
    }

    public void AddNode(NodeViewModel node)
    {
        Nodes.Add(node);
    }

    public void RemoveNode(NodeViewModel node)
    {
        // 연결된 커넥션 제거
        var toRemove = Connections
            .Where(c => c.Source.ParentNode == node || c.Target.ParentNode == node)
            .ToList();
        foreach (var conn in toRemove)
        {
            conn.Source.IsConnected = false;
            conn.Target.IsConnected = false;
            Connections.Remove(conn);
        }

        Nodes.Remove(node);
    }

    [RelayCommand]
    private void DeleteSelected()
    {
        var selected = Nodes.Where(n => n.IsSelected).ToList();
        foreach (var node in selected)
            RemoveNode(node);
    }

    public void Clear()
    {
        Connections.Clear();
        Nodes.Clear();
    }
}
