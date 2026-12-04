# Reproducible usability fixes

Author: Jacob Fonseca
Task: HF-85
Status: Initial code review fix. Classroom feedback is still pending.

## Polling setting was ignored

Observed in code: App reads settings.txt and passes pollingSeconds into MainWindow.Start, but MainWindow constructed its timer with a fixed one second interval. Operators could change the setting without the display following it.

Change: The timer now uses the supplied polling interval. Start rejects invalid values before adding devices or subscriptions. The existing range of 0.2 to 2 seconds is unchanged.

Windows check still needed: Run a disposable app copy using 0.5 seconds, then 2 seconds. Observe real updates and corresponding saved timestamps. Confirm a tab switch does not start a second timer. Restore the test file afterwards.

## Remaining usability testing

No classroom observations have been invented. Use HF-71 for the five tasks. Add actual participant issues and fixes here after HF-83 and HF-84. This PR is not evidence that the final feedback round or HF-85 acceptance is complete.
