# JollyTemplateAppCreator — offline WiX 6.0.2 theme integration

Copy `WixBootstrapperGenerator.cs` over the existing file in the application project.
Copy the `Assets/WixThemes/6.0.2` folder into the **JollyTemplateAppCreator project** (not into a generated installer).

Add the following to the JollyTemplateAppCreator `.csproj` inside `<Project>`:

```xml
<ItemGroup>
  <Content Include="Assets\WixThemes\**\*.*" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

The generator resolves `Assets/WixThemes/<wixVersion>/RtfTheme.xml` relative to the application's output directory. It then sets `Window IconFile="App.ico"`, copies `App.ico`, generates `logo.png`, and declares both as bootstrapper payloads. The theme is never downloaded at runtime.

`RtfTheme.wxl` is retained alongside the source for reference/localisation; the current generator does not explicitly select it in `Bundle.wxs`. Verify localisation strings in the actual WiX 6.0.2 build.

**Important:** Only the user-supplied theme for WiX 6.0.2 is bundled. WiX 7 needs its own verified version-matched theme; this package does not claim WiX 7 compatibility.

Test the generated Setup.exe in Windows: title-bar icon, taskbar icon, EULA, progress, modify/repair/uninstall, and setup branding. The patch has not been compiled or runtime-tested here.
