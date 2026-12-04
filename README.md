# OmniPOS — Windows Desktop (C# / WPF / .NET 8)

Standalone native Windows Desktop application built exclusively with **C#**, **WPF (XAML)**, **.NET 8**, and **SQLite** — completely independent of any web runtime, Node.js, Electron, React, TypeScript, or JavaScript.

## Architecture

- **Framework**: `.NET 8` (`net8.0-windows`) + **WPF** using decoupled **MVVM** (`ObservableObject`, `RelayCommand`, `IDialogService` / `WpfDialogService`, `DataTemplate`-driven navigation).
- **Database**: Embedded `Microsoft.Data.Sqlite` (`WAL` mode + `PRAGMA foreign_keys = ON`) stored under `%APPDATA%\OmniPOS\omnipos.db` with `VACUUM INTO` integrity-verified backups under `%APPDATA%\OmniPOS\backups`.
- **Printing & Export**:
  - Native WPF `FlowDocument` / `PrintDialog` thermal receipt renderer (`58mm` and `80mm`, showing received cash and change due).
  - `ClosedXML` multi-sheet Excel `.xlsx` workbook exporter (`Sales_And_Profit`, `Inventory`, `Purchases`, `Supplier_Payments`, `Expenses`, `Cash_Sessions`).
- **In-Place Updates**:
  - Supports upgrading without uninstalling the prior version and without touching `%APPDATA%\OmniPOS\omnipos.db`.
  - Check & download updates from an HTTP/HTTPS/UNC `update-manifest.json` (verified with SHA-256), or install a local `.exe` / `.zip` update package offline from **Settings → Software Updates**.

## Repository Layout

```
.
├── OmniPOS.Wpf.sln
├── OmniPOS.Wpf/
│   ├── Assets/                  # omnipos.ico (16/32/48/256px application icon)
│   ├── Properties/PublishProfiles/win-x64.pubxml
│   ├── Core/                    # RelayCommand, SecurityHelper (PBKDF2 + RBAC), FormatHelper, PosCartLogic, CsvProductParser
│   ├── Data/                    # DatabaseInitializer (19 SQLite tables, migrations, integrity check)
│   ├── Models/                  # DomainModels, enums (AppLanguage, UserRole, NavPage, PermissionKeys)
│   ├── Services/                # PosService, ExcelExportService, ThermalPrintService, UpdateService, TourService, IDialogService
│   ├── Localization/            # TranslationService (Arabic RTL + French LTR)
│   ├── Themes/                  # LightTheme.xaml, DarkTheme.xaml, SharedStyles.xaml
│   ├── Converters/              # WPF value & multi-value converters
│   ├── ViewModels/              # MainViewModel + 14 module ViewModels
│   ├── Views/                   # XAML views for all 14 modules + AuthView + ThermalReceiptWindow
│   ├── App.xaml(.cs)
│   ├── MainWindow.xaml(.cs)
│   ├── OmniPOS.Wpf.csproj
│   └── app.manifest
├── OmniPOS.Tests/
│   ├── OmniPOS.Tests.csproj
│   ├── PosServiceTests.cs           # Core SQLite, transactions, POS, purchases, RBAC, backup tests
│   └── ViewModelAndServicesTests.cs # ExcelExportService, UpdateService, TourService & ViewModel tests
├── installer/
│   └── OmniPOS.iss              # Inno Setup 6 installer script (in-place upgrade capable)
├── scripts/
│   └── publish-release.ps1      # Builds single-file OmniPOS.exe, single-file ZIP, Setup .exe + update-manifest.json
├── .github/workflows/
│   └── build-windows.yml        # Automated Windows CI build for single-file EXE & Setup installer
├── build-exe.bat                # One-click Windows build script
├── .gitignore
└── README.md
```

## Build, Test & Package on Windows

Requires the **.NET 8 SDK** (or Visual Studio 2022 with `.NET desktop development`), and optionally **Inno Setup 6** to generate `OmniPOS-Setup-win-x64-<version>.exe`:

```powershell
dotnet restore
dotnet build -c Release
dotnet test -c Release
dotnet run --project OmniPOS.Wpf\OmniPOS.Wpf.csproj
```

To build a single standalone **`OmniPOS.exe`** (all runtime & native SQLite libraries bundled inside one file — never splits into DLLs when unzipped), a single-file `.zip`, and the **`OmniPOS-Setup-win-x64-<version>.exe`** installer, double-click **`build-exe.bat`** or run:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\publish-release.ps1 -Version "1.0.0" -DownloadBaseUrl "https://updates.yourdomain.com/omnipos"
```

Outputs are written to `artifacts\release\`:
- `OmniPOS.exe` — standalone self-contained single-file executable
- `OmniPOS-win-x64-<version>.zip` — archive containing strictly one `OmniPOS.exe`
- `OmniPOS-Setup-win-x64-<version>.exe` — single-file Windows installer (with Inno Setup 6)
- `update-manifest.json` — SHA-256 update manifest

