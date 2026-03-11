using NodeSTM32.Models.MCU;

namespace NodeSTM32.Data;

/// <summary>STM32 MCU 정적 데이터베이스 (12종)</summary>
public static class STM32Database
{
    public static Dictionary<string, STM32Info> MCUs { get; }

    static STM32Database()
    {
        var all = CreateAllMCUs();
        MCUs = all.ToDictionary(m => m.Name);
    }

    // ── Helper methods ──────────────────────────────────────────────

    private static STM32Pin P(char port, int pin, params string[] funcs) => new()
    {
        Name = $"P{port}{pin}",
        Port = port,
        PinNumber = pin,
        Functions = funcs.Length > 0 ? new(funcs) : new() { "GPIO" }
    };

    private static ClockTree Clock(long hsi, long hseDefault, long maxSys, long maxApb1, long maxApb2) => new()
    {
        HSI = hsi,
        HSEDefault = hseDefault,
        HSEMin = 4_000_000,
        HSEMax = 25_000_000,
        LSI = 32_000,
        MaxSysClk = maxSys,
        MaxAPB1 = maxApb1,
        MaxAPB2 = maxApb2,
        MaxAHB = maxSys
    };

    // ── Utility methods ─────────────────────────────────────────────

    public static string FormatFrequency(long hz)
    {
        if (hz >= 1_000_000_000) return $"{hz / 1_000_000_000.0:F1} GHz";
        if (hz >= 1_000_000) return $"{hz / 1_000_000.0:F0} MHz";
        if (hz >= 1_000) return $"{hz / 1_000.0:F0} kHz";
        return $"{hz} Hz";
    }

    public static string FormatMemory(int kb)
    {
        if (kb >= 1024) return $"{kb / 1024.0:F0} MB";
        return $"{kb} KB";
    }

    // ── Collector ───────────────────────────────────────────────────

    private static List<STM32Info> CreateAllMCUs() => new()
    {
        CreateF030F4(),
        CreateF103C8(),
        CreateF103RB(),
        CreateF207ZG(),
        CreateF303RE(),
        CreateF401RE(),
        CreateF407VG(),
        CreateF411CE(),
        CreateG431KB(),
        CreateL072CZ(),
        CreateL476RG(),
        CreateH743ZI()
    };

    // ================================================================
    //  1. STM32F030F4 — Entry-level, Cortex-M0, TSSOP20
    // ================================================================
    private static STM32Info CreateF030F4() => new()
    {
        Name = "STM32F030F4",
        Series = "F0",
        Core = "Cortex-M0",
        MaxClock = 48_000_000,
        FlashKB = 16,
        RamKB = 4,
        Package = "TSSOP20",
        Color = "#6A9A3A",
        ClockTree = Clock(8_000_000, 8_000_000, 48_000_000, 48_000_000, 48_000_000),
        Peripherals = new()
        {
            ["USART"] = new() { "USART1" },
            ["SPI"] = new() { "SPI1" },
            ["I2C"] = new() { "I2C1" },
            ["TIM"] = new() { "TIM1", "TIM3", "TIM14", "TIM16", "TIM17" },
            ["ADC"] = new() { "ADC1" },
            ["DMA"] = new() { "DMA1" },
            ["IWDG"] = new() { "IWDG" },
            ["WWDG"] = new() { "WWDG" },
            ["RTC"] = new() { "RTC" }
        },
        Pins = new()
        {
            P('A', 0, "GPIO", "USART1_CTS", "ADC_IN0"),
            P('A', 1, "GPIO", "USART1_RTS", "ADC_IN1"),
            P('A', 2, "GPIO", "USART1_TX", "ADC_IN2", "TIM14_CH1"),
            P('A', 3, "GPIO", "USART1_RX", "ADC_IN3"),
            P('A', 4, "GPIO", "SPI1_NSS", "ADC_IN4", "TIM14_CH1"),
            P('A', 5, "GPIO", "SPI1_SCK", "ADC_IN5"),
            P('A', 6, "GPIO", "SPI1_MISO", "ADC_IN6", "TIM3_CH1", "TIM1_BKIN", "TIM16_CH1"),
            P('A', 7, "GPIO", "SPI1_MOSI", "ADC_IN7", "TIM3_CH2", "TIM1_CH1N", "TIM14_CH1", "TIM17_CH1"),
            P('A', 9, "GPIO", "USART1_TX", "TIM1_CH2", "I2C1_SCL"),
            P('A', 10, "GPIO", "USART1_RX", "TIM1_CH3", "I2C1_SDA", "TIM17_BKIN"),
            P('A', 13, "GPIO", "SWDIO"),
            P('A', 14, "GPIO", "SWCLK"),
            P('B', 1, "GPIO", "TIM3_CH4", "TIM14_CH1", "TIM1_CH3N", "ADC_IN9"),
            P('F', 0, "GPIO", "I2C1_SDA"),
            P('F', 1, "GPIO", "I2C1_SCL")
        }
    };

    // ================================================================
    //  2. STM32F103C8 — "Blue Pill", Cortex-M3, LQFP48
    // ================================================================
    private static STM32Info CreateF103C8() => new()
    {
        Name = "STM32F103C8",
        Series = "F1",
        Core = "Cortex-M3",
        MaxClock = 72_000_000,
        FlashKB = 64,
        RamKB = 20,
        Package = "LQFP48",
        Color = "#2A5A8A",
        ClockTree = Clock(8_000_000, 8_000_000, 72_000_000, 36_000_000, 72_000_000),
        Peripherals = new()
        {
            ["USART"] = new() { "USART1", "USART2", "USART3" },
            ["SPI"] = new() { "SPI1", "SPI2" },
            ["I2C"] = new() { "I2C1", "I2C2" },
            ["TIM"] = new() { "TIM1", "TIM2", "TIM3", "TIM4" },
            ["ADC"] = new() { "ADC1", "ADC2" },
            ["DMA"] = new() { "DMA1" },
            ["USB"] = new() { "USB" },
            ["CAN"] = new() { "CAN1" },
            ["IWDG"] = new() { "IWDG" },
            ["WWDG"] = new() { "WWDG" },
            ["RTC"] = new() { "RTC" }
        },
        Pins = new()
        {
            P('A', 0, "GPIO", "TIM2_CH1", "USART2_CTS", "ADC_IN0", "WKUP"),
            P('A', 1, "GPIO", "TIM2_CH2", "USART2_RTS", "ADC_IN1"),
            P('A', 2, "GPIO", "USART2_TX", "TIM2_CH3", "ADC_IN2"),
            P('A', 3, "GPIO", "USART2_RX", "TIM2_CH4", "ADC_IN3"),
            P('A', 4, "GPIO", "SPI1_NSS", "USART2_CK", "ADC_IN4"),
            P('A', 5, "GPIO", "SPI1_SCK", "ADC_IN5"),
            P('A', 6, "GPIO", "SPI1_MISO", "TIM3_CH1", "ADC_IN6", "TIM1_BKIN"),
            P('A', 7, "GPIO", "SPI1_MOSI", "TIM3_CH2", "ADC_IN7", "TIM1_CH1N"),
            P('A', 8, "GPIO", "TIM1_CH1", "USART1_CK", "MCO"),
            P('A', 9, "GPIO", "USART1_TX", "TIM1_CH2"),
            P('A', 10, "GPIO", "USART1_RX", "TIM1_CH3"),
            P('A', 11, "GPIO", "USART1_CTS", "TIM1_CH4", "CAN_RX", "USB_DM"),
            P('A', 12, "GPIO", "USART1_RTS", "TIM1_ETR", "CAN_TX", "USB_DP"),
            P('A', 13, "GPIO", "SWDIO"),
            P('A', 14, "GPIO", "SWCLK"),
            P('A', 15, "GPIO", "SPI1_NSS", "TIM2_CH1"),
            P('B', 0, "GPIO", "TIM3_CH3", "ADC_IN8", "TIM1_CH2N"),
            P('B', 1, "GPIO", "TIM3_CH4", "ADC_IN9", "TIM1_CH3N"),
            P('B', 3, "GPIO", "SPI1_SCK", "TIM2_CH2"),
            P('B', 4, "GPIO", "SPI1_MISO", "TIM3_CH1"),
            P('B', 5, "GPIO", "SPI1_MOSI", "I2C1_SMBA", "TIM3_CH2"),
            P('B', 6, "GPIO", "I2C1_SCL", "USART1_TX", "TIM4_CH1"),
            P('B', 7, "GPIO", "I2C1_SDA", "USART1_RX", "TIM4_CH2"),
            P('B', 8, "GPIO", "I2C1_SCL", "TIM4_CH3", "CAN_RX"),
            P('B', 9, "GPIO", "I2C1_SDA", "TIM4_CH4", "CAN_TX"),
            P('B', 10, "GPIO", "I2C2_SCL", "USART3_TX", "TIM2_CH3"),
            P('B', 11, "GPIO", "I2C2_SDA", "USART3_RX", "TIM2_CH4"),
            P('B', 12, "GPIO", "SPI2_NSS", "I2C2_SMBA", "USART3_CK", "TIM1_BKIN"),
            P('B', 13, "GPIO", "SPI2_SCK", "USART3_CTS", "TIM1_CH1N"),
            P('B', 14, "GPIO", "SPI2_MISO", "USART3_RTS", "TIM1_CH2N"),
            P('B', 15, "GPIO", "SPI2_MOSI", "TIM1_CH3N")
        }
    };

