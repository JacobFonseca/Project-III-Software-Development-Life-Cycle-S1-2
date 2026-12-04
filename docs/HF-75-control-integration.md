# Control integration

Author: Jacob Fonseca
Task: HF-75

All five actuator controls use the shared ActuatorControlService and CommandInvoker. The Controls tab contains one panel instance. It shows current power, requested setting and unit. LED colour and intensity controls are part of HF-103 and HF-7. PAR readings remain separate from LED settings.

A successful command produces one Command packet; rejected settings must not produce a successful command. OFF remains available when the LED intensity text is invalid. Command messages remain visible during normal telemetry refresh. Device buttons have explicit accessibility names.

Kadeema still owns HF-78 integration requirements, HF-109 layout and feedback acceptance, and the pH and EC dosing settings in HF-10 and HF-12. This card does not implement their dosing algorithms or assume undocumented pump ranges.

Before merge, check all five ON and OFF buttons with a normal mouse and keyboard. Check the manual fan override, automatic refill, LED colour and intensity, and confirm each action appears once in history. Record the tested commit. These live checks have not been performed in the GitHub workspace.
