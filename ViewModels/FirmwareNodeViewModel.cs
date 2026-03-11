using CommunityToolkit.Mvvm.ComponentModel;

namespace NodeSTM32.ViewModels;

/// <summary>펌웨어 노드 타입 - STM32 내장 기능 전체 지원</summary>
public enum FirmwareNodeType
{
    // === 흐름 제어 ===
    Start, WhileLoop, ForLoop, IfCondition, Delay, FunctionCall, Return,

    // === 초기화 ===
    HalInit, ClockInit, GpioInit,
    UartInit, SpiInit, I2cInit, TimerInit, AdcInit, DacInit,
    DmaInit, CanInit, RtcInit, UsbDeviceInit,

    // === GPIO ===
    GpioWrite, GpioRead, GpioToggle,

    // === UART/USART ===
    UartSend, UartReceive, UartSendDMA, UartReceiveDMA, UartSendIT,

    // === SPI ===
    SpiTransmit, SpiReceive, SpiTransmitReceive, SpiTransmitDMA,

    // === I2C ===
    I2cWrite, I2cRead, I2cMemWrite, I2cMemRead,

    // === Timer ===
    TimerStart, TimerStop, PwmSetDuty, TimerGetCounter, InputCapture, EncoderRead,

    // === ADC ===
    AdcRead, AdcStartDMA,

    // === DAC ===
    DacWrite, DacStartDMA,

    // === DMA ===
    DmaConfig, DmaStart, DmaStop,

    // === CAN / FDCAN ===
    CanSend, CanReceive, CanFilterConfig,

    // === USB ===
    UsbInit, UsbSend, UsbReceive,

    // === RTC ===
    RtcSetTime, RtcGetTime, RtcSetAlarm,

    // === Watchdog ===
    IwdgInit, IwdgRefresh, WwdgInit,

    // === Internal Flash ===
    FlashRead, FlashWrite, FlashErase,

    // === NVIC / EXTI ===
    NvicConfig, ExtiConfig,

    // === LCD/Display 드라이버 ===
    LcdInit, LcdClear, LcdSetCursor, LcdPrint, LcdDrawString, LcdFillScreen,

    // === 7-Segment (FND) 드라이버 ===
    FndDisplay,

    // === SPI Flash (W25Q) 드라이버 ===
    SpiFlashWrite, SpiFlashRead, SpiFlashErase,

    // === SD Card (FatFS) 드라이버 ===
    SdMount, SdFileOpen, SdFileWrite, SdFileRead, SdFileClose,

    // === 스텝 모터 드라이버 ===
    StepperStep,

    // === 센서 드라이버 ===
    DhtRead, UltrasonicMeasure, Mpu6050Init, Mpu6050Read, AdcSensorRead,

    // === 데이터 ===
    Variable, Math, InterruptHandler
}

/// <summary>펌웨어 프로그래밍용 노드 ViewModel</summary>
public partial class FirmwareNodeViewModel : NodeViewModel
{
    [ObservableProperty]
    private FirmwareNodeType _fwType;

    /// <summary>이 노드가 요구하는 주변기기 타입 (null이면 기본 노드)</summary>
    public string? RequiredPeripheral { get; set; }

    public FirmwareNodeViewModel()
    {
        NodeType = NodeType.FirmwareFunction;
    }

    public static FirmwareNodeViewModel Create(FirmwareNodeType type)
    {
        var node = new FirmwareNodeViewModel { FwType = type };

        switch (type)
        {
            // ========== 흐름 제어 ==========
            case FirmwareNodeType.Start:
                node.Title = "main()";
                node.Subtitle = "프로그램 시작";
                node.NodeType = NodeType.FirmwareFlow;
                node.BaseColorHex = "#1A7A2A";
                node.AddOutput("시작", "Signal");
                break;

            case FirmwareNodeType.WhileLoop:
                node.Title = "while(1)";
                node.Subtitle = "무한 루프";
                node.NodeType = NodeType.FirmwareFlow;
                node.BaseColorHex = "#1A4A7A";
                node.AddInput("입력", "Signal");
                node.AddOutput("본문", "Signal");
                node.AddInput("반복", "Signal");
                node.AddProperty("condition", "조건식", "text", "1");
                break;

            case FirmwareNodeType.ForLoop:
                node.Title = "for(...)";
                node.Subtitle = "반복문";
                node.NodeType = NodeType.FirmwareFlow;
                node.BaseColorHex = "#1A5A8A";
                node.AddInput("입력", "Signal");
                node.AddOutput("본문", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("init", "초기화", "text", "int i = 0");
                node.AddProperty("condition", "조건식", "text", "i < 10");
                node.AddProperty("increment", "증감", "text", "i++");
                break;

            case FirmwareNodeType.IfCondition:
                node.Title = "if(...)";
                node.Subtitle = "조건 분기";
                node.NodeType = NodeType.FirmwareFlow;
                node.BaseColorHex = "#7A7A1A";
                node.AddInput("실행", "Signal");
                node.AddInput("조건값", "Data");
                node.AddOutput("True", "Signal");
                node.AddOutput("False", "Signal");
                node.AddProperty("condition", "조건식", "text", "value == GPIO_PIN_SET");
                break;

            case FirmwareNodeType.Delay:
                node.Title = "HAL_Delay()";
                node.Subtitle = "지연 함수";
                node.BaseColorHex = "#5A3A1A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("delayMs", "지연 시간", "number", 500, unit: "ms");
                break;

            case FirmwareNodeType.FunctionCall:
                node.Title = "함수 호출";
                node.Subtitle = "사용자 정의 함수";
                node.NodeType = NodeType.FirmwareFlow;
                node.BaseColorHex = "#2A5A2A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddInput("인자", "Data");
                node.AddOutput("반환값", "Data");
                node.AddProperty("funcName", "함수명", "text", "MyFunction");
                node.AddProperty("returnType", "반환 타입", "select", "void",
                    options: new() { "void", "uint8_t", "uint16_t", "uint32_t", "int", "float", "HAL_StatusTypeDef" });
                break;

            case FirmwareNodeType.Return:
                node.Title = "return";
                node.Subtitle = "함수 반환";
                node.NodeType = NodeType.FirmwareFlow;
                node.BaseColorHex = "#5A2A2A";
                node.AddInput("실행", "Signal");
                node.AddInput("값", "Data");
                break;

            // ========== 초기화 ==========
            case FirmwareNodeType.HalInit:
                node.Title = "HAL_Init()";
                node.Subtitle = "HAL 초기화";
                node.BaseColorHex = "#4A1A7A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                break;

            case FirmwareNodeType.ClockInit:
                node.Title = "SystemClock_Config()";
                node.Subtitle = "클럭 설정";
                node.BaseColorHex = "#5A5A1A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                break;

            case FirmwareNodeType.GpioInit:
                node.Title = "MX_GPIO_Init()";
                node.Subtitle = "GPIO 초기화";
                node.BaseColorHex = "#1A7A4A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                break;

            case FirmwareNodeType.UartInit:
                node.Title = "MX_USARTx_Init()";
                node.Subtitle = "UART 초기화";
                node.RequiredPeripheral = "USART";
                node.BaseColorHex = "#7A4A0A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("uart", "UART 핸들", "select", "huart1",
                    options: new() { "huart1", "huart2", "huart3", "huart4", "huart5", "huart6" });
                node.AddProperty("baudRate", "보드레이트", "select", "115200",
                    options: new() { "9600", "19200", "38400", "57600", "115200", "230400", "460800", "921600" });
                node.AddProperty("wordLength", "데이터 비트", "select", "UART_WORDLENGTH_8B",
                    options: new() { "UART_WORDLENGTH_8B", "UART_WORDLENGTH_9B" });
                node.AddProperty("stopBits", "정지 비트", "select", "UART_STOPBITS_1",
                    options: new() { "UART_STOPBITS_1", "UART_STOPBITS_2" });
                node.AddProperty("parity", "패리티", "select", "UART_PARITY_NONE",
                    options: new() { "UART_PARITY_NONE", "UART_PARITY_EVEN", "UART_PARITY_ODD" });
                node.AddProperty("flowControl", "흐름제어", "select", "UART_HWCONTROL_NONE",
                    options: new() { "UART_HWCONTROL_NONE", "UART_HWCONTROL_RTS", "UART_HWCONTROL_CTS", "UART_HWCONTROL_RTS_CTS" });
                node.AddProperty("mode", "모드", "select", "UART_MODE_TX_RX",
                    options: new() { "UART_MODE_TX_RX", "UART_MODE_TX", "UART_MODE_RX" });
                break;

            case FirmwareNodeType.SpiInit:
                node.Title = "MX_SPIx_Init()";
                node.Subtitle = "SPI 초기화";
                node.RequiredPeripheral = "SPI";
                node.BaseColorHex = "#4A0A6A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("spi", "SPI 핸들", "select", "hspi1",
                    options: new() { "hspi1", "hspi2", "hspi3", "hspi4" });
                node.AddProperty("mode", "마스터/슬레이브", "select", "SPI_MODE_MASTER",
                    options: new() { "SPI_MODE_MASTER", "SPI_MODE_SLAVE" });
                node.AddProperty("direction", "방향", "select", "SPI_DIRECTION_2LINES",
                    options: new() { "SPI_DIRECTION_2LINES", "SPI_DIRECTION_2LINES_RXONLY", "SPI_DIRECTION_1LINE" });
                node.AddProperty("dataSize", "데이터 크기", "select", "SPI_DATASIZE_8BIT",
                    options: new() { "SPI_DATASIZE_8BIT", "SPI_DATASIZE_16BIT" });
                node.AddProperty("cpol", "CPOL", "select", "SPI_POLARITY_LOW",
                    options: new() { "SPI_POLARITY_LOW", "SPI_POLARITY_HIGH" });
                node.AddProperty("cpha", "CPHA", "select", "SPI_PHASE_1EDGE",
                    options: new() { "SPI_PHASE_1EDGE", "SPI_PHASE_2EDGE" });
                node.AddProperty("nss", "NSS", "select", "SPI_NSS_SOFT",
                    options: new() { "SPI_NSS_SOFT", "SPI_NSS_HARD_INPUT", "SPI_NSS_HARD_OUTPUT" });
                node.AddProperty("prescaler", "프리스케일러", "select", "SPI_BAUDRATEPRESCALER_16",
                    options: new() { "SPI_BAUDRATEPRESCALER_2", "SPI_BAUDRATEPRESCALER_4", "SPI_BAUDRATEPRESCALER_8",
                        "SPI_BAUDRATEPRESCALER_16", "SPI_BAUDRATEPRESCALER_32", "SPI_BAUDRATEPRESCALER_64",
                        "SPI_BAUDRATEPRESCALER_128", "SPI_BAUDRATEPRESCALER_256" });
                node.AddProperty("firstBit", "비트 순서", "select", "SPI_FIRSTBIT_MSB",
                    options: new() { "SPI_FIRSTBIT_MSB", "SPI_FIRSTBIT_LSB" });
                break;

            case FirmwareNodeType.I2cInit:
                node.Title = "MX_I2Cx_Init()";
                node.Subtitle = "I2C 초기화";
                node.RequiredPeripheral = "I2C";
                node.BaseColorHex = "#0A4A4A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("i2c", "I2C 핸들", "select", "hi2c1",
                    options: new() { "hi2c1", "hi2c2", "hi2c3" });
                node.AddProperty("clockSpeed", "클럭 속도", "select", "100000",
                    options: new() { "100000", "400000" });
                node.AddProperty("dutyCycle", "듀티 사이클", "select", "I2C_DUTYCYCLE_2",
                    options: new() { "I2C_DUTYCYCLE_2", "I2C_DUTYCYCLE_16_9" });
                node.AddProperty("ownAddr", "자체 주소", "text", "0x00");
                node.AddProperty("addrMode", "주소 모드", "select", "I2C_ADDRESSINGMODE_7BIT",
                    options: new() { "I2C_ADDRESSINGMODE_7BIT", "I2C_ADDRESSINGMODE_10BIT" });
                node.AddProperty("dualAddr", "듀얼 주소", "select", "I2C_DUALADDRESS_DISABLE",
                    options: new() { "I2C_DUALADDRESS_DISABLE", "I2C_DUALADDRESS_ENABLE" });
                node.AddProperty("generalCall", "General Call", "select", "I2C_GENERALCALL_DISABLE",
                    options: new() { "I2C_GENERALCALL_DISABLE", "I2C_GENERALCALL_ENABLE" });
                node.AddProperty("noStretch", "No Stretch", "select", "I2C_NOSTRETCH_DISABLE",
                    options: new() { "I2C_NOSTRETCH_DISABLE", "I2C_NOSTRETCH_ENABLE" });
                break;

