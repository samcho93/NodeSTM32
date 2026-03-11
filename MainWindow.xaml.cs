using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using NodeSTM32.CodeGen;
using NodeSTM32.ViewModels;
using Nodify;

namespace NodeSTM32;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        PreviewKeyDown += MainWindow_PreviewKeyDown;

        // 뷰포트 자동 맞춤 (첫 로딩 시)
        ContentRendered += (s, e) =>
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                // 현재 활성 탭의 에디터에 맞춤
                FitEditorToContent(HwEditor);
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        };

        // GeneratedCode 변경 시 구문 강조 적용
        DataContextChanged += (s, e) =>
        {
            if (e.OldValue is MainViewModel oldVm)
                oldVm.PropertyChanged -= OnViewModelPropertyChanged;
            if (e.NewValue is MainViewModel newVm)
            {
                newVm.PropertyChanged += OnViewModelPropertyChanged;
                UpdateSyntaxHighlighting(newVm.GeneratedCode);
            }
        };

        Loaded += (s, e) =>
        {
            if (DataContext is MainViewModel vm)
            {
                vm.PropertyChanged += OnViewModelPropertyChanged;
                UpdateSyntaxHighlighting(vm.GeneratedCode);
            }
        };
    }

    // === 코드 에디터 상태 ===
    private bool _suppressTextChanged;
    private bool _codeModifiedByUser;
    private DispatcherTimer? _highlightTimer;

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.GeneratedCode) && sender is MainViewModel vm)
        {
            _codeModifiedByUser = false;
            UpdateSyntaxHighlighting(vm.GeneratedCode);
            UpdateEditorStatus();
        }
    }

    private void UpdateSyntaxHighlighting(string? code)
    {
        if (CodeRichTextBox == null) return;
        _suppressTextChanged = true;
        var bgBrush = CodeRichTextBox.Background;
        CodeRichTextBox.Document = CSyntaxHighlighter.Highlight(code ?? "", bgBrush);
        _suppressTextChanged = false;
        UpdateLineNumbers();
    }

    /// <summary>코드 편집 시 구문 강조 지연 적용</summary>
    private void CodeRichTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressTextChanged) return;

        _codeModifiedByUser = true;
        UpdateEditorStatus();
        UpdateLineNumbers();

        // 구문 강조 지연 적용 (타이핑 중 과도한 업데이트 방지)
        _highlightTimer?.Stop();
        _highlightTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        _highlightTimer.Tick += (s, args) =>
        {
            _highlightTimer?.Stop();
            ApplyDelayedHighlighting();
        };
        _highlightTimer.Start();
    }

    private void ApplyDelayedHighlighting()
    {
        if (CodeRichTextBox == null) return;

        var text = GetRichTextBoxText();
        if (string.IsNullOrEmpty(text)) return;

        // 캐럿 위치 저장
        var caretOffset = GetCaretCharOffset();

        _suppressTextChanged = true;
        var bgBrush = CodeRichTextBox.Background;
        CodeRichTextBox.Document = CSyntaxHighlighter.Highlight(text, bgBrush);

        // 캐럿 위치 복원
        RestoreCaretPosition(caretOffset);
        _suppressTextChanged = false;

        // ViewModel에 편집된 코드 반영
        if (DataContext is MainViewModel vm)
        {
            _suppressTextChanged = true;
            vm.GeneratedCode = text;
            _suppressTextChanged = false;
        }

        UpdateLineNumbers();
    }

    /// <summary>RichTextBox에서 순수 텍스트 추출</summary>
    private string GetRichTextBoxText()
    {
        if (CodeRichTextBox?.Document == null) return "";
        var range = new TextRange(
            CodeRichTextBox.Document.ContentStart,
            CodeRichTextBox.Document.ContentEnd);
        return range.Text.TrimEnd();
    }

    /// <summary>캐럿의 문자 오프셋 계산</summary>
    private int GetCaretCharOffset()
    {
        if (CodeRichTextBox?.Document == null) return 0;
        var range = new TextRange(
            CodeRichTextBox.Document.ContentStart,
            CodeRichTextBox.CaretPosition);
        return range.Text.Length;
    }

    /// <summary>문자 오프셋으로 캐럿 위치 복원</summary>
    private void RestoreCaretPosition(int charOffset)
    {
        if (CodeRichTextBox?.Document == null) return;
        var pos = CodeRichTextBox.Document.ContentStart;
        int count = 0;
        while (pos != null && count < charOffset)
        {
            if (pos.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text)
            {
                var text = pos.GetTextInRun(LogicalDirection.Forward);
                int remaining = charOffset - count;
                if (remaining <= text.Length)
                {
                    CodeRichTextBox.CaretPosition = pos.GetPositionAtOffset(remaining)!;
                    return;
                }
                count += text.Length;
            }
            pos = pos.GetNextContextPosition(LogicalDirection.Forward);
        }
    }

    /// <summary>커서 위치 표시 업데이트</summary>
    private void CodeRichTextBox_SelectionChanged(object sender, RoutedEventArgs e)
    {
        if (CodeRichTextBox?.Document == null || CodeCursorPos == null) return;

        var caret = CodeRichTextBox.CaretPosition;
        var docStart = CodeRichTextBox.Document.ContentStart;
        var range = new TextRange(docStart, caret);
        var textBefore = range.Text;

        int line = 1;
        int col = 1;
        int lastNewline = textBefore.LastIndexOf('\n');
        if (lastNewline >= 0)
        {
            line = textBefore.Count(c => c == '\n') + 1;
            col = textBefore.Length - lastNewline;
        }
        else
        {
            col = textBefore.Length + 1;
        }

        CodeCursorPos.Text = $"Ln {line}, Col {col}";
    }

    /// <summary>줄번호 업데이트</summary>
    private void UpdateLineNumbers()
    {
        if (CodeRichTextBox?.Document == null || LineNumberBlock == null) return;

        var text = GetRichTextBoxText();
        int lineCount = Math.Max(1, text.Split('\n').Length);

        var sb = new System.Text.StringBuilder();
        for (int i = 1; i <= lineCount; i++)
            sb.AppendLine(i.ToString());

        LineNumberBlock.Text = sb.ToString().TrimEnd();
    }

    /// <summary>줄번호 스크롤 동기화</summary>
    private void CodeRichTextBox_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (LineNumberBlock == null) return;
        // RichTextBox 스크롤에 맞춰 줄번호 위치 조정
        LineNumberBlock.Margin = new Thickness(0, 4 - e.VerticalOffset, 0, 0);
    }

    /// <summary>에디터 특수 키 처리 (Tab, Ctrl+S)</summary>
    private void CodeRichTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Ctrl+S: 프로젝트 저장 (코드 에디터 내에서도 프로젝트 저장)
        if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            ViewModel.SaveProjectCommand.Execute(null);
            return;
        }

        if (e.Key == Key.Tab && !Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            e.Handled = true;
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
            {
                // Shift+Tab: 현재 줄 들여쓰기 제거
                RemoveIndent();
            }
            else
            {
                // Tab: 공백 4칸 삽입
                CodeRichTextBox.CaretPosition.InsertTextInRun("    ");
            }
        }
    }

    /// <summary>현재 줄의 앞 공백 4칸 제거</summary>
    private void RemoveIndent()
    {
        if (CodeRichTextBox == null) return;
        var caret = CodeRichTextBox.CaretPosition;
        var lineStart = caret.GetLineStartPosition(0);
        if (lineStart == null) return;

        var range = new TextRange(lineStart, caret);
        var lineText = range.Text;
        if (lineText.StartsWith("    "))
        {
            var removeRange = new TextRange(lineStart, lineStart.GetPositionAtOffset(4));
            if (removeRange != null)
                removeRange.Text = "";
        }
    }

    /// <summary>재생성 버튼 클릭: 노드에서 C 코드 다시 생성</summary>
    private void OnRegenerateCode_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.CompileCommand.Execute(null);
        _codeModifiedByUser = false;
        UpdateEditorStatus();
    }

    /// <summary>에디터 상태 표시 업데이트</summary>
    private void UpdateEditorStatus()
    {
        if (CodeEditorStatus == null) return;
        CodeEditorStatus.Text = _codeModifiedByUser ? "수정됨 ✎" : "Ready";
    }

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        // 코드 에디터에 포커스가 있으면 노드 단축키 무시
        if (CodeRichTextBox != null && CodeRichTextBox.IsKeyboardFocusWithin)
            return;

        // Delete selected node
        if (e.Key == Key.Delete)
        {
            ViewModel.DeleteSelectedNodeCommand.Execute(null);
            e.Handled = true;
        }
        // Ctrl+A: Select all nodes
        else if (e.Key == Key.A && Keyboard.Modifiers == ModifierKeys.Control)
        {
            ViewModel.SelectAllNodesCommand.Execute(null);
            e.Handled = true;
        }
        // Ctrl+D: Duplicate selected node
        else if (e.Key == Key.D && Keyboard.Modifiers == ModifierKeys.Control)
        {
            ViewModel.DuplicateSelectedNodeCommand.Execute(null);
            e.Handled = true;
        }
        // Ctrl+S: 프로젝트 저장
        else if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
        {
            ViewModel.SaveProjectCommand.Execute(null);
            e.Handled = true;
        }
        // Ctrl+Shift+S: 다른 이름으로 저장
        else if (e.Key == Key.S && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
        {
            ViewModel.SaveProjectAsCommand.Execute(null);
            e.Handled = true;
        }
        // Ctrl+O: 프로젝트 열기
        else if (e.Key == Key.O && Keyboard.Modifiers == ModifierKeys.Control)
        {
            ViewModel.OpenProjectCommand.Execute(null);
            e.Handled = true;
        }
    }

    private MainViewModel ViewModel => (MainViewModel)DataContext;

    /// <summary>Component library item mouse down - start drag</summary>
    private void ComponentItem_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is ComponentItem item)
        {
            DragDrop.DoDragDrop(fe, item, DragDropEffects.Copy);
        }
    }

    /// <summary>Allow drop on editor</summary>
    private void Editor_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(typeof(ComponentItem)))
            e.Effects = DragDropEffects.Copy;
        else
            e.Effects = DragDropEffects.None;
        e.Handled = true;
    }

    /// <summary>Drop component on editor - create node at position</summary>
    private void Editor_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(typeof(ComponentItem)) && sender is NodifyEditor editor)
        {
            var item = (ComponentItem)e.Data.GetData(typeof(ComponentItem))!;
            var screenPos = e.GetPosition(editor);

            // Convert screen position to editor coordinates
            var editorPos = new Point(
                screenPos.X / editor.ViewportZoom + editor.ViewportLocation.X,
                screenPos.Y / editor.ViewportZoom + editor.ViewportLocation.Y);

            if (item.Type == "stm32")
                ViewModel.AddSTM32Node(item.Id, editorPos);
            else if (item.Type == "peripheral")
                ViewModel.AddPeripheralNode(item.Id, editorPos);
            else if (item.Type == "firmware" && Enum.TryParse<FirmwareNodeType>(item.Id, out var fwType))
                ViewModel.AddFirmwareNode(fwType, editorPos);
        }
    }

    /// <summary>에디터 뷰포트를 모든 노드가 보이도록 맞춤</summary>
    private void FitEditorToContent(NodifyEditor editor)
    {
        var vm = ViewModel;
        var nodes = editor == HwEditor ? vm.HardwareEditor.Nodes : vm.FirmwareEditor.Nodes;
        if (nodes.Count == 0) return;

        // 모든 노드의 바운딩 박스 계산
        double minX = double.MaxValue, minY = double.MaxValue;
        double maxX = double.MinValue, maxY = double.MinValue;
        foreach (var node in nodes)
        {
            var loc = node.Location;
            minX = Math.Min(minX, loc.X);
            minY = Math.Min(minY, loc.Y);
            // 노드 크기 추정 (실제 렌더 후 크기를 알 수 없으므로 넉넉하게)
            maxX = Math.Max(maxX, loc.X + 400);
            maxY = Math.Max(maxY, loc.Y + 500);
        }

        // 에디터 크기
        double editorW = editor.ActualWidth;
        double editorH = editor.ActualHeight;
        if (editorW <= 0 || editorH <= 0) return;

        // 적절한 줌 레벨 계산 (여백 포함)
        double contentW = maxX - minX + 100; // 50px 여백 양쪽
        double contentH = maxY - minY + 100;
        double zoomX = editorW / contentW;
        double zoomY = editorH / contentH;
        double zoom = Math.Min(zoomX, zoomY);
        zoom = Math.Max(0.3, Math.Min(zoom, 1.5)); // 0.3 ~ 1.5 범위 제한

        // 뷰포트 설정: 콘텐츠 중심으로
        double centerX = (minX + maxX) / 2;
        double centerY = (minY + maxY) / 2;
        editor.ViewportZoom = zoom;
        editor.ViewportLocation = new Point(
            centerX - editorW / (2 * zoom),
            centerY - editorH / (2 * zoom));
    }

    /// <summary>Track node selection for properties panel</summary>
    private void Editor_PreviewMouseUp(object sender, MouseButtonEventArgs e)
    {
        // Walk up the visual tree from clicked element to find an ItemContainer
        var element = e.OriginalSource as DependencyObject;
        while (element != null)
        {
            if (element is ItemContainer container && container.DataContext is NodeViewModel node)
            {
                ViewModel.SelectedNode = node;
                return;
            }
            element = VisualTreeHelper.GetParent(element);
        }
    }
}
