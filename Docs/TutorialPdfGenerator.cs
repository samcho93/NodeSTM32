using System.IO;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace NodeSTM32.Docs;

/// <summary>Windows 시스템 폰트를 로드하는 PdfSharp 6.x 폰트 리졸버</summary>
internal class SystemFontResolver : IFontResolver
{
    private static readonly string FontDir =
        Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
    {
        var key = familyName.ToLowerInvariant();

        // Arial / 기본 산세리프
        if (key is "arial" or "helvetica" or "sans-serif")
        {
            if (isBold && isItalic) return new FontResolverInfo("arial-bi");
            if (isBold) return new FontResolverInfo("arial-b");
            if (isItalic) return new FontResolverInfo("arial-i");
            return new FontResolverInfo("arial");
        }

        // Consolas / 고정폭
        if (key is "consolas" or "courier new" or "monospace")
        {
            if (isBold && isItalic) return new FontResolverInfo("consolas-bi");
            if (isBold) return new FontResolverInfo("consolas-b");
            if (isItalic) return new FontResolverInfo("consolas-i");
            return new FontResolverInfo("consolas");
        }

        // 맑은 고딕 (한글)
        if (key is "malgun gothic" or "맑은 고딕")
        {
            if (isBold) return new FontResolverInfo("malgun-b");
            return new FontResolverInfo("malgun");
        }

        // 기본 fallback → Arial
        if (isBold) return new FontResolverInfo("arial-b");
        return new FontResolverInfo("arial");
    }

    public byte[]? GetFont(string faceName)
    {
        var path = faceName switch
        {
            "arial"       => Path.Combine(FontDir, "arial.ttf"),
            "arial-b"     => Path.Combine(FontDir, "arialbd.ttf"),
            "arial-i"     => Path.Combine(FontDir, "ariali.ttf"),
            "arial-bi"    => Path.Combine(FontDir, "arialbi.ttf"),
            "consolas"    => Path.Combine(FontDir, "consola.ttf"),
            "consolas-b"  => Path.Combine(FontDir, "consolab.ttf"),
            "consolas-i"  => Path.Combine(FontDir, "consolai.ttf"),
            "consolas-bi" => Path.Combine(FontDir, "consolaz.ttf"),
            "malgun"      => Path.Combine(FontDir, "malgun.ttf"),
            "malgun-b"    => Path.Combine(FontDir, "malgunbd.ttf"),
            _ => Path.Combine(FontDir, "arial.ttf")
        };

        if (File.Exists(path))
            return File.ReadAllBytes(path);

        return null;
    }
}

/// <summary>NodeSTM32 학습교재 PDF 생성기</summary>
public static class TutorialPdfGenerator
{
    private static bool _fontResolverSet;
    private static bool _fontsInitialized;

    private static void EnsureFontResolver()
    {
        if (_fontResolverSet) return;
        GlobalFontSettings.FontResolver = new SystemFontResolver();
        _fontResolverSet = true;
    }

    // 폰트는 FontResolver 등록 후에 생성해야 함 (lazy 초기화)
    private static XFont TitleFont = null!;
    private static XFont H1Font = null!;
    private static XFont H2Font = null!;
    private static XFont BodyFont = null!;
    private static XFont SmallFont = null!;
    private static XFont CodeFont = null!;
    private static XFont NodeTitleFont = null!;
    private static XFont NodePortFont = null!;

    private static void EnsureFonts()
    {
        if (_fontsInitialized) return;
        EnsureFontResolver();
        // 맑은 고딕: 한글+영문 모두 지원
        TitleFont = new XFont("Malgun Gothic", 24, XFontStyleEx.Bold);
        H1Font = new XFont("Malgun Gothic", 18, XFontStyleEx.Bold);
        H2Font = new XFont("Malgun Gothic", 14, XFontStyleEx.Bold);
        BodyFont = new XFont("Malgun Gothic", 11);
        SmallFont = new XFont("Malgun Gothic", 9);
        CodeFont = new XFont("Consolas", 10);
        NodeTitleFont = new XFont("Malgun Gothic", 10, XFontStyleEx.Bold);
        NodePortFont = new XFont("Malgun Gothic", 8);
        _fontsInitialized = true;
    }

