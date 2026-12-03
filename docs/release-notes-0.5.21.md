# Scribe 0.5.21

Scribe 0.5.21 is a small Windows patch for one bug: Scribe could turn a monitor back on about 30 seconds after it was turned off by hand. Existing settings, dictionary, word packs, snippets and history carry over. The database schema remains at `user_version` 7.

## Display and power

- Stop the shortcut watchdog from turning the display back on (issue #91). Scribe checks every 30 seconds that Windows still passes it the keyboard, by sending itself a key that does nothing. Windows treats that key as activity and lights a dark display for it. Scribe already stayed quiet once the PC had been idle for 30 seconds, but turning a monitor off with a shortcut or a tool such as `nircmd monitor off` is itself recent activity, so one more check went out and woke the display. Scribe now follows Windows' own display on and off notification and sends nothing while the display is off. Checking resumes when the display comes back on.
- If Windows cannot report the display state, Scribe keeps its earlier behavior and logs a warning.

## Validation

- The unit tests cover the new rule and the display notification's values, and a hook test on the CI runners confirms that no check is sent while the display is reported off.
- On a development PC, Windows delivered the display notification and reported the display on. A monitor staying off after `nircmd monitor off` with Scribe running was not observed directly before release.