    // ================================================================
    //  3. STM32F103RB — Medium-density, Cortex-M3, LQFP64
    // ================================================================
    private static STM32Info CreateF103RB() => new()
    {
        Name = "STM32F103RB",
        Series = "F1",
        Core = "Cortex-M3",
        MaxClock = 72_000_000,
        FlashKB = 128,
        RamKB = 20,
        Package = "LQFP64",
        Color = "#2A5A8A",
        ClockTree = Clock(8_000_000, 8_000_000, 72_000_000, 36_000_000, 72_000_000),
        Peripherals = new()
        {
            ["USART"] = new() { "USART1", "USART2", "USART3" },
            ["SPI"] = new() { "SPI1", "SPI2" },
            ["I2C"] = new() { "I2C1", "I2C2" },
            ["TIM"] = new() { "TIM1", "TIM2", "TIM3", "TIM4" },
            ["ADC"] = new() { "ADC1", "ADC2" },
            ["DMA"] = new() { "DMA1" },
            ["USB"] = new() { "USB" },
            ["CAN"] = new() { "CAN1" },
            ["IWDG"] = new() { "IWDG" },
            ["WWDG"] = new() { "WWDG" },
            ["RTC"] = new() { "RTC" }
        },
        Pins = new()
        {
            P('A', 0, "GPIO", "TIM2_CH1", "USART2_CTS", "ADC_IN0", "WKUP"),
            P('A', 1, "GPIO", "TIM2_CH2", "USART2_RTS", "ADC_IN1"),
            P('A', 2, "GPIO", "USART2_TX", "TIM2_CH3", "ADC_IN2"),
            P('A', 3, "GPIO", "USART2_RX", "TIM2_CH4", "ADC_IN3"),
            P('A', 4, "GPIO", "SPI1_NSS", "USART2_CK", "ADC_IN4"),
            P('A', 5, "GPIO", "SPI1_SCK", "ADC_IN5"),
            P('A', 6, "GPIO", "SPI1_MISO", "TIM3_CH1", "ADC_IN6", "TIM1_BKIN"),
            P('A', 7, "GPIO", "SPI1_MOSI", "TIM3_CH2", "ADC_IN7", "TIM1_CH1N"),
            P('A', 8, "GPIO", "TIM1_CH1", "USART1_CK", "MCO"),
            P('A', 9, "GPIO", "USART1_TX", "TIM1_CH2"),
            P('A', 10, "GPIO", "USART1_RX", "TIM1_CH3"),
            P('A', 11, "GPIO", "USART1_CTS", "TIM1_CH4", "CAN_RX", "USB_DM"),
            P('A', 12, "GPIO", "USART1_RTS", "TIM1_ETR", "CAN_TX", "USB_DP"),
            P('A', 13, "GPIO", "SWDIO"),
            P('A', 14, "GPIO", "SWCLK"),
            P('A', 15, "GPIO", "SPI1_NSS", "TIM2_CH1"),
            P('B', 0, "GPIO", "TIM3_CH3", "ADC_IN8", "TIM1_CH2N"),
            P('B', 1, "GPIO", "TIM3_CH4", "ADC_IN9", "TIM1_CH3N"),
            P('B', 3, "GPIO", "SPI1_SCK", "TIM2_CH2"),
            P('B', 4, "GPIO", "SPI1_MISO", "TIM3_CH1"),
            P('B', 5, "GPIO", "SPI1_MOSI", "I2C1_SMBA", "TIM3_CH2"),
            P('B', 6, "GPIO", "I2C1_SCL", "USART1_TX", "TIM4_CH1"),
            P('B', 7, "GPIO", "I2C1_SDA", "USART1_RX", "TIM4_CH2"),
            P('B', 8, "GPIO", "I2C1_SCL", "TIM4_CH3", "CAN_RX"),
            P('B', 9, "GPIO", "I2C1_SDA", "TIM4_CH4", "CAN_TX"),
            P('B', 10, "GPIO", "I2C2_SCL", "USART3_TX", "TIM2_CH3"),
            P('B', 11, "GPIO", "I2C2_SDA", "USART3_RX", "TIM2_CH4"),
            P('B', 12, "GPIO", "SPI2_NSS", "I2C2_SMBA", "USART3_CK", "TIM1_BKIN"),
            P('B', 13, "GPIO", "SPI2_SCK", "USART3_CTS", "TIM1_CH1N"),
            P('B', 14, "GPIO", "SPI2_MISO", "USART3_RTS", "TIM1_CH2N"),
            P('B', 15, "GPIO", "SPI2_MOSI", "TIM1_CH3N"),
            P('C', 0, "GPIO", "ADC_IN10"),
            P('C', 1, "GPIO", "ADC_IN11"),
            P('C', 2, "GPIO", "ADC_IN12"),
            P('C', 3, "GPIO", "ADC_IN13"),
            P('C', 4, "GPIO", "ADC_IN14"),
            P('C', 5, "GPIO", "ADC_IN15"),
            P('C', 6, "GPIO", "TIM3_CH1"),
            P('C', 7, "GPIO", "TIM3_CH2"),
            P('C', 8, "GPIO", "TIM3_CH3"),
            P('C', 9, "GPIO", "TIM3_CH4"),
            P('C', 10, "GPIO", "USART3_TX"),
            P('C', 11, "GPIO", "USART3_RX"),
            P('C', 12, "GPIO", "USART3_CK"),
            P('C', 13, "GPIO"),
            P('D', 2, "GPIO", "TIM3_ETR")
        }
    };

    // ================================================================
    //  4. STM32F207ZG — Connectivity, Cortex-M3, LQFP144
    // ================================================================
    private static STM32Info CreateF207ZG() => new()
    {
        Name = "STM32F207ZG",
        Series = "F2",
        Core = "Cortex-M3",
        MaxClock = 120_000_000,
        FlashKB = 1024,
        RamKB = 128,
        Package = "LQFP144",
        Color = "#3A6A9A",
        ClockTree = Clock(16_000_000, 25_000_000, 120_000_000, 30_000_000, 60_000_000),
        Peripherals = new()
        {
            ["USART"] = new() { "USART1", "USART2", "USART3", "UART4", "UART5", "USART6" },
            ["SPI"] = new() { "SPI1", "SPI2", "SPI3" },
            ["I2C"] = new() { "I2C1", "I2C2", "I2C3" },
            ["TIM"] = new() { "TIM1", "TIM2", "TIM3", "TIM4", "TIM5", "TIM6", "TIM7", "TIM8", "TIM9", "TIM10", "TIM11", "TIM12", "TIM13", "TIM14" },
            ["ADC"] = new() { "ADC1", "ADC2", "ADC3" },
            ["DAC"] = new() { "DAC1" },
            ["DMA"] = new() { "DMA1", "DMA2" },
            ["USB_OTG"] = new() { "USB_OTG_FS", "USB_OTG_HS" },
            ["CAN"] = new() { "CAN1", "CAN2" },
            ["ETH"] = new() { "ETH" },
            ["SDIO"] = new() { "SDIO" },
            ["IWDG"] = new() { "IWDG" },
            ["WWDG"] = new() { "WWDG" },
            ["RTC"] = new() { "RTC" },
            ["RNG"] = new() { "RNG" },
            ["DCMI"] = new() { "DCMI" }
        },
        Pins = new()
        {
            P('A', 0, "GPIO", "TIM2_CH1", "TIM5_CH1", "USART2_CTS", "ETH_MII_CRS", "ADC_IN0", "WKUP"),
            P('A', 1, "GPIO", "TIM2_CH2", "TIM5_CH2", "USART2_RTS", "ETH_MII_RX_CLK", "ADC_IN1"),
            P('A', 2, "GPIO", "USART2_TX", "TIM2_CH3", "TIM5_CH3", "TIM9_CH1", "ETH_MDIO", "ADC_IN2"),
            P('A', 3, "GPIO", "USART2_RX", "TIM2_CH4", "TIM5_CH4", "TIM9_CH2", "ETH_MII_COL", "ADC_IN3"),
            P('A', 4, "GPIO", "SPI1_NSS", "SPI3_NSS", "USART2_CK", "DCMI_HSYNC", "ADC_IN4", "DAC_OUT1"),
            P('A', 5, "GPIO", "SPI1_SCK", "TIM2_CH1", "TIM8_CH1N", "ADC_IN5", "DAC_OUT2"),
            P('A', 6, "GPIO", "SPI1_MISO", "TIM3_CH1", "TIM1_BKIN", "TIM13_CH1", "DCMI_PIXCLK", "ADC_IN6"),
            P('A', 7, "GPIO", "SPI1_MOSI", "TIM3_CH2", "TIM1_CH1N", "TIM14_CH1", "TIM8_CH1N", "ETH_MII_RX_DV", "ADC_IN7"),
            P('A', 8, "GPIO", "TIM1_CH1", "USART1_CK", "MCO1", "USB_OTG_FS_SOF", "I2C3_SCL"),
            P('A', 9, "GPIO", "USART1_TX", "TIM1_CH2", "USB_OTG_FS_VBUS", "DCMI_D0"),
            P('A', 10, "GPIO", "USART1_RX", "TIM1_CH3", "USB_OTG_FS_ID", "DCMI_D1"),
            P('A', 11, "GPIO", "USART1_CTS", "TIM1_CH4", "CAN1_RX", "USB_OTG_FS_DM"),
            P('A', 12, "GPIO", "USART1_RTS", "TIM1_ETR", "CAN1_TX", "USB_OTG_FS_DP"),
            P('A', 13, "GPIO", "SWDIO"),
            P('A', 14, "GPIO", "SWCLK"),
            P('A', 15, "GPIO", "SPI1_NSS", "SPI3_NSS", "TIM2_CH1"),
            P('B', 0, "GPIO", "TIM3_CH3", "TIM1_CH2N", "TIM8_CH2N", "ETH_MII_RXD2", "ADC_IN8"),
            P('B', 1, "GPIO", "TIM3_CH4", "TIM1_CH3N", "TIM8_CH3N", "ETH_MII_RXD3", "ADC_IN9"),
            P('B', 5, "GPIO", "SPI1_MOSI", "SPI3_MOSI", "I2C1_SMBA", "TIM3_CH2", "CAN2_RX", "USB_OTG_HS_ULPI_D7", "ETH_PPS_OUT", "DCMI_D10"),
            P('B', 6, "GPIO", "I2C1_SCL", "USART1_TX", "TIM4_CH1", "CAN2_TX", "DCMI_D5"),
            P('B', 7, "GPIO", "I2C1_SDA", "USART1_RX", "TIM4_CH2", "DCMI_VSYNC"),
            P('B', 10, "GPIO", "I2C2_SCL", "USART3_TX", "TIM2_CH3", "SPI2_SCK", "ETH_MII_RX_ER"),
            P('B', 11, "GPIO", "I2C2_SDA", "USART3_RX", "TIM2_CH4", "ETH_MII_TX_EN"),
            P('C', 6, "GPIO", "TIM3_CH1", "TIM8_CH1", "USART6_TX", "SDIO_D6", "DCMI_D0"),
            P('C', 7, "GPIO", "TIM3_CH2", "TIM8_CH2", "USART6_RX", "SDIO_D7", "DCMI_D1")
        }
    };