    public static void Generate(string outputPath)
    {
        EnsureFonts();

        var doc = new PdfDocument();
        doc.Info.Title = "NodeSTM32 학습교재";
        doc.Info.Author = "NodeSTM32";

        DrawCoverPage(doc);
        DrawChapter1_Introduction(doc);
        DrawChapter2_Usage(doc);
        DrawChapter3_McuExample(doc);
        DrawChapter4_PeripheralExample(doc);
        DrawChapter5_EmulatorExample(doc);

        doc.Save(outputPath);
    }

    // === Cover Page ===
    private static void DrawCoverPage(PdfDocument doc)
    {
        var page = doc.AddPage();
        var gfx = XGraphics.FromPdfPage(page);
        double cx = page.Width / 2;

        gfx.DrawRectangle(new XSolidBrush(XColor.FromArgb(30, 30, 46)), 0, 0, page.Width, page.Height);

        gfx.DrawString("NodeSTM32", new XFont("Malgun Gothic", 36, XFontStyleEx.Bold),
            new XSolidBrush(XColor.FromArgb(74, 158, 255)), new XRect(0, 150, page.Width, 60), XStringFormats.Center);

        gfx.DrawString("노드 기반 STM32 펌웨어 시뮬레이터", new XFont("Malgun Gothic", 16),
            new XSolidBrush(XColor.FromArgb(160, 160, 192)), new XRect(0, 210, page.Width, 30), XStringFormats.Center);

        gfx.DrawString("학습교재", new XFont("Malgun Gothic", 20, XFontStyleEx.Bold),
            new XSolidBrush(XColor.FromArgb(74, 255, 138)), new XRect(0, 280, page.Width, 40), XStringFormats.Center);

        // Draw sample node diagram on cover
        DrawNodeBox(gfx, cx - 120, 360, 100, 60, "STM32F103", XColor.FromArgb(74, 110, 180),
            new[] { "NRST", "OSC" }, new[] { "PA0", "PA1", "TX" });
        DrawNodeBox(gfx, cx + 40, 350, 80, 50, "LED", XColor.FromArgb(255, 80, 80),
            new[] { "Anode" }, Array.Empty<string>());
        DrawConnection(gfx, cx - 20, 380, cx + 40, 370);

        DrawNodeBox(gfx, cx + 40, 420, 80, 50, "Serial Mon", XColor.FromArgb(74, 154, 255),
            new[] { "RX" }, Array.Empty<string>());
        DrawConnection(gfx, cx - 20, 400, cx + 40, 440);

        gfx.DrawString("v1.0 | .NET 9.0 | WPF | Nodify", SmallFont,
            new XSolidBrush(XColor.FromArgb(112, 112, 144)), new XRect(0, 550, page.Width, 20), XStringFormats.Center);

        gfx.DrawString($"Generated: {DateTime.Now:yyyy-MM-dd}", SmallFont,
            new XSolidBrush(XColor.FromArgb(112, 112, 144)), new XRect(0, 570, page.Width, 20), XStringFormats.Center);
    }

