using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace NodeSTM32.CodeGen;

/// <summary>C 언어 구문 강조 — FlowDocument 생성</summary>
public static class CSyntaxHighlighter
{
    // === 색상 정의 ===
    private static readonly Brush KeywordBrush = new SolidColorBrush(Color.FromRgb(86, 156, 214));    // 파랑 — C 키워드
    private static readonly Brush TypeBrush = new SolidColorBrush(Color.FromRgb(78, 201, 176));       // 청록 — 타입
    private static readonly Brush PreprocessorBrush = new SolidColorBrush(Color.FromRgb(155, 155, 155)); // 회색 — 전처리기
    private static readonly Brush StringBrush = new SolidColorBrush(Color.FromRgb(206, 145, 120));    // 주황 — 문자열
    private static readonly Brush CommentBrush = new SolidColorBrush(Color.FromRgb(106, 153, 85));    // 초록 — 주석
    private static readonly Brush NumberBrush = new SolidColorBrush(Color.FromRgb(181, 206, 168));    // 연두 — 숫자
    private static readonly Brush FunctionBrush = new SolidColorBrush(Color.FromRgb(220, 220, 170));  // 노랑 — 함수
    private static readonly Brush MacroBrush = new SolidColorBrush(Color.FromRgb(79, 193, 255));      // 하늘색 — 매크로/상수
    private static readonly Brush DefaultBrush = new SolidColorBrush(Color.FromRgb(212, 212, 212));   // 밝은 회색 — 기본

    // === 키워드 세트 ===
    private static readonly HashSet<string> Keywords = new()
    {
        "void", "int", "char", "float", "double", "long", "short", "unsigned", "signed",
        "static", "const", "volatile", "extern", "register", "auto", "inline",
        "if", "else", "while", "for", "do", "switch", "case", "default",
        "break", "continue", "return", "goto", "sizeof", "typedef", "struct", "union", "enum"
    };

    private static readonly HashSet<string> Types = new()
    {
        "uint8_t", "uint16_t", "uint32_t", "int8_t", "int16_t", "int32_t",
        "GPIO_InitTypeDef", "GPIO_TypeDef", "UART_HandleTypeDef", "USART_TypeDef",
        "SPI_HandleTypeDef", "I2C_HandleTypeDef", "TIM_HandleTypeDef",
        "ADC_HandleTypeDef", "DAC_HandleTypeDef", "DMA_HandleTypeDef",
        "CAN_HandleTypeDef", "CAN_TxHeaderTypeDef", "CAN_RxHeaderTypeDef",
        "RTC_HandleTypeDef", "RTC_TimeTypeDef", "RTC_DateTypeDef",
        "IWDG_HandleTypeDef", "WWDG_HandleTypeDef",
        "RCC_OscInitTypeDef", "RCC_ClkInitTypeDef",
        "HAL_StatusTypeDef", "FlagStatus", "ITStatus", "ErrorStatus",
        "FLASH_EraseInitTypeDef", "CAN_FilterTypeDef",
        "size_t", "bool"
    };

    private static readonly HashSet<string> Macros = new()
    {
        "GPIO_PIN_0", "GPIO_PIN_1", "GPIO_PIN_2", "GPIO_PIN_3",
        "GPIO_PIN_4", "GPIO_PIN_5", "GPIO_PIN_6", "GPIO_PIN_7",
        "GPIO_PIN_8", "GPIO_PIN_9", "GPIO_PIN_10", "GPIO_PIN_11",
        "GPIO_PIN_12", "GPIO_PIN_13", "GPIO_PIN_14", "GPIO_PIN_15",
        "GPIO_PIN_SET", "GPIO_PIN_RESET",
        "GPIO_MODE_OUTPUT_PP", "GPIO_MODE_OUTPUT_OD", "GPIO_MODE_INPUT",
        "GPIO_MODE_AF_PP", "GPIO_MODE_AF_OD", "GPIO_MODE_ANALOG",
        "GPIO_MODE_IT_RISING", "GPIO_MODE_IT_FALLING", "GPIO_MODE_IT_RISING_FALLING",
        "GPIO_NOPULL", "GPIO_PULLUP", "GPIO_PULLDOWN",
        "GPIO_SPEED_FREQ_LOW", "GPIO_SPEED_FREQ_MEDIUM", "GPIO_SPEED_FREQ_HIGH",
        "GPIOA", "GPIOB", "GPIOC", "GPIOD", "GPIOE", "GPIOF", "GPIOG",
        "ENABLE", "DISABLE", "SET", "RESET",
        "HAL_OK", "HAL_ERROR", "HAL_BUSY", "HAL_TIMEOUT",
        "RCC_OSCILLATORTYPE_HSE", "RCC_OSCILLATORTYPE_HSI", "RCC_OSCILLATORTYPE_LSE",
        "RCC_HSE_ON", "RCC_HSI_ON", "RCC_PLL_ON", "RCC_PLL_NONE",
        "RCC_PLLSOURCE_HSE", "RCC_PLLSOURCE_HSI",
        "RCC_SYSCLKSOURCE_PLLCLK", "RCC_SYSCLKSOURCE_HSE", "RCC_SYSCLKSOURCE_HSI",
        "FLASH_LATENCY_0", "FLASH_LATENCY_1", "FLASH_LATENCY_2",
        "NULL", "TRUE", "FALSE",
        "UART_WORDLENGTH_8B", "UART_WORDLENGTH_9B",
        "UART_STOPBITS_1", "UART_STOPBITS_2",
        "UART_PARITY_NONE", "UART_PARITY_EVEN", "UART_PARITY_ODD",
        "UART_HWCONTROL_NONE", "UART_HWCONTROL_RTS",
        "UART_MODE_TX_RX", "UART_MODE_TX", "UART_MODE_RX",
        "SPI_MODE_MASTER", "SPI_MODE_SLAVE",
        "SPI_DIRECTION_2LINES", "SPI_DATASIZE_8BIT", "SPI_DATASIZE_16BIT",
        "SPI_POLARITY_LOW", "SPI_POLARITY_HIGH",
        "SPI_PHASE_1EDGE", "SPI_PHASE_2EDGE",
        "SPI_NSS_SOFT", "SPI_FIRSTBIT_MSB", "SPI_FIRSTBIT_LSB",
        "TIM_COUNTERMODE_UP", "TIM_COUNTERMODE_DOWN",
        "TIM_CLOCKDIVISION_DIV1", "TIM_AUTORELOAD_PRELOAD_ENABLE",
        "TIM_CHANNEL_1", "TIM_CHANNEL_2", "TIM_CHANNEL_3", "TIM_CHANNEL_4",
        "BLACK", "WHITE", "RED", "GREEN", "BLUE"
    };

