# NEXBOOST — Windows portable optimizer

Windows 10/11 x64 WinForms app. The GitHub Actions workflow compiles a self-contained single-file EXE, so the destination PC does not need the .NET SDK/runtime installed.

## Build

The current source includes fixes for instance-member access in the diagnostic tools.
Open Actions > Build NEXBOOST portable EXE > Run workflow. Download the `NexBoost-Windows-x64` artifact from the completed run and copy `NexBoost.exe` to your USB drive.

## Notes
- This is an initial functional build. Hardware sensors and SMART health depend on Windows drivers/controllers.
- It does not invent SSD health percentages or precise bottleneck diagnoses from one reading.
- Administrative Windows repairs request UAC.
- It does not disable Defender, Firewall, Windows Update, or essential services.
- Build output is for Windows x64, not ARM or 32-bit Windows.