    // === Chapter 1: Introduction ===
    private static void DrawChapter1_Introduction(PdfDocument doc)
    {
        var page = doc.AddPage();
        var gfx = XGraphics.FromPdfPage(page);
        double y = 40;

        DrawH1(gfx, ref y, "Chapter 1. 프로그램 소개");

        DrawBody(gfx, ref y, page.Width,
            "NodeSTM32는 STM32 마이크로컨트롤러를 위한 노드 기반 펌웨어 시뮬레이터입니다.");
        DrawBody(gfx, ref y, page.Width,
            "CubeMX와 CubeIDE의 기능을 노드 에디터 형태로 제공하여, 직관적인 하드웨어 구성과");
        DrawBody(gfx, ref y, page.Width,
            "비주얼 프로그래밍으로 펌웨어를 개발할 수 있습니다.");
        y += 10;

        DrawH2(gfx, ref y, "기술 스택");
        DrawBody(gfx, ref y, page.Width, "- .NET 9.0 / C# 12 / WPF (Windows Presentation Foundation)");
        DrawBody(gfx, ref y, page.Width, "- Nodify 7.2.0 (노드 에디터 라이브러리)");
        DrawBody(gfx, ref y, page.Width, "- CommunityToolkit.Mvvm 8.4.0 (MVVM 패턴)");
        DrawBody(gfx, ref y, page.Width, "- PdfSharp-MigraDoc 6.2.4 (PDF 생성)");
        DrawBody(gfx, ref y, page.Width, "- STM32 HAL Library 기반 코드 생성");
        y += 10;

        DrawH2(gfx, ref y, "프로그램 구조");
        DrawBody(gfx, ref y, page.Width, "프로그램은 MVVM 패턴으로 구성됩니다:");
        DrawBody(gfx, ref y, page.Width, "- View: MainWindow.xaml (UI 레이아웃, 노드 템플릿)");
        DrawBody(gfx, ref y, page.Width, "- ViewModel: MainViewModel (커맨드, 데이터 바인딩)");
        DrawBody(gfx, ref y, page.Width, "- Model: STM32Database, PeripheralDatabase (데이터)");
        y += 10;

        DrawH2(gfx, ref y, "주요 기능");
        DrawBody(gfx, ref y, page.Width, "1. 12종 STM32 MCU 지원 (F0~H7 시리즈)");
        DrawBody(gfx, ref y, page.Width, "2. 50+ 외부 주변기기 (LED, LCD, 모터, 센서 등)");
        DrawBody(gfx, ref y, page.Width, "3. 60+ 펌웨어 노드 타입 (GPIO, UART, SPI, Timer 등)");
        DrawBody(gfx, ref y, page.Width, "4. 통신 에뮬레이터 (Serial, CAN, USB, LAN)");
        DrawBody(gfx, ref y, page.Width, "5. C 코드 자동 생성 및 컴파일");
        DrawBody(gfx, ref y, page.Width, "6. 다크/라이트 테마 지원");
        y += 20;

        // Architecture diagram
        DrawH2(gfx, ref y, "아키텍처 다이어그램");
        y += 5;
        var archX = 60.0;
        DrawBox(gfx, archX, y, 120, 40, "MainWindow\n(View)", XColor.FromArgb(74, 158, 255));
        DrawBox(gfx, archX + 160, y, 120, 40, "MainViewModel\n(ViewModel)", XColor.FromArgb(74, 255, 138));
        DrawBox(gfx, archX + 320, y, 120, 40, "Database\n(Model)", XColor.FromArgb(255, 170, 74));
        DrawArrow(gfx, archX + 120, y + 20, archX + 160, y + 20);
        DrawArrow(gfx, archX + 280, y + 20, archX + 320, y + 20);

        y += 60;
        DrawBox(gfx, archX + 80, y, 120, 35, "EditorViewModel\n(노드 에디터)", XColor.FromArgb(180, 74, 255));
        DrawBox(gfx, archX + 240, y, 120, 35, "CodeGenerator\n(코드 생성)", XColor.FromArgb(255, 74, 106));
    }