    // ================================================================
    //  5. STM32F303RE — Mixed-signal, Cortex-M4F, LQFP64
    // ================================================================
    private static STM32Info CreateF303RE() => new()
    {
        Name = "STM32F303RE",
        Series = "F3",
        Core = "Cortex-M4F",
        MaxClock = 72_000_000,
        FlashKB = 512,
        RamKB = 80,
        Package = "LQFP64",
        Color = "#4A7AAA",
        ClockTree = Clock(8_000_000, 8_000_000, 72_000_000, 36_000_000, 72_000_000),
        Peripherals = new()
        {
            ["USART"] = new() { "USART1", "USART2", "USART3", "UART4", "UART5" },
            ["SPI"] = new() { "SPI1", "SPI2", "SPI3" },
            ["I2C"] = new() { "I2C1", "I2C2", "I2C3" },
            ["TIM"] = new() { "TIM1", "TIM2", "TIM3", "TIM4", "TIM6", "TIM7", "TIM8", "TIM15", "TIM16", "TIM17", "TIM20" },
            ["ADC"] = new() { "ADC1", "ADC2", "ADC3", "ADC4" },
            ["DAC"] = new() { "DAC1", "DAC2" },
            ["DMA"] = new() { "DMA1", "DMA2" },
            ["COMP"] = new() { "COMP1", "COMP2", "COMP3", "COMP4", "COMP5", "COMP6", "COMP7" },
            ["OPAMP"] = new() { "OPAMP1", "OPAMP2", "OPAMP3", "OPAMP4" },
            ["CAN"] = new() { "CAN1" },
            ["USB"] = new() { "USB" },
            ["IWDG"] = new() { "IWDG" },
            ["WWDG"] = new() { "WWDG" },
            ["RTC"] = new() { "RTC" }
        },
        Pins = new()
        {
            P('A', 0, "GPIO", "TIM2_CH1", "USART2_CTS", "TIM8_BKIN", "TIM8_ETR", "COMP1_OUT", "ADC_IN1"),
            P('A', 1, "GPIO", "TIM2_CH2", "USART2_RTS", "TIM15_CH1N", "ADC_IN2"),
            P('A', 2, "GPIO", "USART2_TX", "TIM2_CH3", "TIM15_CH1", "COMP2_OUT", "ADC_IN3"),
            P('A', 3, "GPIO", "USART2_RX", "TIM2_CH4", "TIM15_CH2", "ADC_IN4"),
            P('A', 4, "GPIO", "SPI1_NSS", "SPI3_NSS", "USART2_CK", "TIM3_CH2", "ADC_IN5", "DAC1_OUT1"),
            P('A', 5, "GPIO", "SPI1_SCK", "TIM2_CH1", "ADC_IN6", "DAC1_OUT2"),
            P('A', 6, "GPIO", "SPI1_MISO", "TIM3_CH1", "TIM1_BKIN", "TIM16_CH1", "TIM8_BKIN", "ADC_IN10", "COMP1_OUT"),
            P('A', 7, "GPIO", "SPI1_MOSI", "TIM3_CH2", "TIM1_CH1N", "TIM17_CH1", "TIM8_CH1N", "ADC_IN15", "COMP2_OUT"),
            P('A', 8, "GPIO", "TIM1_CH1", "USART1_CK", "MCO", "I2C3_SCL", "COMP3_OUT"),
            P('A', 9, "GPIO", "USART1_TX", "TIM1_CH2", "TIM2_CH3", "TIM15_BKIN", "I2C3_SMBA"),
            P('A', 10, "GPIO", "USART1_RX", "TIM1_CH3", "TIM2_CH4", "TIM8_BKIN", "COMP6_OUT"),
            P('A', 11, "GPIO", "USART1_CTS", "TIM1_CH4", "TIM4_CH1", "CAN_RX", "TIM1_BKIN2", "USB_DM", "COMP1_OUT"),
            P('A', 12, "GPIO", "USART1_RTS", "TIM1_ETR", "TIM4_CH2", "CAN_TX", "TIM16_CH1", "USB_DP", "COMP2_OUT"),
            P('A', 13, "GPIO", "SWDIO"),
            P('A', 14, "GPIO", "SWCLK"),
            P('A', 15, "GPIO", "SPI1_NSS", "SPI3_NSS", "TIM2_CH1", "TIM8_CH1", "USART2_RX"),
            P('B', 0, "GPIO", "TIM3_CH3", "TIM1_CH2N", "TIM8_CH2N", "ADC_IN11"),
            P('B', 1, "GPIO", "TIM3_CH4", "TIM1_CH3N", "TIM8_CH3N", "ADC_IN12", "COMP4_OUT"),
            P('B', 3, "GPIO", "SPI1_SCK", "SPI3_SCK", "TIM2_CH2", "TIM8_CH1N", "TIM3_ETR", "USART2_TX"),
            P('B', 4, "GPIO", "SPI1_MISO", "SPI3_MISO", "TIM3_CH1", "TIM8_CH2N", "TIM16_CH1", "USART2_RX"),
            P('B', 5, "GPIO", "SPI1_MOSI", "SPI3_MOSI", "I2C1_SMBA", "TIM3_CH2", "TIM8_CH3N", "TIM17_CH1", "USART2_CK"),
            P('B', 6, "GPIO", "I2C1_SCL", "USART1_TX", "TIM4_CH1", "TIM8_CH1", "TIM8_BKIN2"),
            P('B', 7, "GPIO", "I2C1_SDA", "USART1_RX", "TIM4_CH2", "TIM3_CH4", "TIM8_BKIN"),
            P('B', 10, "GPIO", "I2C2_SCL", "USART3_TX", "TIM2_CH3"),
            P('B', 11, "GPIO", "I2C2_SDA", "USART3_RX", "TIM2_CH4"),
            P('C', 0, "GPIO", "ADC_IN6"),
            P('C', 1, "GPIO", "ADC_IN7"),
            P('C', 2, "GPIO", "ADC_IN8"),
            P('C', 3, "GPIO", "ADC_IN9"),
            P('C', 10, "GPIO", "USART3_TX", "UART4_TX", "SPI3_SCK"),
            P('C', 11, "GPIO", "USART3_RX", "UART4_RX", "SPI3_MISO"),
            P('C', 12, "GPIO", "USART3_CK", "UART5_TX", "SPI3_MOSI")
        }
    };

