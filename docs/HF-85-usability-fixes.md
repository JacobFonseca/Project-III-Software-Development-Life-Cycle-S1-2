# Reproducible usability fixes

Author: Jacob Fonseca
Task: HF-85
Status: Initial code review fix. Classroom feedback is still pending.

## Polling setting was ignored

Observed in code: App reads settings.txt and passes pollingSeconds into MainWindow.Start, but MainWindow constructed its timer with a fixed one second interval. Operators could change the setting without the display following it.

Change: The timer now uses the supplied polling interval. Start rejects invalid values before adding devices or subscriptions. The existing range of 0.2 to 2 seconds is unchanged.

Windows check still needed: Run a disposable app copy using 0.5 seconds, then 2 seconds. Observe real updates and corresponding saved timestamps. Confirm a tab switch does not start a second timer. Restore the test file afterwards.

## Windows rendering review

A Windows runner rendered the initial screens. The header action stretched vertically, the device table competed with the tiles for height, and the control button margins were taller than the table rows.

The header is now compact. Live sensor cards use the available dashboard height, with all 12 devices retained in an expandable detail table and the five actuator controls on their own tab. Control rows have enough height for the buttons. These are renderer observations, not participant feedback.

## Remaining usability testing

No classroom observations have been invented. Use HF-71 for the five tasks. Add actual participant issues and fixes here after HF-83 and HF-84. This PR is not evidence that the final feedback round or HF-85 acceptance is complete.

## Requested reference layout

Jacob requested the compact dark overview from the design image. The overview now has four module panels, a power control rail and an event history preview. Trends remain available inside each module. The same control and history instances move into the full tabs, preserving LED input and history filter state without adding subscriptions. At narrow widths the controls stack below the module panels. The full 12-device detail table is on the Controls tab.
