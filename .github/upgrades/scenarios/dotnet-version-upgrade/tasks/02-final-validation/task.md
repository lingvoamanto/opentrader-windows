# 02-final-validation: Validate the upgraded solution and runtime-sensitive changes

Run full solution validation after the atomic upgrade, including a clean restore/build and the available automated tests. Review remaining behavioral-change findings, especially URI behavior, graphics/image handling, WPF bindings, configuration, and dynamic compilation, and document any non-blocking follow-up if runtime validation cannot cover it.

**Done when**: The full solution build is warning-free, all available tests pass, and remaining deferred risks are explicitly documented in task progress details.

## Research Findings

- The upgraded application project is SDK-style WPF targeting `net10.0-windows`; Visual Studio MSBuild is required for WPF/XAML validation.
- The project-level build succeeds and produces `bin\\Debug\\net10.0-windows\\OpenTrader.dll`, but the repository solution references a missing `Advanced Installer\\Advanced Installer.aiproj` file, which prevents a full solution build.
- The user explicitly accepted the existing warning baseline, so warnings are recorded rather than treated as a blocker for this validation task.
- Test-project discovery found no test projects in the solution scope.
- Remaining runtime-sensitive areas from assessment include System.Drawing image/chart processing, CodeDom-based script compilation, WPF binding/UI behavior, URI handling, and legacy configuration access. These require interactive application testing not available in this session.