    // ================================================================
    //  6. STM32F401RE — Performance, Cortex-M4F, LQFP64
    // ================================================================
    private static STM32Info CreateF401RE() => new()
    {
        Name = "STM32F401RE",
        Series = "F4",
        Core = "Cortex-M4F",
        MaxClock = 84_000_000,
        FlashKB = 512,
        RamKB = 96,
        Package = "LQFP64",
        Color = "#5A8ABA",
        ClockTree = Clock(16_000_000, 8_000_000, 84_000_000, 42_000_000, 84_000_000),
        Peripherals = new()
        {
            ["USART"] = new() { "USART1", "USART2", "USART6" },
            ["SPI"] = new() { "SPI1", "SPI2", "SPI3" },
            ["I2C"] = new() { "I2C1", "I2C2", "I2C3" },
            ["TIM"] = new() { "TIM1", "TIM2", "TIM3", "TIM4", "TIM5", "TIM9", "TIM10", "TIM11" },
            ["ADC"] = new() { "ADC1" },
            ["DMA"] = new() { "DMA1", "DMA2" },
            ["USB_OTG"] = new() { "USB_OTG_FS" },
            ["SDIO"] = new() { "SDIO" },
            ["IWDG"] = new() { "IWDG" },
            ["WWDG"] = new() { "WWDG" },
            ["RTC"] = new() { "RTC" },
            ["I2S"] = new() { "I2S2", "I2S3" }
        },
        Pins = new()
        {
            P('A', 0, "GPIO", "TIM2_CH1", "TIM5_CH1", "USART2_CTS", "ADC_IN0", "WKUP"),
            P('A', 1, "GPIO", "TIM2_CH2", "TIM5_CH2", "USART2_RTS", "ADC_IN1"),
            P('A', 2, "GPIO", "USART2_TX", "TIM2_CH3", "TIM5_CH3", "TIM9_CH1", "ADC_IN2"),
            P('A', 3, "GPIO", "USART2_RX", "TIM2_CH4", "TIM5_CH4", "TIM9_CH2", "ADC_IN3"),
            P('A', 4, "GPIO", "SPI1_NSS", "SPI3_NSS", "USART2_CK", "ADC_IN4"),
            P('A', 5, "GPIO", "SPI1_SCK", "TIM2_CH1", "ADC_IN5"),
            P('A', 6, "GPIO", "SPI1_MISO", "TIM3_CH1", "TIM1_BKIN", "ADC_IN6"),
            P('A', 7, "GPIO", "SPI1_MOSI", "TIM3_CH2", "TIM1_CH1N", "ADC_IN7"),
            P('A', 8, "GPIO", "TIM1_CH1", "USART1_CK", "MCO1", "USB_OTG_FS_SOF", "I2C3_SCL"),
            P('A', 9, "GPIO", "USART1_TX", "TIM1_CH2", "USB_OTG_FS_VBUS"),
            P('A', 10, "GPIO", "USART1_RX", "TIM1_CH3", "USB_OTG_FS_ID"),
            P('A', 11, "GPIO", "USART1_CTS", "TIM1_CH4", "USB_OTG_FS_DM"),
            P('A', 12, "GPIO", "USART1_RTS", "TIM1_ETR", "USB_OTG_FS_DP"),
            P('A', 13, "GPIO", "SWDIO"),
            P('A', 14, "GPIO", "SWCLK"),
            P('A', 15, "GPIO", "SPI1_NSS", "SPI3_NSS", "TIM2_CH1"),
            P('B', 0, "GPIO", "TIM3_CH3", "TIM1_CH2N", "ADC_IN8"),
            P('B', 1, "GPIO", "TIM3_CH4", "TIM1_CH3N", "ADC_IN9"),
            P('B', 3, "GPIO", "SPI1_SCK", "SPI3_SCK", "TIM2_CH2", "I2C2_SDA"),
            P('B', 4, "GPIO", "SPI1_MISO", "SPI3_MISO", "TIM3_CH1", "I2C3_SDA"),
            P('B', 5, "GPIO", "SPI1_MOSI", "SPI3_MOSI", "I2C1_SMBA", "TIM3_CH2"),
            P('B', 6, "GPIO", "I2C1_SCL", "USART1_TX", "TIM4_CH1"),
            P('B', 7, "GPIO", "I2C1_SDA", "USART1_RX", "TIM4_CH2"),
            P('B', 8, "GPIO", "I2C1_SCL", "TIM4_CH3", "TIM10_CH1", "SDIO_D4"),
            P('B', 9, "GPIO", "I2C1_SDA", "TIM4_CH4", "TIM11_CH1", "SPI2_NSS", "SDIO_D5"),
            P('B', 10, "GPIO", "I2C2_SCL", "SPI2_SCK", "TIM2_CH3"),
            P('B', 12, "GPIO", "SPI2_NSS", "TIM1_BKIN"),
            P('B', 13, "GPIO", "SPI2_SCK", "TIM1_CH1N"),
            P('B', 14, "GPIO", "SPI2_MISO", "TIM1_CH2N"),
            P('B', 15, "GPIO", "SPI2_MOSI", "TIM1_CH3N"),
            P('C', 0, "GPIO", "ADC_IN10"),
            P('C', 1, "GPIO", "ADC_IN11"),
            P('C', 2, "GPIO", "SPI2_MISO", "ADC_IN12"),
            P('C', 3, "GPIO", "SPI2_MOSI", "ADC_IN13"),
            P('C', 6, "GPIO", "TIM3_CH1", "USART6_TX", "I2S2_MCK"),
            P('C', 7, "GPIO", "TIM3_CH2", "USART6_RX", "SPI2_SCK", "I2S3_MCK"),
            P('C', 8, "GPIO", "TIM3_CH3", "SDIO_D0"),
            P('C', 9, "GPIO", "TIM3_CH4", "SDIO_D1", "I2C3_SDA"),
            P('C', 10, "GPIO", "SPI3_SCK", "USART3_TX", "SDIO_D2"),
            P('C', 11, "GPIO", "SPI3_MISO", "USART3_RX", "SDIO_D3"),
            P('C', 12, "GPIO", "SPI3_MOSI", "SDIO_CK"),
            P('C', 13, "GPIO")
        }
    };

    // ================================================================
    //  7. STM32F407VG — High performance, Cortex-M4F, LQFP100
    // ================================================================
    private static STM32Info CreateF407VG() => new()
    {
        Name = "STM32F407VG",
        Series = "F4",
        Core = "Cortex-M4F",
        MaxClock = 168_000_000,
        FlashKB = 1024,
        RamKB = 192,
        Package = "LQFP100",
        Color = "#5A8ABA",
        ClockTree = Clock(16_000_000, 8_000_000, 168_000_000, 42_000_000, 84_000_000),
        Peripherals = new()
        {
            ["USART"] = new() { "USART1", "USART2", "USART3", "UART4", "UART5", "USART6" },
            ["SPI"] = new() { "SPI1", "SPI2", "SPI3" },
            ["I2C"] = new() { "I2C1", "I2C2", "I2C3" },
            ["TIM"] = new() { "TIM1", "TIM2", "TIM3", "TIM4", "TIM5", "TIM6", "TIM7", "TIM8", "TIM9", "TIM10", "TIM11", "TIM12", "TIM13", "TIM14" },
            ["ADC"] = new() { "ADC1", "ADC2", "ADC3" },
            ["DAC"] = new() { "DAC1" },
            ["DMA"] = new() { "DMA1", "DMA2" },
            ["USB_OTG"] = new() { "USB_OTG_FS", "USB_OTG_HS" },
            ["CAN"] = new() { "CAN1", "CAN2" },
            ["SDIO"] = new() { "SDIO" },
            ["IWDG"] = new() { "IWDG" },
            ["WWDG"] = new() { "WWDG" },
            ["RTC"] = new() { "RTC" },
            ["RNG"] = new() { "RNG" },
            ["DCMI"] = new() { "DCMI" },
            ["FSMC"] = new() { "FSMC" },
            ["I2S"] = new() { "I2S2", "I2S3" }
        },
        Pins = new()
        {
            P('A', 0, "GPIO", "TIM2_CH1", "TIM5_CH1", "USART2_CTS", "ETH_MII_CRS", "ADC_IN0", "WKUP"),
            P('A', 1, "GPIO", "TIM2_CH2", "TIM5_CH2", "USART2_RTS", "ETH_MII_RX_CLK", "ADC_IN1"),
            P('A', 2, "GPIO", "USART2_TX", "TIM2_CH3", "TIM5_CH3", "TIM9_CH1", "ADC_IN2"),
            P('A', 3, "GPIO", "USART2_RX", "TIM2_CH4", "TIM5_CH4", "TIM9_CH2", "ADC_IN3"),
            P('A', 4, "GPIO", "SPI1_NSS", "SPI3_NSS", "USART2_CK", "ADC_IN4", "DAC_OUT1"),
            P('A', 5, "GPIO", "SPI1_SCK", "TIM2_CH1", "TIM8_CH1N", "ADC_IN5", "DAC_OUT2"),
            P('A', 6, "GPIO", "SPI1_MISO", "TIM3_CH1", "TIM1_BKIN", "TIM13_CH1", "TIM8_BKIN", "DCMI_PIXCLK", "ADC_IN6"),
            P('A', 7, "GPIO", "SPI1_MOSI", "TIM3_CH2", "TIM1_CH1N", "TIM14_CH1", "TIM8_CH1N", "ADC_IN7"),
            P('A', 8, "GPIO", "TIM1_CH1", "USART1_CK", "MCO1", "USB_OTG_FS_SOF", "I2C3_SCL"),
            P('A', 9, "GPIO", "USART1_TX", "TIM1_CH2", "USB_OTG_FS_VBUS", "DCMI_D0"),
            P('A', 10, "GPIO", "USART1_RX", "TIM1_CH3", "USB_OTG_FS_ID", "DCMI_D1"),
            P('A', 11, "GPIO", "USART1_CTS", "TIM1_CH4", "CAN1_RX", "USB_OTG_FS_DM"),
            P('A', 12, "GPIO", "USART1_RTS", "TIM1_ETR", "CAN1_TX", "USB_OTG_FS_DP"),
            P('A', 13, "GPIO", "SWDIO"),
            P('A', 14, "GPIO", "SWCLK"),
            P('A', 15, "GPIO", "SPI1_NSS", "SPI3_NSS", "TIM2_CH1"),
            P('B', 0, "GPIO", "TIM3_CH3", "TIM1_CH2N", "TIM8_CH2N", "ADC_IN8"),
            P('B', 1, "GPIO", "TIM3_CH4", "TIM1_CH3N", "TIM8_CH3N", "ADC_IN9"),
            P('B', 3, "GPIO", "SPI1_SCK", "SPI3_SCK", "TIM2_CH2", "I2C2_SDA"),
            P('B', 4, "GPIO", "SPI1_MISO", "SPI3_MISO", "TIM3_CH1", "I2C3_SDA"),
            P('B', 5, "GPIO", "SPI1_MOSI", "SPI3_MOSI", "I2C1_SMBA", "TIM3_CH2", "CAN2_RX", "DCMI_D10"),
            P('B', 6, "GPIO", "I2C1_SCL", "USART1_TX", "TIM4_CH1", "CAN2_TX", "DCMI_D5"),
            P('B', 7, "GPIO", "I2C1_SDA", "USART1_RX", "TIM4_CH2", "DCMI_VSYNC"),
            P('B', 8, "GPIO", "I2C1_SCL", "TIM4_CH3", "TIM10_CH1", "CAN1_RX", "SDIO_D4"),
            P('B', 9, "GPIO", "I2C1_SDA", "TIM4_CH4", "TIM11_CH1", "CAN1_TX", "SPI2_NSS", "SDIO_D5"),
            P('B', 10, "GPIO", "I2C2_SCL", "USART3_TX", "TIM2_CH3", "SPI2_SCK"),
            P('B', 11, "GPIO", "I2C2_SDA", "USART3_RX", "TIM2_CH4"),
            P('B', 12, "GPIO", "SPI2_NSS", "I2C2_SMBA", "USART3_CK", "TIM1_BKIN", "CAN2_RX"),
            P('B', 13, "GPIO", "SPI2_SCK", "USART3_CTS", "TIM1_CH1N", "CAN2_TX"),
            P('B', 14, "GPIO", "SPI2_MISO", "USART3_RTS", "TIM1_CH2N", "TIM12_CH1", "USB_OTG_HS_DM"),
            P('B', 15, "GPIO", "SPI2_MOSI", "TIM1_CH3N", "TIM12_CH2", "USB_OTG_HS_DP"),
            P('C', 0, "GPIO", "ADC_IN10"),
            P('C', 1, "GPIO", "ADC_IN11"),
            P('C', 2, "GPIO", "SPI2_MISO", "ADC_IN12"),
            P('C', 3, "GPIO", "SPI2_MOSI", "ADC_IN13"),
            P('C', 4, "GPIO", "ADC_IN14"),
            P('C', 5, "GPIO", "ADC_IN15"),
            P('C', 6, "GPIO", "TIM3_CH1", "TIM8_CH1", "USART6_TX", "SDIO_D6", "DCMI_D0"),
            P('C', 7, "GPIO", "TIM3_CH2", "TIM8_CH2", "USART6_RX", "SDIO_D7", "DCMI_D1"),
            P('C', 8, "GPIO", "TIM3_CH3", "TIM8_CH3", "USART6_CK", "SDIO_D0", "DCMI_D2"),
            P('C', 9, "GPIO", "TIM3_CH4", "TIM8_CH4", "SDIO_D1", "I2C3_SDA", "DCMI_D3"),
            P('C', 10, "GPIO", "SPI3_SCK", "USART3_TX", "UART4_TX", "SDIO_D2", "DCMI_D8"),
            P('C', 11, "GPIO", "SPI3_MISO", "USART3_RX", "UART4_RX", "SDIO_D3", "DCMI_D4"),
            P('C', 12, "GPIO", "SPI3_MOSI", "USART3_CK", "UART5_TX", "SDIO_CK"),
            P('C', 13, "GPIO"),
            P('D', 0, "GPIO", "CAN1_RX", "FSMC_D2"),
            P('D', 1, "GPIO", "CAN1_TX", "FSMC_D3"),
            P('D', 2, "GPIO", "TIM3_ETR", "UART5_RX", "SDIO_CMD"),
            P('E', 0, "GPIO", "TIM4_ETR", "DCMI_D2", "FSMC_NBL0"),
            P('E', 1, "GPIO", "DCMI_D3", "FSMC_NBL1")
        }
    };

