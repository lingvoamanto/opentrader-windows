# Projects and dependencies analysis

This document provides a comprehensive overview of the projects and their dependencies in the context of upgrading to .NETCoreApp,Version=v10.0.

## Table of Contents

- [Executive Summary](#executive-Summary)
  - [Highlevel Metrics](#highlevel-metrics)
  - [Projects Compatibility](#projects-compatibility)
  - [Package Compatibility](#package-compatibility)
  - [API Compatibility](#api-compatibility)
  - [Binding Redirect Configuration](#binding-redirect-configuration)
- [Aggregate NuGet packages details](#aggregate-nuget-packages-details)
- [Top API Migration Challenges](#top-api-migration-challenges)
  - [Technologies and Features](#technologies-and-features)
  - [Most Frequent API Issues](#most-frequent-api-issues)
- [Projects Relationship Graph](#projects-relationship-graph)
- [Project Details](#project-details)

  - [OpenTrader-Windows.csproj](#opentrader-windowscsproj)


## Executive Summary

### Highlevel Metrics

| Metric | Count | Status |
| :--- | :---: | :--- |
| Total Projects | 1 | All require upgrade |
| Total NuGet Packages | 0 | All compatible |
| Total Code Files | 172 |  |
| Total Code Files with Incidents | 90 |  |
| Total Lines of Code | 29841 |  |
| Total Number of Issues | 6025 |  |
| Estimated LOC to modify | 6018+ | at least 20.2% of codebase |

### Projects Compatibility

| Project | Target Framework | Difficulty | Package Issues | API Issues | Binding Issues | Est. LOC Impact | Description |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| [OpenTrader-Windows.csproj](#opentrader-windowscsproj) | net5.0-windows | 🟡 Medium | 6 | 6018 | 0 | 6018+ | Wpf, Sdk Style = True |

### Package Compatibility

| Status | Count | Percentage |
| :--- | :---: | :---: |
| ✅ Compatible | 0 | 0.0% |
| ⚠️ Incompatible | 0 | 0.0% |
| 🔄 Upgrade Recommended | 0 | 0.0% |
| ***Total NuGet Packages*** | ***0*** | ***100%*** |

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 5570 | High - Require code changes |
| 🟡 Source Incompatible | 352 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 96 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 45539 |  |
| ***Total APIs Analyzed*** | ***51557*** |  |

## Aggregate NuGet packages details

| Package | Current Version | Suggested Version | Projects | Description |
| :--- | :---: | :---: | :--- | :--- |

## Top API Migration Challenges

### Technologies and Features

| Technology | Issues | Percentage | Migration Path |
| :--- | :---: | :---: | :--- |
| WPF (Windows Presentation Foundation) | 3912 | 65.0% | WPF APIs for building Windows desktop applications with XAML-based UI that are available in .NET on Windows. WPF provides rich desktop UI capabilities with data binding and styling. Enable Windows Desktop support: Option 1 (Recommended): Target net9.0-windows; Option 2: Add <UseWindowsDesktop>true</UseWindowsDesktop>. |
| GDI+ / System.Drawing | 316 | 5.3% | System.Drawing APIs for 2D graphics, imaging, and printing that are available via NuGet package System.Drawing.Common. Note: Not recommended for server scenarios due to Windows dependencies; consider cross-platform alternatives like SkiaSharp or ImageSharp for new code. |
| CodeDom & Dynamic Code Generation | 9 | 0.1% | Runtime code generation, compilation, and scripting APIs including CodeDom and JScript that have limited support in .NET Core/.NET. These were used for dynamic code generation but are largely obsolete. Consider Roslyn APIs for code generation or alternative scripting solutions. |
| Windows Forms | 7 | 0.1% | Windows Forms APIs for building Windows desktop applications with traditional Forms-based UI that are available in .NET on Windows. Enable Windows Desktop support: Option 1 (Recommended): Target net9.0-windows; Option 2: Add <UseWindowsDesktop>true</UseWindowsDesktop>; Option 3 (Legacy): Use Microsoft.NET.Sdk.WindowsDesktop SDK. |
| Legacy Configuration System | 2 | 0.0% | Legacy XML-based configuration system (app.config/web.config) that has been replaced by a more flexible configuration model in .NET Core. The old system was rigid and XML-based. Migrate to Microsoft.Extensions.Configuration with JSON/environment variables; use System.Configuration.ConfigurationManager NuGet package as interim bridge if needed. |

### Most Frequent API Issues

| API | Count | Percentage | Category |
| :--- | :---: | :---: | :--- |
| T:System.Windows.RoutedEventHandler | 264 | 4.4% | Binary Incompatible |
| T:System.Windows.Controls.Canvas | 179 | 3.0% | Binary Incompatible |
| T:System.Windows.Controls.TextBox | 161 | 2.7% | Binary Incompatible |
| T:System.Windows.Point | 131 | 2.2% | Binary Incompatible |
| T:System.Windows.Controls.Button | 112 | 1.9% | Binary Incompatible |
| T:System.Windows.Visibility | 91 | 1.5% | Binary Incompatible |
| T:System.Windows.RoutedEventArgs | 88 | 1.5% | Binary Incompatible |
| P:System.Windows.Controls.TextBox.Text | 86 | 1.4% | Binary Incompatible |
| M:System.Windows.Point.#ctor(System.Double,System.Double) | 82 | 1.4% | Binary Incompatible |
| T:System.Windows.Controls.ItemCollection | 77 | 1.3% | Binary Incompatible |
| P:System.Windows.Controls.ItemsControl.Items | 77 | 1.3% | Binary Incompatible |
| T:System.Windows.Media.SolidColorBrush | 76 | 1.3% | Binary Incompatible |
| T:System.Windows.Controls.UIElementCollection | 75 | 1.2% | Binary Incompatible |
| T:System.Windows.Media.Color | 71 | 1.2% | Binary Incompatible |
| E:System.Windows.Controls.Primitives.ButtonBase.Click | 64 | 1.1% | Binary Incompatible |
| P:System.Windows.Controls.Panel.Children | 63 | 1.0% | Binary Incompatible |
| T:System.Windows.Controls.ContextMenu | 63 | 1.0% | Binary Incompatible |
| E:System.Windows.Controls.MenuItem.Click | 63 | 1.0% | Binary Incompatible |
| M:System.Windows.Controls.UIElementCollection.Add(System.Windows.UIElement) | 61 | 1.0% | Binary Incompatible |
| T:System.Windows.Controls.DataGrid | 59 | 1.0% | Binary Incompatible |
| T:System.Windows.Controls.Image | 55 | 0.9% | Binary Incompatible |
| T:System.Uri | 54 | 0.9% | Behavioral Change |
| M:System.Windows.Controls.ItemCollection.Add(System.Object) | 54 | 0.9% | Binary Incompatible |
| P:System.Windows.FrameworkElement.Tag | 50 | 0.8% | Binary Incompatible |
| T:System.Windows.Controls.Label | 49 | 0.8% | Binary Incompatible |
| T:System.Windows.Media.Imaging.BitmapImage | 47 | 0.8% | Binary Incompatible |
| T:System.Windows.Media.Brush | 45 | 0.7% | Binary Incompatible |
| P:System.Windows.Controls.HeaderedItemsControl.Header | 43 | 0.7% | Binary Incompatible |
| T:System.Windows.Controls.MenuItem | 41 | 0.7% | Binary Incompatible |
| M:System.Windows.Controls.MenuItem.#ctor | 41 | 0.7% | Binary Incompatible |
| M:System.Windows.Media.SolidColorBrush.#ctor(System.Windows.Media.Color) | 40 | 0.7% | Binary Incompatible |
| T:System.Windows.Thickness | 38 | 0.6% | Binary Incompatible |
| T:System.Windows.Media.Brushes | 36 | 0.6% | Binary Incompatible |
| T:System.Windows.Media.DrawingContext | 35 | 0.6% | Binary Incompatible |
| T:System.Windows.Media.ImageSource | 34 | 0.6% | Binary Incompatible |
| P:System.Windows.Controls.ContentControl.Content | 33 | 0.5% | Binary Incompatible |
| P:System.Windows.Controls.Image.Source | 33 | 0.5% | Binary Incompatible |
| T:System.Windows.MessageBoxResult | 33 | 0.5% | Binary Incompatible |
| T:System.Windows.Application | 32 | 0.5% | Binary Incompatible |
| T:System.Drawing.Bitmap | 32 | 0.5% | Source Incompatible |
| M:System.Windows.Window.#ctor | 32 | 0.5% | Binary Incompatible |
| T:System.Windows.MessageBox | 31 | 0.5% | Binary Incompatible |
| T:System.Drawing.Font | 30 | 0.5% | Source Incompatible |
| M:System.Uri.#ctor(System.String,System.UriKind) | 29 | 0.5% | Behavioral Change |
| P:System.Windows.FrameworkElement.Width | 29 | 0.5% | Binary Incompatible |
| P:System.Windows.UIElement.Visibility | 29 | 0.5% | Binary Incompatible |
| M:System.Windows.Application.LoadComponent(System.Object,System.Uri) | 28 | 0.5% | Binary Incompatible |
| M:System.Windows.Controls.UserControl.#ctor | 28 | 0.5% | Binary Incompatible |
| T:System.Windows.Markup.IComponentConnector | 28 | 0.5% | Binary Incompatible |
| T:System.Windows.FlowDirection | 28 | 0.5% | Binary Incompatible |

## Projects Relationship Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart LR
    P1["<b>📦&nbsp;OpenTrader-Windows.csproj</b><br/><small>net5.0-windows</small>"]
    click P1 "#opentrader-windowscsproj"

```

## Project Details

<a id="opentrader-windowscsproj"></a>
### OpenTrader-Windows.csproj

#### Project Info

- **Current Target Framework:** net5.0-windows
- **Proposed Target Framework:** net10.0-windows
- **SDK-style**: True
- **Project Kind:** Wpf
- **Dependencies**: 0
- **Dependants**: 0
- **Number of Files**: 213
- **Number of Files with Incidents**: 90
- **Lines of Code**: 29841
- **Estimated LOC to modify**: 6018+ (at least 20.2% of the project)

#### Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph current["OpenTrader-Windows.csproj"]
        MAIN["<b>📦&nbsp;OpenTrader-Windows.csproj</b><br/><small>net5.0-windows</small>"]
        click MAIN "#opentrader-windowscsproj"
    end

```

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 5570 | High - Require code changes |
| 🟡 Source Incompatible | 352 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 96 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 45539 |  |
| ***Total APIs Analyzed*** | ***51557*** |  |

#### Project Technologies and Features

| Technology | Issues | Percentage | Migration Path |
| :--- | :---: | :---: | :--- |
| Legacy Configuration System | 2 | 0.0% | Legacy XML-based configuration system (app.config/web.config) that has been replaced by a more flexible configuration model in .NET Core. The old system was rigid and XML-based. Migrate to Microsoft.Extensions.Configuration with JSON/environment variables; use System.Configuration.ConfigurationManager NuGet package as interim bridge if needed. |
| Windows Forms | 7 | 0.1% | Windows Forms APIs for building Windows desktop applications with traditional Forms-based UI that are available in .NET on Windows. Enable Windows Desktop support: Option 1 (Recommended): Target net9.0-windows; Option 2: Add <UseWindowsDesktop>true</UseWindowsDesktop>; Option 3 (Legacy): Use Microsoft.NET.Sdk.WindowsDesktop SDK. |
| GDI+ / System.Drawing | 316 | 5.3% | System.Drawing APIs for 2D graphics, imaging, and printing that are available via NuGet package System.Drawing.Common. Note: Not recommended for server scenarios due to Windows dependencies; consider cross-platform alternatives like SkiaSharp or ImageSharp for new code. |
| CodeDom & Dynamic Code Generation | 9 | 0.1% | Runtime code generation, compilation, and scripting APIs including CodeDom and JScript that have limited support in .NET Core/.NET. These were used for dynamic code generation but are largely obsolete. Consider Roslyn APIs for code generation or alternative scripting solutions. |
| WPF (Windows Presentation Foundation) | 3912 | 65.0% | WPF APIs for building Windows desktop applications with XAML-based UI that are available in .NET on Windows. WPF provides rich desktop UI capabilities with data binding and styling. Enable Windows Desktop support: Option 1 (Recommended): Target net9.0-windows; Option 2: Add <UseWindowsDesktop>true</UseWindowsDesktop>. |