    // === Chapter 2: Usage ===
    private static void DrawChapter2_Usage(PdfDocument doc)
    {
        var page = doc.AddPage();
        var gfx = XGraphics.FromPdfPage(page);
        double y = 40;

        DrawH1(gfx, ref y, "Chapter 2. 사용법");

        DrawH2(gfx, ref y, "2.1 노드 추가");
        DrawBody(gfx, ref y, page.Width,
            "왼쪽 Component 패널에서 원하는 노드를 더블클릭하거나 에디터로 드래그합니다.");
        y += 5;

        // Node adding diagram
        DrawBox(gfx, 60, y, 100, 80, "Component\nPalette\n\nMCU\n내부기기\n주변기기", XColor.FromArgb(42, 42, 62));
        gfx.DrawString("더블클릭", SmallFont, XBrushes.Orange,
            new XRect(170, y + 30, 50, 15), XStringFormats.Center);
        DrawArrow(gfx, 160, y + 40, 230, y + 40);
        DrawNodeBox(gfx, 230, y + 15, 100, 50, "STM32F103", XColor.FromArgb(74, 110, 180),
            new[] { "NRST" }, new[] { "PA0", "PA1" });
        y += 100;

        DrawH2(gfx, ref y, "2.2 포트 연결");
        DrawBody(gfx, ref y, page.Width,
            "출력 포트(오른쪽)에서 입력 포트(왼쪽)로 드래그하여 노드를 연결합니다.");
        y += 5;

        // Connection diagram
        DrawNodeBox(gfx, 80, y, 100, 50, "STM32", XColor.FromArgb(74, 110, 180),
            Array.Empty<string>(), new[] { "PA0", "TX" });
        DrawNodeBox(gfx, 280, y, 80, 40, "LED", XColor.FromArgb(255, 80, 80),
            new[] { "Anode" }, Array.Empty<string>());
        DrawNodeBox(gfx, 280, y + 50, 100, 40, "Serial Mon", XColor.FromArgb(74, 154, 255),
            new[] { "RX" }, Array.Empty<string>());
        DrawConnection(gfx, 180, y + 18, 280, y + 18);
        DrawConnection(gfx, 180, y + 35, 280, y + 68);
        y += 110;

        DrawH2(gfx, ref y, "2.3 속성 설정");
        DrawBody(gfx, ref y, page.Width,
            "노드를 클릭하면 오른쪽 Properties 패널에서 클럭, GPIO, 주변기기 등을 설정합니다.");
        DrawBody(gfx, ref y, page.Width,
            "STM32 노드: 클럭 소스(HSI/HSE/PLL), GPIO 핀 모드, 주변기기 추가 등");
        y += 5;

        DrawH2(gfx, ref y, "2.4 코드 생성 및 컴파일");
        DrawBody(gfx, ref y, page.Width,
            "1. 'Generate Code' → HW 구성과 펌웨어 노드로부터 C 코드를 자동 생성");
        DrawBody(gfx, ref y, page.Width,
            "2. 'Compile' → 생성된 코드를 문법 검사하고 빌드 결과를 출력");
        DrawBody(gfx, ref y, page.Width,
            "3. 'Simulate' → 시뮬레이션을 시작하여 노드 상태를 실시간 업데이트");

        // Page 2
        page = doc.AddPage();
        gfx = XGraphics.FromPdfPage(page);
        y = 40;

        DrawH2(gfx, ref y, "2.5 프로그램 화면 구성");
        y += 5;

        // UI layout diagram
        var layoutX = 50.0;
        var layoutW = page.Width - 100;
        // Toolbar
        DrawBox(gfx, layoutX, y, layoutW, 25, "Toolbar: [New] [Generate] [Compile] [Simulate] [Stop] [Help] [Theme]",
            XColor.FromArgb(42, 42, 62));
        y += 30;
        // Main area
        DrawBox(gfx, layoutX, y, 100, 200, "Component\nLibrary\n\n[MCU]\n[내부기기]\n[주변기기]",
            XColor.FromArgb(42, 42, 62));
        DrawBox(gfx, layoutX + 105, y, layoutW - 220, 200,
            "Node Editor\n\n[HW 구성] [노드 펌웨어] [C 펌웨어]\n\nSTM32 ←→ LED\n  ↓\nSerial Monitor",
            XColor.FromArgb(26, 26, 42));
        DrawBox(gfx, layoutX + layoutW - 110, y, 110, 200,
            "Properties\n\nTitle\nSubtitle\n---\nSettings\n  clockSource\n  gpioMode\n---\nInputs\nOutputs",
            XColor.FromArgb(42, 42, 62));
        y += 205;
        DrawBox(gfx, layoutX, y, layoutW, 20, "Status Bar: [준비] [8 MHz]",
            XColor.FromArgb(42, 42, 62));
    }