    // 토큰 패턴 (순서 중요: 주석 → 문자열 → 전처리기 → 숫자 → 식별자 → 그 외)
    private static readonly Regex TokenRegex = new(
        @"(//[^\n]*)" +                        // 한줄 주석
        @"|(\/\*[\s\S]*?\*\/)" +                // 블록 주석
        @"|(""(?:[^""\\]|\\.)*"")" +            // 문자열 ""
        @"|('(?:[^'\\]|\\.)*')" +               // 문자 ''
        @"|(#\w+)" +                            // 전처리기 (#include, #define)
        @"|(\b0[xX][0-9a-fA-F]+\b)" +           // 16진수
        @"|(\b\d+\.?\d*[fFuUlL]?\b)" +          // 10진수
        @"|(\b[A-Za-z_]\w*\s*(?=\())" +         // 함수 호출 (식별자 + 괄호)
        @"|(\b[A-Za-z_]\w*\b)" +                // 일반 식별자
        @"|([^\w\s]+|[\s]+)",                    // 연산자, 공백 등
        RegexOptions.Compiled);

    /// <summary>C 코드 문자열을 구문 강조된 FlowDocument로 변환</summary>
    public static FlowDocument Highlight(string code, Brush? bgBrush = null)
    {
        var doc = new FlowDocument
        {
            FontFamily = new FontFamily("Consolas"),
            FontSize = 12,
            PagePadding = new Thickness(8),
            LineHeight = 1
        };

        if (bgBrush != null)
            doc.Background = bgBrush;

        var para = new Paragraph { Margin = new Thickness(0), LineHeight = 16 };

        if (string.IsNullOrEmpty(code))
        {
            doc.Blocks.Add(para);
            return doc;
        }

        var matches = TokenRegex.Matches(code);
        int lastIndex = 0;

        foreach (Match m in matches)
        {
            // 매치 사이에 남은 텍스트 처리
            if (m.Index > lastIndex)
            {
                para.Inlines.Add(new Run(code[lastIndex..m.Index]) { Foreground = DefaultBrush });
            }
            lastIndex = m.Index + m.Length;

            string token = m.Value;
            Brush color;

            if (m.Groups[1].Success || m.Groups[2].Success)
            {
                // 주석 (한줄 / 블록)
                color = CommentBrush;
            }
            else if (m.Groups[3].Success || m.Groups[4].Success)
            {
                // 문자열 / 문자
                color = StringBrush;
            }
            else if (m.Groups[5].Success)
            {
                // 전처리기
                color = PreprocessorBrush;
            }
            else if (m.Groups[6].Success || m.Groups[7].Success)
            {
                // 숫자 (16진수 / 10진수)
                color = NumberBrush;
            }
            else if (m.Groups[8].Success)
            {
                // 함수 호출
                var funcName = token.TrimEnd();
                color = FunctionBrush;
                // 함수명 뒤에 공백이 있으면 분리
                if (token.Length > funcName.Length)
                {
                    para.Inlines.Add(new Run(funcName) { Foreground = color });
                    para.Inlines.Add(new Run(token[funcName.Length..]) { Foreground = DefaultBrush });
                    continue;
                }
            }
            else if (m.Groups[9].Success)
            {
                // 식별자 → 키워드/타입/매크로 분류
                var word = token;
                if (Keywords.Contains(word))
                    color = KeywordBrush;
                else if (Types.Contains(word))
                    color = TypeBrush;
                else if (Macros.Contains(word) || (word.Length > 2 && word == word.ToUpper() && word.Contains('_')))
                    color = MacroBrush;
                else
                    color = DefaultBrush;
            }
            else
            {
                // 연산자, 공백 등
                color = DefaultBrush;
            }

            para.Inlines.Add(new Run(token) { Foreground = color });
        }

        // 남은 텍스트
        if (lastIndex < code.Length)
        {
            para.Inlines.Add(new Run(code[lastIndex..]) { Foreground = DefaultBrush });
        }

        doc.Blocks.Add(para);
        return doc;
    }
}
