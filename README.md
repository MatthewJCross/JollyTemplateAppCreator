# JollyTemplateAppCreator

JollyTemplateAppCreator is a Windows desktop application that generates standalone C# WPF starter projects with the standard Jolly application appearance, optional Jolly2DEngine integration and configurable application infrastructure.

It removes the repetitive setup involved in starting new utilities, editors, emulators, visualisation tools and games, while keeping the generated source code fully editable in Visual Studio.

## Recent generator improvements (December 2026)

The current generator includes several additions beyond the original starter template:

| Area | Available options and behaviour |
| --- | --- |
| Window appearance | Jolly custom frame or standard Windows frame; dark and light application themes; compact horizontal section separators. |
| Toolbars | Rounded, flat or icon toolbar styling; generated command/tooltips infrastructure. |
| Live preview | Embedded preview plus a larger preview window for checking appearance before generation. The preview is a representation, not a running generated application. |
| Layouts | Standard, split-view, sidebar navigation, tabbed documents and dashboard starter layouts for standard WPF applications. |
| Status bar | Optional status text, progress, elapsed application time and version fields. |
| Documents and MVVM | Starter New/Open/Save/Save As/Undo/Redo functionality, keyboard shortcuts and ViewModel-based document state where MVVM is selected. |
| Persistence | JSON-backed application preferences, including window and document-related settings. |
| Diagnostics | Optional exception reporting, diagnostics collection and ZIP export. |
| Performance | Optional `Stopwatch`-based operation timing through the generated logger. |
| Optional services | Recent-files tracking, notification service and single-instance application support. |
| Tests | Optional MSTest project; restoring test packages requires configured NuGet sources. |
| Validation | Pre-generation checks for project configuration, output paths and related inputs. |
| About dialog | Updated About presentation with application metadata and improved selection of ICO image resolutions. |
| Notifications | A themed visual notification popup driven by the notification service. |

The generator retains its existing WiX MSI and Burn bootstrapper functionality, JSON profiles, `.gitignore` generation and optional Jolly2DEngine templates. Not all options apply to engine-based applications; layout and document features primarily target standard WPF projects.

### Quick start

1. Open `JollyTemplateAppCreator.slnx` in Visual Studio with the .NET 10 desktop workload installed.
2. Build for **x64**. If Visual Studio's XAML designer reports that custom elements need building, rebuild the solution and reopen the designer. A designer warning alone does not establish that the project fails to compile.
3. Enter the application name, namespace, output location and metadata.
4. Select a template, window frame, theme, layout and toolbar style. Review the live preview.
5. Select optional infrastructure (MVVM, logger, timing, settings, diagnostics, notifications and tests) as required.
6. Validate the configuration, then generate the solution and build the generated application.
7. If packaging is required, configure WiX installer options and test the resulting MSI/Setup.exe on a clean Windows machine.

### Notes on recent features

**Window frames and preview:** The Jolly custom frame renders its own title bar. Standard Windows frame uses native window chrome. The standalone preview should not show two title bars; if it does, verify that the latest generated files and creator build are in use. The live preview does not execute application logic.

**About dialog and icons:** The About dialog reads application information and selects an appropriate image from the `.ico` resource. Image selection cannot improve inherently low-resolution source artwork. Supply a crisp multi-resolution ICO if the application icon appears blurry.

**Notifications:** The notification service raises notifications and, when enabled, presents a themed popup. It is an in-application notification, not a Windows Action Center toast.

**Operation timing:** The generated timer measures elapsed execution time with `Stopwatch` and can log a warning when a configured threshold is exceeded. It logs elapsed time on disposal, including exceptional exits; a thrown exception is not automatically labelled as a failed operation unless the caller explicitly reports failure.

**MVVM:** MVVM remains optional. Generated ViewModels and commands handle application/document state; window-specific WPF interactions such as file dialogs and routed events can remain in the view layer. The document starter is a foundation, not a complete multi-document editor.

**Testing:** The optional MSTest project is a starter test suite, not proof that every generated configuration has been verified. Test both dark and light themes, both frame styles, and generated solutions with and without optional services.

### Suggested verification matrix

| Scenario | Check |
| --- | --- |
| Standard WPF + dark + custom frame | Window title, separators, toolbar, status bar, About dialog. |
| Standard WPF + light + native frame | Native caption, readable contrast, menu and toolbar resources. |
| MVVM + document commands | Keyboard shortcuts, Open/Save/Save As, undo/redo state. |
| Optional services | Notification popup, recent files, settings persistence and single-instance handling. |
| Diagnostics and timing | Log output, duration reporting and diagnostics export. |
| MSTest enabled | Solution restores, compiles and runs its generated tests. |
| WiX packaging | MSI, bootstrapper, application icons, installer logo and uninstall. |