    // === Chapter 3: MCU Example ===
    private static void DrawChapter3_McuExample(PdfDocument doc)
    {
        var page = doc.AddPage();
        var gfx = XGraphics.FromPdfPage(page);
        double y = 40;

        DrawH1(gfx, ref y, "Chapter 3. MCU 전체 기능 예제");

        DrawBody(gfx, ref y, page.Width,
            "STM32F407VG의 모든 주변기기를 활용하는 종합 예제입니다.");
        y += 5;

        DrawH2(gfx, ref y, "3.1 하드웨어 구성");
        y += 5;

        // MCU node (large, centered)
        double mcuX = 100, mcuY = y;
        DrawNodeBox(gfx, mcuX, mcuY, 140, 180, "STM32F407VG", XColor.FromArgb(74, 110, 180),
            new[] { "NRST", "OSC_IN", "OSC_OUT" },
            new[] { "PA0-GPIO", "PA1-GPIO", "PA2-TX", "PA3-RX", "PB6-SCL", "PB7-SDA", "PA5-SCK", "PA6-MISO", "PA7-MOSI" });

        // Connected peripherals
        DrawNodeBox(gfx, 320, mcuY, 80, 35, "LED (Red)", XColor.FromArgb(255, 74, 74),
            new[] { "Anode" }, Array.Empty<string>());
        DrawConnection(gfx, 240, mcuY + 48, 320, mcuY + 16);

        DrawNodeBox(gfx, 320, mcuY + 45, 100, 35, "Serial Mon", XColor.FromArgb(74, 154, 255),
            new[] { "RX" }, Array.Empty<string>());
        DrawConnection(gfx, 240, mcuY + 68, 320, mcuY + 60);

        DrawNodeBox(gfx, 320, mcuY + 90, 100, 40, "SSD1306\nOLED", XColor.FromArgb(0, 180, 255),
            new[] { "SCL", "SDA" }, Array.Empty<string>());
        DrawConnection(gfx, 240, mcuY + 88, 320, mcuY + 105);
        DrawConnection(gfx, 240, mcuY + 108, 320, mcuY + 118);

        DrawNodeBox(gfx, 320, mcuY + 140, 100, 35, "W25Q128\nFlash", XColor.FromArgb(255, 170, 74),
            new[] { "SCK", "MOSI", "MISO" }, Array.Empty<string>());
        DrawConnection(gfx, 240, mcuY + 128, 320, mcuY + 150);
        DrawConnection(gfx, 240, mcuY + 148, 320, mcuY + 160);

        DrawNodeBox(gfx, 30, mcuY + 60, 60, 35, "8MHz\nX-TAL", XColor.FromArgb(255, 200, 50),
            Array.Empty<string>(), new[] { "OUT" });
        DrawConnection(gfx, 90, mcuY + 75, 100, mcuY + 28);

        y = mcuY + 200;

        DrawH2(gfx, ref y, "3.2 펌웨어 구성");
        y += 5;

        // Firmware flow
        var fw = new[] { "main()", "HAL_Init", "Clock_Config", "GPIO_Init", "UART_Init", "I2C_Init", "SPI_Init" };
        var fwColors = new[] {
            XColor.FromArgb(26, 122, 42), XColor.FromArgb(74, 26, 122), XColor.FromArgb(90, 90, 26),
            XColor.FromArgb(26, 122, 74), XColor.FromArgb(26, 80, 140), XColor.FromArgb(26, 80, 140),
            XColor.FromArgb(26, 80, 140)
        };
        double fwX = 60;
        for (int i = 0; i < fw.Length; i++)
        {
            var w = 75.0;
            DrawBox(gfx, fwX, y, w, 25, fw[i], fwColors[i]);
            if (i < fw.Length - 1)
            {
                DrawArrow(gfx, fwX + w, y + 12, fwX + w + 5, y + 12);
                fwX += w + 8;
            }
        }

        y += 40;
        DrawBox(gfx, 60, y, 75, 25, "while(1)", XColor.FromArgb(26, 74, 122));
        DrawArrow(gfx, 135, y + 12, 150, y + 12);

        var loopNodes = new[] { "GPIO_Toggle", "UART_Send", "I2C_Write", "SPI_Read", "Delay(500)" };
        fwX = 150;
        for (int i = 0; i < loopNodes.Length; i++)
        {
            DrawBox(gfx, fwX, y, 80, 25, loopNodes[i], XColor.FromArgb(26, 100, 80));
            if (i < loopNodes.Length - 1)
            {
                DrawArrow(gfx, fwX + 80, y + 12, fwX + 85, y + 12);
                fwX += 85;
            }
        }

        y += 50;
        DrawBody(gfx, ref y, page.Width, "이 예제에서는 STM32F407VG의 다음 기능을 모두 사용합니다:");
        DrawBody(gfx, ref y, page.Width, "- GPIO: PA0 출력 (LED 제어)");
        DrawBody(gfx, ref y, page.Width, "- USART2: PA2(TX)/PA3(RX) 시리얼 통신");
        DrawBody(gfx, ref y, page.Width, "- I2C1: PB6(SCL)/PB7(SDA) OLED 디스플레이");
        DrawBody(gfx, ref y, page.Width, "- SPI1: PA5(SCK)/PA6(MISO)/PA7(MOSI) Flash 메모리");
        DrawBody(gfx, ref y, page.Width, "- PLL 클럭: 8MHz HSE → 168MHz SYSCLK");
    }

