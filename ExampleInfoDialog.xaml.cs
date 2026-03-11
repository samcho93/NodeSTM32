using System.Windows;

namespace NodeSTM32;

public partial class ExampleInfoDialog : Window
{
    public bool IsConfirmed { get; private set; }

    public ExampleInfoDialog()
    {
        InitializeComponent();
    }

    public void SetInfo(string title, string mcu, string description, string components, string learnPoints)
    {
        TitleText.Text = title;
        McuChip.Text = mcu;
        DescText.Text = description;
        ComponentsText.Text = components;
        LearnText.Text = learnPoints;
    }

    private void Load_Click(object sender, RoutedEventArgs e)
    {
        IsConfirmed = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        IsConfirmed = false;
        Close();
    }

    /// <summary>정적 헬퍼: 예제 설명 팝업을 띄우고 결과 반환</summary>
    public static bool Show(Window owner, string title, string mcu,
        string description, string components, string learnPoints)
    {
        var dlg = new ExampleInfoDialog();
        dlg.Owner = owner;
        dlg.SetInfo(title, mcu, description, components, learnPoints);
        dlg.ShowDialog();
        return dlg.IsConfirmed;
    }
}
