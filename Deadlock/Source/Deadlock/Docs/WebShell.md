# Web template check · Prompt 02

The selected Web template is `PROJECT:Deadlock`. The canvas fills its containing viewport and caps pixel ratio at 1.25 for touch devices and 1.5 elsewhere. The loader takes its paths from the Unity Web build. The splash disappears and focus moves to the game canvas when the loader resolves.

## Tests performed

On 20 December 2026, a Playwright script ran the template in headless Chromium with Unity macros expanded to test values and a synthetic JS loader. Each viewport used a simulated device pixel ratio of 3.

| Viewport | Input | Result |
| --- | --- | --- |
| 1366 × 768 | Mouse | Pass |
| 844 × 390 | Emulated touch | Pass |
| 568 × 320 | Emulated touch | Pass |
| 390 × 844 | Emulated touch | Pass |

Each test checked progress display, the device pixel ratio cap, canvas dimensions before and after swapping viewport dimensions, suppression of the canvas context menu, automatic canvas focus, failed WebGL initialization, a missing loader, visibility of the retry button, and successful retry by click or tap.

## Remaining checks

Unity template preprocessing, loading the exported player and gameplay are unverified. Repeat the checks with the real build over HTTP or HTTPS in desktop Chrome, on an Android phone in Chrome and on an iPhone in Safari. Confirm the test scene responds to mouse and touch, the canvas resizes when rotated, controls clear on focus loss and the frame rate remains readable. The emulated tests do not establish mobile hardware compatibility.
