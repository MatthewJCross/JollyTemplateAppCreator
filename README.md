# JollyTemplateAppCreator

A Windows desktop application for generating ready-to-develop C# WPF projects using a consistent Jolly application framework, with optional Jolly2DEngine integration.

The aim is to eliminate repetitive project setup and provide a common starting point for desktop utilities, editors, simulators, emulators and 2D games.

## Features

- Generates complete Visual Studio 2026 solutions (`.slnx`) targeting .NET 10 and x64.
- Standard custom window chrome with minimise, maximise, restore and close controls.
- Shared dark theme and window button styles.
- Menu bar, expandable main content area and bottom status bar.
- Optional multicolour application headings with live preview.
- Custom ICO file selection or bundled default icon.
- Optional Jolly2DEngine integration with bundled binaries and DirectX shaders.
- Optional unsafe C# code support.
- Starter view model, README and Git ignore file.
- Automatic opening of the generated solution, if selected.
- Existing destination protection and temporary generation directory cleanup.

## Application templates

| Feature | Standard WPF | Jolly2DEngine |
| --- | --- | --- |
| Custom window frame and themes | Yes | Yes |
| Menu and status bars | Yes | Yes |
| Main content area | Empty, allocated | DirectX rendering control |
| Application icon and heading | Yes | Yes |
| Starter view model | Yes | Yes |
| Game class and game loop | No | Yes |
| Libraries and shaders | No | Yes |
| NAudio and Vortice dependencies | No | Yes |

Standard WPF projects contain no Jolly2DEngine references or unnecessary game and library folders.

## Getting started

### Requirements

- Windows
- Visual Studio 2026 with the .NET desktop development workload
- .NET 10 SDK
- DirectX-compatible graphics hardware for engine-enabled applications
- NuGet access to restore engine-related dependencies when required

### Creating an application

1. Open `JollyTemplateAppCreator.slnx`, build and run the creator.
2. Enter a valid C# application name, such as `JollyExample`.
3. Browse to an existing destination directory.
4. Optionally select an application icon (`.ico`). Leave the field empty to use the bundled icon.
5. Select **Include Jolly2DEngine** if the project requires DirectX rendering and a game loop.
6. Choose whether to enable multicolour headings and unsafe code.
7. Select **Open solution after creation** if desired.
8. Click **Create application**.

A new directory named after the application is created inside the selected destination. Existing projects are not overwritten.

## Multicolour headings

Application names are split at PascalCase and acronym boundaries, with colours assigned in sequence. For example, `JollyC64GameAnalyser` becomes:

```xml
<TextBlock FontSize="20" FontWeight="SemiBold" VerticalAlignment="Center">
    <Run Text="Jolly" Foreground="#60E6A0"/>
    <Run Text="C64" Foreground="#73A7FF"/>
    <Run Text="Game" Foreground="#FFD166"/>
    <Run Text="Analyser" Foreground="#FF7777"/>
</TextBlock>
```

| Colour | Hex |
| --- | --- |
| Green | `#60E6A0` |
| Blue | `#73A7FF` |
| Gold | `#FFD166` |
| Coral | `#FF7777` |

The palette repeats for longer names. Disabling multicolour headings uses a single green heading (`#50FF78`).

## Generated project structure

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
    ├── Resources/
    │   └── App.ico
    ├── Themes/
    │   ├── DarkTheme.xaml
    │   └── ButtonTheme.xaml
    └── ViewModels/
        └── MainViewModel.cs
```

When Jolly2DEngine is enabled, the following additional directories are generated inside the application project:

```text
Game/
└── JollyExampleGame.cs
Libraries/
├── Jolly2DEngine.dll
├── Jolly2DEngine.pdb
├── Jolly2DEngine.deps.json
└── Rendering/
    └── DirectX/
        └── Shaders/
            └── *.cso
```

## Jolly2DEngine integration

The engine template provides a `DirectXControl` in the main content area and a starter game class derived from `JollyGame`.

The window waits for the rendering control to become ready before creating and starting the game. On closing, it stops the game and disposes it if supported.

The default timing configuration is:

```csharp
GameLoopFPS = 200.0;
RenderFPS = 50.0;
```

The game class provides `OnInitialize`, `OnUpdate` and `OnShutdown` extension points for application-specific logic. The bundled engine DLL and shaders are copied locally into each engine-enabled project; no separate engine source checkout is required.

## Architecture and customisation

`Generator.cs` handles project name validation, template substitution, optional engine inclusion, icon copying and solution generation. Templates are stored in the `Templates` directory as text files, allowing the standard framework to evolve without rewriting the generation logic.

Template placeholders include `__NS__`, `__NAME__`, `__HEADING__` and `__UNSAFE__`.

Generated applications use traditional block-scoped C# namespaces, Allman-style braces and readable XAML. Shared styling is maintained in `DarkTheme.xaml` and `ButtonTheme.xaml`.

## Future development

Potential enhancements include:

- Additional application templates for editors, games and utilities.
- Configurable heading colours and theme selection.
- Persistent creator preferences and recent destinations.
- Optional logging, settings and expanded MVVM infrastructure.
- Engine library update management.
- Automated build and smoke tests for both generation modes.

## Project status

The core generator and both application templates are implemented. Generated projects provide a starting framework rather than finished applications; application-specific menu commands and game logic must be implemented as required. Windows build and DirectX runtime validation should be performed before relying on generated projects for production use.
