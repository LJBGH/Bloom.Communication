# Bloom.Communication

[![NuGet Version](https://img.shields.io/nuget/v/Bloom.Communication)](https://www.nuget.org/packages/Bloom.Communication)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![Target Framework](https://img.shields.io/badge/dynamic/xml?color=%23512bd4&label=target&query=%2F%2FTargetFramework&url=https%3A%2F%2Fraw.githubusercontent.com%2FSWJ-Projects%2FBloom.Communication%2Fmain%2FBloom.Communication%2FBloom.Communication.csproj)](https://github.com/SWJ-Projects/Bloom.Communication)

A .NET library for industrial communication protocols with support for **Modbus TCP**, **Modbus RTU**, and **Modbus ASCII**. Provides serial port (RS-232/RS-485) and Ethernet communication components for PLC and industrial device integration.

## Features

- ✅ **Modbus TCP** — Ethernet-based Modbus communication with synchronous and asynchronous read/write
- ✅ **Modbus RTU** — Serial port Modbus communication with CRC16 verification
- ✅ **Modbus ASCII** — Serial port Modbus communication with LRC verification
- ✅ **Serial Communication** — Configurable port name, baud rate, data bits, parity, and stop bits
- ✅ **Ethernet Communication** — TCP socket communication with connect/reconnect handling
- ✅ **Endian Conversion** — Big-Endian / Little-Endian byte order conversion (ABCD, BADC, CDAB, DCBA)
- ✅ **CRC16 / LRC** — Cyclic Redundancy Check and Longitudinal Redundancy Check utilities
- ✅ **Generic Result Pattern** — Unified `Result<T>` return type with success status and error messages

## Supported Modbus Function Codes

| Function Code | Description               |
|--------------|---------------------------|
| 0x01         | Read Coils                |
| 0x02         | Read Discrete Inputs      |
| 0x03         | Read Holding Registers    |
| 0x04         | Read Input Registers      |
| 0x05         | Write Single Coil         |
| 0x06         | Write Single Register     |
| 0x0F         | Write Multiple Coils      |
| 0x10         | Write Multiple Registers  |

## Installation

```bash
dotnet add package Bloom.Communication
```

## Quick Start

### Modbus TCP

```csharp
using Bloom.Communication.Modbus;

// Connect to a Modbus TCP device
using var modbusTcp = new ModbusTcp("192.168.1.100", 502);

// Read holding registers (address 40001-40010)
var result = modbusTcp.ReadRegisters<ushort>(1, "40001", 10);
if (result.IsSuccess)
{
    foreach (var value in result.Value)
    {
        Console.WriteLine($"Register value: {value}");
    }
}

// Write to a holding register
var writeResult = modbusTcp.WriteRegisters<ushort>(1, 0, new List<ushort> { 1234 });
```

### Modbus RTU

```csharp
using Bloom.Communication.Modbus;
using System.IO.Ports;

// Connect via RS-485/RS-232
using var modbusRtu = new ModbusRtu("COM1", 9600, 8, Parity.None, StopBits.One);

// Read coils
var coilResult = modbusRtu.ReadCoils(1, "00001", 8);
if (coilResult.IsSuccess)
{
    for (int i = 0; i < coilResult.Value.Count; i++)
    {
        Console.WriteLine($"Coil {i}: {coilResult.Value[i]}");
    }
}
```

### Modbus ASCII

```csharp
using Bloom.Communication.Modbus;
using System.IO.Ports;

using var modbusAscii = new ModbusAscii("COM1", 9600, 8, Parity.Even, StopBits.One);

// Read input registers
var result = modbusAscii.ReadRegisters<ushort>(1, "30001", 5);
```

## Architecture

```
Bloom.Communication
├── Component/              # Communication base components
│   ├── ICommunicationUnit  # Communication interface
│   ├── Serial              # Serial port (RS-232/RS-485)
│   └── Ethernet            # TCP socket communication
├── Modbus/                 # Modbus protocol implementations
│   ├── ModbusBase          # Abstract base class
│   ├── ModbusTcp           # Modbus TCP protocol
│   ├── ModbusRtu           # Modbus RTU protocol
│   └── ModbusAscii         # Modbus ASCII protocol
├── Common/                 # Utility classes
│   ├── CRC                 # CRC16 calculation & verification
│   ├── LRC                 # LRC calculation & verification
│   └── EndianConversion    # Byte order conversion
├── Enums/
│   └── FuncType            # Modbus function code enum
├── Result.cs               # Generic result pattern
├── EndianFormat.cs         # Endian format enum
└── EndianType.cs           # Endian type enum
```

## Build & Pack

```bash
# Build the project
dotnet build

# Create NuGet package
dotnet pack -c Release

# The .nupkg file will be generated at:
# Bloom.Communication/bin/Release/Bloom.Communication.1.0.0.nupkg
```

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.
