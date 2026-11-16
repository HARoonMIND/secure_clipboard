# Privacy Policy — Secure Clipboard

**Last updated: November 16, 2026**

**Secure Clipboard collects zero personal data. Nothing leaves your computer.**

## What the app does with your data

Secure Clipboard is a local clipboard manager. It records text and images you
copy so you can paste them later, and lets you lock sensitive items into an
encrypted "Secure" section.

- All clipboard history is stored **only on your device**, in
  `%LOCALAPPDATA%\SecureClipboard`.
- Items marked "Locked" are encrypted with **Windows DPAPI**, tied to your
  Windows user account.
- Unlocking a secret uses **Windows Hello** (PIN, fingerprint, or face).
  Verification is performed entirely by Windows — the app never sees or
  stores your PIN or biometric data.

## What the app does NOT do

- No accounts, no sign-in, no registration.
- No telemetry, analytics, or crash reporting.
- No network connections — the app does not send any data to the internet.
- No advertising, tracking, or third-party SDKs.
- No clipboard data is synced, backed up, or shared with anyone.

## Deleting your data

Press **Clear** in the app to delete unpinned history instantly. To remove
everything, uninstall the app and delete `%LOCALAPPDATA%\SecureClipboard`.
Nothing is stored in the cloud, so deleting the local folder removes all
data completely.

## Permissions used

- **Clipboard** — to record the text/images you copy.
- **Windows Hello** — to verify your identity before revealing or pasting
  locked items.
- **Start at login** (optional) — registered in your user registry hive;
  can be turned off in Settings.

## Contact

Open an issue on the GitHub repository.
