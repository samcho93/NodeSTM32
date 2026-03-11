using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace NodeSTM32.ViewModels;

/// <summary>드래그 중인 연결선 ViewModel</summary>
public partial class PendingConnectionViewModel : ObservableObject
{
    private readonly EditorViewModel _editor;
    private ConnectorViewModel? _source;

    public PendingConnectionViewModel(EditorViewModel editor)
    {
        _editor = editor;
    }

    [RelayCommand]
    private void Start(ConnectorViewModel? source)
    {
        _source = source;
    }

    [RelayCommand]
    private void Finish(ConnectorViewModel? target)
    {
        if (target != null && _source != null && _source != target)
        {
            // 같은 노드 커넥터끼리 연결 방지
            if (_source.ParentNode == target.ParentNode) return;

            // 같은 방향끼리 연결 방지
            if (_source.IsInput == target.IsInput) return;

            _editor.Connect(_source, target);
        }
    }
}