**Build status:** This documentation describes the source templates and options. It does not imply that every configuration has been compiled or runtime-tested on Windows.

## Features

- Generates .NET 10 Windows WPF applications targeting x64.
- Explicit x64 solution-to-project platform mapping for every template, including standard WPF.
- Creates a Visual Studio solution (`.slnx`), project, source files, starter README and Git ignore file.
- Resizable WPF windows with either Jolly custom chrome or standard Windows chrome, dark/light themes, menus, toolbar options and optional status bar.
- Optional multicolour application heading with a live preview.
- Custom ICO file selection or bundled default icon.
- Optional About window displaying application information, framework and process architecture.
- Three distinct templates: Standard WPF application, Jolly2D application, and Jolly2D game.
- Bundled Jolly2DEngine 2.8.0 RC1 DLL and compiled shaders.
- Configurable MVVM, command, logging, settings, window persistence, exception reporting, dialog and status infrastructure.
- Application description, author/company and assembly version metadata.
- Reusable JSON profiles for starter infrastructure and metadata.
- Compact creator form with aligned input fields and side-by-side options, without a form scrollbar.
- Destination validation and protection against overwriting existing projects.

## WiX installer generation

JollyTemplateAppCreator can generate WiX Toolset MSI installers for new applications or add installer projects to an existing Visual Studio solution. The generator supports WiX SDK 6.0.2 and 7.0.1, with optional Burn `Setup.exe` bootstrapper generation.

### Creating an installer

1. Create a new application with installer generation enabled, or use **Add WiX to existing** and select the solution and application `.csproj`.
2. Choose the installer version, publisher, installation scope, shortcut options and whether to publish self-contained.
3. Optionally select a custom `.ico`, MSI UI artwork, licence, and offline prerequisite installers.
4. Generate the installer projects, then build the solution in Visual Studio or use `dotnet build` on the `.wixproj` files.

The generator creates an MSI project in `<ApplicationName>.Installer/` and, if selected, a Burn bootstrapper project in its `Bootstrapper/` subdirectory. The MSI publishes the application for `win-x64` before packaging its published files. The MSI and bootstrapper have separate WiX source files. Generated installers are not overwritten when the installer directory already exists.

The MSI supports optional Start Menu and desktop shortcuts, per-machine or per-user installation, upgrade/downgrade rules, and an optional install-directory UI. The Burn bootstrapper can include offline .NET runtime, Visual C++ runtime and WebView2 installers when configured; it does not automatically download these prerequisites.

### Icons and installer branding

The generator first reads `<ApplicationIcon>` from the application's `.csproj`, then checks common `App.ico` locations. A manually selected installer icon takes precedence.

- **Application and shortcuts:** the installed application's executable supplies its icon; generated shortcuts target that executable.
- **Installed Apps:** the MSI includes `ARPPRODUCTICON` when an icon is available.
- **Setup.exe:** Burn's executable icon is set from the application `.ico`.
- **Installer logo:** a PNG is generated from the application icon for the standard Burn UI.
- **Setup window title bar and taskbar:** a compatible custom WiX bootstrapper theme is currently required. Place a WiX 6 `RtfTheme.xml`-compatible theme at `Assets/InstallerTheme.xml` **inside the generated installer directory before bootstrapper generation**. The generator sets `Window/@IconFile` and embeds the `.ico` payload. If no theme is available, the standard theme is retained, so the window and taskbar icons may remain generic. This is not yet a fully automatic feature.
- **MSI file in Explorer:** Windows normally shows the registered Windows Installer file-type icon; it is not controlled by `ARPPRODUCTICON`.

### Licence

The bootstrapper uses an explicitly supplied RTF licence when available. Otherwise it generates an editable generic proprietary EULA as `Bootstrapper/License.rtf`. **Review and replace the default licence before distributing software**, especially if the application uses an open-source or other existing licence. The generated text is a starting template, not legal advice.

### Building and testing

From the solution directory, build the generated MSI first, then the optional bootstrapper:

```powershell
dotnet build ".\<ApplicationName>.Installer\<ApplicationName>.Installer.wixproj" -c Release -p:Platform=x64
dotnet build ".\<ApplicationName>.Installer\Bootstrapper\<ApplicationName>.Setup.wixproj" -c Release -p:Platform=x64
```

Verify installation, application launch, shortcuts, Installed Apps branding, uninstall and upgrades on a Windows test machine. A successful build does not by itself validate installer behaviour. The MSI can be distributed directly, but `Setup.exe` is preferred when bundled prerequisites or branded setup UI are needed.

