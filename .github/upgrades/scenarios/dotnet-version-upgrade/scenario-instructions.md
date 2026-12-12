# .NET Version Upgrade

## Preferences
- **Flow Mode**: Automatic
- **Target Framework**: net10.0
- **Project Scope**: OpenTrader-Windows/OpenTrader-Windows.csproj
- **Warning Policy**: Accept the existing warning baseline and continue validation; do not block the upgrade on pre-existing warnings.

## Source Control
- **Source Branch**: main
- **Working Branch**: upgrade-dotnet-10
- **Commit Strategy**: After Each Task
- **Branch Sync**: Auto (Merge)

## Upgrade Options
**Source**: .github/upgrades/dotnet-version-upgrade/upgrade-options.md

### Strategy
- Upgrade Strategy: All-at-Once

### Compatibility
- Unsupported API Handling: Fix Inline

## Strategy
**Selected**: All-at-Once
**Rationale**: Single SDK-style WPF project with no project dependency graph; an atomic upgrade avoids unnecessary staging overhead.

### Execution Constraints
- Upgrade the project target framework, package references, and source compatibility issues in one atomic pass.
- Preserve Windows desktop targeting and WPF support.
- Restore dependencies and build the solution after the upgrade.
- Resolve API compatibility issues inline rather than leaving deferred stubs.
- Run tests after the atomic upgrade and final validation.