    // === Chapter 4: Peripheral Example ===
    private static void DrawChapter4_PeripheralExample(PdfDocument doc)
    {
        var page = doc.AddPage();
        var gfx = XGraphics.FromPdfPage(page);
        double y = 40;

        DrawH1(gfx, ref y, "Chapter 4. 주변기기 예제");

        DrawBody(gfx, ref y, page.Width,
            "다양한 외부 주변기기를 STM32F103C8에 연결하는 종합 예제입니다.");
        y += 5;

        DrawH2(gfx, ref y, "4.1 하드웨어 구성도");
        y += 5;

        // Central MCU
        double mcuX = 180, mcuY = y;
        DrawNodeBox(gfx, mcuX, mcuY, 120, 160, "STM32F103C8", XColor.FromArgb(74, 130, 180),
            new[] { "NRST", "ADC_IN" },
            new[] { "PA0-OUT", "PA1-PWM", "PA2-TX", "PB6-SCL", "PB7-SDA", "PA5-SCK", "PA7-MOSI" });

        // Left peripherals (input)
        DrawNodeBox(gfx, 40, mcuY + 20, 90, 35, "Temp Sensor\n(NTC)", XColor.FromArgb(74, 255, 138),
            Array.Empty<string>(), new[] { "Analog" });
        DrawConnection(gfx, 130, mcuY + 35, 180, mcuY + 28);

        // Right peripherals (output)
        DrawNodeBox(gfx, 370, mcuY, 80, 30, "LED (Red)", XColor.FromArgb(255, 74, 74),
            new[] { "Anode" }, Array.Empty<string>());
        DrawConnection(gfx, 300, mcuY + 35, 370, mcuY + 14);

        DrawNodeBox(gfx, 370, mcuY + 40, 80, 30, "Servo", XColor.FromArgb(74, 255, 138),
            new[] { "PWM" }, Array.Empty<string>());
        DrawConnection(gfx, 300, mcuY + 52, 370, mcuY + 54);

        DrawNodeBox(gfx, 370, mcuY + 80, 100, 40, "SSD1306\nOLED 128x64", XColor.FromArgb(0, 180, 255),
            new[] { "SCL", "SDA" }, Array.Empty<string>());
        DrawConnection(gfx, 300, mcuY + 87, 370, mcuY + 93);
        DrawConnection(gfx, 300, mcuY + 104, 370, mcuY + 108);

        DrawNodeBox(gfx, 370, mcuY + 130, 100, 30, "EEPROM\n(AT24C256)", XColor.FromArgb(255, 170, 74),
            new[] { "SCK", "MOSI" }, Array.Empty<string>());
        DrawConnection(gfx, 300, mcuY + 122, 370, mcuY + 137);
        DrawConnection(gfx, 300, mcuY + 139, 370, mcuY + 150);

        y = mcuY + 180;

        DrawH2(gfx, ref y, "4.2 주변기기 설명");
        y += 3;

        var peripherals = new[]
        {
            ("LED (단색)", "GPIO 출력으로 제어, Active High/Low 선택 가능"),
            ("서보 모터", "PWM 신호로 각도 제어 (0~180도)"),
            ("SSD1306 OLED", "I2C 128x64 픽셀 OLED 디스플레이"),
            ("온도 센서 (NTC)", "ADC로 아날로그 온도 값 읽기"),
            ("EEPROM (AT24C256)", "SPI 기반 비휘발성 메모리 (32KB)")
        };

        foreach (var (name, desc) in peripherals)
        {
            gfx.DrawString($"- {name}: ", H2Font, XBrushes.White, 70, y);
            gfx.DrawString(desc, BodyFont, new XSolidBrush(XColor.FromArgb(160, 160, 192)), 70, y + 16);
            y += 34;
        }

        y += 10;
        DrawH2(gfx, ref y, "4.3 펌웨어 흐름");
        y += 5;
        var flow = new[] { "main()", "Init All", "while(1)", "Read ADC", "Update OLED", "Toggle LED", "Move Servo", "Save EEPROM", "Delay" };
        fwX = 40;
        foreach (var node in flow)
        {
            var w = Math.Max(55, node.Length * 6.5);
            DrawBox(gfx, fwX, y, w, 22, node, XColor.FromArgb(26, 90, 60));
            fwX += w + 4;
            if (fwX > page.Width - 60) { fwX = 70; y += 28; }
        }
    }