    // ================================================================
    //  8. STM32F411CE — "Black Pill", Cortex-M4F, UFQFPN48
    // ================================================================
    private static STM32Info CreateF411CE() => new()
    {
        Name = "STM32F411CE",
        Series = "F4",
        Core = "Cortex-M4F",
        MaxClock = 100_000_000,
        FlashKB = 512,
        RamKB = 128,
        Package = "UFQFPN48",
        Color = "#5A8ABA",
        ClockTree = Clock(16_000_000, 25_000_000, 100_000_000, 50_000_000, 100_000_000),
        Peripherals = new()
        {
            ["USART"] = new() { "USART1", "USART2", "USART6" },
            ["SPI"] = new() { "SPI1", "SPI2", "SPI3" },
            ["I2C"] = new() { "I2C1", "I2C2", "I2C3" },
            ["TIM"] = new() { "TIM1", "TIM2", "TIM3", "TIM4", "TIM5", "TIM9", "TIM10", "TIM11" },
            ["ADC"] = new() { "ADC1" },
            ["DMA"] = new() { "DMA1", "DMA2" },
            ["USB_OTG"] = new() { "USB_OTG_FS" },
            ["SDIO"] = new() { "SDIO" },
            ["IWDG"] = new() { "IWDG" },
            ["WWDG"] = new() { "WWDG" },
            ["RTC"] = new() { "RTC" },
            ["I2S"] = new() { "I2S2", "I2S3" }
        },
        Pins = new()
        {
            P('A', 0, "GPIO", "TIM2_CH1", "TIM5_CH1", "USART2_CTS", "ADC_IN0", "WKUP"),
            P('A', 1, "GPIO", "TIM2_CH2", "TIM5_CH2", "USART2_RTS", "ADC_IN1"),
            P('A', 2, "GPIO", "USART2_TX", "TIM2_CH3", "TIM5_CH3", "TIM9_CH1", "ADC_IN2"),
            P('A', 3, "GPIO", "USART2_RX", "TIM2_CH4", "TIM5_CH4", "TIM9_CH2", "ADC_IN3"),
            P('A', 4, "GPIO", "SPI1_NSS", "SPI3_NSS", "USART2_CK", "ADC_IN4"),
            P('A', 5, "GPIO", "SPI1_SCK", "TIM2_CH1", "ADC_IN5"),
            P('A', 6, "GPIO", "SPI1_MISO", "TIM3_CH1", "TIM1_BKIN", "ADC_IN6"),
            P('A', 7, "GPIO", "SPI1_MOSI", "TIM3_CH2", "TIM1_CH1N", "ADC_IN7"),
            P('A', 8, "GPIO", "TIM1_CH1", "USART1_CK", "MCO1", "USB_OTG_FS_SOF", "I2C3_SCL"),
            P('A', 9, "GPIO", "USART1_TX", "TIM1_CH2", "USB_OTG_FS_VBUS", "I2C2_SMBA"),
            P('A', 10, "GPIO", "USART1_RX", "TIM1_CH3", "USB_OTG_FS_ID"),
            P('A', 11, "GPIO", "USART1_CTS", "TIM1_CH4", "USB_OTG_FS_DM", "USART6_TX"),
            P('A', 12, "GPIO", "USART1_RTS", "TIM1_ETR", "USB_OTG_FS_DP", "USART6_RX"),
            P('A', 13, "GPIO", "SWDIO"),
            P('A', 14, "GPIO", "SWCLK"),
            P('A', 15, "GPIO", "SPI1_NSS", "SPI3_NSS", "TIM2_CH1"),
            P('B', 0, "GPIO", "TIM3_CH3", "TIM1_CH2N", "ADC_IN8"),
            P('B', 1, "GPIO", "TIM3_CH4", "TIM1_CH3N", "ADC_IN9"),
            P('B', 3, "GPIO", "SPI1_SCK", "SPI3_SCK", "TIM2_CH2", "I2C2_SDA"),
            P('B', 4, "GPIO", "SPI1_MISO", "SPI3_MISO", "TIM3_CH1", "I2C3_SDA"),
            P('B', 5, "GPIO", "SPI1_MOSI", "SPI3_MOSI", "I2C1_SMBA", "TIM3_CH2"),
            P('B', 6, "GPIO", "I2C1_SCL", "USART1_TX", "TIM4_CH1"),
            P('B', 7, "GPIO", "I2C1_SDA", "USART1_RX", "TIM4_CH2"),
            P('B', 8, "GPIO", "I2C1_SCL", "TIM4_CH3", "TIM10_CH1", "SDIO_D4"),
            P('B', 9, "GPIO", "I2C1_SDA", "TIM4_CH4", "TIM11_CH1", "SPI2_NSS", "I2C2_SDA", "SDIO_D5"),
            P('B', 10, "GPIO", "I2C2_SCL", "SPI2_SCK", "TIM2_CH3"),
            P('B', 12, "GPIO", "SPI2_NSS", "TIM1_BKIN"),
            P('B', 13, "GPIO", "SPI2_SCK", "TIM1_CH1N"),
            P('B', 14, "GPIO", "SPI2_MISO", "TIM1_CH2N"),
            P('B', 15, "GPIO", "SPI2_MOSI", "TIM1_CH3N")
        }
    };

    // ================================================================
    //  9. STM32G431KB — New gen, Cortex-M4F, LQFP32
    // ================================================================
    private static STM32Info CreateG431KB() => new()
    {
        Name = "STM32G431KB",
        Series = "G4",
        Core = "Cortex-M4F",
        MaxClock = 170_000_000,
        FlashKB = 128,
        RamKB = 32,
        Package = "LQFP32",
        Color = "#7A5A9A",
        ClockTree = Clock(16_000_000, 8_000_000, 170_000_000, 170_000_000, 170_000_000),
        Peripherals = new()
        {
            ["USART"] = new() { "USART1", "USART2", "USART3" },
            ["LPUART"] = new() { "LPUART1" },
            ["SPI"] = new() { "SPI1", "SPI2", "SPI3" },
            ["I2C"] = new() { "I2C1", "I2C2", "I2C3" },
            ["TIM"] = new() { "TIM1", "TIM2", "TIM3", "TIM4", "TIM6", "TIM7", "TIM8", "TIM15", "TIM16", "TIM17" },
            ["ADC"] = new() { "ADC1", "ADC2" },
            ["DAC"] = new() { "DAC1", "DAC3" },
            ["DMA"] = new() { "DMA1", "DMA2" },
            ["COMP"] = new() { "COMP1", "COMP2", "COMP3", "COMP4" },
            ["OPAMP"] = new() { "OPAMP1", "OPAMP2", "OPAMP3" },
            ["FDCAN"] = new() { "FDCAN1" },
            ["USB"] = new() { "USB" },
            ["CORDIC"] = new() { "CORDIC" },
            ["FMAC"] = new() { "FMAC" },
            ["IWDG"] = new() { "IWDG" },
            ["WWDG"] = new() { "WWDG" },
            ["RTC"] = new() { "RTC" },
            ["RNG"] = new() { "RNG" }
        },
        Pins = new()
        {
            P('A', 0, "GPIO", "TIM2_CH1", "USART2_CTS", "COMP1_OUT", "ADC1_IN1"),
            P('A', 1, "GPIO", "TIM2_CH2", "USART2_RTS", "TIM15_CH1N", "ADC1_IN2"),
            P('A', 2, "GPIO", "USART2_TX", "TIM2_CH3", "TIM15_CH1", "COMP2_OUT", "LPUART1_TX", "ADC1_IN3"),
            P('A', 3, "GPIO", "USART2_RX", "TIM2_CH4", "TIM15_CH2", "LPUART1_RX", "ADC1_IN4"),
            P('A', 4, "GPIO", "SPI1_NSS", "SPI3_NSS", "USART2_CK", "TIM3_CH2", "ADC2_IN17"),
            P('A', 5, "GPIO", "SPI1_SCK", "TIM2_CH1", "ADC2_IN13", "DAC1_OUT2"),
            P('A', 6, "GPIO", "SPI1_MISO", "TIM3_CH1", "TIM1_BKIN", "TIM16_CH1", "COMP1_OUT", "ADC2_IN3"),
            P('A', 7, "GPIO", "SPI1_MOSI", "TIM3_CH2", "TIM1_CH1N", "TIM17_CH1", "TIM8_CH1N", "COMP2_OUT", "ADC2_IN4"),
            P('A', 8, "GPIO", "TIM1_CH1", "USART1_CK", "MCO", "I2C3_SCL", "FDCAN1_RX", "COMP3_OUT"),
            P('A', 9, "GPIO", "USART1_TX", "TIM1_CH2", "TIM2_CH3", "TIM15_BKIN", "I2C3_SMBA"),
            P('A', 10, "GPIO", "USART1_RX", "TIM1_CH3", "TIM2_CH4", "COMP6_OUT"),
            P('A', 11, "GPIO", "USART1_CTS", "TIM1_CH4", "TIM4_CH1", "FDCAN1_RX", "TIM1_BKIN2", "USB_DM", "COMP1_OUT"),
            P('A', 12, "GPIO", "USART1_RTS", "TIM1_ETR", "TIM4_CH2", "FDCAN1_TX", "TIM16_CH1", "USB_DP", "COMP2_OUT"),
            P('A', 13, "GPIO", "SWDIO"),
            P('A', 14, "GPIO", "SWCLK"),
            P('A', 15, "GPIO", "SPI1_NSS", "SPI3_NSS", "TIM2_CH1", "TIM8_CH1", "USART2_RX"),
            P('B', 0, "GPIO", "TIM3_CH3", "TIM1_CH2N", "TIM8_CH2N", "ADC1_IN15"),
            P('B', 1, "GPIO", "TIM3_CH4", "TIM1_CH3N", "TIM8_CH3N", "ADC1_IN12", "COMP4_OUT"),
            P('B', 3, "GPIO", "SPI1_SCK", "SPI3_SCK", "TIM2_CH2", "TIM8_CH1N", "TIM3_ETR", "USART2_TX"),
            P('B', 4, "GPIO", "SPI1_MISO", "SPI3_MISO", "TIM3_CH1", "TIM8_CH2N", "TIM16_CH1", "USART2_RX"),
            P('B', 5, "GPIO", "SPI1_MOSI", "SPI3_MOSI", "I2C1_SMBA", "TIM3_CH2", "TIM8_CH3N", "TIM17_CH1", "USART2_CK"),
            P('B', 6, "GPIO", "I2C1_SCL", "USART1_TX", "TIM4_CH1", "TIM8_CH1", "TIM8_BKIN2", "FDCAN2_TX", "COMP4_OUT"),
            P('B', 7, "GPIO", "I2C1_SDA", "USART1_RX", "TIM4_CH2", "TIM3_CH4", "TIM8_BKIN", "FDCAN2_RX", "COMP3_OUT")
        }
    };