## Requirements

- Windows with the .NET 10 SDK and WPF desktop development support.
- Visual Studio with the .NET desktop development workload and support for .NET 10 and `.slnx` solutions.
- x64 build configuration.
- NuGet package restore for engine-enabled applications.
- A compatible Direct3D 11 graphics device when using Jolly2DEngine.

No separate Jolly2DEngine source checkout is needed to generate an engine-enabled project.

## Getting started

1. Open `JollyTemplateAppCreator.csproj` in Visual Studio, then build and run it.
2. Enter a valid C# application name, such as `JollyExample`.
3. Browse to an existing destination directory.
4. Optionally browse to an ICO file. Leave the application icon field blank to use the bundled icon.
5. Choose the **Project template**, then configure application options and starter infrastructure. For Jolly2D game, enter the logical resolution and choose whether to start fullscreen.
6. Set the description, author/company and initial version.
7. Enable **Open solution after creation** if required.
8. Select **Create project**.

The creator produces a new folder named after the application inside the destination directory. It generates files in a temporary staging directory before moving them into place; existing projects are not overwritten.

Application names must be valid C# identifiers accepted by the generator. Versions must have three or four numeric components, for example `1.0.0` or `1.0.0.1`.

## Application options

| Option | Description |
| --- | --- |
| Project template | Standard WPF, Jolly2D application (desktop + DirectX), or Jolly2D game (game-only surface). |
| Game resolution | Logical width and height; enabled for the 2D game template. |
| Start fullscreen | Start the game borderless on its current monitor. |
| Multicolour heading | Splits the application name at PascalCase and acronym boundaries and assigns the Jolly colour palette. |
| Include About window | Adds the About window and Help menu entry. |
| Enable unsafe code | Sets the generated project's `AllowUnsafeBlocks` property. |
| Open solution after creation | Opens the generated solution using the Windows file association. |

By default, the multicolour heading, About window and automatic solution opening are enabled. Standard WPF is the default template and unsafe code is disabled.

## Starter infrastructure

All ten starter infrastructure options are enabled by default. They can be selected individually before creating a project.

| Option | Generated functionality |
| --- | --- |
| MVVM starter | `ObservableObject`, `ViewModelBase`, property change notifications and a starter `MainViewModel` assigned to the window's DataContext. |
| RelayCommand | Non-generic and generic `ICommand` implementations with optional execution predicates and explicit command-state notifications. |
| AsyncRelayCommand | Asynchronous command execution with cancellation, re-entry prevention and a caller-supplied error handler. |
| File logger | Thread-safe, synchronous file logging with severity filtering, daily log files and size-based rotation. |
| Log viewer | A themed modal viewer for today's log file, accessible through View > Application log. |
| JSON settings | A generic `SettingsService<T>` for loading and saving application settings as JSON. |
| Window state persistence | Restores and saves the generated main window's position, dimensions and maximised state. |
| Global exception handling | Reports WPF dispatcher, application-domain and unobserved task exceptions. It does not suppress exceptions or guarantee recovery. |
| Themed dialogs | Reusable information, warning, error and confirmation dialogs. |
| Status and progress | Dispatcher-aware status updates and an optional progress bar in the generated window. |

Dependencies between options are handled automatically:

- Enabling the log viewer includes the logger, even when File logger is unchecked.
- Enabling window state persistence includes the settings service, even when JSON settings is unchecked.
- Exception reporting uses the logger when available, otherwise it writes diagnostic output.

The starter contains reusable building blocks rather than a complete application. Menu placeholders, application-specific commands and business logic need to be implemented as required.

### Logging

Generated applications with logging enabled write a startup message and can log through the static `Services.Logger` class:

```csharp
Services.Logger.Info("Application started");
Services.Logger.Warning("Configuration missing");
Services.Logger.Error("Operation failed", exception);
```

The default minimum level is Information. Logs are stored under:

```text
%LOCALAPPDATA%\<ApplicationName>\Logs\yyyy-MM-dd.log
```

A daily log is renamed with a unique suffix when it exceeds 5,000,000 bytes before a subsequent write. The log viewer displays the current day's active file, not a continuously refreshed stream or an archive browser.

### Settings and window persistence

The generic settings service stores one JSON file for each settings type under:

```text
%LOCALAPPDATA%\<ApplicationName>\<SettingsType>.json
```

For example, define a settings class and use `new Services.SettingsService<MySettings>()` to load and save instances. When window state persistence is selected, the generated main window attaches the persistence service automatically and uses `WindowSettings.json`.