    private static double fwX; // temp for flow layout

    // === Chapter 5: Emulator Example ===
    private static void DrawChapter5_EmulatorExample(PdfDocument doc)
    {
        var page = doc.AddPage();
        var gfx = XGraphics.FromPdfPage(page);
        double y = 40;

        DrawH1(gfx, ref y, "Chapter 5. 통신 에뮬레이터 예제");

        DrawBody(gfx, ref y, page.Width,
            "시리얼, CAN, USB, LAN 통신 에뮬레이터를 활용하는 예제입니다.");
        y += 5;

        DrawH2(gfx, ref y, "5.1 시리얼 통신 (UART)");
        y += 5;

        DrawNodeBox(gfx, 80, y, 120, 60, "STM32F411CE", XColor.FromArgb(74, 130, 180),
            Array.Empty<string>(), new[] { "USART1_TX", "USART2_TX" });
        DrawNodeBox(gfx, 300, y, 110, 35, "Serial Monitor", XColor.FromArgb(74, 154, 255),
            new[] { "RX" }, Array.Empty<string>());
        DrawNodeBox(gfx, 300, y + 40, 110, 35, "Serial Plotter", XColor.FromArgb(74, 170, 255),
            new[] { "RX" }, Array.Empty<string>());
        DrawConnection(gfx, 200, y + 18, 300, y + 16);
        DrawConnection(gfx, 200, y + 35, 300, y + 56);
        y += 90;

        DrawH2(gfx, ref y, "5.2 CAN 버스 통신");
        y += 5;

        DrawNodeBox(gfx, 80, y, 120, 50, "STM32F407VG", XColor.FromArgb(74, 110, 180),
            Array.Empty<string>(), new[] { "CAN_TX", "CAN_RX" });
        DrawNodeBox(gfx, 300, y, 110, 50, "CAN Bus\nEmulator", XColor.FromArgb(255, 140, 74),
            new[] { "CAN_RX" }, new[] { "CAN_TX" });
        DrawConnection(gfx, 200, y + 18, 300, y + 18);
        DrawConnection(gfx, 410, y + 35, 200, y + 35);
        y += 70;

        DrawH2(gfx, ref y, "5.3 USB 통신");
        y += 5;

        DrawNodeBox(gfx, 80, y, 120, 50, "STM32F411CE", XColor.FromArgb(74, 130, 180),
            Array.Empty<string>(), new[] { "USB_DP", "USB_DM" });
        DrawNodeBox(gfx, 300, y, 100, 40, "USB Host\nEmulator", XColor.FromArgb(184, 74, 255),
            new[] { "D+", "D-" }, Array.Empty<string>());
        DrawConnection(gfx, 200, y + 18, 300, y + 15);
        DrawConnection(gfx, 200, y + 35, 300, y + 28);
        y += 65;

        DrawH2(gfx, ref y, "5.4 Ethernet / TCP / MQTT");
        y += 5;

        DrawNodeBox(gfx, 80, y, 120, 50, "STM32H743ZI", XColor.FromArgb(180, 80, 80),
            Array.Empty<string>(), new[] { "ETH_TX", "ETH_RX" });
        DrawNodeBox(gfx, 300, y, 110, 35, "Ethernet Emu", XColor.FromArgb(74, 224, 160),
            new[] { "RX" }, new[] { "TX" });
        DrawNodeBox(gfx, 300, y + 45, 110, 35, "MQTT Client", XColor.FromArgb(74, 200, 180),
            new[] { "Data" }, Array.Empty<string>());
        DrawConnection(gfx, 200, y + 18, 300, y + 16);
        DrawConnection(gfx, 410, y + 55, 300, y + 60);
        y += 100;

        DrawBody(gfx, ref y, page.Width,
            "에뮬레이터 노드는 MCU 탭의 통신 그룹에서 추가할 수 있습니다.");
        DrawBody(gfx, ref y, page.Width,
            "시리얼 모니터: 터미널 형태로 송수신 데이터를 실시간 표시합니다.");
        DrawBody(gfx, ref y, page.Width,
            "시리얼 플로터: 수치 데이터를 그래프로 시각화합니다.");
        DrawBody(gfx, ref y, page.Width,
            "CAN Bus: CAN 2.0A/B 프레임을 송수신하고 모니터링합니다.");
        DrawBody(gfx, ref y, page.Width,
            "USB: HID, CDC, MSC 클래스를 에뮬레이션합니다.");
        DrawBody(gfx, ref y, page.Width,
            "Ethernet/TCP/MQTT: 네트워크 통신을 시뮬레이션합니다.");
    }