    // ================================================================
    //  10. STM32L072CZ — Ultra-low-power, Cortex-M0+, LQFP48
    // ================================================================
    private static STM32Info CreateL072CZ() => new()
    {
        Name = "STM32L072CZ",
        Series = "L0",
        Core = "Cortex-M0+",
        MaxClock = 32_000_000,
        FlashKB = 192,
        RamKB = 20,
        Package = "LQFP48",
        Color = "#3AAA6A",
        ClockTree = Clock(16_000_000, 8_000_000, 32_000_000, 32_000_000, 32_000_000),
        Peripherals = new()
        {
            ["USART"] = new() { "USART1", "USART2", "USART4", "USART5" },
            ["LPUART"] = new() { "LPUART1" },
            ["SPI"] = new() { "SPI1", "SPI2" },
            ["I2C"] = new() { "I2C1", "I2C2", "I2C3" },
            ["TIM"] = new() { "TIM2", "TIM3", "TIM6", "TIM7", "TIM21", "TIM22" },
            ["LPTIM"] = new() { "LPTIM1" },
            ["ADC"] = new() { "ADC1" },
            ["DAC"] = new() { "DAC1" },
            ["DMA"] = new() { "DMA1" },
            ["USB"] = new() { "USB" },
            ["TSC"] = new() { "TSC" },
            ["IWDG"] = new() { "IWDG" },
            ["WWDG"] = new() { "WWDG" },
            ["RTC"] = new() { "RTC" },
            ["RNG"] = new() { "RNG" },
            ["CRS"] = new() { "CRS" }
        },
        Pins = new()
        {
            P('A', 0, "GPIO", "TIM2_CH1", "USART2_CTS", "USART4_TX", "COMP1_OUT", "ADC_IN0", "WKUP"),
            P('A', 1, "GPIO", "TIM2_CH2", "USART2_RTS", "USART4_RX", "TIM21_ETR", "ADC_IN1"),
            P('A', 2, "GPIO", "USART2_TX", "TIM2_CH3", "TIM21_CH1", "LPUART1_TX", "COMP2_OUT", "ADC_IN2"),
            P('A', 3, "GPIO", "USART2_RX", "TIM2_CH4", "TIM21_CH2", "LPUART1_RX", "ADC_IN3"),
            P('A', 4, "GPIO", "SPI1_NSS", "USART2_CK", "TIM22_ETR", "ADC_IN4", "DAC_OUT1"),
            P('A', 5, "GPIO", "SPI1_SCK", "TIM2_CH1", "TIM2_ETR", "ADC_IN5", "DAC_OUT2"),
            P('A', 6, "GPIO", "SPI1_MISO", "TIM3_CH1", "TIM22_CH1", "LPUART1_CTS", "COMP1_OUT", "ADC_IN6"),
            P('A', 7, "GPIO", "SPI1_MOSI", "TIM3_CH2", "TIM22_CH2", "COMP2_OUT", "ADC_IN7"),
            P('A', 8, "GPIO", "USART1_CK", "MCO", "I2C3_SCL", "CRS_SYNC"),
            P('A', 9, "GPIO", "USART1_TX", "I2C1_SCL", "I2C3_SMBA", "MCO"),
            P('A', 10, "GPIO", "USART1_RX", "I2C1_SDA"),
            P('A', 11, "GPIO", "USART1_CTS", "SPI1_MISO", "COMP1_OUT", "USB_DM"),
            P('A', 12, "GPIO", "USART1_RTS", "SPI1_MOSI", "COMP2_OUT", "USB_DP"),
            P('A', 13, "GPIO", "SWDIO", "LPUART1_RX"),
            P('A', 14, "GPIO", "SWCLK", "USART2_TX", "LPUART1_TX"),
            P('A', 15, "GPIO", "SPI1_NSS", "TIM2_CH1", "USART4_RTS"),
            P('B', 0, "GPIO", "TIM3_CH3", "USART5_TX", "TSC_G3_IO2", "ADC_IN8"),
            P('B', 1, "GPIO", "TIM3_CH4", "USART5_RX", "LPUART1_RTS", "TSC_G3_IO3", "ADC_IN9"),
            P('B', 3, "GPIO", "SPI1_SCK", "TIM2_CH2", "USART5_TX"),
            P('B', 4, "GPIO", "SPI1_MISO", "TIM3_CH1", "TIM22_CH1", "USART5_RX", "TSC_G2_IO1"),
            P('B', 5, "GPIO", "SPI1_MOSI", "I2C1_SMBA", "TIM3_CH2", "TIM22_CH2", "USART5_CK", "LPTIM1_IN1"),
            P('B', 6, "GPIO", "I2C1_SCL", "USART1_TX", "TIM21_CH1", "LPTIM1_ETR", "TSC_G5_IO3"),
            P('B', 7, "GPIO", "I2C1_SDA", "USART1_RX", "LPTIM1_IN2", "TSC_G5_IO4", "USART4_CTS"),
            P('B', 8, "GPIO", "I2C1_SCL"),
            P('B', 9, "GPIO", "I2C1_SDA"),
            P('B', 10, "GPIO", "I2C2_SCL", "SPI2_SCK", "TIM2_CH3", "LPUART1_TX"),
            P('B', 11, "GPIO", "I2C2_SDA", "TIM2_CH4", "LPUART1_RX"),
            P('B', 12, "GPIO", "SPI2_NSS", "I2C2_SMBA", "LPUART1_RTS", "TSC_G6_IO2"),
            P('B', 13, "GPIO", "SPI2_SCK", "I2C2_SCL", "LPUART1_CTS", "TIM21_CH1", "TSC_G6_IO3"),
            P('B', 14, "GPIO", "SPI2_MISO", "I2C2_SDA", "TIM21_CH2", "TSC_G6_IO4"),
            P('B', 15, "GPIO", "SPI2_MOSI")
        }
    };

