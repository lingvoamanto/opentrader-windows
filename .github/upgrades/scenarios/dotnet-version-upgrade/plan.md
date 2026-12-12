# .NET Version Upgrade Plan

## Overview

**Target**: Upgrade `OpenTrader-Windows/OpenTrader-Windows.csproj` from `net5.0-windows` to `net10.0-windows`.
**Scope**: One SDK-style WPF desktop project with approximately 29,841 lines of code, no project dependencies, and substantial WPF/System.Drawing/API compatibility findings.

### Selected Strategy
**All-At-Once** — the project is upgraded simultaneously in a single operation.
**Rationale**: One SDK-style WPF project with no dependency graph to stage; a single atomic pass is the simplest execution model.

## Tasks

### 01-upgrade-wpf-project: Upgrade the WPF project and resolve compatibility changes

Update the project target framework and review the existing framework/package references for .NET 10 Windows desktop compatibility while preserving WPF, x64, unsafe-code, embedded assets, and application behavior. The project already uses SDK-style format and nullable reference types, so no project conversion or nullable enablement task is needed.

Resolve the assessment’s API compatibility findings inline, focusing on WPF API compilation changes, System.Drawing.Common usage, CodeDom/dynamic compilation, legacy configuration access, and any package/reference issues exposed during restore and compilation. Research affected source locations before editing and keep the application Windows-specific unless a compatibility issue requires a direct replacement.

**Done when**: The project targets `net10.0-windows`, restore succeeds, the solution builds without errors or warnings, and all identified compatibility changes that block compilation are resolved without deferred stubs.

---

### 02-final-validation: Validate the upgraded solution and runtime-sensitive changes

Run full solution validation after the atomic upgrade, including a clean restore/build and the available automated tests. Review remaining behavioral-change findings, especially URI behavior, graphics/image handling, WPF bindings, configuration, and dynamic compilation, and document any non-blocking follow-up if runtime validation cannot cover it.

**Done when**: The full solution build is warning-free, all available tests pass, and remaining deferred risks are explicitly documented in task progress details.