    // === Drawing Helpers ===

    private static void DrawH1(XGraphics gfx, ref double y, string text)
    {
        gfx.DrawString(text, H1Font, new XSolidBrush(XColor.FromArgb(74, 158, 255)), 40, y);
        y += 8;
        gfx.DrawLine(new XPen(XColor.FromArgb(74, 158, 255), 1.5), 40, y, 500, y);
        y += 16;
    }

    private static void DrawH2(XGraphics gfx, ref double y, string text)
    {
        gfx.DrawString(text, H2Font, new XSolidBrush(XColor.FromArgb(255, 170, 74)), 50, y);
        y += 20;
    }

    private static void DrawBody(XGraphics gfx, ref double y, double pageWidth, string text)
    {
        gfx.DrawString(text, BodyFont, new XSolidBrush(XColor.FromArgb(200, 200, 220)), 60, y);
        y += 16;
    }

    private static void DrawBox(XGraphics gfx, double x, double y, double w, double h, string text, XColor color)
    {
        gfx.DrawRoundedRectangle(new XPen(XColor.FromArgb(80, 80, 100)), new XSolidBrush(color), x, y, w, h, 4, 4);
        var lines = text.Split('\n');
        double ty = y + (h - lines.Length * 12) / 2 + 10;
        foreach (var line in lines)
        {
            gfx.DrawString(line, SmallFont, XBrushes.White, new XRect(x, ty, w, 12), XStringFormats.Center);
            ty += 12;
        }
    }

    private static void DrawNodeBox(XGraphics gfx, double x, double y, double w, double h,
        string title, XColor headerColor, string[] inputs, string[] outputs)
    {
        // Body
        gfx.DrawRoundedRectangle(new XPen(XColor.FromArgb(80, 80, 100)),
            new XSolidBrush(XColor.FromArgb(40, 40, 58)), x, y, w, h, 4, 4);
        // Header
        gfx.DrawRoundedRectangle(new XSolidBrush(headerColor), x + 1, y + 1, w - 2, 16, 3, 3);
        gfx.DrawString(title, NodeTitleFont, XBrushes.White, new XRect(x, y + 2, w, 14), XStringFormats.Center);

        // Input ports
        double py = y + 22;
        foreach (var port in inputs)
        {
            gfx.DrawEllipse(new XSolidBrush(XColor.FromArgb(74, 255, 138)), x - 4, py, 8, 8);
            gfx.DrawString(port, NodePortFont, new XSolidBrush(XColor.FromArgb(160, 192, 224)), x + 6, py + 7);
            py += 14;
        }

        // Output ports
        py = y + 22;
        foreach (var port in outputs)
        {
            gfx.DrawEllipse(new XSolidBrush(XColor.FromArgb(255, 170, 74)), x + w - 4, py, 8, 8);
            var size = gfx.MeasureString(port, NodePortFont);
            gfx.DrawString(port, NodePortFont, new XSolidBrush(XColor.FromArgb(160, 192, 224)), x + w - 8 - size.Width, py + 7);
            py += 14;
        }
    }

    private static void DrawConnection(XGraphics gfx, double x1, double y1, double x2, double y2)
    {
        var pen = new XPen(XColor.FromArgb(120, 153, 187, 221), 1.5);
        double midX = (x1 + x2) / 2;
        gfx.DrawBezier(pen,
            new XPoint(x1, y1), new XPoint(midX, y1),
            new XPoint(midX, y2), new XPoint(x2, y2));
    }

    private static void DrawArrow(XGraphics gfx, double x1, double y1, double x2, double y2)
    {
        var pen = new XPen(XColor.FromArgb(160, 160, 192), 1.5);
        gfx.DrawLine(pen, x1, y1, x2, y2);
        // Arrowhead
        gfx.DrawLine(pen, x2, y2, x2 - 5, y2 - 3);
        gfx.DrawLine(pen, x2, y2, x2 - 5, y2 + 3);
    }
}