    // ================================================================
    //  11. STM32L476RG — Low-power perf, Cortex-M4F, LQFP64
    // ================================================================
    private static STM32Info CreateL476RG() => new()
    {
        Name = "STM32L476RG",
        Series = "L4",
        Core = "Cortex-M4F",
        MaxClock = 80_000_000,
        FlashKB = 1024,
        RamKB = 128,
        Package = "LQFP64",
        Color = "#4ABA7A",
        ClockTree = Clock(16_000_000, 8_000_000, 80_000_000, 80_000_000, 80_000_000),
        Peripherals = new()
        {
            ["USART"] = new() { "USART1", "USART2", "USART3", "UART4", "UART5" },
            ["LPUART"] = new() { "LPUART1" },
            ["SPI"] = new() { "SPI1", "SPI2", "SPI3" },
            ["I2C"] = new() { "I2C1", "I2C2", "I2C3" },
            ["TIM"] = new() { "TIM1", "TIM2", "TIM3", "TIM4", "TIM5", "TIM6", "TIM7", "TIM8", "TIM15", "TIM16", "TIM17" },
            ["LPTIM"] = new() { "LPTIM1", "LPTIM2" },
            ["ADC"] = new() { "ADC1", "ADC2", "ADC3" },
            ["DAC"] = new() { "DAC1" },
            ["DMA"] = new() { "DMA1", "DMA2" },
            ["COMP"] = new() { "COMP1", "COMP2" },
            ["OPAMP"] = new() { "OPAMP1", "OPAMP2" },
            ["CAN"] = new() { "CAN1" },
            ["USB_OTG"] = new() { "USB_OTG_FS" },
            ["SAI"] = new() { "SAI1", "SAI2" },
            ["SDMMC"] = new() { "SDMMC1" },
            ["SWPMI"] = new() { "SWPMI1" },
            ["DFSDM"] = new() { "DFSDM1" },
            ["IWDG"] = new() { "IWDG" },
            ["WWDG"] = new() { "WWDG" },
            ["RTC"] = new() { "RTC" },
            ["RNG"] = new() { "RNG" },
            ["TSC"] = new() { "TSC" },
            ["QUADSPI"] = new() { "QUADSPI" }
        },
        Pins = new()
        {
            P('A', 0, "GPIO", "TIM2_CH1", "TIM5_CH1", "USART2_CTS", "COMP1_OUT", "SAI1_EXTCLK", "ADC_IN5"),
            P('A', 1, "GPIO", "TIM2_CH2", "TIM5_CH2", "USART2_RTS", "I2C1_SMBA", "ADC_IN6"),
            P('A', 2, "GPIO", "USART2_TX", "TIM2_CH3", "TIM5_CH3", "TIM15_CH1", "LPUART1_TX", "COMP2_OUT", "QUADSPI_BK1_NCS", "ADC_IN7"),
            P('A', 3, "GPIO", "USART2_RX", "TIM2_CH4", "TIM5_CH4", "TIM15_CH2", "LPUART1_RX", "SAI1_MCLK_A", "QUADSPI_CLK", "ADC_IN8"),
            P('A', 4, "GPIO", "SPI1_NSS", "SPI3_NSS", "USART2_CK", "ADC_IN9", "DAC1_OUT1", "SAI1_FS_B", "LPTIM2_OUT"),
            P('A', 5, "GPIO", "SPI1_SCK", "TIM2_CH1", "TIM2_ETR", "TIM8_CH1N", "ADC_IN10", "DAC1_OUT2", "LPTIM2_ETR"),
            P('A', 6, "GPIO", "SPI1_MISO", "TIM3_CH1", "TIM1_BKIN", "TIM16_CH1", "TIM8_BKIN", "COMP1_OUT", "LPUART1_CTS", "QUADSPI_BK1_IO3", "ADC_IN11"),
            P('A', 7, "GPIO", "SPI1_MOSI", "TIM3_CH2", "TIM1_CH1N", "TIM17_CH1", "TIM8_CH1N", "COMP2_OUT", "QUADSPI_BK1_IO2", "ADC_IN12"),
            P('A', 8, "GPIO", "TIM1_CH1", "USART1_CK", "MCO", "USB_OTG_FS_SOF", "LPTIM2_OUT", "SAI1_SCK_A"),
            P('A', 9, "GPIO", "USART1_TX", "TIM1_CH2", "TIM15_BKIN", "I2C1_SCL", "SAI1_FS_A", "USB_OTG_FS_VBUS"),
            P('A', 10, "GPIO", "USART1_RX", "TIM1_CH3", "I2C1_SDA", "USB_OTG_FS_ID"),
            P('A', 11, "GPIO", "USART1_CTS", "TIM1_CH4", "TIM1_BKIN2", "CAN1_RX", "USB_OTG_FS_DM", "COMP1_OUT", "SPI1_MISO"),
            P('A', 12, "GPIO", "USART1_RTS", "TIM1_ETR", "CAN1_TX", "USB_OTG_FS_DP", "COMP2_OUT", "SPI1_MOSI"),
            P('A', 13, "GPIO", "SWDIO"),
            P('A', 14, "GPIO", "SWCLK"),
            P('A', 15, "GPIO", "SPI1_NSS", "SPI3_NSS", "TIM2_CH1", "TIM2_ETR", "USART2_RX", "USART3_RTS", "TSC_G3_IO1"),
            P('B', 0, "GPIO", "TIM3_CH3", "TIM1_CH2N", "TIM8_CH2N", "COMP1_OUT", "QUADSPI_BK1_IO1", "ADC_IN15"),
            P('B', 1, "GPIO", "TIM3_CH4", "TIM1_CH3N", "TIM8_CH3N", "COMP4_OUT", "DFSDM1_DATIN0", "QUADSPI_BK1_IO0", "ADC_IN16"),
            P('B', 3, "GPIO", "SPI1_SCK", "SPI3_SCK", "TIM2_CH2", "USART1_RTS", "SAI1_SCK_B"),
            P('B', 4, "GPIO", "SPI1_MISO", "SPI3_MISO", "TIM3_CH1", "USART1_CTS", "TSC_G2_IO1", "SAI1_MCLK_B", "UART5_RTS"),
            P('B', 5, "GPIO", "SPI1_MOSI", "SPI3_MOSI", "I2C1_SMBA", "TIM3_CH2", "COMP2_OUT", "LPTIM1_IN1", "SAI1_SD_B", "UART5_CTS"),
            P('B', 6, "GPIO", "I2C1_SCL", "USART1_TX", "TIM4_CH1", "TIM8_CH1", "TIM8_BKIN2", "LPTIM1_ETR", "SAI1_FS_B", "DFSDM1_DATIN5", "TSC_G5_IO3"),
            P('B', 7, "GPIO", "I2C1_SDA", "USART1_RX", "TIM4_CH2", "TIM8_BKIN", "LPTIM1_IN2", "TSC_G5_IO4", "UART4_CTS", "DFSDM1_CKIN5"),
            P('B', 8, "GPIO", "I2C1_SCL", "TIM4_CH3", "TIM16_CH1", "CAN1_RX", "SAI1_MCLK_A", "SDMMC1_D4", "DFSDM1_CKOUT"),
            P('B', 9, "GPIO", "I2C1_SDA", "TIM4_CH4", "TIM17_CH1", "CAN1_TX", "SAI1_FS_A", "SPI2_NSS", "SDMMC1_D5"),
            P('B', 10, "GPIO", "I2C2_SCL", "USART3_TX", "TIM2_CH3", "SPI2_SCK", "SAI1_SCK_A", "LPUART1_RX", "COMP1_OUT", "QUADSPI_CLK", "TSC_SYNC"),
            P('B', 11, "GPIO", "I2C2_SDA", "USART3_RX", "TIM2_CH4", "COMP2_OUT", "LPUART1_TX", "QUADSPI_BK1_NCS"),
            P('B', 12, "GPIO", "SPI2_NSS", "I2C2_SMBA", "USART3_CK", "TIM1_BKIN", "TIM15_BKIN", "LPUART1_RTS", "SAI2_FS_A", "TSC_G1_IO1", "DFSDM1_DATIN1"),
            P('B', 13, "GPIO", "SPI2_SCK", "I2C2_SCL", "USART3_CTS", "TIM1_CH1N", "TIM15_CH1N", "LPUART1_CTS", "SAI2_SCK_A", "TSC_G1_IO2", "DFSDM1_CKIN1"),
            P('B', 14, "GPIO", "SPI2_MISO", "I2C2_SDA", "USART3_RTS", "TIM1_CH2N", "TIM15_CH1", "SAI2_MCLK_A", "TSC_G1_IO3", "DFSDM1_DATIN2"),
            P('B', 15, "GPIO", "SPI2_MOSI", "TIM1_CH3N", "TIM15_CH2", "SAI2_SD_A", "TSC_G1_IO4", "DFSDM1_CKIN2"),
            P('C', 0, "GPIO", "LPTIM1_IN1", "ADC_IN1"),
            P('C', 1, "GPIO", "LPTIM1_OUT", "SPI2_MOSI", "ADC_IN2"),
            P('C', 2, "GPIO", "LPTIM1_IN2", "SPI2_MISO", "ADC_IN3"),
            P('C', 3, "GPIO", "LPTIM1_ETR", "SPI2_MOSI", "SAI1_SD_A", "ADC_IN4"),
            P('C', 6, "GPIO", "TIM3_CH1", "TIM8_CH1", "SDMMC1_D6", "TSC_G4_IO1"),
            P('C', 7, "GPIO", "TIM3_CH2", "TIM8_CH2", "SDMMC1_D7", "TSC_G4_IO2"),
            P('C', 8, "GPIO", "TIM3_CH3", "TIM8_CH3", "SDMMC1_D0", "TSC_G4_IO3"),
            P('C', 9, "GPIO", "TIM3_CH4", "TIM8_CH4", "SDMMC1_D1", "I2C3_SDA", "TSC_G4_IO4", "USB_OTG_FS_NOE"),
            P('C', 10, "GPIO", "SPI3_SCK", "USART3_TX", "UART4_TX", "SDMMC1_D2", "SAI2_SCK_B", "TSC_G3_IO2"),
            P('C', 11, "GPIO", "SPI3_MISO", "USART3_RX", "UART4_RX", "SDMMC1_D3", "SAI2_MCLK_B"),
            P('C', 12, "GPIO", "SPI3_MOSI", "USART3_CK", "UART5_TX", "SDMMC1_CK", "SAI2_SD_B", "TSC_G3_IO4"),
            P('C', 13, "GPIO")
        }
    };