            case FirmwareNodeType.TimerInit:
                node.Title = "MX_TIMx_Init()";
                node.Subtitle = "타이머 초기화";
                node.RequiredPeripheral = "TIM";
                node.BaseColorHex = "#1A5A4A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("timer", "타이머 핸들", "select", "htim1",
                    options: new() { "htim1", "htim2", "htim3", "htim4", "htim5", "htim6", "htim7", "htim8" });
                node.AddProperty("prescaler", "프리스케일러", "number", 71);
                node.AddProperty("period", "주기 (ARR)", "number", 999);
                node.AddProperty("clockDiv", "클럭 분주", "select", "TIM_CLOCKDIVISION_DIV1",
                    options: new() { "TIM_CLOCKDIVISION_DIV1", "TIM_CLOCKDIVISION_DIV2", "TIM_CLOCKDIVISION_DIV4" });
                node.AddProperty("counterMode", "카운터 모드", "select", "TIM_COUNTERMODE_UP",
                    options: new() { "TIM_COUNTERMODE_UP", "TIM_COUNTERMODE_DOWN", "TIM_COUNTERMODE_CENTERALIGNED1",
                        "TIM_COUNTERMODE_CENTERALIGNED2", "TIM_COUNTERMODE_CENTERALIGNED3" });
                node.AddProperty("autoReload", "자동 리로드", "select", "Enable",
                    options: new() { "Enable", "Disable" });
                break;

            case FirmwareNodeType.AdcInit:
                node.Title = "MX_ADCx_Init()";
                node.Subtitle = "ADC 초기화";
                node.RequiredPeripheral = "ADC";
                node.BaseColorHex = "#6A1A4A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("adc", "ADC 핸들", "select", "hadc1",
                    options: new() { "hadc1", "hadc2", "hadc3" });
                node.AddProperty("resolution", "해상도", "select", "ADC_RESOLUTION_12B",
                    options: new() { "ADC_RESOLUTION_12B", "ADC_RESOLUTION_10B", "ADC_RESOLUTION_8B", "ADC_RESOLUTION_6B" });
                node.AddProperty("scanMode", "스캔 모드", "select", "DISABLE",
                    options: new() { "ENABLE", "DISABLE" });
                node.AddProperty("contMode", "연속 모드", "select", "DISABLE",
                    options: new() { "ENABLE", "DISABLE" });
                node.AddProperty("nbrOfConv", "변환 수", "number", 1);
                node.AddProperty("externalTrigger", "외부 트리거", "select", "ADC_SOFTWARE_START",
                    options: new() { "ADC_SOFTWARE_START", "ADC_EXTERNALTRIGCONV_T1_CC1", "ADC_EXTERNALTRIGCONV_T2_TRGO",
                        "ADC_EXTERNALTRIGCONV_T3_TRGO" });
                node.AddProperty("dataAlign", "데이터 정렬", "select", "ADC_DATAALIGN_RIGHT",
                    options: new() { "ADC_DATAALIGN_RIGHT", "ADC_DATAALIGN_LEFT" });
                break;

            case FirmwareNodeType.DacInit:
                node.Title = "MX_DACx_Init()";
                node.Subtitle = "DAC 초기화";
                node.RequiredPeripheral = "DAC";
                node.BaseColorHex = "#3A1A5A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("dac", "DAC 핸들", "select", "hdac1",
                    options: new() { "hdac1", "hdac2" });
                node.AddProperty("channel", "채널", "select", "DAC_CHANNEL_1",
                    options: new() { "DAC_CHANNEL_1", "DAC_CHANNEL_2" });
                node.AddProperty("trigger", "트리거", "select", "DAC_TRIGGER_NONE",
                    options: new() { "DAC_TRIGGER_NONE", "DAC_TRIGGER_T2_TRGO", "DAC_TRIGGER_T6_TRGO",
                        "DAC_TRIGGER_T7_TRGO", "DAC_TRIGGER_SOFTWARE", "DAC_TRIGGER_EXT_IT9" });
                node.AddProperty("outputBuffer", "출력 버퍼", "select", "DAC_OUTPUTBUFFER_ENABLE",
                    options: new() { "DAC_OUTPUTBUFFER_ENABLE", "DAC_OUTPUTBUFFER_DISABLE" });
                break;

            case FirmwareNodeType.DmaInit:
                node.Title = "MX_DMA_Init()";
                node.Subtitle = "DMA 초기화";
                node.RequiredPeripheral = "DMA";
                node.BaseColorHex = "#2A2A5A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("dma", "DMA 채널", "select", "DMA1_Channel1",
                    options: new() { "DMA1_Channel1", "DMA1_Channel2", "DMA1_Channel3", "DMA1_Channel4",
                        "DMA1_Channel5", "DMA1_Channel6", "DMA1_Channel7",
                        "DMA2_Channel1", "DMA2_Channel2", "DMA2_Channel3" });
                node.AddProperty("request", "요청 소스", "select", "DMA_REQUEST_0",
                    options: new() { "DMA_REQUEST_0", "DMA_REQUEST_1", "DMA_REQUEST_2", "DMA_REQUEST_3",
                        "DMA_REQUEST_4", "DMA_REQUEST_5", "DMA_REQUEST_6", "DMA_REQUEST_7" });
                node.AddProperty("direction", "전송 방향", "select", "DMA_PERIPH_TO_MEMORY",
                    options: new() { "DMA_PERIPH_TO_MEMORY", "DMA_MEMORY_TO_PERIPH", "DMA_MEMORY_TO_MEMORY" });
                node.AddProperty("periphInc", "주변기기 증가", "select", "DMA_PINC_DISABLE",
                    options: new() { "DMA_PINC_ENABLE", "DMA_PINC_DISABLE" });
                node.AddProperty("memInc", "메모리 증가", "select", "DMA_MINC_ENABLE",
                    options: new() { "DMA_MINC_ENABLE", "DMA_MINC_DISABLE" });
                node.AddProperty("periphDataAlign", "주변기기 데이터폭", "select", "DMA_PDATAALIGN_BYTE",
                    options: new() { "DMA_PDATAALIGN_BYTE", "DMA_PDATAALIGN_HALFWORD", "DMA_PDATAALIGN_WORD" });
                node.AddProperty("memDataAlign", "메모리 데이터폭", "select", "DMA_MDATAALIGN_BYTE",
                    options: new() { "DMA_MDATAALIGN_BYTE", "DMA_MDATAALIGN_HALFWORD", "DMA_MDATAALIGN_WORD" });
                node.AddProperty("mode", "모드", "select", "DMA_NORMAL",
                    options: new() { "DMA_NORMAL", "DMA_CIRCULAR" });
                node.AddProperty("priority", "우선순위", "select", "DMA_PRIORITY_LOW",
                    options: new() { "DMA_PRIORITY_LOW", "DMA_PRIORITY_MEDIUM", "DMA_PRIORITY_HIGH", "DMA_PRIORITY_VERY_HIGH" });
                break;

            case FirmwareNodeType.CanInit:
                node.Title = "MX_CANx_Init()";
                node.Subtitle = "CAN 초기화";
                node.RequiredPeripheral = "CAN";
                node.BaseColorHex = "#5A2A0A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("can", "CAN 핸들", "select", "hcan1",
                    options: new() { "hcan1", "hcan2" });
                node.AddProperty("prescaler", "프리스케일러", "number", 9);
                node.AddProperty("mode", "모드", "select", "CAN_MODE_NORMAL",
                    options: new() { "CAN_MODE_NORMAL", "CAN_MODE_LOOPBACK", "CAN_MODE_SILENT", "CAN_MODE_SILENT_LOOPBACK" });
                node.AddProperty("sjw", "SJW", "select", "CAN_SJW_1TQ",
                    options: new() { "CAN_SJW_1TQ", "CAN_SJW_2TQ", "CAN_SJW_3TQ", "CAN_SJW_4TQ" });
                node.AddProperty("bs1", "BS1", "select", "CAN_BS1_4TQ",
                    options: new() { "CAN_BS1_1TQ", "CAN_BS1_2TQ", "CAN_BS1_3TQ", "CAN_BS1_4TQ",
                        "CAN_BS1_5TQ", "CAN_BS1_6TQ", "CAN_BS1_7TQ", "CAN_BS1_8TQ" });
                node.AddProperty("bs2", "BS2", "select", "CAN_BS2_3TQ",
                    options: new() { "CAN_BS2_1TQ", "CAN_BS2_2TQ", "CAN_BS2_3TQ", "CAN_BS2_4TQ",
                        "CAN_BS2_5TQ", "CAN_BS2_6TQ", "CAN_BS2_7TQ", "CAN_BS2_8TQ" });
                node.AddProperty("ttcm", "TTCM", "select", "DISABLE",
                    options: new() { "ENABLE", "DISABLE" });
                node.AddProperty("abom", "ABOM", "select", "DISABLE",
                    options: new() { "ENABLE", "DISABLE" });
                break;

            case FirmwareNodeType.RtcInit:
                node.Title = "MX_RTC_Init()";
                node.Subtitle = "RTC 초기화";
                node.RequiredPeripheral = "RTC";
                node.BaseColorHex = "#3A3A1A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("clockSource", "클럭 소스", "select", "RTC_CLOCK_LSI",
                    options: new() { "RTC_CLOCK_LSI", "RTC_CLOCK_LSE", "RTC_CLOCK_HSE_DIV128" });
                node.AddProperty("asyncPrediv", "비동기 프리스케일러", "number", 127);
                node.AddProperty("syncPrediv", "동기 프리스케일러", "number", 255);
                node.AddProperty("hourFormat", "시간 형식", "select", "RTC_HOURFORMAT_24",
                    options: new() { "RTC_HOURFORMAT_24", "RTC_HOURFORMAT_12" });
                break;

            case FirmwareNodeType.UsbDeviceInit:
                node.Title = "MX_USB_Init()";
                node.Subtitle = "USB Device 초기화";
                node.RequiredPeripheral = "USB";
                node.BaseColorHex = "#1A1A6A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("class", "USB 클래스", "select", "CDC",
                    options: new() { "CDC", "HID", "MSC", "Custom" });
                node.AddProperty("speed", "속도", "select", "USB_SPEED_FULL",
                    options: new() { "USB_SPEED_FULL", "USB_SPEED_HIGH", "USB_SPEED_LOW" });
                node.AddProperty("vid", "VID", "text", "0x0483");
                node.AddProperty("pid", "PID", "text", "0x5740");
                node.AddProperty("maxPacketSize", "Max Packet", "select", "64",
                    options: new() { "8", "16", "32", "64" });
                break;

            // ========== GPIO ==========
            case FirmwareNodeType.GpioWrite:
                node.Title = "GPIO_WritePin()";
                node.Subtitle = "GPIO 출력";
                node.BaseColorHex = "#1A7A4A";
                node.AddInput("실행", "Signal");
                node.AddInput("값", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("port", "포트", "select", "GPIOA",
                    options: new() { "GPIOA", "GPIOB", "GPIOC", "GPIOD", "GPIOE", "GPIOF" });
                node.AddProperty("pin", "핀", "select", "GPIO_PIN_0",
                    options: Enumerable.Range(0, 16).Select(i => $"GPIO_PIN_{i}").ToList());
                node.AddProperty("state", "상태", "select", "GPIO_PIN_SET",
                    options: new() { "GPIO_PIN_SET", "GPIO_PIN_RESET" });
                break;

            case FirmwareNodeType.GpioRead:
                node.Title = "GPIO_ReadPin()";
                node.Subtitle = "GPIO 읽기";
                node.BaseColorHex = "#2A8A5A";
                node.AddInput("실행", "Signal");
                node.AddOutput("값", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("port", "포트", "select", "GPIOA",
                    options: new() { "GPIOA", "GPIOB", "GPIOC", "GPIOD", "GPIOE", "GPIOF" });
                node.AddProperty("pin", "핀", "select", "GPIO_PIN_0",
                    options: Enumerable.Range(0, 16).Select(i => $"GPIO_PIN_{i}").ToList());
                break;

            case FirmwareNodeType.GpioToggle:
                node.Title = "GPIO_TogglePin()";
                node.Subtitle = "GPIO 토글";
                node.BaseColorHex = "#1A8A3A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("port", "포트", "select", "GPIOA",
                    options: new() { "GPIOA", "GPIOB", "GPIOC", "GPIOD", "GPIOE", "GPIOF" });
                node.AddProperty("pin", "핀", "select", "GPIO_PIN_0",
                    options: Enumerable.Range(0, 16).Select(i => $"GPIO_PIN_{i}").ToList());
                break;

            // ========== UART/USART ==========
            case FirmwareNodeType.UartSend:
                node.Title = "UART_Transmit()";
                node.Subtitle = "UART 전송";
                node.RequiredPeripheral = "USART";
                node.BaseColorHex = "#7A5A1A";
                node.AddInput("실행", "Signal");
                node.AddInput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("uart", "UART 핸들", "select", "huart1",
                    options: new() { "huart1", "huart2", "huart3", "huart4", "huart5", "huart6" });
                node.AddProperty("data", "전송 데이터", "text", "\"Hello\\r\\n\"");
                node.AddProperty("timeout", "타임아웃", "number", 1000, unit: "ms");
                break;

            case FirmwareNodeType.UartReceive:
                node.Title = "UART_Receive()";
                node.Subtitle = "UART 수신";
                node.RequiredPeripheral = "USART";
                node.BaseColorHex = "#6A4A1A";
                node.AddInput("실행", "Signal");
                node.AddOutput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("uart", "UART 핸들", "select", "huart1",
                    options: new() { "huart1", "huart2", "huart3", "huart4", "huart5", "huart6" });
                node.AddProperty("bufferSize", "버퍼 크기", "number", 64, unit: "bytes");
                node.AddProperty("timeout", "타임아웃", "number", 1000, unit: "ms");
                break;

            case FirmwareNodeType.UartSendDMA:
                node.Title = "UART_Transmit_DMA()";
                node.Subtitle = "UART DMA 전송";
                node.RequiredPeripheral = "USART";
                node.BaseColorHex = "#8A6A2A";
                node.AddInput("실행", "Signal");
                node.AddInput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("uart", "UART 핸들", "select", "huart1",
                    options: new() { "huart1", "huart2", "huart3", "huart4", "huart5", "huart6" });
                node.AddProperty("size", "전송 크기", "number", 64, unit: "bytes");
                break;

            case FirmwareNodeType.UartReceiveDMA:
                node.Title = "UART_Receive_DMA()";
                node.Subtitle = "UART DMA 수신";
                node.RequiredPeripheral = "USART";
                node.BaseColorHex = "#7A5A2A";
                node.AddInput("실행", "Signal");
                node.AddOutput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("uart", "UART 핸들", "select", "huart1",
                    options: new() { "huart1", "huart2", "huart3", "huart4", "huart5", "huart6" });
                node.AddProperty("bufferSize", "버퍼 크기", "number", 64, unit: "bytes");
                break;

            case FirmwareNodeType.UartSendIT:
                node.Title = "UART_Transmit_IT()";
                node.Subtitle = "UART 인터럽트 전송";
                node.RequiredPeripheral = "USART";
                node.BaseColorHex = "#7A6A1A";
                node.AddInput("실행", "Signal");
                node.AddInput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("uart", "UART 핸들", "select", "huart1",
                    options: new() { "huart1", "huart2", "huart3", "huart4", "huart5", "huart6" });
                node.AddProperty("size", "전송 크기", "number", 64, unit: "bytes");
                break;

            // ========== SPI ==========
            case FirmwareNodeType.SpiTransmit:
                node.Title = "SPI_Transmit()";
                node.Subtitle = "SPI 전송";
                node.RequiredPeripheral = "SPI";
                node.BaseColorHex = "#5A1A7A";
                node.AddInput("실행", "Signal");
                node.AddInput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("spi", "SPI 핸들", "select", "hspi1",
                    options: new() { "hspi1", "hspi2", "hspi3", "hspi4" });
                node.AddProperty("size", "크기", "number", 1, unit: "bytes");
                node.AddProperty("timeout", "타임아웃", "number", 1000, unit: "ms");
                break;

            case FirmwareNodeType.SpiReceive:
                node.Title = "SPI_Receive()";
                node.Subtitle = "SPI 수신";
                node.RequiredPeripheral = "SPI";
                node.BaseColorHex = "#4A1A6A";
                node.AddInput("실행", "Signal");
                node.AddOutput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("spi", "SPI 핸들", "select", "hspi1",
                    options: new() { "hspi1", "hspi2", "hspi3", "hspi4" });
                node.AddProperty("size", "크기", "number", 1, unit: "bytes");
                node.AddProperty("timeout", "타임아웃", "number", 1000, unit: "ms");
                break;

            case FirmwareNodeType.SpiTransmitReceive:
                node.Title = "SPI_TransmitReceive()";
                node.Subtitle = "SPI 송수신";
                node.RequiredPeripheral = "SPI";
                node.BaseColorHex = "#6A2A8A";
                node.AddInput("실행", "Signal");
                node.AddInput("TX 데이터", "Data");
                node.AddOutput("RX 데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("spi", "SPI 핸들", "select", "hspi1",
                    options: new() { "hspi1", "hspi2", "hspi3", "hspi4" });
                node.AddProperty("size", "크기", "number", 1, unit: "bytes");
                node.AddProperty("timeout", "타임아웃", "number", 1000, unit: "ms");
                break;

            case FirmwareNodeType.SpiTransmitDMA:
                node.Title = "SPI_Transmit_DMA()";
                node.Subtitle = "SPI DMA 전송";
                node.RequiredPeripheral = "SPI";
                node.BaseColorHex = "#5A2A7A";
                node.AddInput("실행", "Signal");
                node.AddInput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("spi", "SPI 핸들", "select", "hspi1",
                    options: new() { "hspi1", "hspi2", "hspi3", "hspi4" });
                node.AddProperty("size", "크기", "number", 1, unit: "bytes");
                break;

            // ========== I2C ==========
            case FirmwareNodeType.I2cWrite:
                node.Title = "I2C_Master_Transmit()";
                node.Subtitle = "I2C 쓰기";
                node.RequiredPeripheral = "I2C";
                node.BaseColorHex = "#1A5A5A";
                node.AddInput("실행", "Signal");
                node.AddInput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("i2c", "I2C 핸들", "select", "hi2c1",
                    options: new() { "hi2c1", "hi2c2", "hi2c3" });
                node.AddProperty("devAddr", "디바이스 주소", "text", "0x50");
                node.AddProperty("size", "크기", "number", 1, unit: "bytes");
                node.AddProperty("timeout", "타임아웃", "number", 1000, unit: "ms");
                break;

            case FirmwareNodeType.I2cRead:
                node.Title = "I2C_Master_Receive()";
                node.Subtitle = "I2C 읽기";
                node.RequiredPeripheral = "I2C";
                node.BaseColorHex = "#1A4A5A";
                node.AddInput("실행", "Signal");
                node.AddOutput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("i2c", "I2C 핸들", "select", "hi2c1",
                    options: new() { "hi2c1", "hi2c2", "hi2c3" });
                node.AddProperty("devAddr", "디바이스 주소", "text", "0x50");
                node.AddProperty("size", "크기", "number", 1, unit: "bytes");
                node.AddProperty("timeout", "타임아웃", "number", 1000, unit: "ms");
                break;

            case FirmwareNodeType.I2cMemWrite:
                node.Title = "I2C_Mem_Write()";
                node.Subtitle = "I2C 메모리 쓰기";
                node.RequiredPeripheral = "I2C";
                node.BaseColorHex = "#2A6A6A";
                node.AddInput("실행", "Signal");
                node.AddInput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("i2c", "I2C 핸들", "select", "hi2c1",
                    options: new() { "hi2c1", "hi2c2", "hi2c3" });
                node.AddProperty("devAddr", "디바이스 주소", "text", "0x50");
                node.AddProperty("memAddr", "메모리 주소", "text", "0x00");
                node.AddProperty("memAddrSize", "주소 크기", "select", "I2C_MEMADD_SIZE_8BIT",
                    options: new() { "I2C_MEMADD_SIZE_8BIT", "I2C_MEMADD_SIZE_16BIT" });
                node.AddProperty("size", "크기", "number", 1, unit: "bytes");
                node.AddProperty("timeout", "타임아웃", "number", 1000, unit: "ms");
                break;

            case FirmwareNodeType.I2cMemRead:
                node.Title = "I2C_Mem_Read()";
                node.Subtitle = "I2C 메모리 읽기";
                node.RequiredPeripheral = "I2C";
                node.BaseColorHex = "#1A5A6A";
                node.AddInput("실행", "Signal");
                node.AddOutput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("i2c", "I2C 핸들", "select", "hi2c1",
                    options: new() { "hi2c1", "hi2c2", "hi2c3" });
                node.AddProperty("devAddr", "디바이스 주소", "text", "0x50");
                node.AddProperty("memAddr", "메모리 주소", "text", "0x00");
                node.AddProperty("memAddrSize", "주소 크기", "select", "I2C_MEMADD_SIZE_8BIT",
                    options: new() { "I2C_MEMADD_SIZE_8BIT", "I2C_MEMADD_SIZE_16BIT" });
                node.AddProperty("size", "크기", "number", 1, unit: "bytes");
                node.AddProperty("timeout", "타임아웃", "number", 1000, unit: "ms");
                break;

            // ========== Timer ==========
            case FirmwareNodeType.TimerStart:
                node.Title = "TIM_Start()";
                node.Subtitle = "타이머 시작";
                node.RequiredPeripheral = "TIM";
                node.BaseColorHex = "#2A6A5A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("timer", "타이머 핸들", "select", "htim1",
                    options: new() { "htim1", "htim2", "htim3", "htim4", "htim5", "htim6" });
                node.AddProperty("channel", "채널", "select", "TIM_CHANNEL_1",
                    options: new() { "TIM_CHANNEL_1", "TIM_CHANNEL_2", "TIM_CHANNEL_3", "TIM_CHANNEL_4" });
                node.AddProperty("mode", "모드", "select", "PWM",
                    options: new() { "Base", "PWM", "OC", "IC", "Encoder" });
                break;

            case FirmwareNodeType.TimerStop:
                node.Title = "TIM_Stop()";
                node.Subtitle = "타이머 정지";
                node.RequiredPeripheral = "TIM";
                node.BaseColorHex = "#2A5A4A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("timer", "타이머 핸들", "select", "htim1",
                    options: new() { "htim1", "htim2", "htim3", "htim4", "htim5", "htim6" });
                node.AddProperty("channel", "채널", "select", "TIM_CHANNEL_1",
                    options: new() { "TIM_CHANNEL_1", "TIM_CHANNEL_2", "TIM_CHANNEL_3", "TIM_CHANNEL_4" });
                break;

            case FirmwareNodeType.PwmSetDuty:
                node.Title = "PWM_SetDuty()";
                node.Subtitle = "PWM 듀티 설정";
                node.RequiredPeripheral = "TIM";
                node.BaseColorHex = "#3A7A5A";
                node.AddInput("실행", "Signal");
                node.AddInput("듀티값", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("timer", "타이머 핸들", "select", "htim1",
                    options: new() { "htim1", "htim2", "htim3", "htim4", "htim5", "htim6" });
                node.AddProperty("channel", "채널", "select", "TIM_CHANNEL_1",
                    options: new() { "TIM_CHANNEL_1", "TIM_CHANNEL_2", "TIM_CHANNEL_3", "TIM_CHANNEL_4" });
                node.AddProperty("duty", "듀티(%)", "number", 50, unit: "%");
                break;

            case FirmwareNodeType.TimerGetCounter:
                node.Title = "TIM_GetCounter()";
                node.Subtitle = "카운터 읽기";
                node.RequiredPeripheral = "TIM";
                node.BaseColorHex = "#2A7A6A";
                node.AddInput("실행", "Signal");
                node.AddOutput("값", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("timer", "타이머 핸들", "select", "htim1",
                    options: new() { "htim1", "htim2", "htim3", "htim4", "htim5", "htim6" });
                break;

            case FirmwareNodeType.InputCapture:
                node.Title = "TIM_IC_Start()";
                node.Subtitle = "입력 캡처";
                node.RequiredPeripheral = "TIM";
                node.BaseColorHex = "#1A6A7A";
                node.AddInput("실행", "Signal");
                node.AddOutput("캡처값", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("timer", "타이머 핸들", "select", "htim1",
                    options: new() { "htim1", "htim2", "htim3", "htim4", "htim5", "htim6" });
                node.AddProperty("channel", "채널", "select", "TIM_CHANNEL_1",
                    options: new() { "TIM_CHANNEL_1", "TIM_CHANNEL_2", "TIM_CHANNEL_3", "TIM_CHANNEL_4" });
                node.AddProperty("polarity", "극성", "select", "Rising",
                    options: new() { "Rising", "Falling", "Both" });
                break;

            case FirmwareNodeType.EncoderRead:
                node.Title = "Encoder_Read()";
                node.Subtitle = "엔코더 읽기";
                node.RequiredPeripheral = "TIM";
                node.BaseColorHex = "#2A5A7A";
                node.AddInput("실행", "Signal");
                node.AddOutput("값", "Data");
                node.AddOutput("방향", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("timer", "타이머 핸들", "select", "htim1",
                    options: new() { "htim1", "htim2", "htim3", "htim4" });
                break;

            // ========== ADC ==========
            case FirmwareNodeType.AdcRead:
                node.Title = "ADC_GetValue()";
                node.Subtitle = "ADC 읽기";
                node.RequiredPeripheral = "ADC";
                node.BaseColorHex = "#7A2A5A";
                node.AddInput("실행", "Signal");
                node.AddOutput("값", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("adc", "ADC 핸들", "select", "hadc1",
                    options: new() { "hadc1", "hadc2", "hadc3" });
                node.AddProperty("channel", "채널", "select", "ADC_CHANNEL_0",
                    options: Enumerable.Range(0, 16).Select(i => $"ADC_CHANNEL_{i}").ToList());
                break;

            case FirmwareNodeType.AdcStartDMA:
                node.Title = "ADC_Start_DMA()";
                node.Subtitle = "ADC DMA 시작";
                node.RequiredPeripheral = "ADC";
                node.BaseColorHex = "#6A2A5A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("adc", "ADC 핸들", "select", "hadc1",
                    options: new() { "hadc1", "hadc2", "hadc3" });
                node.AddProperty("numChannels", "채널 수", "number", 1);
                node.AddProperty("bufferSize", "버퍼 크기", "number", 100);
                break;

            // ========== DAC ==========
            case FirmwareNodeType.DacWrite:
                node.Title = "DAC_SetValue()";
                node.Subtitle = "DAC 출력";
                node.RequiredPeripheral = "DAC";
                node.BaseColorHex = "#5A2A6A";
                node.AddInput("실행", "Signal");
                node.AddInput("값", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("dac", "DAC 핸들", "select", "hdac1",
                    options: new() { "hdac1", "hdac2" });
                node.AddProperty("channel", "채널", "select", "DAC_CHANNEL_1",
                    options: new() { "DAC_CHANNEL_1", "DAC_CHANNEL_2" });
                node.AddProperty("alignment", "정렬", "select", "DAC_ALIGN_12B_R",
                    options: new() { "DAC_ALIGN_12B_R", "DAC_ALIGN_12B_L", "DAC_ALIGN_8B_R" });
                node.AddProperty("value", "초기값", "number", 2048);
                break;

            case FirmwareNodeType.DacStartDMA:
                node.Title = "DAC_Start_DMA()";
                node.Subtitle = "DAC DMA 출력";
                node.RequiredPeripheral = "DAC";
                node.BaseColorHex = "#4A2A5A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("dac", "DAC 핸들", "select", "hdac1",
                    options: new() { "hdac1", "hdac2" });
                node.AddProperty("channel", "채널", "select", "DAC_CHANNEL_1",
                    options: new() { "DAC_CHANNEL_1", "DAC_CHANNEL_2" });
                node.AddProperty("bufferSize", "버퍼 크기", "number", 256);
                break;

            // ========== DMA ==========
            case FirmwareNodeType.DmaConfig:
                node.Title = "DMA_Config()";
                node.Subtitle = "DMA 설정";
                node.RequiredPeripheral = "DMA";
                node.BaseColorHex = "#3A3A7A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("dma", "DMA 채널", "select", "DMA1_Channel1",
                    options: new() { "DMA1_Channel1", "DMA1_Channel2", "DMA1_Channel3", "DMA1_Channel4",
                        "DMA1_Channel5", "DMA1_Channel6", "DMA1_Channel7",
                        "DMA2_Channel1", "DMA2_Channel2", "DMA2_Channel3" });
                node.AddProperty("direction", "방향", "select", "PeriphToMemory",
                    options: new() { "PeriphToMemory", "MemoryToPeriph", "MemoryToMemory" });
                node.AddProperty("mode", "모드", "select", "Normal",
                    options: new() { "Normal", "Circular" });
                node.AddProperty("priority", "우선순위", "select", "Low",
                    options: new() { "Low", "Medium", "High", "VeryHigh" });
                node.AddProperty("dataWidth", "데이터 폭", "select", "Byte",
                    options: new() { "Byte", "HalfWord", "Word" });
                break;

            case FirmwareNodeType.DmaStart:
                node.Title = "DMA_Start()";
                node.Subtitle = "DMA 시작";
                node.RequiredPeripheral = "DMA";
                node.BaseColorHex = "#2A3A7A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("dma", "DMA 채널", "select", "DMA1_Channel1",
                    options: new() { "DMA1_Channel1", "DMA1_Channel2", "DMA1_Channel3", "DMA1_Channel4" });
                node.AddProperty("srcAddr", "소스 주소", "text", "0x00000000");
                node.AddProperty("dstAddr", "대상 주소", "text", "0x20000000");
                node.AddProperty("dataLength", "데이터 수", "number", 256);
                break;

            case FirmwareNodeType.DmaStop:
                node.Title = "DMA_Stop()";
                node.Subtitle = "DMA 정지";
                node.RequiredPeripheral = "DMA";
                node.BaseColorHex = "#2A2A6A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("dma", "DMA 채널", "select", "DMA1_Channel1",
                    options: new() { "DMA1_Channel1", "DMA1_Channel2", "DMA1_Channel3", "DMA1_Channel4" });
                break;

            // ========== CAN / FDCAN ==========
            case FirmwareNodeType.CanSend:
                node.Title = "CAN_Transmit()";
                node.Subtitle = "CAN 전송";
                node.RequiredPeripheral = "CAN";
                node.BaseColorHex = "#6A3A1A";
                node.AddInput("실행", "Signal");
                node.AddInput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("can", "CAN 핸들", "select", "hcan1",
                    options: new() { "hcan1", "hcan2", "hfdcan1", "hfdcan2" });
                node.AddProperty("stdId", "표준 ID", "text", "0x321");
                node.AddProperty("dlc", "DLC", "select", "8",
                    options: new() { "0", "1", "2", "3", "4", "5", "6", "7", "8" });
                node.AddProperty("ide", "ID 타입", "select", "Standard",
                    options: new() { "Standard", "Extended" });
                break;

            case FirmwareNodeType.CanReceive:
                node.Title = "CAN_Receive()";
                node.Subtitle = "CAN 수신";
                node.RequiredPeripheral = "CAN";
                node.BaseColorHex = "#5A3A1A";
                node.AddInput("실행", "Signal");
                node.AddOutput("데이터", "Data");
                node.AddOutput("ID", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("can", "CAN 핸들", "select", "hcan1",
                    options: new() { "hcan1", "hcan2", "hfdcan1", "hfdcan2" });
                node.AddProperty("fifo", "FIFO", "select", "CAN_RX_FIFO0",
                    options: new() { "CAN_RX_FIFO0", "CAN_RX_FIFO1" });
                break;

            case FirmwareNodeType.CanFilterConfig:
                node.Title = "CAN_FilterConfig()";
                node.Subtitle = "CAN 필터 설정";
                node.RequiredPeripheral = "CAN";
                node.BaseColorHex = "#5A2A1A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("can", "CAN 핸들", "select", "hcan1",
                    options: new() { "hcan1", "hcan2" });
                node.AddProperty("filterBank", "필터 뱅크", "number", 0);
                node.AddProperty("filterMode", "필터 모드", "select", "IdMask",
                    options: new() { "IdMask", "IdList" });
                node.AddProperty("filterScale", "필터 스케일", "select", "32bit",
                    options: new() { "16bit", "32bit" });
                node.AddProperty("filterId", "필터 ID", "text", "0x000");
                node.AddProperty("filterMask", "필터 마스크", "text", "0x000");
                break;

            // ========== USB ==========
            case FirmwareNodeType.UsbInit:
                node.Title = "USB_Init()";
                node.Subtitle = "USB 초기화";
                node.RequiredPeripheral = "USB";
                node.BaseColorHex = "#2A2A7A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("mode", "모드", "select", "CDC",
                    options: new() { "CDC", "HID", "MSC", "Custom" });
                break;

            case FirmwareNodeType.UsbSend:
                node.Title = "USB_Transmit()";
                node.Subtitle = "USB 전송";
                node.RequiredPeripheral = "USB";
                node.BaseColorHex = "#3A3A8A";
                node.AddInput("실행", "Signal");
                node.AddInput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("size", "크기", "number", 64, unit: "bytes");
                break;

            case FirmwareNodeType.UsbReceive:
                node.Title = "USB_Receive()";
                node.Subtitle = "USB 수신";
                node.RequiredPeripheral = "USB";
                node.BaseColorHex = "#2A2A8A";
                node.AddInput("실행", "Signal");
                node.AddOutput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("bufferSize", "버퍼 크기", "number", 64, unit: "bytes");
                break;

            // ========== RTC ==========
            case FirmwareNodeType.RtcSetTime:
                node.Title = "RTC_SetTime()";
                node.Subtitle = "RTC 시간 설정";
                node.RequiredPeripheral = "RTC";
                node.BaseColorHex = "#4A4A2A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("hours", "시", "number", 12);
                node.AddProperty("minutes", "분", "number", 0);
                node.AddProperty("seconds", "초", "number", 0);
                node.AddProperty("format", "형식", "select", "24H",
                    options: new() { "24H", "12H_AM", "12H_PM" });
                break;

            case FirmwareNodeType.RtcGetTime:
                node.Title = "RTC_GetTime()";
                node.Subtitle = "RTC 시간 읽기";
                node.RequiredPeripheral = "RTC";
                node.BaseColorHex = "#3A3A2A";
                node.AddInput("실행", "Signal");
                node.AddOutput("시간", "Data");
                node.AddOutput("완료", "Signal");
                break;

            case FirmwareNodeType.RtcSetAlarm:
                node.Title = "RTC_SetAlarm()";
                node.Subtitle = "RTC 알람 설정";
                node.RequiredPeripheral = "RTC";
                node.BaseColorHex = "#5A5A2A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("alarm", "알람", "select", "RTC_ALARM_A",
                    options: new() { "RTC_ALARM_A", "RTC_ALARM_B" });
                node.AddProperty("hours", "시", "number", 12);
                node.AddProperty("minutes", "분", "number", 0);
                node.AddProperty("seconds", "초", "number", 0);
                break;

            // ========== Watchdog ==========
            case FirmwareNodeType.IwdgInit:
                node.Title = "IWDG_Init()";
                node.Subtitle = "독립 워치독 초기화";
                node.RequiredPeripheral = "IWDG";
                node.BaseColorHex = "#7A3A3A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("prescaler", "프리스케일러", "select", "IWDG_PRESCALER_64",
                    options: new() { "IWDG_PRESCALER_4", "IWDG_PRESCALER_8", "IWDG_PRESCALER_16",
                        "IWDG_PRESCALER_32", "IWDG_PRESCALER_64", "IWDG_PRESCALER_128", "IWDG_PRESCALER_256" });
                node.AddProperty("reload", "리로드 값", "number", 4095);
                break;

            case FirmwareNodeType.IwdgRefresh:
                node.Title = "IWDG_Refresh()";
                node.Subtitle = "워치독 리프레시";
                node.RequiredPeripheral = "IWDG";
                node.BaseColorHex = "#6A2A2A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                break;

            case FirmwareNodeType.WwdgInit:
                node.Title = "WWDG_Init()";
                node.Subtitle = "윈도우 워치독 초기화";
                node.RequiredPeripheral = "WWDG";
                node.BaseColorHex = "#8A3A3A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("prescaler", "프리스케일러", "select", "WWDG_PRESCALER_8",
                    options: new() { "WWDG_PRESCALER_1", "WWDG_PRESCALER_2", "WWDG_PRESCALER_4", "WWDG_PRESCALER_8" });
                node.AddProperty("window", "윈도우 값", "number", 80);
                node.AddProperty("counter", "카운터", "number", 127);
                break;

            // ========== Internal Flash ==========
            case FirmwareNodeType.FlashRead:
                node.Title = "Flash_Read()";
                node.Subtitle = "플래시 읽기";
                node.BaseColorHex = "#5A5A1A";
                node.AddInput("실행", "Signal");
                node.AddOutput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("address", "주소", "text", "0x08010000");
                node.AddProperty("size", "크기", "number", 4, unit: "bytes");
                break;

            case FirmwareNodeType.FlashWrite:
                node.Title = "Flash_Write()";
                node.Subtitle = "플래시 쓰기";
                node.BaseColorHex = "#6A6A1A";
                node.AddInput("실행", "Signal");
                node.AddInput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("address", "주소", "text", "0x08010000");
                node.AddProperty("size", "크기", "number", 4, unit: "bytes");
                break;

            case FirmwareNodeType.FlashErase:
                node.Title = "Flash_Erase()";
                node.Subtitle = "플래시 삭제";
                node.BaseColorHex = "#7A7A1A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("eraseType", "삭제 타입", "select", "Page",
                    options: new() { "Page", "Sector", "Mass" });
                node.AddProperty("page", "페이지/섹터", "number", 0);
                node.AddProperty("numPages", "개수", "number", 1);
                break;

            // ========== SPI Flash (W25Q) ==========
            case FirmwareNodeType.SpiFlashWrite:
                node.Title = "W25Q_Write()";
                node.Subtitle = "SPI Flash 페이지 쓰기";
                node.RequiredPeripheral = "SPI";
                node.BaseColorHex = "#6A5A1A";
                node.AddInput("실행", "Signal");
                node.AddInput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("spi", "SPI 핸들", "select", "hspi1",
                    options: new() { "hspi1", "hspi2", "hspi3" });
                node.AddProperty("csPort", "CS 포트", "select", "GPIOA",
                    options: new() { "GPIOA", "GPIOB", "GPIOC", "GPIOD" });
                node.AddProperty("csPin", "CS 핀", "select", "GPIO_PIN_0",
                    options: new() { "GPIO_PIN_0", "GPIO_PIN_1", "GPIO_PIN_2", "GPIO_PIN_3", "GPIO_PIN_4" });
                node.AddProperty("memAddr", "메모리 주소", "text", "0x000000");
                node.AddProperty("size", "크기", "number", 256, unit: "bytes");
                break;

            case FirmwareNodeType.SpiFlashRead:
                node.Title = "W25Q_Read()";
                node.Subtitle = "SPI Flash 데이터 읽기";
                node.RequiredPeripheral = "SPI";
                node.BaseColorHex = "#5A5A2A";
                node.AddInput("실행", "Signal");
                node.AddOutput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("spi", "SPI 핸들", "select", "hspi1",
                    options: new() { "hspi1", "hspi2", "hspi3" });
                node.AddProperty("csPort", "CS 포트", "select", "GPIOA",
                    options: new() { "GPIOA", "GPIOB", "GPIOC", "GPIOD" });
                node.AddProperty("csPin", "CS 핀", "select", "GPIO_PIN_0",
                    options: new() { "GPIO_PIN_0", "GPIO_PIN_1", "GPIO_PIN_2", "GPIO_PIN_3", "GPIO_PIN_4" });
                node.AddProperty("memAddr", "메모리 주소", "text", "0x000000");
                node.AddProperty("size", "크기", "number", 256, unit: "bytes");
                break;

            case FirmwareNodeType.SpiFlashErase:
                node.Title = "W25Q_Erase()";
                node.Subtitle = "SPI Flash 섹터 소거";
                node.RequiredPeripheral = "SPI";
                node.BaseColorHex = "#7A6A1A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("spi", "SPI 핸들", "select", "hspi1",
                    options: new() { "hspi1", "hspi2", "hspi3" });
                node.AddProperty("csPort", "CS 포트", "select", "GPIOA",
                    options: new() { "GPIOA", "GPIOB", "GPIOC", "GPIOD" });
                node.AddProperty("csPin", "CS 핀", "select", "GPIO_PIN_0",
                    options: new() { "GPIO_PIN_0", "GPIO_PIN_1", "GPIO_PIN_2", "GPIO_PIN_3", "GPIO_PIN_4" });
                node.AddProperty("eraseType", "소거 타입", "select", "Sector",
                    options: new() { "Sector", "Block32", "Block64", "Chip" });
                node.AddProperty("sectorAddr", "섹터 주소", "text", "0x000000");
                break;

            // ========== SD Card (FatFS) ==========
            case FirmwareNodeType.SdMount:
                node.Title = "f_mount()";
                node.Subtitle = "SD 카드 마운트";
                node.RequiredPeripheral = "SPI";
                node.BaseColorHex = "#4466AA";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddOutput("에러", "Signal");
                node.AddProperty("drive", "드라이브", "select", "0:",
                    options: new() { "0:", "1:" });
                node.AddProperty("option", "마운트 옵션", "select", "1",
                    options: new() { "0", "1" });  // 0=lazy, 1=immediate
                break;

            case FirmwareNodeType.SdFileOpen:
                node.Title = "f_open()";
                node.Subtitle = "파일 열기";
                node.RequiredPeripheral = "SPI";
                node.BaseColorHex = "#5577BB";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddOutput("에러", "Signal");
                node.AddProperty("fileName", "파일명", "text", "data.txt");
                node.AddProperty("mode", "모드", "select", "FA_WRITE | FA_CREATE_ALWAYS",
                    options: new()
                    {
                        "FA_READ",
                        "FA_WRITE | FA_CREATE_ALWAYS",
                        "FA_WRITE | FA_OPEN_APPEND",
                        "FA_READ | FA_WRITE",
                        "FA_WRITE | FA_CREATE_NEW"
                    });
                break;

            case FirmwareNodeType.SdFileWrite:
                node.Title = "f_write()";
                node.Subtitle = "파일 쓰기";
                node.RequiredPeripheral = "SPI";
                node.BaseColorHex = "#4455AA";
                node.AddInput("실행", "Signal");
                node.AddInput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("data", "쓰기 데이터", "text", "Hello SD Card!\\n");
                node.AddProperty("size", "크기", "number", 0, unit: "bytes (0=strlen)");
                break;

            case FirmwareNodeType.SdFileRead:
                node.Title = "f_read()";
                node.Subtitle = "파일 읽기";
                node.RequiredPeripheral = "SPI";
                node.BaseColorHex = "#3355AA";
                node.AddInput("실행", "Signal");
                node.AddOutput("데이터", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("size", "크기", "number", 256, unit: "bytes");
                break;

            case FirmwareNodeType.SdFileClose:
                node.Title = "f_close()";
                node.Subtitle = "파일 닫기";
                node.RequiredPeripheral = "SPI";
                node.BaseColorHex = "#6677BB";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                break;

            // ========== NVIC / EXTI ==========
            case FirmwareNodeType.NvicConfig:
                node.Title = "NVIC_Config()";
                node.Subtitle = "인터럽트 우선순위";
                node.BaseColorHex = "#7A2A3A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("irq", "IRQ", "select", "EXTI0_IRQn",
                    options: new() { "EXTI0_IRQn", "EXTI1_IRQn", "EXTI2_IRQn", "EXTI3_IRQn", "EXTI4_IRQn",
                        "EXTI9_5_IRQn", "EXTI15_10_IRQn", "TIM1_UP_IRQn", "TIM2_IRQn", "TIM3_IRQn",
                        "USART1_IRQn", "USART2_IRQn", "SPI1_IRQn", "I2C1_EV_IRQn",
                        "DMA1_Channel1_IRQn", "ADC1_2_IRQn", "CAN1_RX0_IRQn" });
                node.AddProperty("preemptPriority", "선점 우선순위", "number", 0);
                node.AddProperty("subPriority", "하위 우선순위", "number", 0);
                node.AddProperty("enable", "활성화", "boolean", true);
                break;

            case FirmwareNodeType.ExtiConfig:
                node.Title = "EXTI_Config()";
                node.Subtitle = "외부 인터럽트 설정";
                node.BaseColorHex = "#6A2A3A";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("port", "포트", "select", "GPIOA",
                    options: new() { "GPIOA", "GPIOB", "GPIOC", "GPIOD", "GPIOE" });
                node.AddProperty("pin", "핀", "select", "GPIO_PIN_0",
                    options: Enumerable.Range(0, 16).Select(i => $"GPIO_PIN_{i}").ToList());
                node.AddProperty("trigger", "트리거", "select", "Rising",
                    options: new() { "Rising", "Falling", "Rising_Falling" });
                break;

            // ========== 데이터/인터럽트 ==========
            case FirmwareNodeType.Variable:
                node.Title = "변수";
                node.Subtitle = "변수 선언/사용";
                node.BaseColorHex = "#3A5A7A";
                node.AddInput("설정", "Signal");
                node.AddInput("값입력", "Data");
                node.AddOutput("값", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("varName", "변수명", "text", "myVar");
                node.AddProperty("varType", "타입", "select", "uint8_t",
                    options: new() { "uint8_t", "uint16_t", "uint32_t", "int8_t", "int16_t", "int32_t", "float", "double", "char" });
                node.AddProperty("initValue", "초기값", "text", "0");
                break;

            case FirmwareNodeType.Math:
                node.Title = "연산";
                node.Subtitle = "수학 연산";
                node.BaseColorHex = "#5A5A3A";
                node.AddInput("A", "Data");
                node.AddInput("B", "Data");
                node.AddOutput("결과", "Data");
                node.AddProperty("operation", "연산자", "select", "+",
                    options: new() { "+", "-", "*", "/", "%", "&", "|", "^", "<<", ">>" });
                node.AddProperty("expression", "수식", "text", "A + B");
                break;

            case FirmwareNodeType.InterruptHandler:
                node.Title = "IRQ Handler";
                node.Subtitle = "인터럽트 핸들러";
                node.BaseColorHex = "#7A2A2A";
                node.AddInput("트리거", "Signal");
                node.AddOutput("처리", "Signal");
                node.AddProperty("irqType", "인터럽트 타입", "select", "EXTI0_IRQn",
                    options: new() { "EXTI0_IRQn", "EXTI1_IRQn", "EXTI2_IRQn", "EXTI3_IRQn", "EXTI4_IRQn",
                        "EXTI9_5_IRQn", "EXTI15_10_IRQn", "TIM1_UP_IRQn", "TIM2_IRQn", "TIM3_IRQn",
                        "USART1_IRQn", "USART2_IRQn", "SPI1_IRQn", "I2C1_EV_IRQn", "DMA1_Channel1_IRQn" });
                node.AddProperty("priority", "우선순위", "number", 0);
                break;

            // ========== LCD/Display 드라이버 ==========
            case FirmwareNodeType.LcdInit:
                node.Title = "LCD_Init()";
                node.Subtitle = "디스플레이 초기화";
                node.BaseColorHex = "#CCAA00";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("displayType", "디스플레이 타입", "select", "SSD1306",
                    options: new() { "SSD1306", "ST7735", "LCD1602" });
                node.AddProperty("interface", "인터페이스", "select", "I2C",
                    options: new() { "I2C", "SPI", "GPIO" });
                node.AddProperty("resolution", "해상도", "select", "128x64",
                    options: new() { "128x64", "128x32", "128x160", "128x128", "80x160", "16x2", "20x4" });
                node.AddProperty("rotation", "화면 회전", "select", "0",
                    options: new() { "0", "90", "180", "270" });
                break;

            case FirmwareNodeType.LcdClear:
                node.Title = "LCD_Clear()";
                node.Subtitle = "화면 지우기";
                node.BaseColorHex = "#CCAA00";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                break;

            case FirmwareNodeType.LcdSetCursor:
                node.Title = "LCD_SetCursor()";
                node.Subtitle = "커서 위치 설정";
                node.BaseColorHex = "#CCAA00";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("row", "행", "number", 0);
                node.AddProperty("col", "열", "number", 0);
                break;

            case FirmwareNodeType.LcdPrint:
                node.Title = "LCD_Print()";
                node.Subtitle = "텍스트 출력";
                node.BaseColorHex = "#CCAA00";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("text", "텍스트", "text", "Hello");
                node.AddProperty("row", "행", "number", 0);
                node.AddProperty("col", "열", "number", 0);
                break;

            case FirmwareNodeType.LcdDrawString:
                node.Title = "LCD_DrawString()";
                node.Subtitle = "문자열 그리기 (그래픽)";
                node.BaseColorHex = "#CCAA00";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("x", "X 좌표", "number", 0);
                node.AddProperty("y", "Y 좌표", "number", 0);
                node.AddProperty("text", "텍스트", "text", "Hello");
                node.AddProperty("fontSize", "폰트 크기", "select", "1",
                    options: new() { "1", "2", "3" });
                node.AddProperty("textColor", "글자 색상", "select", "WHITE",
                    options: new() { "WHITE", "BLACK", "RED", "GREEN", "BLUE", "YELLOW", "CYAN", "MAGENTA", "ORANGE" });
                node.AddProperty("bgColor", "배경 색상", "select", "BLACK",
                    options: new() { "BLACK", "WHITE", "RED", "GREEN", "BLUE", "YELLOW", "CYAN", "MAGENTA", "ORANGE" });
                break;

            case FirmwareNodeType.LcdFillScreen:
                node.Title = "LCD_FillScreen()";
                node.Subtitle = "화면 채우기";
                node.BaseColorHex = "#CCAA00";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("color", "색상", "select", "BLACK",
                    options: new() { "BLACK", "WHITE", "RED", "GREEN", "BLUE", "YELLOW", "CYAN", "MAGENTA", "ORANGE" });
                break;

            // ========== 7-Segment (FND) 드라이버 ==========
            case FirmwareNodeType.FndDisplay:
                node.Title = "FND_Display()";
                node.Subtitle = "7-Segment 출력";
                node.BaseColorHex = "#FF6644";
                node.AddInput("실행", "Signal");
                node.AddInput("숫자", "Data");
                node.AddOutput("완료", "Signal");
                node.AddProperty("mode", "표시 모드", "select", "Counter",
                    options: new() { "Counter", "Fixed" });
                node.AddProperty("digit", "고정 숫자", "number", 0);
                node.AddProperty("fndType", "FND 타입", "select", "CommonCathode",
                    options: new() { "CommonCathode", "CommonAnode" });
                node.HelpText = "7-Segment 디스플레이에 숫자를 표시합니다.\n" +
                    "Counter 모드: 0~9 자동 순환\n" +
                    "Fixed 모드: 지정한 숫자 고정 표시\n" +
                    "세그먼트 A~G 핀에 맞는 패턴을 자동 출력합니다.";
                break;

            // ========== 스텝 모터 드라이버 ==========
            case FirmwareNodeType.StepperStep:
                node.Title = "Stepper_Step()";
                node.Subtitle = "스텝 모터 구동";
                node.BaseColorHex = "#CC44AA";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("steps", "스텝 수", "number", 200);
                node.AddProperty("direction", "방향", "select", "CW",
                    options: new() { "CW", "CCW" });
                node.AddProperty("mode", "구동 모드", "select", "FullStep",
                    options: new() { "FullStep", "HalfStep", "WaveDrive" });
                node.AddProperty("delayMs", "스텝 간격 (ms)", "number", 5);
                node.HelpText = "스텝 모터를 지정한 스텝 수만큼 회전합니다.\n" +
                    "CW: 시계 방향, CCW: 반시계 방향\n" +
                    "FullStep: 2상 여자, HalfStep: 1-2상 여자\n" +
                    "WaveDrive: 1상 여자 (저전력)\n" +
                    "IN1~IN4 핀에 4상 순차 패턴을 출력합니다.";
                break;

            // ========== 센서 드라이버 ==========
            case FirmwareNodeType.DhtRead:
                node.Title = "DHT_Read()";
                node.Subtitle = "DHT11 온습도 읽기";
                node.BaseColorHex = "#44CC44";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddOutput("온도", "Data");
                node.AddOutput("습도", "Data");
                node.AddProperty("port", "GPIO 포트", "select", "GPIOA",
                    options: new() { "GPIOA", "GPIOB", "GPIOC", "GPIOD", "GPIOE" });
                node.AddProperty("pin", "GPIO 핀", "select", "GPIO_PIN_0",
                    options: new() { "GPIO_PIN_0", "GPIO_PIN_1", "GPIO_PIN_2", "GPIO_PIN_3",
                        "GPIO_PIN_4", "GPIO_PIN_5", "GPIO_PIN_6", "GPIO_PIN_7",
                        "GPIO_PIN_8", "GPIO_PIN_9", "GPIO_PIN_10", "GPIO_PIN_11",
                        "GPIO_PIN_12", "GPIO_PIN_13", "GPIO_PIN_14", "GPIO_PIN_15" });
                node.AddProperty("tempVar", "온도 변수", "text", "temperature");
                node.AddProperty("humiVar", "습도 변수", "text", "humidity");
                node.HelpText = "DHT11 온습도 센서에서 데이터를 읽습니다.\n" +
                    "단선(Single-Wire) 프로토콜로 통신합니다.\n" +
                    "온도: 0~50°C, 습도: 20~90%RH\n" +
                    "최소 읽기 간격: 1초";
                break;

            case FirmwareNodeType.UltrasonicMeasure:
                node.Title = "HC_SR04_Read()";
                node.Subtitle = "초음파 거리 측정";
                node.BaseColorHex = "#44CCCC";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddOutput("거리", "Data");
                node.AddProperty("trigPort", "TRIG 포트", "select", "GPIOA",
                    options: new() { "GPIOA", "GPIOB", "GPIOC", "GPIOD", "GPIOE" });
                node.AddProperty("trigPin", "TRIG 핀", "select", "GPIO_PIN_0",
                    options: new() { "GPIO_PIN_0", "GPIO_PIN_1", "GPIO_PIN_2", "GPIO_PIN_3",
                        "GPIO_PIN_4", "GPIO_PIN_5", "GPIO_PIN_6", "GPIO_PIN_7",
                        "GPIO_PIN_8", "GPIO_PIN_9", "GPIO_PIN_10", "GPIO_PIN_11",
                        "GPIO_PIN_12", "GPIO_PIN_13", "GPIO_PIN_14", "GPIO_PIN_15" });
                node.AddProperty("echoPort", "ECHO 포트", "select", "GPIOA",
                    options: new() { "GPIOA", "GPIOB", "GPIOC", "GPIOD", "GPIOE" });
                node.AddProperty("echoPin", "ECHO 핀", "select", "GPIO_PIN_1",
                    options: new() { "GPIO_PIN_0", "GPIO_PIN_1", "GPIO_PIN_2", "GPIO_PIN_3",
                        "GPIO_PIN_4", "GPIO_PIN_5", "GPIO_PIN_6", "GPIO_PIN_7",
                        "GPIO_PIN_8", "GPIO_PIN_9", "GPIO_PIN_10", "GPIO_PIN_11",
                        "GPIO_PIN_12", "GPIO_PIN_13", "GPIO_PIN_14", "GPIO_PIN_15" });
                node.AddProperty("distVar", "거리 변수", "text", "distance_cm");
                node.HelpText = "HC-SR04 초음파 센서로 거리를 측정합니다.\n" +
                    "TRIG 핀에 10us 펄스를 출력하고\n" +
                    "ECHO 핀의 HIGH 시간으로 거리를 계산합니다.\n" +
                    "측정 범위: 2~450cm";
                break;

            case FirmwareNodeType.Mpu6050Init:
                node.Title = "MPU6050_Init()";
                node.Subtitle = "MPU6050 초기화";
                node.BaseColorHex = "#AACC44";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddProperty("i2c", "I2C 핸들", "select", "hi2c1",
                    options: new() { "hi2c1", "hi2c2", "hi2c3" });
                node.AddProperty("devAddr", "I2C 주소", "select", "0x68",
                    options: new() { "0x68", "0x69" });
                node.AddProperty("accelRange", "가속도 범위", "select", "AFS_SEL_2G",
                    options: new() { "AFS_SEL_2G", "AFS_SEL_4G", "AFS_SEL_8G", "AFS_SEL_16G" });
                node.AddProperty("gyroRange", "자이로 범위", "select", "FS_SEL_250",
                    options: new() { "FS_SEL_250", "FS_SEL_500", "FS_SEL_1000", "FS_SEL_2000" });
                node.HelpText = "MPU6050 6축 IMU 센서를 초기화합니다.\n" +
                    "전원 관리 레지스터(0x6B)를 설정하고\n" +
                    "가속도/자이로 범위를 설정합니다.";
                break;

            case FirmwareNodeType.Mpu6050Read:
                node.Title = "MPU6050_Read()";
                node.Subtitle = "MPU6050 데이터 읽기";
                node.BaseColorHex = "#88AA33";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddOutput("가속도", "Data");
                node.AddOutput("자이로", "Data");
                node.AddProperty("i2c", "I2C 핸들", "select", "hi2c1",
                    options: new() { "hi2c1", "hi2c2", "hi2c3" });
                node.AddProperty("devAddr", "I2C 주소", "select", "0x68",
                    options: new() { "0x68", "0x69" });
                node.AddProperty("dataType", "읽기 대상", "select", "All",
                    options: new() { "All", "Accel", "Gyro" });
                node.AddProperty("accelVar", "가속도 변수", "text", "accel");
                node.AddProperty("gyroVar", "자이로 변수", "text", "gyro");
                node.HelpText = "MPU6050에서 가속도/자이로 데이터를 읽습니다.\n" +
                    "가속도: 레지스터 0x3B~0x40 (X/Y/Z)\n" +
                    "자이로: 레지스터 0x43~0x48 (X/Y/Z)\n" +
                    "All: 14바이트 일괄 읽기 (Accel+Temp+Gyro)";
                break;

            case FirmwareNodeType.AdcSensorRead:
                node.Title = "ADC_Sensor_Read()";
                node.Subtitle = "ADC 센서 읽기";
                node.BaseColorHex = "#CC8844";
                node.AddInput("실행", "Signal");
                node.AddOutput("완료", "Signal");
                node.AddOutput("값", "Data");
                node.AddProperty("adc", "ADC 핸들", "select", "hadc1",
                    options: new() { "hadc1", "hadc2", "hadc3" });
                node.AddProperty("channel", "ADC 채널", "select", "ADC_CHANNEL_0",
                    options: new() { "ADC_CHANNEL_0", "ADC_CHANNEL_1", "ADC_CHANNEL_2", "ADC_CHANNEL_3",
                        "ADC_CHANNEL_4", "ADC_CHANNEL_5", "ADC_CHANNEL_6", "ADC_CHANNEL_7",
                        "ADC_CHANNEL_8", "ADC_CHANNEL_9", "ADC_CHANNEL_10", "ADC_CHANNEL_11" });
                node.AddProperty("sensorType", "센서 타입", "select", "Potentiometer",
                    options: new() { "Potentiometer", "NTC_Thermistor", "LM35", "Photoresistor" });
                node.AddProperty("resultVar", "결과 변수", "text", "adcValue");
                node.HelpText = "ADC를 통해 아날로그 센서 값을 읽습니다.\n" +
                    "Potentiometer: 0~4095 원시값\n" +
                    "NTC: 베타 방정식으로 온도 변환 (°C)\n" +
                    "LM35: 10mV/°C 비례 변환\n" +
                    "Photoresistor: 조도 값 (lux)";
                break;
        }

        // 도움말 텍스트 자동 생성
        node.HelpText = $"{node.Title}\n{node.Subtitle}\n\n" +
            (node.Input.Count > 0 ? $"입력: {string.Join(", ", node.Input.Select(c => c.Title))}\n" : "") +
            (node.Output.Count > 0 ? $"출력: {string.Join(", ", node.Output.Select(c => c.Title))}\n" : "") +
            (node.PropertyEntries.Count > 0 ? $"\nProperties에서 {string.Join(", ", node.PropertyEntries.Select(p => p.Label))} 설정 가능." : "");

        return node;
    }

    /// <summary>주변기기 타입 키에서 해당하는 펌웨어 노드 타입 목록 반환</summary>
    public static List<(FirmwareNodeType Type, string Name, string Desc, string Color)> GetNodesForPeripheral(string peripheralKey)
    {
        return peripheralKey switch
        {
            "USART" or "UART" or "LPUART" => new()
            {
                (FirmwareNodeType.UartInit, "MX_USARTx_Init()", "UART 초기화", "#7A4A0A"),
                (FirmwareNodeType.UartSend, "UART_Transmit()", "UART 전송", "#7A5A1A"),
                (FirmwareNodeType.UartReceive, "UART_Receive()", "UART 수신", "#6A4A1A"),
                (FirmwareNodeType.UartSendDMA, "UART_Transmit_DMA()", "UART DMA 전송", "#8A6A2A"),
                (FirmwareNodeType.UartReceiveDMA, "UART_Receive_DMA()", "UART DMA 수신", "#7A5A2A"),
                (FirmwareNodeType.UartSendIT, "UART_Transmit_IT()", "UART IT 전송", "#7A6A1A"),
            },
            "SPI" => new()
            {
                (FirmwareNodeType.SpiInit, "MX_SPIx_Init()", "SPI 초기화", "#4A0A6A"),
                (FirmwareNodeType.SpiTransmit, "SPI_Transmit()", "SPI 전송", "#5A1A7A"),
                (FirmwareNodeType.SpiReceive, "SPI_Receive()", "SPI 수신", "#4A1A6A"),
                (FirmwareNodeType.SpiTransmitReceive, "SPI_TransmitReceive()", "SPI 송수신", "#6A2A8A"),
                (FirmwareNodeType.SpiTransmitDMA, "SPI_Transmit_DMA()", "SPI DMA", "#5A2A7A"),
                (FirmwareNodeType.SpiFlashWrite, "W25Q_Write()", "SPI Flash 쓰기", "#6A5A1A"),
                (FirmwareNodeType.SpiFlashRead, "W25Q_Read()", "SPI Flash 읽기", "#5A5A2A"),
                (FirmwareNodeType.SpiFlashErase, "W25Q_Erase()", "SPI Flash 소거", "#7A6A1A"),
                (FirmwareNodeType.SdMount, "f_mount()", "SD 마운트", "#4466AA"),
                (FirmwareNodeType.SdFileOpen, "f_open()", "파일 열기", "#5577BB"),
                (FirmwareNodeType.SdFileWrite, "f_write()", "파일 쓰기", "#4455AA"),
                (FirmwareNodeType.SdFileRead, "f_read()", "파일 읽기", "#3355AA"),
                (FirmwareNodeType.SdFileClose, "f_close()", "파일 닫기", "#6677BB"),
            },
            "I2C" => new()
            {
                (FirmwareNodeType.I2cInit, "MX_I2Cx_Init()", "I2C 초기화", "#0A4A4A"),
                (FirmwareNodeType.I2cWrite, "I2C_Transmit()", "I2C 쓰기", "#1A5A5A"),
                (FirmwareNodeType.I2cRead, "I2C_Receive()", "I2C 읽기", "#1A4A5A"),
                (FirmwareNodeType.I2cMemWrite, "I2C_Mem_Write()", "I2C 메모리 쓰기", "#2A6A6A"),
                (FirmwareNodeType.I2cMemRead, "I2C_Mem_Read()", "I2C 메모리 읽기", "#1A5A6A"),
            },
            "TIM" => new()
            {
                (FirmwareNodeType.TimerInit, "MX_TIMx_Init()", "타이머 초기화", "#1A5A4A"),
                (FirmwareNodeType.TimerStart, "TIM_Start()", "타이머 시작", "#2A6A5A"),
                (FirmwareNodeType.TimerStop, "TIM_Stop()", "타이머 정지", "#2A5A4A"),
                (FirmwareNodeType.PwmSetDuty, "PWM_SetDuty()", "PWM 듀티", "#3A7A5A"),
                (FirmwareNodeType.TimerGetCounter, "TIM_GetCounter()", "카운터 읽기", "#2A7A6A"),
                (FirmwareNodeType.InputCapture, "TIM_IC_Start()", "입력 캡처", "#1A6A7A"),
                (FirmwareNodeType.EncoderRead, "Encoder_Read()", "엔코더", "#2A5A7A"),
            },
            "ADC" => new()
            {
                (FirmwareNodeType.AdcInit, "MX_ADCx_Init()", "ADC 초기화", "#6A1A4A"),
                (FirmwareNodeType.AdcRead, "ADC_GetValue()", "ADC 읽기", "#7A2A5A"),
                (FirmwareNodeType.AdcStartDMA, "ADC_Start_DMA()", "ADC DMA", "#6A2A5A"),
            },
            "DAC" => new()
            {
                (FirmwareNodeType.DacInit, "MX_DACx_Init()", "DAC 초기화", "#3A1A5A"),
                (FirmwareNodeType.DacWrite, "DAC_SetValue()", "DAC 출력", "#5A2A6A"),
                (FirmwareNodeType.DacStartDMA, "DAC_Start_DMA()", "DAC DMA", "#4A2A5A"),
            },
            "DMA" => new()
            {
                (FirmwareNodeType.DmaInit, "MX_DMA_Init()", "DMA 초기화", "#2A2A5A"),
                (FirmwareNodeType.DmaConfig, "DMA_Config()", "DMA 설정", "#3A3A7A"),
                (FirmwareNodeType.DmaStart, "DMA_Start()", "DMA 시작", "#2A3A7A"),
                (FirmwareNodeType.DmaStop, "DMA_Stop()", "DMA 정지", "#2A2A6A"),
            },
            "CAN" or "FDCAN" => new()
            {
                (FirmwareNodeType.CanInit, "MX_CANx_Init()", "CAN 초기화", "#5A2A0A"),
                (FirmwareNodeType.CanSend, "CAN_Transmit()", "CAN 전송", "#6A3A1A"),
                (FirmwareNodeType.CanReceive, "CAN_Receive()", "CAN 수신", "#5A3A1A"),
                (FirmwareNodeType.CanFilterConfig, "CAN_FilterConfig()", "CAN 필터", "#5A2A1A"),
            },
            "USB" => new()
            {
                (FirmwareNodeType.UsbDeviceInit, "MX_USB_Init()", "USB 초기화", "#1A1A6A"),
                (FirmwareNodeType.UsbInit, "USB_Init()", "USB 클래스 초기화", "#2A2A7A"),
                (FirmwareNodeType.UsbSend, "USB_Transmit()", "USB 전송", "#3A3A8A"),
                (FirmwareNodeType.UsbReceive, "USB_Receive()", "USB 수신", "#2A2A8A"),
            },
            "RTC" => new()
            {
                (FirmwareNodeType.RtcInit, "MX_RTC_Init()", "RTC 초기화", "#3A3A1A"),
                (FirmwareNodeType.RtcSetTime, "RTC_SetTime()", "시간 설정", "#4A4A2A"),
                (FirmwareNodeType.RtcGetTime, "RTC_GetTime()", "시간 읽기", "#3A3A2A"),
                (FirmwareNodeType.RtcSetAlarm, "RTC_SetAlarm()", "알람 설정", "#5A5A2A"),
            },
            "IWDG" => new()
            {
                (FirmwareNodeType.IwdgInit, "IWDG_Init()", "IWDG 초기화", "#7A3A3A"),
                (FirmwareNodeType.IwdgRefresh, "IWDG_Refresh()", "IWDG 리프레시", "#6A2A2A"),
            },
            "WWDG" => new()
            {
                (FirmwareNodeType.WwdgInit, "WWDG_Init()", "WWDG 초기화", "#8A3A3A"),
            },
            "SENSOR" => new()
            {
                (FirmwareNodeType.DhtRead, "DHT_Read()", "DHT11 온습도 읽기", "#44CC44"),
                (FirmwareNodeType.UltrasonicMeasure, "HC_SR04_Read()", "초음파 거리 측정", "#44CCCC"),
                (FirmwareNodeType.Mpu6050Init, "MPU6050_Init()", "MPU6050 초기화", "#AACC44"),
                (FirmwareNodeType.Mpu6050Read, "MPU6050_Read()", "MPU6050 데이터 읽기", "#88AA33"),
                (FirmwareNodeType.AdcSensorRead, "ADC_Sensor_Read()", "ADC 센서 읽기", "#CC8844"),
            },
            _ => new()
        };
    }

}
