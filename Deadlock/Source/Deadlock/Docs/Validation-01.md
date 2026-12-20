# Validation record · 20 December 2026

**Open** · Unity import and full project compilation could not run. The Editor stopped before invoking the validation method.

| Evidence | Result |
| --- | --- |
| Editor and Web Build Support downloads | Both matched the integrity values in Unity's release manifest. The Editor reported 6000.3.31f1. |
| Static asset and package checks | Passed. See the command output below. |
| FoundationCheck.cs | The Editor's Roslyn compiler produced a DLL with warnings treated as errors. It used Unity 6000.3.31f1 assemblies. |
| Validator failure cases | Six deliberate faults in a temporary copy were rejected. The tests covered scene order, a dangling scene ID, the Web preset, input backend, a collision mask and the default font. |
| Linux launcher | The launcher rejected a missing executable, an empty successful process with a stale result file and a failed process. It also propagated the real Editor failure. |
| Windows and macOS launchers | Windows command file and macOS path untested on those systems. |
| Unity batch mode | Exit 199 on Linux. Repeated with an absolute path and with the bundled licensing client started separately. The license utility reported no local licenses. |
| Package Manager, Editor scene loading and complete compile | Pending. No pass marker was produced. |
| Web build, desktop play and physical touch tests | Pending. These are separate from the independent checks used to continue development. |

## Independent source checks

```text
PASS  89 unique asset and folder identifiers
PASS  3 linked scenes, camera and light, internal references and build order
PASS  Web preset, URP pipeline, renderer, image scale and HDR
PASS  Input System, UI pointer bindings for mouse and touch, TMP and font references
PASS  32 layer slots and all 1,024 collision matrix entries
PASS  Web extension and 14 direct package versions
PASS  External asset identifiers matched to project or package metadata
PASS  FoundationCheck.cs compiled with Unity Roslyn against Editor modules
Source checks complete. Unity import and runtime validation are separate.
```
