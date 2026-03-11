using System.IO;
using System.Windows;
using NodeSTM32.Docs;

namespace NodeSTM32;

public partial class HelpWindow : Window
{
    public HelpWindow()
    {
        InitializeComponent();
        TryLoadExistingPdf();
    }

    private void TryLoadExistingPdf()
    {
        var pdfPath = GetPdfPath();
        if (File.Exists(pdfPath))
            PdfViewer.Navigate(new Uri(pdfPath));
    }

    private void GeneratePdf_Click(object sender, RoutedEventArgs e)
    {
        var pdfPath = GetPdfPath();
        try
        {
            TutorialPdfGenerator.Generate(pdfPath);
            PdfViewer.Navigate(new Uri(pdfPath));
            MessageBox.Show("PDF가 생성되었습니다.", "완료", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"PDF 생성 오류: {ex.Message}", "오류", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static string GetPdfPath()
    {
        var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Docs");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "NodeSTM32_Tutorial.pdf");
    }
}