    // ================================================================
    //  12. STM32H743ZI — High perf, Cortex-M7, LQFP144
    // ================================================================
    private static STM32Info CreateH743ZI() => new()
    {
        Name = "STM32H743ZI",
        Series = "H7",
        Core = "Cortex-M7",
        MaxClock = 480_000_000,
        FlashKB = 2048,
        RamKB = 1024,
        Package = "LQFP144",
        Color = "#AA5A3A",
        ClockTree = Clock(64_000_000, 25_000_000, 480_000_000, 120_000_000, 120_000_000),
        Peripherals = new()
        {
            ["USART"] = new() { "USART1", "USART2", "USART3", "UART4", "UART5", "USART6", "UART7", "UART8" },
            ["LPUART"] = new() { "LPUART1" },
            ["SPI"] = new() { "SPI1", "SPI2", "SPI3", "SPI4", "SPI5", "SPI6" },
            ["I2C"] = new() { "I2C1", "I2C2", "I2C3", "I2C4" },
            ["TIM"] = new() { "TIM1", "TIM2", "TIM3", "TIM4", "TIM5", "TIM6", "TIM7", "TIM8", "TIM12", "TIM13", "TIM14", "TIM15", "TIM16", "TIM17" },
            ["LPTIM"] = new() { "LPTIM1", "LPTIM2", "LPTIM3", "LPTIM4", "LPTIM5" },
            ["ADC"] = new() { "ADC1", "ADC2", "ADC3" },
            ["DAC"] = new() { "DAC1" },
            ["DMA"] = new() { "DMA1", "DMA2", "BDMA", "MDMA" },
            ["FDCAN"] = new() { "FDCAN1", "FDCAN2" },
            ["USB_OTG"] = new() { "USB_OTG_FS", "USB_OTG_HS" },
            ["ETH"] = new() { "ETH" },
            ["SDMMC"] = new() { "SDMMC1", "SDMMC2" },
            ["SAI"] = new() { "SAI1", "SAI2", "SAI3", "SAI4" },
            ["FMC"] = new() { "FMC" },
            ["QUADSPI"] = new() { "QUADSPI" },
            ["DCMI"] = new() { "DCMI" },
            ["HDMI_CEC"] = new() { "HDMI_CEC" },
            ["IWDG"] = new() { "IWDG1" },
            ["WWDG"] = new() { "WWDG1" },
            ["RTC"] = new() { "RTC" },
            ["RNG"] = new() { "RNG" },
            ["CRC"] = new() { "CRC" },
            ["COMP"] = new() { "COMP1", "COMP2" },
            ["OPAMP"] = new() { "OPAMP1", "OPAMP2" },
            ["DFSDM"] = new() { "DFSDM1" }
        },
        Pins = new()
        {
            P('A', 0, "GPIO", "TIM2_CH1", "TIM5_CH1", "USART2_CTS", "ETH_MII_CRS", "SAI2_SD_B", "UART4_TX", "SDMMC2_CMD", "ADC1_INP16"),
            P('A', 1, "GPIO", "TIM2_CH2", "TIM5_CH2", "USART2_RTS", "ETH_MII_RX_CLK", "SAI2_MCLK_B", "UART4_RX", "QUADSPI_BK1_IO3", "ADC1_INP17"),
            P('A', 2, "GPIO", "USART2_TX", "TIM2_CH3", "TIM5_CH3", "TIM15_CH1", "ETH_MDIO", "SAI2_SCK_B", "ADC1_INP14"),
            P('A', 3, "GPIO", "USART2_RX", "TIM2_CH4", "TIM5_CH4", "TIM15_CH2", "ETH_MII_COL", "LPTIM5_OUT", "ADC1_INP15"),
            P('A', 4, "GPIO", "SPI1_NSS", "SPI3_NSS", "SPI6_NSS", "USART2_CK", "TIM5_ETR", "DCMI_HSYNC", "ADC1_INP18", "DAC1_OUT1"),
            P('A', 5, "GPIO", "SPI1_SCK", "TIM2_CH1", "TIM2_ETR", "TIM8_CH1N", "ADC1_INP19", "DAC1_OUT2"),
            P('A', 6, "GPIO", "SPI1_MISO", "TIM3_CH1", "TIM1_BKIN", "TIM13_CH1", "TIM8_BKIN", "DCMI_PIXCLK", "ADC1_INP3"),
            P('A', 7, "GPIO", "SPI1_MOSI", "TIM3_CH2", "TIM1_CH1N", "TIM14_CH1", "TIM8_CH1N", "ETH_MII_RX_DV", "SPI6_MOSI", "ADC1_INP7"),
            P('A', 8, "GPIO", "TIM1_CH1", "USART1_CK", "MCO1", "TIM8_BKIN2", "USB_OTG_FS_SOF", "I2C3_SCL", "UART7_RX"),
            P('A', 9, "GPIO", "USART1_TX", "TIM1_CH2", "SPI2_SCK", "USB_OTG_FS_VBUS", "DCMI_D0", "LPUART1_TX"),
            P('A', 10, "GPIO", "USART1_RX", "TIM1_CH3", "USB_OTG_FS_ID", "DCMI_D1", "LPUART1_RX"),
            P('A', 11, "GPIO", "USART1_CTS", "TIM1_CH4", "FDCAN1_RX", "USB_OTG_FS_DM", "SPI2_NSS", "UART4_RX", "LPUART1_CTS"),
            P('A', 12, "GPIO", "USART1_RTS", "TIM1_ETR", "FDCAN1_TX", "USB_OTG_FS_DP", "SPI2_SCK", "UART4_TX", "SAI2_FS_B"),
            P('A', 13, "GPIO", "SWDIO"),
            P('A', 14, "GPIO", "SWCLK"),
            P('A', 15, "GPIO", "SPI1_NSS", "SPI3_NSS", "SPI6_NSS", "TIM2_CH1", "TIM2_ETR", "UART4_RTS", "HDMI_CEC"),
            P('B', 0, "GPIO", "TIM3_CH3", "TIM1_CH2N", "TIM8_CH2N", "UART4_CTS", "DFSDM1_CKOUT", "ETH_MII_RXD2", "ADC1_INP9"),
            P('B', 1, "GPIO", "TIM3_CH4", "TIM1_CH3N", "TIM8_CH3N", "DFSDM1_DATIN1", "ETH_MII_RXD3", "ADC1_INP5"),
            P('B', 3, "GPIO", "SPI1_SCK", "SPI3_SCK", "SPI6_SCK", "TIM2_CH2", "UART7_RX", "SDMMC2_D2"),
            P('B', 4, "GPIO", "SPI1_MISO", "SPI3_MISO", "SPI6_MISO", "TIM3_CH1", "SPI2_NSS", "UART7_TX", "SDMMC2_D3"),
            P('B', 5, "GPIO", "SPI1_MOSI", "SPI3_MOSI", "SPI6_MOSI", "I2C1_SMBA", "TIM3_CH2", "FDCAN2_RX", "UART5_RX", "ETH_PPS_OUT", "DCMI_D10"),
            P('B', 6, "GPIO", "I2C1_SCL", "USART1_TX", "TIM4_CH1", "TIM16_CH1N", "FDCAN2_TX", "QUADSPI_BK1_NCS", "HDMI_CEC", "DFSDM1_DATIN5", "UART5_TX", "DCMI_D5"),
            P('B', 7, "GPIO", "I2C1_SDA", "USART1_RX", "TIM4_CH2", "TIM17_CH1N", "DFSDM1_CKIN5", "FMC_NL", "DCMI_VSYNC"),
            P('B', 8, "GPIO", "I2C1_SCL", "I2C4_SCL", "TIM4_CH3", "TIM16_CH1", "FDCAN1_RX", "UART4_RX", "SDMMC1_D4", "ETH_MII_TXD3", "SDMMC2_D4", "DCMI_D6"),
            P('B', 9, "GPIO", "I2C1_SDA", "I2C4_SDA", "TIM4_CH4", "TIM17_CH1", "FDCAN1_TX", "UART4_TX", "SPI2_NSS", "SDMMC1_D5", "SDMMC2_D5", "DCMI_D7"),
            P('B', 10, "GPIO", "I2C2_SCL", "USART3_TX", "TIM2_CH3", "SPI2_SCK", "LPTIM2_IN1", "QUADSPI_BK1_NCS", "ETH_MII_RX_ER", "DFSDM1_DATIN7"),
            P('B', 11, "GPIO", "I2C2_SDA", "USART3_RX", "TIM2_CH4", "LPTIM2_ETR", "ETH_MII_TX_EN", "DFSDM1_CKIN7"),
            P('C', 0, "GPIO", "SAI2_FS_B", "DFSDM1_DATIN4", "DFSDM1_CKIN0", "ADC1_INP10"),
            P('C', 1, "GPIO", "SPI2_MOSI", "SAI1_SD_A", "ETH_MDC", "DFSDM1_CKIN4", "DFSDM1_DATIN0", "ADC1_INP11"),
            P('C', 6, "GPIO", "TIM3_CH1", "TIM8_CH1", "USART6_TX", "FMC_NWAIT", "SDMMC1_D6", "DCMI_D0", "SDMMC2_D6", "DFSDM1_CKIN3"),
            P('C', 7, "GPIO", "TIM3_CH2", "TIM8_CH2", "USART6_RX", "FMC_NE1", "SDMMC1_D7", "DCMI_D1", "SDMMC2_D7", "DFSDM1_DATIN3"),
            P('C', 8, "GPIO", "TIM3_CH3", "TIM8_CH3", "USART6_CK", "UART5_RTS", "SDMMC1_D0", "DCMI_D2"),
            P('C', 9, "GPIO", "TIM3_CH4", "TIM8_CH4", "I2C3_SDA", "SDMMC1_D1", "DCMI_D3", "QUADSPI_BK1_IO0"),
            P('C', 10, "GPIO", "SPI3_SCK", "USART3_TX", "UART4_TX", "SDMMC1_D2", "DCMI_D8", "DFSDM1_CKIN5", "QUADSPI_BK1_IO1"),
            P('C', 11, "GPIO", "SPI3_MISO", "USART3_RX", "UART4_RX", "SDMMC1_D3", "DCMI_D4", "QUADSPI_BK2_NCS"),
            P('C', 12, "GPIO", "SPI3_MOSI", "USART3_CK", "UART5_TX", "SDMMC1_CK", "DCMI_D9"),
            P('C', 13, "GPIO"),
            P('D', 0, "GPIO", "FDCAN1_RX", "FMC_D2", "DFSDM1_CKIN6"),
            P('D', 1, "GPIO", "FDCAN1_TX", "FMC_D3", "DFSDM1_DATIN6"),
            P('D', 2, "GPIO", "TIM3_ETR", "UART5_RX", "SDMMC1_CMD", "DCMI_D11"),
            P('E', 0, "GPIO", "TIM4_ETR", "LPTIM1_ETR", "FMC_NBL0", "DCMI_D2", "SAI2_MCLK_A"),
            P('E', 1, "GPIO", "LPTIM1_IN2", "FMC_NBL1", "DCMI_D3", "SAI2_MCLK_B")
        }
    };
}
