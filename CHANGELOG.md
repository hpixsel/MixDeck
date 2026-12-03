# Changelog

## 0.4.0

**Clearer mixer**
- The channel × output matrix is lighter: one surface per channel row, output columns separated by thin lines under their headers, and the row lights up while hovered or focused. The whole row is the drop target for dragged apps.
- An unplugged output keeps its device's name ("XGIMI (not connected)"), says "Nothing plays here", and its column fades; the tray mixer shows the same note.
- Each output's device list offers only its own unplugged device, not every other output's. Long device names end in "…".
- App chips show their own volume when it is turned down ("40%") and warn when MixDeck couldn't capture the app.
- The tray icon's tooltip shows MixDeck's status.
- Tray mixer: output tabs share the width evenly and long names end in "…"; outputs or channels that are muted or unplugged fade.
- Removing an output, channel or profile asks first, in a dark dialog where Cancel is the default.
- New first-run welcome showing how apps, channels and outputs connect; the collector step warns not to pick real speakers.

**Keyboard and screen readers**
- Every slider, mute button and menu button can be reached with Tab and shows a focus ring. Sliders: arrows, Page Up/Down, Home/End, M to mute, 0 for 100%.
- App chips: Enter opens the app's own volume, Shift+F10 the "Move to" menu.
- Ctrl+, opens Settings; Esc closes Settings, the effects dialogs and the tray mixer, and focus goes back where it was.
- Every control has a name for Narrator ("Mute Chat on Headphones", "Music on Monitor"…).
- Phone remote: sliders work with VoiceOver/TalkBack and the keyboard, mute buttons are named, and controls are disabled while the PC can't be reached.

**Fixes**
- Hotkeys stopped working while Settings was open even when the window was hidden in the tray.
- "Shortcut taken by another app" wasn't reported while Settings was open.
- Profile trigger apps with spaces in their name ("League of Legends.exe") were split into several.
- Profile switch popups now respect the on-screen popup setting.
- The tray mixer switches to another output when its output is removed.
- A failed update check could leave an older update installable.
- The main window opens where you left it (size, position, maximised).
- Faint text has more contrast.

## 0.3.3

- **Games launched from Steam (or any other app MixDeck already captures) had no sound.** A process was skipped when one of its ancestors was being captured, assuming the ancestor's loopback tree covers it; it doesn't for processes started later. Now only helper processes of the same app are skipped (e.g. browser tabs), so a game gets its own capture and its own channel.

## 0.3.2

- **Idle CPU down from ~25% of a core to under 2%.** The device poll read every endpoint's friendly name each 1.5 s; NAudio walks the whole property store for that (~40–50 ms per device), about 500 ms of CPU per poll. Names are now cached per device id.
- Handle count stays flat instead of climbing into the thousands: the COM objects created by each poll are released promptly.
- Level meters only animate while the window or the tray mixer is visible.
- RAM in the tray: ~180 MB instead of ~280 MB.
- Fixed a rare error when a second launch arrived while MixDeck was closing.
- `MIXDECK_DEBUG=1` now also logs CPU time per poll stage.

## 0.3.1

- Level meters never extend past the slider's volume setting (the meter uses a dB scale, the slider a linear one).
- Fixed the "Switch on while running" label overlapping its text box in profile settings.
- New installs check this repository for updates by default.

## 0.3.0 — first public release

**Mixing**
- Channels × outputs: every channel has its own volume and mute on every output, plus a mute-everywhere switch.
- Apps appear as chips with their icons; drag them between channels or right-click → Move to. Click a chip for the app's own volume.
- Apps are captured individually with WASAPI process loopback from a silent collector device — no virtual audio driver.
- Outputs play in the device's native format (including 8-channel "7.1" gaming headsets), with fallback devices when one is unplugged.
- Smooth clock-drift correction between capture and output devices (no pitch shift, no dropouts).

**Sound**
- Auto-ducking: chosen channels get quieter while another one (e.g. Chat) is active.
- Per-output EQ (bass / mid / treble), AutoEQ headphone correction, hearing-protection limiter.
- Microphone channels with RNNoise noise suppression, rumble filter, noise gate, compressor and gain.

**Everyday use**
- Tray mini mixer, first-run setup wizard, global hotkeys with an on-screen popup.
- Profiles that switch on automatically while a chosen app runs.
- Guards the Windows default output; restores it on exit, with a crash watchdog as a backup.
- Warning and one-click fix for apps that play past the mixer.

**Remote**
- Phone remote via QR code, token-protected local HTTP + WebSocket API, Home Assistant and Stream Deck examples.

**Install and updates**
- Per-user installer (no admin) that installs .NET 10 if needed; in-app updates from GitHub Releases.
