# Upgrade Options — OpenTrader-Windows

Assessment: 1 SDK-style WPF project, net5.0-windows → net10.0-windows, with 5,570 binary and 352 source API compatibility findings.

## Strategy

### Upgrade Strategy
A single-project upgrade has no dependency tiers, so an atomic pass avoids unnecessary staging overhead.

| Value | Description |
|-------|-------------|
| **All-at-Once** (selected) | Upgrade the project in one atomic pass, then validate the full solution. |
| Top-Down | Upgrade entry-point applications first and temporarily multi-target shared libraries. |

## Compatibility

### Unsupported API Handling
The assessment identifies binary and source incompatible APIs, including WPF, System.Drawing, and CodeDom usage.

| Value | Description |
|-------|-------------|
| **Fix Inline** (selected) | Resolve API changes in the upgrade task, including complex changes, leaving no deferred stubs. |
| Defer Complex Changes | Apply simple replacements immediately and create stubs plus follow-up work for complex changes. |
