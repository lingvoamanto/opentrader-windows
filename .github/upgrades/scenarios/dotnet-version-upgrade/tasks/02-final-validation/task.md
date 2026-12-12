# 02-final-validation: Validate the upgraded solution and runtime-sensitive changes

Run full solution validation after the atomic upgrade, including a clean restore/build and the available automated tests. Review remaining behavioral-change findings, especially URI behavior, graphics/image handling, WPF bindings, configuration, and dynamic compilation, and document any non-blocking follow-up if runtime validation cannot cover it.

**Done when**: The full solution build is warning-free, all available tests pass, and remaining deferred risks are explicitly documented in task progress details.
