# RAMSPDToolkit (RustIO Adapted)

`RAMSPDToolkit` provides utilities to interact with DDR/DDR5 RAM SPD (Serial Presence Detect) data. This repository has been refactored to utilize the `RustIO` Windows kernel driver, migrating away from legacy tools like `PawnIO`.

## Overview

- **Native RustIO Support**: Implements `IGenericDriver` wrapping standard I2C and SMBus commands through the driver.
- Used to pull memory module timings, voltages, and structural configurations securely.
