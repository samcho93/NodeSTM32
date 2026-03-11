# NodeSTM32

**STM32 노드 기반 펌웨어 시뮬레이터**

<p align="center">
  <strong>노드 기반 시각적 프로그래밍으로 STM32 펌웨어를 설계하고 시뮬레이션하는 WPF 데스크톱 애플리케이션</strong>
</p>

![NodeSTM32 메인 화면](screenshot.png)

---

## 목차

- [개요](#개요)
- [주요 기능](#주요-기능)
- [지원 MCU (12종)](#지원-mcu-12종)
- [지원 주변기기 (39종)](#지원-주변기기-39종)
- [펌웨어 노드 (78종)](#펌웨어-노드-78종)
- [기술 스택](#기술-스택)
- [프로그램 구조](#프로그램-구조)
- [아키텍처](#아키텍처)
- [빌드 및 실행](#빌드-및-실행)
- [사용 방법](#사용-방법)
- [내장 예제](#내장-예제)
- [CubeIDE 프로젝트 내보내기](#cubeide-프로젝트-내보내기)
- [프로젝트 저장 형식](#프로젝트-저장-형식)
- [단축키](#단축키)
- [스크린샷](#스크린샷)

---

## 개요

NodeSTM32는 STM32CubeMX/CubeIDE의 핵심 기능을 **시각적 노드 기반 인터페이스**로 재해석한 통합 개발 도구입니다. 실제 하드웨어 없이도 STM32 마이크로컨트롤러의 하드웨어 구성, 펌웨어 개발, C 코드 생성, 실시간 시뮬레이션을 수행할 수 있습니다.

### 3-탭 워크플로우

| 탭 | 역할 | 설명 |
|----|------|------|
| **HW 구성** | 하드웨어 설계 | MCU와 외부 주변기기를 노드로 배치하고 포트를 연결하여 회로 구성 |
| **노드 펌웨어** | 펌웨어 로직 | 흐름 제어, 초기화, GPIO/UART/SPI/I2C/Timer 등의 노드를 연결하여 펌웨어 작성 |
| **C 펌웨어** | 코드 확인/편집 | 노드 그래프에서 자동 생성된 HAL Library 기반 C 코드를 확인, 편집, 저장 |

세 개의 탭이 유기적으로 연동되어, 하드웨어 설정 변경이 펌웨어 노드와 C 코드에 즉시 반영됩니다.

---

## 주요 기능

### 하드웨어 구성
- **12종의 STM32 MCU** 지원 (F0/F1/F2/F3/F4/G4/L0/L4/H7 시리즈, 5개 코어)
- **39종의 외부 주변기기** (LED, LCD, 모터, 센서, 메모리, 통신, 에뮬레이터)
- GPIO 핀별 **Mode/Pull/Speed/OutputType/ActiveLevel** 개별 설정
- 내부 클럭(HSI) 및 외부 클럭(HSE/PLL/MSI) 설정, **클럭 트리 자동 계산**
- 주변기기(UART, SPI, I2C, Timer, ADC, DAC, DMA, CAN, USB, RTC) 활성화 및 세부 설정
- 포트 간 **드래그 연결** (자유곡선 베지어 커브)

### 노드 기반 펌웨어 개발
- **78종의 펌웨어 노드** (흐름 제어, 초기화, 통신, 센서, 디스플레이, 메모리 등)
- 노드 연결만으로 펌웨어 로직 완성 (코딩 불필요)
- HW 탭에서 주변기기 추가 시 **Init 노드 자동 생성**
- HW ↔ FW 설정값 **양방향 동기화**
- 노드→C 코드 변환 (역방향 지원 예정)

### C 코드 생성
- **HAL Library 기반** 표준 C 코드 자동 생성
- C 문법 **구문 강조** (키워드, 타입, 전처리기, 문자열, 주석, 숫자, 매크로, 함수)
- **편집 가능한 코드 에디터** (라인 번호, Tab/Shift+Tab 들여쓰기, 커서 위치 표시)
- 수정 상태 표시 및 노드로부터 **코드 재생성** 기능
- STM32CubeIDE 호환 **프로젝트 내보내기**

### 시뮬레이션
- 노드 그래프 기반 **실시간 시뮬레이션 엔진** (DispatcherTimer, 500ms tick)
- GPIO 핀 상태, 사용자 변수, 주변기기 레지스터 **실시간 모니터링**
- LED ON/OFF, LCD 텍스트 출력, FND 숫자 표시, 모터 속도/각도 등 **주변기기 프리뷰**
- 포트 신호 **색상 시각화** (Active: 초록/파랑, Inactive: 회색)
- **변수 모니터 패널** (Pin/Var/REG 카테고리별 실시간 디버깅)
- DHT11, HC-SR04, MPU6050 등 센서 시뮬레이션 (사인파/입력값 기반)

### 프로젝트 관리
- 프로젝트 **저장/불러오기** (`.nstm32` JSON 형식)
- C 코드 **개별 저장** (`.c` / `.h`)
- **8종 이상의 내장 예제** 프로젝트 + 주변기기별 개별 예제
- **PDF 튜토리얼** 생성 (PdfSharp)

### UI/UX
- **다크/라이트 테마** 전환
- 3-탭 **컴포넌트 라이브러리** (MCU/내부기기, 외부기기, 펌웨어)
- **드래그 앤 드롭**으로 노드 추가
- 노드 선택/삭제/복제/전체선택
- **도움말/튜토리얼** 창

---

## 지원 MCU (12종)

9개 시리즈, 5개 ARM Cortex 코어를 포괄하는 12종의 STM32 MCU를 지원합니다.

| # | MCU | 시리즈 | 코어 | 최대 클럭 | Flash | RAM | 패키지 |
|---|-----|--------|------|-----------|-------|-----|--------|
| 1 | STM32F030F4 | F0 | Cortex-M0 | 48 MHz | 16 KB | 4 KB | TSSOP20 |
| 2 | STM32F103C8 | F1 | Cortex-M3 | 72 MHz | 64 KB | 20 KB | LQFP48 |
| 3 | STM32F103RB | F1 | Cortex-M3 | 72 MHz | 128 KB | 20 KB | LQFP64 |
| 4 | STM32F207ZG | F2 | Cortex-M3 | 120 MHz | 1024 KB | 128 KB | LQFP144 |
| 5 | STM32F303RE | F3 | Cortex-M4F | 72 MHz | 512 KB | 80 KB | LQFP64 |
| 6 | STM32F401RE | F4 | Cortex-M4F | 84 MHz | 512 KB | 96 KB | LQFP64 |
| 7 | STM32F407VG | F4 | Cortex-M4F | 168 MHz | 1024 KB | 192 KB | LQFP100 |
| 8 | STM32F411CE | F4 | Cortex-M4F | 100 MHz | 512 KB | 128 KB | UFQFPN48 |
| 9 | STM32G431KB | G4 | Cortex-M4F | 170 MHz | 128 KB | 32 KB | LQFP32 |
| 10 | STM32L072CZ | L0 | Cortex-M0+ | 32 MHz | 192 KB | 20 KB | LQFP48 |
| 11 | STM32L476RG | L4 | Cortex-M4F | 80 MHz | 1024 KB | 128 KB | LQFP64 |
| 12 | STM32H743ZI | H7 | Cortex-M7 | 480 MHz | 2048 KB | 1024 KB | LQFP144 |

각 MCU에는 **핀아웃** (Alternate Function 포함), **내부 주변기기** (USART, SPI, I2C, TIM, ADC, DAC, DMA, CAN, USB 등), **클럭 트리** (HSI, HSE, LSI, LSE, PLL, APB1/APB2/AHB 버스)가 완전히 정의되어 있습니다.

### 클럭 설정

| 클럭 소스 | 설명 |
|-----------|------|
| HSI | 내부 고속 RC 오실레이터 (8MHz 기본) |
| HSE | 외부 고속 크리스탈/오실레이터 |
| PLL | 위상 동기 루프 (체배기 2~16배) |
| MSI | 멀티 스피드 내부 오실레이터 (L 시리즈) |
| LSI | 내부 저속 오실레이터 (RTC/WDT용) |
| LSE | 외부 저속 크리스탈 (32.768kHz, RTC용) |

---

## 지원 주변기기 (39종)

8개 카테고리, 39종의 외부 주변기기를 지원합니다. 각 주변기기에는 포트, 속성, Active Level, 시뮬레이션 프리뷰가 정의됩니다.

### 입출력 장치 (IO) — 8종

| 주변기기 | ID | 인터페이스 | 설명 |
|----------|----|-----------|------|
| 단일 LED | `LED_SINGLE` | GPIO | Active High/Low 설정, 색상 선택 |
| RGB LED | `LED_RGB` | GPIO×3 | R/G/B 개별 제어 |
| 푸시 버튼 | `SWITCH_PUSH` | GPIO | 풀업/풀다운, Active Level 설정 |
| 토글 스위치 | `SWITCH_TOGGLE` | GPIO | ON/OFF 유지형 |
| 4-bit DIP 스위치 | `SWITCH_DIP` | GPIO×4 | 비트별 입력 |
| 부저 | `BUZZER` | GPIO/PWM | 주파수 제어 가능 |
| 릴레이 모듈 | `RELAY` | GPIO | Active High/Low |
| 4×4 매트릭스 키패드 | `KEYPAD_4X4` | GPIO×8 | 행/열 스캔 방식 |

### 디스플레이 — 4종

| 주변기기 | ID | 인터페이스 | 해상도 |
|----------|----|-----------|--------|
| 7-Segment (FND) | `FND_SINGLE` | GPIO | 숫자/문자 표시 |
| 16×2 Character LCD | `LCD_1602` | GPIO/I2C | 16문자 × 2줄 |
| 0.96" OLED SSD1306 | `SSD1306` | I2C/SPI | 128×64 모노크롬 |
| 1.8" TFT LCD ST7735 | `TFT_ST7735` | SPI | 128×160 컬러 |

### 모터/액추에이터 — 4종

| 주변기기 | ID | 인터페이스 | 설명 |
|----------|----|-----------|------|
| DC 모터 | `MOTOR_DC` | PWM | 속도/방향 제어 |
| 서보 모터 | `MOTOR_SERVO` | PWM | 각도 제어 (0~180°) |
| 스테핑 모터 | `MOTOR_STEPPER` | GPIO×4 | 풀/하프 스텝 |
| L298N 드라이버 | `L298N` | GPIO+PWM | 듀얼 H-브릿지 |

### 메모리/저장장치 — 3종

| 주변기기 | ID | 인터페이스 | 설명 |
|----------|----|-----------|------|
| I2C EEPROM 24Cxx | `EEPROM_24C` | I2C | 바이트/페이지 R/W, 용량 선택 |
| SPI Flash W25Qxx | `FLASH_W25Q` | SPI | 섹터/블록 Erase, 용량 선택 |
| SD Card 모듈 | `SD_CARD` | SPI | FatFS 파일 시스템 |

### 센서 — 6종

| 주변기기 | ID | 인터페이스 | 측정 대상 |
|----------|----|-----------|-----------|
| DHT11 | `SENSOR_DHT11` | GPIO (1-Wire) | 온도/습도 |
| NTC 서미스터 | `SENSOR_NTC_TEMP` | ADC | 온도 (저항→온도 변환) |
| LM35 | `SENSOR_LM35` | ADC | 온도 (전압→온도 변환) |
| HC-SR04 초음파 | `SENSOR_HC_SR04` | GPIO (Trig/Echo) | 거리 (2~400cm) |
| MPU6050 IMU | `SENSOR_MPU6050` | I2C | 6축 가속도/자이로 |
| 가변저항기 | `POTENTIOMETER` | ADC | 아날로그 입력 (0~3.3V) |

### 통신 장치 — 2종

| 주변기기 | ID | 인터페이스 | 설명 |
|----------|----|-----------|------|
| USB-UART 컨버터 | `UART_USB` | UART | PC 시리얼 통신 |
| HC-05 블루투스 | `BLUETOOTH_HC05` | UART | BT 2.0 SPP |

### 클럭 소스 — 3종

| 주변기기 | ID | 설명 |
|----------|----|------|
| 수정 발진자 (HSE) | `XTAL` | 외부 고속 클럭 (4~26MHz) |
| 외부 오실레이터 | `OSC_EXT` | 능동형 클럭 소스 |
| 32.768kHz 크리스탈 (LSE) | `XTAL_32K` | RTC용 저속 클럭 |

### 통신 에뮬레이터 — 9종

| 에뮬레이터 | ID | 기능 |
|-----------|-----|------|
| 시리얼 모니터 | `EmuSerialMonitor` | UART 텍스트 로그 |
| 시리얼 플로터 | `EmuSerialPlotter` | UART 실시간 그래프 |
| CAN 버스 모니터 | `EmuCANBus` | CAN 프레임 모니터링 |
| CAN 디바이스 | `EmuCANDevice` | CAN 노드 시뮬레이션 |
| USB 디바이스 모니터 | `EmuUSBDevice` | USB 패킷 모니터링 |
| USB 호스트 | `EmuUSBHost` | USB 호스트 시뮬레이션 |
| 이더넷 모니터 | `EmuEthernet` | 이더넷 프레임 모니터링 |
| TCP 클라이언트 | `EmuTCPClient` | TCP 소켓 통신 |
| MQTT 클라이언트 | `EmuMQTT` | MQTT Pub/Sub |

---

## 펌웨어 노드 (78종)

17개 카테고리, 78종의 펌웨어 노드로 코딩 없이 펌웨어를 구성합니다.

### 흐름 제어 (7)

| 노드 | HAL 함수 | 설명 |
|------|----------|------|
| Start | `main()` | 프로그램 진입점 |
| WhileLoop | `while(1)` | 무한 루프 |
| ForLoop | `for(...)` | 반복문 (횟수/조건 지정) |
| IfCondition | `if(...)` | 조건 분기 (True/False) |
| Delay | `HAL_Delay()` | ms 단위 지연 |
| FunctionCall | `func()` | 사용자 정의 함수 호출 |
| Return | `return` | 함수 반환 |

### 초기화 (13)

| 노드 | HAL 함수 | 설명 |
|------|----------|------|
| HalInit | `HAL_Init()` | HAL 라이브러리 초기화 |
| ClockInit | `SystemClock_Config()` | 시스템 클럭 설정 |
| GpioInit | `MX_GPIO_Init()` | GPIO 핀 초기화 |
| UartInit | `MX_USARTx_Init()` | UART 초기화 |
| SpiInit | `MX_SPIx_Init()` | SPI 초기화 |
| I2cInit | `MX_I2Cx_Init()` | I2C 초기화 |
| TimerInit | `MX_TIMx_Init()` | 타이머 초기화 |
| AdcInit | `MX_ADCx_Init()` | ADC 초기화 |
| DacInit | `MX_DACx_Init()` | DAC 초기화 |
| DmaInit | `MX_DMAx_Init()` | DMA 초기화 |
| CanInit | `MX_CANx_Init()` | CAN 초기화 |
| RtcInit | `MX_RTC_Init()` | RTC 초기화 |
| UsbDeviceInit | `MX_USB_Init()` | USB 디바이스 초기화 |

### GPIO (3)

`GpioWrite` · `GpioRead` · `GpioToggle`

### UART/USART (5)

`UartSend` · `UartReceive` · `UartSendDMA` · `UartReceiveDMA` · `UartSendIT`

### SPI (4)

`SpiTransmit` · `SpiReceive` · `SpiTransmitReceive` · `SpiTransmitDMA`

### I2C (4)

`I2cWrite` · `I2cRead` · `I2cMemWrite` · `I2cMemRead`

### Timer/PWM (6)

`TimerStart` · `TimerStop` · `PwmSetDuty` · `TimerGetCounter` · `InputCapture` · `EncoderRead`

### ADC/DAC (4)

`AdcRead` · `AdcStartDMA` · `DacWrite` · `DacStartDMA`

### DMA (3)

`DmaConfig` · `DmaStart` · `DmaStop`

### CAN/FDCAN (3)

`CanSend` · `CanReceive` · `CanFilterConfig`

### USB (3)

`UsbInit` · `UsbSend` · `UsbReceive`

### RTC (3)

`RtcSetTime` · `RtcGetTime` · `RtcSetAlarm`

### Watchdog (3)

`IwdgInit` · `IwdgRefresh` · `WwdgInit`

### 내부 Flash (3)

`FlashRead` · `FlashWrite` · `FlashErase`

### NVIC/EXTI (2)

`NvicConfig` · `ExtiConfig`

### 디스플레이 드라이버 (7)

`LcdInit` · `LcdClear` · `LcdSetCursor` · `LcdPrint` · `LcdDrawString` · `LcdFillScreen` · `FndDisplay`

### 외부 메모리 드라이버 (8)

`SpiFlashWrite` · `SpiFlashRead` · `SpiFlashErase` · `SdMount` · `SdFileOpen` · `SdFileWrite` · `SdFileRead` · `SdFileClose`

### 센서 드라이버 (5)

| 노드 | 대상 센서 | 설명 |
|------|-----------|------|
| DhtRead | DHT11 | 온도/습도 1-Wire 프로토콜 |
| UltrasonicMeasure | HC-SR04 | Trigger/Echo 거리 측정 |
| Mpu6050Init | MPU6050 | I2C 레지스터 초기화 |
| Mpu6050Read | MPU6050 | 3축 가속도/자이로 읽기 |
| AdcSensorRead | NTC/LM35/포토/POT | ADC 기반 센서 변환 |

### 데이터/인터럽트 (3)

`Variable` · `Math` · `InterruptHandler`

---

## 기술 스택

| 항목 | 기술 | 버전 |
|------|------|------|
| **런타임** | .NET | 9.0 |
| **언어** | C# | 13 |
| **UI 프레임워크** | WPF (Windows Presentation Foundation) | — |
| **노드 에디터** | [Nodify](https://github.com/miroiu/nodify) | 7.2.0 |
| **MVVM 프레임워크** | [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | 8.4.0 |
| **PDF 생성** | PdfSharp-MigraDoc | 6.2.4 |
| **직렬화** | System.Text.Json | 내장 |
| **아키텍처** | MVVM (Model-View-ViewModel) | — |
| **코드 생성** | STM32 HAL Library 기반 C 코드 | — |
| **플랫폼** | Windows 10/11 | — |

---

## 프로그램 구조

```
NodeSTM32/
├── App.xaml(.cs)                          # 앱 진입점
├── MainWindow.xaml(.cs)                   # 메인 윈도우 (3탭 UI + 툴바 + 속성 패널)
├── HelpWindow.xaml(.cs)                   # 도움말/튜토리얼 창
├── ExampleInfoDialog.xaml(.cs)            # 예제 정보 다이얼로그
│
├── ViewModels/                            # MVVM ViewModel 계층
│   ├── MainViewModel.cs                   # 메인 VM (탭/예제/저장/시뮬레이션 관리)
│   ├── EditorViewModel.cs                 # Nodify 에디터 VM (HW/FW 탭 공용)
│   ├── NodeViewModel.cs                   # 노드 기본 VM (위치/속성/포트/색상)
│   ├── STM32NodeViewModel.cs              # STM32 MCU 전용 VM (클럭/GPIO/주변기기)
│   ├── PeripheralNodeViewModel.cs         # 외부 주변기기 VM (프리뷰/시뮬레이션)
│   ├── FirmwareNodeViewModel.cs           # 펌웨어 노드 VM (78종 타입 + Create 팩토리)
│   ├── ConnectionViewModel.cs             # 노드 간 연결 VM
│   ├── ConnectorViewModel.cs              # 포트/커넥터 VM (Title/PortType/IsInput)
│   ├── PendingConnectionViewModel.cs      # 연결 중 상태 VM
│   └── VariableEntry.cs                   # 변수 모니터 엔트리 (Name/Value/Category)
│
├── Models/                                # 데이터 모델
│   ├── MCU/
│   │   ├── STM32Info.cs                   # MCU 정보 (이름/코어/핀/주변기기/클럭트리)
│   │   ├── STM32Pin.cs                    # 핀 정의 (이름/Functions/AlternateFunctions)
│   │   ├── STM32Peripheral.cs             # 내부 주변기기 설정 모델
│   │   │                                  #   UsartConfig, SpiConfig, I2cConfig
│   │   │                                  #   TimerConfig, AdcConfig, DmaConfig
│   │   ├── STM32ClockConfig.cs            # 클럭 소스/트리/분주비 설정
│   │   └── GpioPinConfig.cs               # GPIO 핀 개별 설정 (Mode/Pull/Speed/OutputType)
│   ├── Peripherals/
│   │   └── PeripheralInfo.cs              # 외부 주변기기 정보 (포트/속성/카테고리)
│   └── ProjectData.cs                     # 프로젝트 직렬화 모델 (JSON Save/Load)
│
├── Data/                                  # 정적 데이터베이스
│   ├── STM32Database.cs                   # MCU 12종 사양 데이터
│   └── PeripheralDatabase.cs              # 외부 주변기기 39종 데이터
│
├── CodeGen/                               # 코드 생성
│   ├── HalCodeGenerator.cs                # HAL C 코드 생성기 (main.c 전체 생성)
│   ├── CSyntaxHighlighter.cs              # C 문법 구문 강조 (FlowDocument)
│   └── CubeIdeProjectExporter.cs          # CubeIDE 프로젝트 내보내기
│
├── Simulation/                            # 시뮬레이션 엔진
│   └── SimulationEngine.cs                # 노드 그래프 실행 엔진
│                                          #   (GPIO/Timer/UART/I2C/SPI/ADC 시뮬레이션)
│
├── Themes/                                # UI 테마
│   ├── ThemeManager.cs                    # 다크/라이트 전환 관리
│   ├── DarkTheme.xaml                     # 다크 테마 리소스 딕셔너리
│   ├── LightTheme.xaml                    # 라이트 테마 리소스 딕셔너리
│   └── SharedStyles.xaml                  # 공용 스타일/컨트롤 템플릿
│
├── Converters/                            # WPF 값 변환기
│   ├── ColorStringToBrushConverter.cs     # 색상 문자열("#RRGGBB") → Brush
│   └── SignalValueToBrushConverter.cs     # 신호 값 → 색상 Brush
│
└── Docs/                                  # 문서 생성
    └── TutorialPdfGenerator.cs            # PDF 튜토리얼 생성기 (PdfSharp)
```

---

## 아키텍처

### 3-탭 워크플로우 다이어그램

```
┌─────────────────────────────────────────────────────────┐
│  Tab 1: 하드웨어 구성                                      │
│  ┌──────────┐    ┌───────────┐    ┌──────────┐          │
│  │ STM32    │    │  연결선     │    │ LED      │          │
│  │ F103C8   │════│  (베지어)   │════│ (ANODE)  │          │
│  │ PA0 ──→  │    │           │    │          │          │
│  └──────────┘    └───────────┘    └──────────┘          │
├─────────────────────────────────────────────────────────┤
│  Tab 2: 노드 기반 펌웨어                                   │
│  [Start] → [HAL_Init] → [ClockInit] → [GPIO_Init]      │
│                                        ↓                │
│                              [while(1)] → [TogglePin]   │
│                                   ↑           ↓         │
│                                   └── [Delay] ←┘        │
├─────────────────────────────────────────────────────────┤
│  Tab 3: C 언어 펌웨어 (자동 생성 + 편집 가능)               │
│  #include "stm32f1xx_hal.h"                             │
│  int main(void) {                                       │
│      HAL_Init();                                        │
│      SystemClock_Config();                              │
│      MX_GPIO_Init();                                    │
│      while(1) {                                         │
│          HAL_GPIO_TogglePin(GPIOA, GPIO_PIN_0);         │
│          HAL_Delay(500);                                │
│      }                                                  │
│  }                                                      │
└─────────────────────────────────────────────────────────┘
```

### MVVM 아키텍처

```
┌──────────────────────────────────────────────────────┐
│                    View Layer                         │
│  MainWindow.xaml ─ HelpWindow.xaml ─ Themes/*.xaml   │
└──────────────────────┬───────────────────────────────┘
                       │ Data Binding (CommunityToolkit.Mvvm)
┌──────────────────────▼───────────────────────────────┐
│                 ViewModel Layer                       │
│  MainViewModel ─────────────────────────────────┐    │
│   ├── HardwareEditor (EditorViewModel)          │    │
│   │   ├── Nodes: STM32NodeVM, PeripheralNodeVM  │    │
│   │   └── Connections: ConnectionVM             │    │
│   ├── FirmwareEditor (EditorViewModel)          │    │
│   │   ├── Nodes: FirmwareNodeVM                 │    │
│   │   └── Connections: ConnectionVM             │    │
│   ├── HalCodeGenerator → GeneratedCode          │    │
│   ├── SimulationEngine → PinStates/Variables    │    │
│   └── ProjectData → Save/Load (.nstm32)        │    │
└──────────────────────┬───────────────────────────────┘
                       │
┌──────────────────────▼───────────────────────────────┐
│                   Model Layer                        │
│  STM32Info ─ STM32Pin ─ ClockConfig ─ GpioPinConfig  │
│  PeripheralInfo ─ PeripheralInstance ─ UsartConfig    │
│  SpiConfig ─ I2cConfig ─ TimerConfig ─ AdcConfig     │
└──────────────────────────────────────────────────────┘
```

### 신호 타입

노드 간 연결 시 사용되는 포트 신호 타입:

```
GPIO · UART_TX · UART_RX · SPI_SCK · SPI_MOSI · SPI_MISO · SPI_CS
I2C_SCL · I2C_SDA · ADC · DAC · PWM · Timer · Clock · Data · Signal · Reset
```

---

## 빌드 및 실행

### 요구사항

- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) 이상
- Windows 10/11 (WPF 필수)
- Visual Studio 2022 (선택사항)

### CLI 빌드 및 실행

```bash
git clone https://github.com/samcho93/nodeSTM32.git
cd nodeSTM32/NodeSTM32
dotnet build
dotnet run
```

### Visual Studio

1. `NodeSTM32/NodeSTM32.sln` 열기
2. F5 또는 Ctrl+F5로 실행

---

## 사용 방법

### 1. MCU 선택
왼쪽 컴포넌트 라이브러리의 **MCU** 그룹에서 원하는 STM32 칩을 더블 클릭하거나 에디터 영역으로 드래그합니다. 우측 Properties 패널에서 클럭, 전원, 리셋 방식을 설정할 수 있습니다.

### 2. 주변기기 추가
**외부기기** 탭에서 LED, 센서, 디스플레이 등을 에디터에 추가하고, MCU GPIO 포트와 주변기기 포트를 드래그로 연결합니다.

### 3. MCU 주변기기 활성화
STM32 노드의 Properties에서 `주변기기 추가` 드롭다운으로 USART1, SPI1, I2C1, TIM2 등 내부 주변기기를 활성화합니다. 활성화하면 노드에 해당 포트가 추가되고, 펌웨어 탭에 Init 노드가 자동 생성됩니다.

### 4. 펌웨어 작성
**노드 펌웨어** 탭으로 전환하여 기본 흐름 (Start → HalInit → ClockInit → GpioInit → WhileLoop)을 확인하고, 루프 본문에 동작 노드 (GpioToggle, UartSend, AdcRead 등)를 추가합니다.

### 5. 코드 생성
**Compile** 버튼을 클릭하면 HAL Library 기반 C 코드가 자동 생성되어 **C 펌웨어** 탭에 구문 강조와 함께 표시됩니다. 코드는 직접 편집도 가능합니다.

### 6. 시뮬레이션
**Simulate** 버튼으로 노드 그래프를 실시간 실행합니다. 변수 모니터에서 핀 상태, 변수 값, 레지스터를 확인하고, 주변기기 노드에서 LED 점등, LCD 출력 등을 확인합니다.

### 7. 저장 및 내보내기
- **Save** (Ctrl+S): 전체 프로젝트를 `.nstm32` 파일로 저장
- **Save Code**: C 코드를 `.c` / `.h` 파일로 개별 저장
- **Export CubeIDE**: STM32CubeIDE 호환 프로젝트 디렉터리 생성

---

## 내장 예제

메뉴에서 바로 불러올 수 있는 완성된 예제 프로젝트입니다.

### MCU 종합 예제

| # | 예제 | MCU | 학습 내용 |
|---|------|-----|-----------|
| 1 | GPIO + Flow Control | F103C8 | GPIO 입출력, IF/While 분기, LED 제어 |
| 2 | UART + SPI 통신 | F103C8 | 시리얼 송수신, SPI 데이터 전송 |
| 3 | I2C + Timer/PWM | F103C8 | I2C 메모리 R/W, PWM 듀티 제어 |
| 4 | ADC + DAC + 시리얼 플로터 | F103C8 | 아날로그 변환, DMA, 그래프 표시 |

### 에뮬레이터 예제

| # | 예제 | MCU | 학습 내용 |
|---|------|-----|-----------|
| 5 | 시리얼 모니터/플로터 | F103C8 | UART 데이터 모니터링 |
| 6 | CAN + USB | F407VG | CAN 버스, USB 통신 |
| 7 | LAN/TCP/MQTT | F407VG | 이더넷, MQTT 프로토콜 |

### 주변기기별 예제

각 주변기기(LED, Switch, LCD, Motor, Sensor, Memory 등)마다 개별 예제가 내장되어 있어, 해당 주변기기의 HW 연결 + FW 노드 구성 + C 코드를 한 번에 확인할 수 있습니다.

---

## CubeIDE 프로젝트 내보내기

`Export CubeIDE` 버튼으로 STM32CubeIDE와 호환되는 완전한 프로젝트 구조를 생성합니다.

```
ProjectName/
├── .project                              # Eclipse 프로젝트 파일
├── .cproject                             # CDT 빌드 설정
├── .mxproject                            # CubeMX 메타데이터
├── ProjectName.ioc                       # 핀/주변기기 설정
├── Makefile                              # ARM GCC 빌드 스크립트
├── Core/
│   ├── Src/
│   │   ├── main.c                        # HAL 코드 (자동 생성)
│   │   ├── stm32f1xx_it.c               # 인터럽트 핸들러
│   │   └── system_stm32f1xx.c           # 시스템 초기화
│   ├── Inc/
│   │   ├── main.h                        # GPIO 핀 정의
│   │   ├── stm32f1xx_it.h               # 인터럽트 프로토타입
│   │   └── stm32f1xx_hal_conf.h         # HAL 모듈 설정
│   └── Startup/
│       └── startup_stm32f103c8tx.s      # 스타트업 어셈블리
└── Drivers/
    ├── STM32F1xx_HAL_Driver/
    │   └── Inc/                          # HAL 드라이버 스텁 헤더
    └── CMSIS/                            # CMSIS 디렉토리 구조
```

### CubeIDE에서 불러오기
1. STM32CubeIDE 실행
2. `File` → `Import` → `Existing Projects into Workspace`
3. 내보낸 프로젝트 폴더 선택
4. `Finish` 클릭

> **Note**: 실제 빌드를 위해서는 ST 공식 STM32Cube 펌웨어 패키지의 HAL 드라이버를 Drivers 폴더에 복사해야 합니다.

---

## 프로젝트 저장 형식

`.nstm32` 파일은 JSON 형식으로, 프로젝트의 모든 상태를 직렬화합니다.

```json
{
  "Version": "1.0",
  "McuId": "STM32F103C8",
  "HardwareNodes": [
    {
      "Id": "12345",
      "NodeTypeName": "STM32",
      "ComponentId": "STM32F103C8",
      "X": 300, "Y": 200,
      "ClockSource": "HSI",
      "HseFrequency": 8000000,
      "PllMultiplier": 9,
      "EnabledPeripherals": [
        { "Type": "USART", "Name": "USART1", "ConfigJson": "{...}" }
      ],
      "GpioPinConfigs": {
        "PA0": { "Mode": "Output", "Pull": "NoPull", "Speed": "Low" }
      }
    }
  ],
  "FirmwareNodes": [
    {
      "Id": "67890",
      "NodeTypeName": "Firmware",
      "FwType": "GpioToggle",
      "Properties": { "port": "GPIOA", "pin": "GPIO_PIN_0" }
    }
  ],
  "HardwareConnections": [
    {
      "SourceNodeId": "12345", "SourcePortTitle": "PA0",
      "TargetNodeId": "11111", "TargetPortTitle": "ANODE"
    }
  ],
  "FirmwareConnections": [...],
  "GeneratedCode": "// HAL C 코드..."
}
```

저장 대상:
- **HW 노드**: MCU (클럭/GPIO/주변기기 Config), 외부 주변기기 (속성)
- **FW 노드**: 펌웨어 노드 (타입/속성)
- **연결**: HW/FW 각각의 노드 간 포트 연결
- **C 코드**: 마지막으로 생성/편집된 C 소스 코드

---

## 단축키

| 단축키 | 기능 | 범위 |
|--------|------|------|
| `Ctrl+S` | 프로젝트 저장 | 전체 |
| `Ctrl+Shift+S` | 다른 이름으로 저장 | 전체 |
| `Ctrl+O` | 프로젝트 열기 | 전체 |
| `Ctrl+A` | 모든 노드 선택 | 에디터 |
| `Ctrl+D` | 선택 노드 복제 | 에디터 |
| `Delete` | 선택 노드 삭제 | 에디터 |
| `Tab` | 공백 4칸 삽입 | C 에디터 |
| `Shift+Tab` | 들여쓰기 제거 | C 에디터 |

---

## 스크린샷

### 메인 에디터 화면
![에디터 영역](editor_area.png)

### 노드 상세
![노드 확대](node_zoom.png)
![노드 확대 2](node_zoom2.png)

### 툴바
![툴바](toolbar.png)

### 전체 화면
![전체 화면](screenshot2.png)

---

## 변수 모니터

시뮬레이션 중 실시간으로 내부 상태를 확인합니다.

| 카테고리 | 아이콘 | 표시 내용 |
|----------|--------|----------|
| **Pin** | 📌 | GPIO 핀 상태 (HIGH/LOW, 16진수 값) |
| **Var** | 📊 | 사용자 변수 (adcValue, temperature 등) |
| **REG** | 🔧 | 주변기기 레지스터 (TIM1.CR1, USART1.BRR 등) |

---

## License

This project is developed for educational and prototyping purposes for STM32 firmware development.

---

## Acknowledgments

- [STMicroelectronics](https://www.st.com/) — STM32 HAL Library reference
- [Nodify](https://github.com/miroiu/nodify) — WPF Node Editor library
- [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) — MVVM Framework
- [PdfSharp](http://www.pdfsharp.net/) — PDF generation library
