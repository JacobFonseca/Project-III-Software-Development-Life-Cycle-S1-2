# Dark dashboard review

Author: Jacob Fonseca
Task: HF-111

The chosen design uses charcoal screens, grouped panels, green accents and clear status text. Theme.xaml contains the shared styles. Warning and Alarm retain separate amber and red colours. OFF is a neutral power state, not an alarm.

Dashboard, Controls and Event history use the same theme. Dropdowns and selected table cells are styled as well. Keyboard focus is outlined and the window has a minimum usable size. Alarm handling remains in Afsana's existing UserControl.

Before merging, run the app on Windows at 100 and 125 percent scaling. Resize to 900 by 650 and maximize. Confirm no controls are cut off, dropdowns and text are readable, and every tab and action can be reached by keyboard. Check both empty history and a full 50-row result. Use the five tasks in HF-71 with new users.

This is an implemented design awaiting live visual review, not evidence that a classroom UX test has happened. Threshold tooltips remain Evangeline's HF-110 work. No threshold numbers were copied into the visual theme.
