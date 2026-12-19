# CC-Play

Use your Android phone as a PC game controller (Xbox-compatible virtual controller) for Windows games.

## Project structure
- `android-app/` — Android controller app (Kotlin, Android 10+)
- `pc-app/` — Windows receiver/emulator app (C# .NET, ViGEmBus)
- `shared/protocol/` — input protocol reference

## Features (v0.1)
- WiFi connection (UDP, low latency) — **working primary mode**
- USB connection mode (UDP/TCP over USB tethering / network path)
- Bluetooth mode (basic/experimental; RFCOMM on Android, TCP bridge fallback on PC)
- Xbox-style controls: A/B/X/Y, D-pad, LB/RB, LT/RT, Start/Back/Guide, left/right sticks
- Per-game profile names (save/load on Android)
- PC virtual Xbox 360 controller emulation (ViGEmBus) for broad game compatibility
- Usable UI on both Android and PC

## PC setup (Windows)
1. Install **.NET 8 SDK** (or Desktop Runtime + SDK for building).
2. Install **ViGEmBus Driver** (required): https://github.com/ViGEm/ViGEmBus/releases
3. Build/run:
   ```powershell
   cd "C:\Users\Kushal\OneDrive - UMGC\ssd\CC-Play\pc-app\CCPlay.PC"
   dotnet restore
   dotnet run
   ```
4. To build an EXE:
   ```powershell
   dotnet publish -c Release -r win-x64 --self-contained false
   ```
   Output will be in `bin/Release/net8.0-windows/win-x64/publish/`.

## Android setup (without Android Studio)
You can test on a real device. You need Android command-line tools + JDK (no Android Studio required).

1. Install **JDK 17**.
2. Install **Android SDK command-line tools** (and platform-tools/adb).
3. Set `ANDROID_HOME` / SDK path. Create `android-app/local.properties` (see `local.properties.example`).
4. Build APK:
   ```powershell
   cd "C:\Users\Kushal\OneDrive - UMGC\ssd\CC-Play\android-app"
   .\gradlew assembleDebug
   ```
5. Install to connected phone (USB debugging enabled):
   ```powershell
   adb install -r app\build\outputs\apk\debug\app-debug.apk
   ```

> If you don't have Gradle wrapper jar locally, run `gradle wrapper` once (with Gradle installed) or build using Android command-line tools on another machine/CI.

## How to use (WiFi - recommended)
1. Start CC-Play on PC, select **WiFi (UDP)**, click **Start**.
2. Note the PC IP shown in the app.
3. On phone, open CC-Play, select WiFi, enter PC IP and port `50505`, tap **Connect**.
4. Play. The PC will show a virtual Xbox 360 controller.

## USB mode
- Use USB tethering (or a network path where phone can reach PC IP).
- Select USB mode on both sides and connect using the reachable PC IP.

## Bluetooth mode (basic/experimental)
- Pair phone and PC first.
- Android app attempts Bluetooth RFCOMM (SPP) to the MAC/paired device.
- PC app provides TCP bridge fallback in Bluetooth mode for now.
- For reliable play, prefer WiFi.

## Per-game profiles
- Enter a profile name in the Android app and tap **Save Profile**.
- Tap **Load** to cycle saved profiles.
- PC shows the active profile name received from phone.

## Safety
- If input stops for 3 seconds, PC clears controller state (prevents stuck buttons).

## Notes
- ViGEmBus driver is required on PC for virtual Xbox controller.
- Windows Firewall may prompt for network access; allow it on private networks.
- For best game compatibility, games see the PC app as an **Xbox 360 controller**.
