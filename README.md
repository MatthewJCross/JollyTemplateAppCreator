# JollyTemplateAppCreator

JollyTemplateAppCreator is a Windows desktop application that generates standalone C# WPF starter projects with the standard Jolly application appearance, optional Jolly2DEngine integration and configurable application infrastructure.

It removes the repetitive setup involved in starting new utilities, editors, emulators, visualisation tools and games, while keeping the generated source code fully editable in Visual Studio.

## Features

- Generates .NET 10 Windows WPF applications targeting x64.
- Creates a Visual Studio solution (`.slnx`), project, source files, starter README and Git ignore file.
- Frameless, resizable dark-themed windows with custom caption controls, menus and a status bar.
- Optional multicolour application heading with a live preview.
- Custom ICO file selection or bundled default icon.
- Optional About window displaying application information, framework and process architecture.
- Optional Jolly2DEngine integration using the bundled engine DLL and compiled shaders.
- Configurable MVVM, command, logging, settings, window persistence, exception reporting, dialog and status infrastructure.
- Application description, author/company and assembly version metadata.
- Reusable JSON profiles for starter infrastructure and metadata.
- Compact creator form with aligned input fields and side-by-side options, without a form scrollbar.
- Destination validation and protection against overwriting existing projects.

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
5. Choose application options and starter infrastructure.
6. Set the description, author/company and initial version.
7. Enable **Open solution after creation** if required.
8. Select **Create application**.

The creator produces a new folder named after the application inside the destination directory. It generates files in a temporary staging directory before moving them into place; existing projects are not overwritten.

Application names must be valid C# identifiers accepted by the generator. Versions must have three or four numeric components, for example `1.0.0` or `1.0.0.1`.

## Application options

| Option | Description |
| --- | --- |
| Include Jolly2DEngine | Adds the engine DLL, shaders, dependencies, DirectX control and starter game class. |
| Multicolour heading | Splits the application name at PascalCase and acronym boundaries and assigns the Jolly colour palette. |
| Include About window | Adds the About window and Help menu entry. |
| Enable unsafe code | Sets the generated project's `AllowUnsafeBlocks` property. |
| Open solution after creation | Opens the generated solution using the Windows file association. |

By default, the multicolour heading, About window and automatic solution opening are enabled. Engine integration and unsafe code are disabled.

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

Profiles include the ten infrastructure options, description, author/company and version. They do not save the application name, destination folder, icon path or the five application-level options. The File > New command resets the form to its defaults.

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
| `Templates/Project.txt` | Standard WPF project template. |
| `Templates/ProjectEngine.txt` | Engine-enabled project template and NuGet dependencies. |
| `Templates/Window*.txt` and `Templates/Code*.txt` | Generated main windows and code-behind. |
| `Templates/Libraries/` | Bundled engine binaries and shaders. |
| `Templates/*.txt` | Starter classes, services, styles and other project content. |
| `Themes/` | Creator's own shared styles. |

Templates are copied to the creator's build output. To change the generated application framework, update the relevant template rather than editing each generated project individually. Placeholders such as `__NS__`, `__NAME__`, `__HEADING__`, `__UNSAFE__`, `__VERSION__`, `__AUTHOR__` and `__DESCRIPTION__` are replaced during generation.

Use the Jolly C# conventions when extending templates: block-scoped namespaces, Allman braces, four-space indentation, one statement per line and blank lines between methods. Keep XAML elements and their attributes together on a single line where practical.

## Troubleshooting

- **Destination already exists:** select a different application name or destination directory; the generator will not overwrite a project.
- **Invalid application name or version:** use a C# identifier and a numeric three- or four-part version.
- **Icon error:** select an existing ICO file or clear the icon field.
- **Missing templates or default icon:** rebuild the creator and check that the Templates and Resources directories have been copied to its output.
- **Engine build errors:** restore NuGet packages, select x64 and check the DLL and shader files are present.
- **Unexpected NAudio version:** inspect the generated project and make sure the creator is running with the current `Templates/ProjectEngine.txt`. Rebuild the creator if the output directory still holds an old copy.
- **Window layout:** the creator uses a 900 × 550 WPF-unit initial window, with a minimum of 880 × 550 to keep the complete form visible. Windows display scaling affects the physical pixel dimensions.

## Validation

After updating templates, generate and build both standard and engine-enabled applications using different option combinations. Verify the resulting window, About dialog, profiles, services, DirectX startup and shutdown and dependency versions on Windows.