### Themed dialogs and status updates

```csharp
Services.DialogService.ShowInformation("Operation complete");

if (Services.DialogService.Confirm("Continue?"))
{
    Services.StatusService.SetStatus("Processing", 50);
}

Services.StatusService.SetStatus("Ready");
```

These examples require the corresponding options to be included. Progress values range from 0 to 100; omitting progress hides the progress bar.

## Profiles

Use **Save profile** to export your starter infrastructure selections and metadata to a JSON file. Use **Load profile** to restore them for another project.

Profiles include the ten infrastructure options, description, author/company, version, selected project template, logical resolution and startup fullscreen flag. They do not save application name, destination folder, icon path, multicolour heading, About, unsafe code or automatic solution opening. Old profiles default to Standard WPF. The File > New command resets the form to its defaults.

## Application appearance

Generated projects include a shared dark theme and custom caption button styles. The standard window supports minimise, maximise, restore, close and resizing.

The multicolour heading palette repeats across the name's component words:

| Colour | Hex |
| --- | --- |
| Green | `#60E6A0` |
| Blue | `#73A7FF` |
| Gold | `#FFD166` |
| Coral | `#FF7777` |

For example, `JollyC64GameAnalyser` uses separate XAML Run elements for Jolly, C64, Game and Analyser. With multicolour disabled, the heading uses a single green colour.

The optional About window uses the configured description, application icon, assembly version, framework, process architecture and rendering mode.

## Jolly2DEngine integration

Engine-enabled projects reference the separately built engine from:

```text
Libraries\Jolly2DEngine.dll
```

The generator copies the bundled engine files, including its PDB, dependency manifest and compiled shader files. The project references the DLL directly rather than referencing an engine source project. Shader files are copied to `Rendering\DirectX\Shaders` in the build output.

The engine project template includes the following NuGet packages:

| Package | Version |
| --- | --- |
| NAudio | 3.3.0 |
| Vortice.Direct3D11 | 3.8.1 |
| Vortice.DXGI | 3.8.1 |

NAudio 3.3.0 matches the dependency manifest of the bundled engine. Standard WPF projects do not reference these packages.

The main window waits for the DirectX control to become ready before starting the game; on shutdown it stops the game and disposes it if supported.

The generated game class derives from `JollyGame` and provides `OnInitialize`, `OnUpdate` and `OnShutdown` extension points. The initial timing configuration is:

```csharp
GameLoopFPS = 200.0;
RenderFPS = 50.0;
```

These are starter settings, not performance guarantees. When integrating an updated engine build, keep the DLL, required shaders and dependency versions compatible.

## Jolly2D game template

Select **Jolly2D game** to create an uncluttered game window rather than the
standard desktop application with menus, toolbar and status area. The logical
resolution defaults to 640 × 360 and can be changed to any integer width from
320 to 1920 and height from 180 to 1080. The game hosts a proportionally fitted
DirectX view with black margins when the window aspect ratio differs.

The game ships with a minimal, original interactive starter: title, moving square,
pause and options. The engine performs updates at 60 Hz and presents at a
60 FPS target, while the window owns fullscreen and lifecycle operations.
Keyboard capture is limited to game keys while the game's window has foreground
focus, because the native DirectX child can receive focus instead of WPF.
Gamepad input uses the engine's JollyInput. Losing focus pauses play.

F11 / Xbox Y toggles monitor-aware borderless fullscreen, restoring previous
windowed bounds. F3 toggles the optional engine-rendered FPS/UPS diagnostics;
Xbox X does so in the options screen. F1 and F2 open the optional About and log
viewer. The original app options remain available; multicolour heading is not
used in a dedicated game window, and the status option enables game diagnostics
rather than a desktop status bar. Game-specific settings can use the optional
generic JSON settings service. Fullscreen is not persisted as maximised state.

A ready-to-load example profile for the original Crystal Depths game is in
`Examples/CrystalDepths.profile.json`. Select an output location and project name
after loading it.

The game template adds:
- `GameConfiguration.cs`: internal resolution and engine rates.
- `GameHost.cs`: window requests, error reporting and render FPS readback.
- `GameControls.cs`: foreground-only key snapshots and press edges.
- `FullscreenWindow.cs`: monitor-aware fullscreen transitions.
- `GameDiagnostics.cs`: engine-rendered cached-digit FPS / UPS display.
- `<Name>Game.cs`: sample game and looping optional title music
  (`Assets/Music/Title.wav`).
- Runtime-copyable `Assets/`, `Levels/` and a design journal.
- Bundled engine DLL, dependency manifest, PDB and eight shaders.

