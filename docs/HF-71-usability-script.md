# HydroFlow usability test script

Author: Jacob Fonseca
Task: HF-71
Status: Ready for team review. No participant tests have been run or recorded here.

## Purpose and method

Check whether a new operator can find readings, understand alerts, use controls and find saved events. Use a moderated classroom test with five tasks. Ask the participant to think aloud. Give the goal, not the button sequence. Do not explain the screen before they try it. Record help when it is needed.

This follows Module 3, Usability Planning and Testing: purpose, traceability, prerequisites, steps, input data and expected results. Traceability below uses the supplied system requirements and the team's user stories. Confirm detailed Jira acceptance criteria before classroom testing.

## Setup

Record the app commit, screen size, Windows scaling, participant code and date. Use a simulation only, with all seven sensors and five actuators registered. Use a test database and keep other participants' results separate. Confirm logging is available and the selected build includes LED colour and intensity controls before tasks 3 and 4. Do not edit production data or delete an existing database.

The facilitator should prepare a repeatable water temperature sequence with a normal value of 20 degrees C, an alarm value of 28 degrees C, then a return to 20 degrees C. Use the team's scenario controls if available. Otherwise prepare a disposable test copy of the sample file before launching, and note that method. Do not change files during a participant task.

Read aloud: "We are testing the app, not you. Please say what you are looking for and what you expect to happen. You can stop at any time."

## Task 1: Find a reading and its status

Participant goal: "Find the current water temperature and light reading. Tell me their units, their status and whether the readings are updating."

Traceability: REQ-SYS-020, REQ-SYS-030; dashboard and lighting stories.

Starting conditions: Dashboard is open and receiving sample readings. No control action is required.

Facilitator steps: Start timing when the goal is read. Observe how the participant finds Water and Lighting. Ask what the status colours mean after they answer.

Expected result: Participant identifies WT-01 in degrees C and PAR-01 in lux, reads the displayed status and finds last-updated information without changing a device. Do not expect a fixed reading from a looping data file.

Record: Time, wrong destinations, confusion between lux and LED percent, help given and whether text explains status without relying only on colour.

## Task 2: Handle an alarm

Participant goal: "A water temperature alert has appeared. Find which device needs attention. When the reading returns to normal, explain whether anything still needs acknowledgement, then acknowledge that event."

Traceability: REQ-SYS-020, REQ-SYS-060; water temperature and alarm acknowledgement stories.

Starting conditions: The prepared sequence produces 28 degrees C, then returns to 20 degrees C. The matching event is not already acknowledged.

Facilitator steps: Observe the participant checking the reading, current status and retained alarm. Do not tell them where Acknowledge is. Record whether the event clears before acknowledgement.

Expected result: Participant distinguishes current Normal status from an event waiting for acknowledgement. Acknowledge dismisses that event and produces one logged acknowledgement command. Acknowledgement does not change the sensor or its thresholds.

Record: Time, explanation of current versus retained alerts, accidental clicks and whether alarm controls remain reachable.

## Task 3: Change the light settings

Participant goal: "Set the LED light to White at 60 percent and turn it on. Tell me how you know the change worked."

Traceability: REQ-SYS-040, REQ-SYS-050, REQ-SYS-060; US-2, HF-7, HF-103.

Starting conditions: LED controls are included in this build. LED is off and Green. PAR continues to read its own sample data.

Input data: White, 60 percent, ON.

Expected result: Current LED colour is White, requested intensity is 60 percent and state is ON. Feedback distinguishes the requested setting from simulated feedback. PAR lux is not presented as a guaranteed consequence of the command. Each submitted action appears once in history.

Record: Time, confidence in feedback, confusion between ON state and alert status, and whether settings are clearly labelled.

## Task 4: Recover from an invalid setting

Participant goal: "Try an LED intensity of 120 percent. Then correct it to 50 percent."

Traceability: REQ-SYS-040, REQ-SYS-050; lighting validation and error tolerance.

Starting conditions: Task 3 is complete. The participant can enter a setting or use a control that prevents invalid input.

Input data: 120, then 50 percent.

Expected result: Out-of-range input is prevented or rejected with a clear explanation. No invalid command is applied or logged as successful. The last valid state remains until 50 percent is submitted. The participant can recover without restarting.

Record: Whether prevention or validation occurred, message clarity, help given and final setting.

## Task 5: Find a saved event

Participant goal: "Find your recent light command in event history. Show only commands, refresh the list, then show only alarms. Close and reopen the app and find an earlier event."

Traceability: REQ-SYS-060, REQ-SYS-070; HF-104 and persistence.

Starting conditions: A test database contains the participant's recent actions plus at least one alarm. Record an earlier row before closing.

Expected result: Commands excludes alarms; Alarms excludes commands. Refresh retains the chosen filter. The newest 50 limit applies to matching events. Date and time are readable. Earlier rows remain after restart. The default All option includes alarms and commands, not the high-volume telemetry readings.

Record: Time, filter misunderstandings, whether dates distinguish days and whether the earlier row was found after restart.

## Observation sheet

Do not fill this from automated test results. Use one row per participant and task.

| Participant | Task | Completed without help / with help / not completed | Seconds | Errors | Help given | Participant words | Issue and severity |
| --- | --- | --- | --- | --- | --- | --- | --- |
| | | | | | | | |

Suggested severity: blocks the task, makes the task difficult, or minor presentation issue. These are facilitator labels, not measured scores.

After each task ask: "How easy was that from 1, very difficult, to 5, very easy?" Then ask: "What was unclear?"

Finish with: "What would you change first?" Record the answer without rewriting it. Send observations to Afsana for HF-84 and the summary report. HF-85 fixes must cite an observed problem or a reproducible check. The team and instructor review under HF-77 is still required.
