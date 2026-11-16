# Publishing to the Microsoft Store

The Store only accepts **MSIX packages**, so the flow is:
Partner Center account → reserve app name → package as MSIX → submit.

## 1. Create a Partner Center account — FREE

Since September 2025, registration is **completely free** for individual
developers (and company accounts) in ~200 markets — the old $19/$99 fees
are gone and no credit card is needed.

1. Go to <https://storedeveloper.microsoft.com> (start here — this is the
   free onboarding flow) and click **Get started for free**.
2. Select **Individual developer**, sign in with your Microsoft account.
3. Verify identity with a government-issued ID + selfie — takes minutes,
   then you're dropped straight into Partner Center.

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

### Option B — Command line (already set up in this repo)

`Package.appxmanifest`, `Images\` tiles and `pack_msix.ps1` are ready.

1. Fill the 3 identity placeholders in `Package.appxmanifest`
   (`YOUR-PACKAGE-ID-NAME`, `CN=YOUR-PUBLISHER-ID`,
   `YOUR-PUBLISHER-DISPLAY-NAME`) with the values from Partner Center.
2. Run:

   ```powershell
   powershell -ExecutionPolicy Bypass -File pack_msix.ps1
   ```

   It publishes the self-contained payload, injects the manifest +
   images and produces `SecureClipboard.msix` (unsigned is fine — the
   Store signs it on ingestion).
3. Upload `SecureClipboard.msix` in your Partner Center submission.

Optional sideload test before uploading: create a test cert whose
subject matches the manifest Publisher, sign with
`signtool sign /fd SHA256 /a /f testcert.pfx /p <pw> SecureClipboard.msix`,
install the cert to *LocalMachine\TrustedPeople*, then double-click the
.msix.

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

- **Signing is free through the Store**: when you submit an MSIX,
  Microsoft re-signs it automatically after certification — no
  certificate to buy, and Store installs show **no SmartScreen warning**.
- The standalone `SecureClipboard.exe` (direct download) is unsigned, so
  SmartScreen warns until reputation builds. Free/cheap fixes:
  - **SignPath Foundation** — free code signing for eligible open-source
    projects (needs CI-integrated builds, e.g. GitHub Actions; they look
    for projects with some community traction).
  - **Azure Artifact Signing** — ~$9.99/month (individuals: US & Canada
    only; orgs also EU/UK).
  - **Certum open-source cert** — low-cost option issued to
    "Open Source Developer".
  - Or just let SmartScreen reputation build naturally — free, but the
    warning fades only after enough installs.
  - Note: EV certificates no longer bypass SmartScreen since 2024 — an
    expensive EV cert buys nothing extra.
- Windows Hello, clipboard monitoring and global hotkeys all work inside
  MSIX (`runFullTrust`); no code changes needed.
- "Run at startup" via the registry Run key works in MSIX too, but the
  packaged equivalent (StartupTask) is cleaner — optional improvement.