Use the DesignJournal template for every subsequent game milestone.

### Validation

Run `Tools/Test-Templates.ps1` on a machine with the .NET 10 SDK for generation
checks covering full and minimal infrastructure selections for all three
templates, invalid resolution and overwrite protection. Add `-BuildGenerated`
on Windows to build the generated examples. The GUI and DirectX runtime still
require Windows acceptance testing.

## Generated project structure

Example with all starter infrastructure and engine integration enabled:

```text
JollyExample/
├── JollyExample.slnx
├── README.md
├── .gitignore
└── JollyExample/
    ├── JollyExample.csproj
    ├── App.xaml
    ├── App.xaml.cs
    ├── MainWindow.xaml
    ├── MainWindow.xaml.cs
    ├── AboutWindow.xaml
    ├── AboutWindow.xaml.cs
    ├── Core/
    │   ├── ObservableObject.cs
    │   ├── RelayCommand.cs
    │   └── AsyncRelayCommand.cs
    ├── ViewModels/
    │   └── MainViewModel.cs
    ├── Services/
    │   ├── Logger.cs
    │   ├── LogViewer.cs
    │   ├── SettingsService.cs
    │   ├── WindowStateService.cs
    │   ├── ExceptionService.cs
    │   ├── DialogService.cs
    │   └── StatusService.cs
    ├── Resources/
    │   └── App.ico
    ├── Themes/
    │   ├── DarkTheme.xaml
    │   └── ButtonTheme.xaml
    ├── Game/
    │   └── JollyExampleGame.cs
    └── Libraries/
        ├── Jolly2DEngine.dll
        ├── Jolly2DEngine.pdb
        ├── Jolly2DEngine.deps.json
        └── Rendering/
            └── DirectX/
                └── Shaders/
                    └── *.cso
```

Optional files are omitted when their features are not selected, subject to the dependencies described above.

## Maintaining the template creator

| File or folder | Purpose |
| --- | --- |
| `MainWindow.xaml` | Creator form and compact layout. |
| `MainWindow.xaml.cs` | Form handling, profile persistence, heading preview and generation commands. |
| `Generator.cs` | Input validation, template substitution, conditional file generation and solution creation. |
| `InstallerProjectGenerator.cs` | WiX MSI generation, application publishing, shortcuts, assets and solution integration. |
| `WixBootstrapperGenerator.cs` | Burn bootstrapper, prerequisites, licence, logo and optional custom theme. |
| `Templates/Project.txt` | Standard WPF project template. |
| `Templates/ProjectEngine.txt` | Engine-enabled project template and NuGet dependencies. |
| `Templates/Window*.txt` and `Templates/Code*.txt` | Generated main windows and code-behind. |
| `Templates/Libraries/` | Bundled engine binaries and shaders. |
| `Templates/*.txt` | Starter classes, services, styles and other project content. |
| `Themes/` | Creator's own shared styles. |

Templates are copied to the creator's build output. To change the generated application framework, update the relevant template rather than editing each generated project individually. Placeholders such as `__NS__`, `__NAME__`, `__HEADING__`, `__UNSAFE__`, `__VERSION__`, `__AUTHOR__` and `__DESCRIPTION__` are replaced during generation.

Use the Jolly C# conventions when extending templates: block-scoped namespaces, Allman braces, four-space indentation, one statement per line and blank lines between methods. Keep XAML elements and their attributes together on a single line where practical.

## Troubleshooting

- **Unable to start debugging:** open the generated `.slnx`, select Debug | x64, and set the application project as the startup project if needed. The generated solution explicitly maps x64 to the project, and every project declares `Platforms` and `PlatformTarget` as x64.

- **Destination already exists:** select a different application name or destination directory; the generator will not overwrite a project.
- **Invalid application name or version:** use a C# identifier and a numeric three- or four-part version.
- **Icon error:** select an existing ICO file or clear the icon field.
- **Missing templates or default icon:** rebuild the creator and check that the Templates and Resources directories have been copied to its output.
- **Engine build errors:** restore NuGet packages, select x64 and check the DLL and shader files are present.
- **Unexpected NAudio version:** inspect the generated project and make sure the creator is running with the current `Templates/ProjectEngine.txt`. Rebuild the creator if the output directory still holds an old copy.
- **Window layout:** the creator uses a 900 × 620 WPF-unit initial window, with a minimum of 880 × 620 to keep the complete form visible. Windows display scaling affects the physical pixel dimensions.

## Validation

After updating templates, generate and build both standard and engine-enabled applications using different option combinations. Verify the resulting window, About dialog, profiles, services, DirectX startup and shutdown and dependency versions on Windows.
