# 01-upgrade-wpf-project: Upgrade the WPF project and resolve compatibility changes

Update the project target framework and review the existing framework/package references for .NET 10 Windows desktop compatibility while preserving WPF, x64, unsafe-code, embedded assets, and application behavior. The project already uses SDK-style format and nullable reference types, so no project conversion or nullable enablement task is needed.

Resolve the assessment’s API compatibility findings inline, focusing on WPF API compilation changes, System.Drawing.Common usage, CodeDom/dynamic compilation, legacy configuration access, and any package/reference issues exposed during restore and compilation. Research affected source locations before editing and keep the application Windows-specific unless a compatibility issue requires a direct replacement.

**Done when**: The project targets `net10.0-windows`, restore succeeds, the solution builds without errors or warnings, and all identified compatibility changes that block compilation are resolved without deferred stubs.

## Research Findings

- **Project**: `OpenTrader-Windows/OpenTrader-Windows.csproj`; SDK-style WPF WinExe; current TFM `net5.0-windows`; no project-to-project dependencies or imported shared package-management files detected.
- **Assessment scope**: 1 project, approximately 29,841 lines of code and 172 C# code files; 5,570 binary-incompatible API findings, 352 source-incompatible findings, and 96 behavioral-change findings. Main affected technologies are WPF, System.Drawing/GDI+, CodeDom/dynamic compilation, Windows Forms, and legacy configuration.
- **Project properties to preserve**: `<UseWPF>true</UseWPF>`, nullable enabled, x64 Debug/Release platform targeting, unsafe blocks in Debug, custom root namespace/assembly name, application icon, and explicit content asset handling.
- **Package references**: 20 direct references are defined in the project, including two `System.Drawing.Common` entries (5.0.0 and 5.0.1), `System.Drawing.Primitives` 4.3.0, `Microsoft.CodeAnalysis.CSharp` 3.11.0, `System.Data.SQLite.Core` 1.0.115, WebView2 1.0.1020.30, and other legacy packages. Dependency analysis reported no central package management.
- **Affected source patterns found**: System.Drawing is used in `Extensions/Math.cs`, `Extensions/BitmapImage.cs`, `Controls/ChartControl.xaml.cs`, `Strategy/TraderScript.cs`, `Strategy/BaseScript.cs`, `Strategy/Annotation.cs`, `OpenCompiler/Interpreter.cs`, and `NoteBook/EditorPage.cs`. CodeDom compiler APIs are used by `OpenCompiler/Interpreter.cs`, `NoteBook/TraderBook.cs`, and `NoteBook/EditorPage.cs`.
- **Stub scan**: No existing `STUB:` markers were found in C# sources, so no stub-resolution decomposition is required.
- **Execution approach**: Apply the confirmed All-at-Once strategy and Fix Inline API handling. Because the project is WPF and targets `net10.0-windows`, use Visual Studio MSBuild for validation rather than relying solely on `dotnet build`.
