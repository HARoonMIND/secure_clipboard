# Publishing to the Microsoft Store

The Store only accepts **MSIX packages**, so the flow is:
Partner Center account → reserve app name → package as MSIX → submit.

## 1. Create a Partner Center account

1. Go to <https://partner.microsoft.com/dashboard> and register.
   - Individual account: ~$19 one-time fee
   - Company account: ~$99
2. Verify your identity (email/ID — takes a day or two for individuals).

## 2. Reserve your app name

1. Partner Center → **Apps and games** → **New product** → **MSIX or PWA app**.
2. Reserve the name `Secure Clipboard` (if taken, pick another).
3. Open **Product management → Product identity** and copy:
   - `Package/Identity/Name`
   - `Package/Identity/Publisher`
   - `Package/Properties/PublisherDisplayName`

You'll need these for the package manifest in step 3.

## 3. Package the app as MSIX

### Option A — Visual Studio packaging project (recommended, GUI)

Requires **Visual Studio 2022** (Community is free) with the
".NET desktop development" + "Windows application packaging" workloads.

1. Open the solution in VS, right-click → **Add → New Project** →
   **Windows Application Packaging Project**.
2. In the packaging project: **Dependencies → Add reference** →
   select `SecureClipboard`.
3. Open `Package.appxmanifest` and set:
   - **Identity name / Publisher**: paste the values from Partner Center
   - **Display name**: Secure Clipboard
   - **Logo**: provide tile icons (150×150 etc. — VS can generate them
     from one PNG via the manifest editor)
   - **Capabilities**: none needed beyond `runFullTrust` (desktop bridge),
     which the packaging project adds automatically.
4. Right-click the packaging project → **Publish → Create App Packages**
   → choose **Microsoft Store** and sign in with the Partner Center
   account. VS associates the identity and builds `SecureClipboard.msixupload`.

### Option B — Command line

1. Create an `AppxManifest.xml` with the identity values from Partner
   Center and `<Capability Name="runFullTrust"/>`.
2. Build the payload: `dotnet publish -c Release -r win-x64 --self-contained true`
3. Pack with `makeappx pack` and sign with `signtool` (test cert for
   sideloading; the Store re-signs on ingestion anyway).
4. Zip the `.msix` as your upload or use the MSIX Packaging Tool GUI.

## 4. Create the Store submission

In Partner Center, on your app:

1. **Packages** → upload the `.msixupload` / `.msix`.
2. **Store listings** (per language):
   - Description — reuse the feature list from `docs/index.html` / README
   - **Screenshots** — required, use `docs/images/*.png` (min. 1366×768 —
     take full-size captures of the popup in both themes)
   - App icon/logo images
3. **Properties**: category "Utilities & tools", age rating questionnaire,
   privacy policy URL (the app collects no data — a short statement saying
   "all data is stored locally" on your GitHub Pages site is enough).
4. **Pricing**: Free (or set a price — individual accounts can publish paid apps).
5. **Submission options**: leave default; add notes for testers, e.g.
   "Global hotkey Ctrl+Alt+V opens the popup; secrets use Windows Hello."

## 5. Certification

- Review usually takes 1–3 business days.
- Common snags: missing privacy policy URL, screenshots that don't show
  the real UI, or a name that clashes. Fix and resubmit.
- After approval the app goes live at
  `https://apps.microsoft.com/detail/<StoreId>` — put that link in the
  download button on `docs/index.html` (alongside the direct .exe link).

## Notes specific to this app

- The exe is **unsigned** right now — fine for the Store (they sign it),
  but the standalone download will show a SmartScreen warning for users.
  To kill that warning you need an **EV or OV code-signing certificate**
  (~$200–400/yr) and `signtool sign /a SecureClipboard.exe`.
- Windows Hello, clipboard monitoring and global hotkeys all work inside
  MSIX (`runFullTrust`); no code changes needed.
- "Run at startup" via the registry Run key works in MSIX too, but the
  packaged equivalent (StartupTask) is cleaner — optional improvement.
