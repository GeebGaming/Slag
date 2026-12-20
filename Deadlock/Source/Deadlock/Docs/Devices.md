# Browser acceptance log

Use the same hosted player on every device. Record the URL, build revision, browser version, device, duration, FPS, and any console errors. Clear only a disposable test site's data when checking the first run.

| Check | Desktop Chrome | Android Chrome | iPhone Safari |
| --- | --- | --- | --- |
| Loading screen and retry paths with synthetic loader | Chromium desktop emulation passed | Chromium touch emulation only | Untested |
| Production Web player starts without download | Pending | Pending | Pending |
| Steering, acceleration, reverse and brake | Pending | Pending | Pending |
| Boost and fire simultaneously while steering | Pending | Pending | Pending |
| Mouse aiming or assisted touch targeting around cover | Pending | Pending | Pending |
| Pause, focus loss, orientation and re-entry | Pending | Pending | Pending |
| Win and lose solo and team rounds | Pending | Pending | Pending |
| Apply one perk, repair and advance | Pending | Pending | Pending |
| Boss warning, rear damage and final results | Pending | Pending | Pending |
| New run resets equipment and saves unlocks across reload | Pending | Pending | Pending |
| Sound starts after interaction, settings persist | Pending | Pending | Pending |
| Frame rates in an eight-car round and after three restarts | Pending | Pending | Pending |

Use a landscape phone and check that browser controls, cutouts and home indicators do not cover the action buttons. On a touch laptop pause to switch between touch and PC input. Verify that leaving and returning to the tab clears all held controls. Confirm the target host accepts the build inside its embed and that audio and local storage work there. Private browsing, cleared storage or changed site origin can reset a profile.

Browser checks here cover loading and error UI in headless Chromium using a controlled loader. They do not demonstrate that a Unity Web player is playable on desktop or mobile.
