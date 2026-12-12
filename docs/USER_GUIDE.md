# IntegrityGuard — User guide

**by YSAAI**

File Integrity Monitoring • Vulnerability Scanning • Guided Remediation

*Detect Changes. Find Vulnerabilities. Fix with Confidence.*

Plain-language guide for solo operators and small teams. You install IntegrityGuard and optional security tools yourself; no IT department required.

**Data location:** `%ProgramData%\IntegrityGuard\` (database, baselines, reports, scanner settings, logs).


**Find the right instructions:** [First-time setup](#first-time-setup-recommended-order) · [Scans and results](#scans-scan-results) · [Vulnerabilities](#vulnerabilities) · [Agent jobs](#agent-overnight-scans) · [Email](#choosing-an-smtp-provider-for-notifications) · [Ask yAI](#ask-yai-help-evidence-and-response-modes) · [Reports and audit](#reports-and-audit-log) · [Installation](#installation-upgrades-and-uninstall).

| What you want to do | Where to start | Where the outcome appears |
| --- | --- | --- |
| Compare one folder with its baseline and checked scanners | Monitored Folders → Scan Now → Scan Selected Folder | Scan Results for changes; Vulnerabilities for security findings |
| Compare every enabled folder with a baseline | Monitored Folders → Scan Now → Scan All Folders | Saved scan histories for the scanned folders |
| Run only security tools on current files | Vulnerabilities → Scan a folder now | New dated security record under Browse saved findings |
| Change SMTP settings | Settings → Email → Save email settings | Reloaded saved values; use Send test email separately |
| Schedule automatic work | Settings → Agent → Add job | Saved job and its View details/history |
| Recover files | Restore → choose folder/baseline | Confirmation and Recent restore operations |

---

## 1. What IntegrityGuard does

| Area | What you get |
|------|----------------|
| **File integrity** | Compare a folder to a **baseline** — see added, modified, deleted, renamed files. |
| **Restore** | Put files back from baseline copies you stored when the baseline was created. |
| **Security (optional)** | **Semgrep** (code issues), **Trivy** (library/CVEs), optional **Dependency-Check** (OWASP/NVD). |
| **Reports & audit** | HTML/PDF reports, activity log, restore history. |
| **Agent (optional)** | Windows service for scheduled overnight scans (see [AGENT.md](./AGENT.md)). |

---

## 2. First-time setup (recommended order)

1. **Get a license key** — register at https://integrityguard.ysaai.com/Register. Confirm the emailed verification link within 30 minutes, then check your inbox for the issued key. If delivery fails, contact https://integrityguard.ysaai.com/Support. Registering again can resend an existing valid key; it does not renew an expired license.
2. **Download and install** — use https://integrityguard.ysaai.com/Download, review the published release details, run setup and approve the administrator prompt. The Agent is normally included in full setup; it is optional for manual scans.
3. **Activate** — IntegrityGuard is free. Register, then open **Settings → License**, paste the complete emailed key and choose **Activate license**. Check the displayed status. Activation is saved for your Windows account. Until that key is activated, adding a folder, creating a baseline, running a scan, checking for vulnerabilities, and starting an Agent job wait. For 14 days after the key expires, those actions still start. After that, they stop until you paste a renewed key from the email-verified renewal page. Saved scans and restore stay available.
4. **Add a monitored folder** — **Monitored Folders → Add Folder → Local Folder**. Select an existing directory, review its name and exclusions, then choose **Add Folder**. FTP/GitHub import downloads files; uploading back to a server is not implemented.
5. **Choose your first check** — use **Scan for vulnerabilities** in the Folder added dialog to check current files before trusting them. This opens **Vulnerabilities → Scan a folder now**; choose installed scanners and confirm the scan. No baseline or previous integrity scan is required. For change monitoring, select **Monitored Folders → Create Baseline** after reviewing the files you intend to trust. Keep **Keep file copies for restore** enabled if you need recovery. Baseline creation records the current files; it does not establish that they are secure.
6. **Optional security scanners** — install from **Settings → Security**, then **Refresh**. Update Trivy vulnerability data. Dependency-Check also needs Java and an NVD API key. Select the intended scanners for each folder; basic integrity comparison works without them.
7. **Run a scan** — **Monitored Folders → Scan Now → Scan Selected Folder** compares the selected folder. **Scan All Folders** covers all enabled folders with baselines. Both use applicable selected optional scanners; leave them unchecked for integrity-only comparison.
8. **Review and follow up** — inspect **Scan Results** for file changes and **Vulnerabilities** for security findings. Review a fix before applying it, verify the outcome, then review resulting integrity changes before trusting a new baseline. Generate a report when needed.

More detail on scanners: [SCANNER_DISTRIBUTION.md](./SCANNER_DISTRIBUTION.md).

---

## 3. Monitored folders & baselines

- **Monitored folder** = one root path IntegrityGuard watches.
- **Baseline** = snapshot of file hashes (and optional file copies) at a point in time.
- Each monitored folder can retain multiple baselines, but only one is active at a time for that folder. Integrity scans use that active reference. **Baselines → Set Active** switches it without changing live files or deleting the previous baseline. Activate another baseline before deleting the active one.
- **Integrity scan** = compare live folder to active baseline → change list.
- Use **information icons** on add-folder and FTP/GitHub dialogs for field-level help.

**Link source profiles:** select a folder, then **Actions → Link source profiles…**. Choose saved FTP/GitHub profiles, set the FTP remote folder for this site if needed, and **Save links**. Create profiles under Settings → Sources first. **(None)** removes an association. Saving links alone does not connect, transfer, scan or create a baseline.

**Tip:** Turn on **store baseline copies** when creating a baseline if you plan to use **Restore**.

---

The **Baselines** library lists snapshots and their active reference, counts, file-copy indicator and shortened manifest hash. **Set Active** changes that folder’s future comparison reference without restoring files. **Delete** is blocked for active or referenced snapshots even if the button is enabled; it removes eligible stored snapshot data after confirmation. **Refresh** only reloads history. Create snapshots from Monitored Folders or the reviewed Scan Results flow, not from a separate Baselines creation/details dialog.

## 4. Scans & scan results

- On **Monitored Folders**, select a folder with an active baseline and choose **Scan Now → Scan Selected Folder** to compare it with that baseline.
- **Scan All Folders** scans all enabled folders with baselines. Both actions use applicable optional security scanners selected for each folder; leave scanners unchecked for integrity-only comparison.
- **Scan results** — pick a scan, filter changes, **View diff** on modified files.
- **Ask yAI** — select exactly one scan and optionally a file change, then choose Ask yAI. Context prepares automatically. Expand Review included details to read or exclude fields; press Ask in the separate window. No attach dialog is needed. For Ask about scan, the File changes list includes up to 20 changed files across the scan, independent of paging/filters, and is selected by default. Review its relative paths and uncheck it to exclude the list. Omitted files are counted. Separate folder-name/path fields are unchecked by default. S1 shows the approved historical snapshot. For a selected file, a bounded Diff excerpt loads automatically and is included by default; inspect or uncheck it under Review included details. It labels recorded scan content versus a comparison with current disk. Text may contain secrets; review before Ask. Binary/missing contents and credential/key paths remain metadata-only. A partial diff cannot establish safety; review View diff and edit/deployment history. Opening the assistant sends no question and changes no files.
- To undo changes from a *single* scan workflow, use Scan results; for broader rollback vs a baseline, use **Restore**.

---

In **Scan Results**, **Target** and the upper pager choose which integrity history to display. Select one or more scans to inspect aggregate recorded changes; **Change type** and the lower pager only filter/display the change list. Revert/Restore and yAI attachment actions require exactly one scan. **Ask about selected file** adds a bounded supported diff; **Ask about scan** includes a bounded recorded change list, not all source files.

Review icons toggle **Mark as expected** / **Needs review** without editing files. The reviewed **Create baseline** needs every loaded row reviewed, including filtered-out rows, and a completed error-free scan against the active reference; the service rechecks current evidence before trusting it. **View diff** is read-only; **Previous change** and **Next change** navigate changed blocks. Read comparison status to distinguish saved scan evidence from current-file fallback. **Revert all** affects the selected scan’s planned changes, not just the current filter/page; read its preview before confirming.

## 5. Restore

Open **Restore** from the navigation menu.

1. Choose **Monitored folder** and **Baseline**.
2. IntegrityGuard compares live disk to the baseline and lists **file changes**.
3. Use the **count chips** (Added, Modified, …) to filter the table, or the **Filter** dropdown (**Changes only** hides unchanged files).
4. **Select recommended** checks rows that have baseline copies and are safe to revert.
5. Read the action bar: **`X of Y changes selected · Z will be restored`** describes the selected restore candidates. It does not limit the separate folder-wide **Delete extras** action.
6. **Delete extras** (optional) — removes files on disk that are *not* in the baseline (e.g. newly added files). Those files are backed up before removal. Leave off unless you intend to delete extras.
7. Choose **Restore selected** for checked, restorable rows in the current change-type filter. **Restore recommended** currently uses the broader all-files restore path, including recoverable baseline files outside that selection. Read the confirmation before proceeding.
8. **Diff** — compare one selected modified/renamed/deleted/permission row to the baseline.
9. **Recent restore operations** — history at the bottom; expand if you need more rows.

Footer line **`N changes detected · M files have a baseline copy`** counts unchanged files that still have copies; it is not the same as “will restore now.”

Help in app: **information icon** next to the Restore title.

---

Restore compares the **live folder** with the selected baseline. **Restore selected** submits checked, restorable rows within the current change-type filter across its pages; checked rows hidden by another filter are excluded. **Restore recommended** currently invokes the all-files path, including recoverable baseline files outside the visible/checked subset. **Delete extras** is a separate folder-wide removal of baseline-absent files, not limited to selected paths. Review the confirmation before applying.

**Select recommended** and **Clear** only change checkbox selection. **Diff** is read-only. Restore history **View details** shows recorded outcomes/errors and does not undo an operation. Baseline copies and pre-restore backups serve different recovery purposes; neither a history row nor a file count proves every intended recovery/deletion succeeded.

## 6. Settings → Security

Three cards:

### Installed scanners

- **Run installer** / vendor links for **Semgrep**, **Trivy**, and **Dependency-Check**.
- Table: status, version, details. **Refresh** (top of Settings) after installing tools.

### Trivy vulnerability data

- **Update** runs `trivy db update` (internet required).
- **Last successful refresh** shows local date/time.

### Dependency-Check (optional)

- Needs **Java** and a free **NIST NVD API key**.
- **Request key** → NIST site; paste key → **Save key** (stored under `%ProgramData%\IntegrityGuard\Config\`, not in your project).
- **Update** runs `dependency-check --updateonly` (can take a long time; watch for **java.exe** in Task Manager).
- Green status box = last successful NVD data update on this PC.

**Semgrep** uses IntegrityGuard’s bundled rules by default, with no database update required. If you explicitly configure `auto`, Semgrep retrieves rules over the internet as part of the scan.

---

## 7. Vulnerabilities

- **Browse saved findings** shows stored results, with the summary, search, filters and finding actions. Changing this view does not start a scan.
- **Scan a folder now** lets you pick a folder, check scanners and use the button named **Scan [folder]**. It scans current files in that folder only; it does not run an integrity scan or change a baseline.
- Each scan creates a **new dated security-scan record** for the selected scanners. Previous results stay unchanged. Scanners that were not run do not establish whether their earlier findings are resolved.
- After scanning, **Browse saved findings** opens on the new record with table filters cleared, including when no findings remain. The scan tab retains the outcome and a **View results** button.
- Filter by severity, scanner, scan.
- Use **Auto-fix candidates only** to show findings with a recorded automatic fix option. **Check required** means you can select the row and choose **Check and apply**. **Ready to apply** asks for approval. **Manual review needed** explains what blocked the edit. If Semgrep reports **No changes made** after running, use **Review manual fix** when offered.
- A successful **Apply fix** normally reruns the reporting scanner when it is selected and available. If the app says it could not verify, select the scanner and run it again. A changed file alone does not confirm the vulnerability is gone.
- After a manual edit, select the finding and choose **Verify fix**. Failed, skipped or cancelled verification does not establish a fix; the result records that check, not permanent safety.
- **Suggest fix with yAI** is the action when Auto fix is Manual. A known safe shape is corrected locally without waiting for the model. Otherwise Propose sends one Fast local-model request (thinking off). If Ollama or the selected model is missing, Ask yAI shows a readiness cue; reviewed patterns still work. A draft that fails the checks is withheld, with the reason, and that same failure is not sent again. Merge / Object.assign findings need Add repair context → Behavior to preserve before Propose. A file marked planted by the Malicious content check is contained, not edited line by line.
- **Ask yAI** can explain a selected finding and propose code from an approved excerpt. Review included details before pressing Ask; context prepares automatically without an attach dialog. Nothing is written until you confirm **Review and fix** (backup and freshness check). Then use **Verify fix**. Scan Results includes recorded metadata and a bounded selected-file diff when available.
- **Manual review** records Accepted risk or False positive with a reason. Accepted risk can include a review date. That decision does not apply a suggestion or clear the finding.
- Export PDF/Excel from the toolbar when needed.

---

Ask yAI recognizes the current Vulnerabilities control names, including **Browse saved findings**, **Scan a folder now**, **Included context** and **Review code comparison**. Ask what a control does to receive its bundled reviewed instructions. These explanations do not inspect your live findings; attach the selected finding for code analysis. Review included fields before Ask. An outdated line can include a limited fallback excerpt with a warning. AI proposals remain untested until you confirm Review and fix; **Copy replacement** copies code without applying it.

## 8. Settings (general)

| Control | Purpose |
|---------|---------|
| **License** | Activate the complete emailed license key and inspect status/expiry. |
| **Ask yAI** | Configure optional local Ollama runtime and models. |
| **Sources** | FTP and GitHub profiles for download/import. |
| **Email** | Save SMTP STARTTLS settings, send a test message and configure Agent-job notifications. OAuth and manual Desktop scan emails are not supported in this version. |
| **Check for updates** | Compares to online manifest if configured ([INSTALLER.md](./INSTALLER.md)). |
| **Refresh** | Reload the active Settings information. It does not save pending edits; Ask yAI refreshes runtime/model information separately. |

---

## 9. Agent & overnight scans

**Detection timing:** IntegrityGuard currently detects changes through manual and scheduled scans, not continuous live monitoring. Agent schedules support Daily, Weekdays and Every N hours, with a minimum interval of one hour. The roughly five-second due-job check is not a file scan every five seconds. Active jobs and scanner runtime affect detection time. Near-real-time Live file monitoring is not implemented. FTP/GitHub imports are local snapshots; remote changes need downloading or refreshing, followed by a scan.

Check that the Agent is running. It is normally installed during setup; use **Install Agent** or **Start Agent** only if shown in **Settings → Agent**. An already running development Agent does not require a separate Windows service installation for development testing.

For automatic scans, open **Settings → Agent**, check the service status, then **Add job**, configure the folder and schedule and **Save job**. Review **Before scanning**: choose local files or the intended source download; this dropdown does not create a baseline. Enable **Run this job automatically** for scheduled execution. Use **Run job now** to test and **View details** for history. Folders need baselines for integrity scans. An installed Agent runs independently of Desktop; it is optional for manual scans.

Optional scanners must be available on the Agent's PC. Refresh their vulnerability data when needed. Configure SMTP notifications separately under **Settings → Email**.

Follow [Set up Agent jobs](./AGENT.md) for step-by-step creation, a manual test, scheduling and troubleshooting. [Agent source-sync design history](./AGENT_SOURCE_SYNC.md) records an older proposal.

---

## 10. Troubleshooting

| Issue | What to try |
|-------|-------------|
| Scanner “Not installed” | Install from Settings → Security links; **Refresh** Settings. |
| Trivy CVEs look old | Settings → Security → Trivy → **Update**. |
| Dependency-Check update fails | Java installed? NVD key saved? See warning dialog text. |
| Restore row **Restorable: No** | No baseline copy for that path, or added file (use **Delete extras** only if intentional). |
| “Check for updates” empty URL | Normal for dev builds; set `IntegrityGuard:UpdateCheck:UpdateManifestUrl` when you publish releases. |

Logs: `%ProgramData%\IntegrityGuard\Logs\`

---

## 11. More documentation (technical)

- [ARCHITECTURE.md](../ARCHITECTURE.md) — for developers  
- [SECURITY.md](../SECURITY.md) — security behavior and limits  
- [INSTALLER.md](./INSTALLER.md) — packaging and updates  
- [SETUP_ASSISTANT.md](./SETUP_ASSISTANT.md) — planned first-run wizard  

---

## 12. Getting help in the app

- Information icons on pages and next to form fields provide contextual help.
- Search Help with a feature name or a question such as **how to add SMTP**, **where to add SMTP** or **how to update SMTP**. Choose a category to browse related instructions.
- Select a topic and press **Enter** or **Space**, or click it, to read the full instructions. Opening help does not perform an action.
- Use Ask yAI for the same reviewed product guidance. For an actual finding or file change, open it from that selected item and review the included evidence first.

## 13. Support and release readiness

Report problems at https://integrityguard.ysaai.com/Support with your app version, steps, expected/actual behavior and redacted error details. Keep the ticket reference. Never include license keys, passwords or tokens. See [Core user journey audit](CORE_USER_JOURNEY_AUDIT.md) for source checks and outstanding release validation.

## 14. Choosing an SMTP provider for notifications

Email is optional. IntegrityGuard supports **authenticated STARTTLS SMTP**, normally port **587**, with username/password-style SMTP credentials. OAuth sign-in and implicit TLS on port 465 are not implemented. Examples below describe provider configuration, not successful end-to-end tests. Account policies and provider requirements may change; checked against official instructions on 2026-11-01.

| Provider | STARTTLS setup example | Requirements |
| --- | --- | --- |
| Gmail | `smtp.gmail.com`, port 587; username = full email address | Eligible accounts can use a Google app password with 2-Step Verification. Managed accounts, security-key-only setup or Advanced Protection can restrict app passwords. Do not use the normal account password or enable less-secure-app access. |
| Zoho | Port 587; `smtp.zoho.com` or `smtppro.zoho.com` where specified for the account | Copy the actual host from your account's Server Configuration Details; region and account type matter. An application-specific password may be required with two-factor authentication. |
| SendGrid | `smtp.sendgrid.net`, port 587; username literally `apikey` | Use a SendGrid API key with sending permission in the password field; configure sender verification with the provider. This is SMTP credential authentication, not a new API integration in IntegrityGuard. |
| Hosting/company relay | Administrator-provided host, STARTTLS port and SMTP credentials | Confirm permitted sender, authentication and relay policies. No universal host or password applies. |
| Hotmail / Outlook.com | Microsoft lists `smtp-mail.outlook.com`, port 587, OAuth2 | **The documented OAuth2 flow is not supported by this version.** Do not assume a Microsoft password/app password works. `smtp.office365.com` is not a substitute consumer Hotmail configuration. Microsoft 365 business policies are separate and do not establish compatibility. |

In **Settings → Email**, enter provider settings, permitted sender and recipients, **Save**, then **Send test email**. Verify receipt and spam folders; SMTP acceptance alone does not prove inbox delivery. Keep passwords/API keys out of Ask yAI and screenshots.

Official instructions: [Google SMTP](https://support.google.com/mail/answer/7104828), [Google app passwords](https://support.google.com/accounts/answer/185833), [Zoho SMTP](https://www.zoho.com/mail/help/zoho-smtp.html), [SendGrid SMTP](https://www.twilio.com/docs/sendgrid/for-developers/sending-email/integrating-with-the-smtp-api), [Microsoft Outlook.com](https://support.microsoft.com/en-us/outlook/pop-imap-and-smtp-settings-for-outlook-com).

## 15. Understanding the Dashboard

**Baseline and scan prerequisites:** vulnerability scans examine current files and require neither a baseline nor a prior integrity scan. Add or enable a folder, open **Vulnerabilities → Scan a folder now**, select installed scanners, and confirm. Integrity scans still require an active baseline to compare file changes; restoring file changes requires baseline evidence and available copies. A baseline is a chosen reference snapshot, not proof that its files are free of vulnerabilities. Quarantine can preserve a suspect file in backup history even when no baseline exists.

**After a vulnerability scan:** select its dated result under Browse saved findings to see **Next steps** for that folder. **Review findings** clears table filters for that saved scan. **Scan again** opens scanner choices for the same folder; confirm separately to run it. **Review and create baseline** opens that folder's existing baseline trust confirmation, including saved security decisions. No baseline is created by navigation alone. The card shows the saved finding count and scanner coverage; zero visible rows, zero saved findings, failed scans, or skipped scanners do not establish that current files are safe to trust. Combined/current views spanning scans do not offer this single-folder handoff.

Check **Latest attempt / coverage** for each folder before interpreting counts. A newer attempt can fail even when older successful results remain available. Change totals and first-scan setup progress use completed integrity scans without file errors. File-read errors are shown as **Partial results** in Scan results. Security coverage distinguishes integrity-only scans, completed security scanners, failed/skipped scanners, cancellation, and older scans with no saved outcome. Zero findings do not establish coverage.

Select one scan in **Scan results** to see saved scanner outcomes and up to ten file-error details. **Open folder to retry** selects its folder in Monitored Folders; review scanner choices and run a new scan. **Open scanner settings** opens Settings → Security for installation and detection checks. These shortcuts do not run a scan or change settings automatically. Saved coverage describes the last security attempt on that scan; it does not prove coverage by every possible scanner.

The Dashboard summarizes saved results from each folder's latest completed scan; it does not scan continuously. **Monitored Folders** counts saved folders. **Last Scan** is the latest completion time. **Changed Files**, **Critical** and **High** summarize the latest completed scan for each folder. Click the linked counts to open the corresponding page; severity links filter Vulnerabilities.

When no usable license is activated, the Dashboard shows **IntegrityGuard is free** and **Activate your free license**. That button opens Settings → License. Register at https://integrityguard.ysaai.com/Register, then paste the emailed key. An expired key past the 14-day grace period shows **Renew your license** and opens the same page. A valid key, or a key still inside that grace period, restores the folder setup card.

With a usable license and no folders registered, the Dashboard shows **Add your first folder**, which opens local-folder setup. After adding folders, a setup card points to an enabled folder needing a baseline or first completed integrity scan. It shows counts for folders added, active baselines, and folders with a completed integrity scan. Security-only and failed scans do not complete the integrity-scan step. If all folders are disabled, the card links to folder management. Setup guidance disappears once all enabled folders have a baseline and completed integrity scan.

**Baseline Age** currently shows the newest active baseline's creation date/time across folders, rather than elapsed age. Check individual folders under Baselines. **By Monitored Folder** lists all registered folders and their setup status; select a row to filter **Recent Changes**, or use **Open selected folder** to open that folder in Monitored Folders. Recent Changes defaults to 10 rows per page; **Show all folders** clears the filter. **Refresh** reloads saved data and does not run a scan. A zero count is not proof of safety. Ask yAI does not receive live Dashboard data or see the screen; share relevant numbers explicitly for questions about them.


### Dashboard control reference

Dashboard reads saved results. It has no editable text fields, Save button or file-changing actions. You can select a folder row, clear that selection, refresh results or follow linked counts.

| Control / label | What it means or does |
| --- | --- |
| IntegrityGuard; File Integrity Monitoring • Vulnerability Scanning • Guided Remediation | Page heading and description. |
| Refresh | Reloads saved summaries and clears the folder selection. It does not start scans. There is no periodic refresh timer. |
| Monitored Folders | All saved targets, including disabled targets and targets without completed scans. Click the count to manage folders. |
| Last Scan | Newest completed scan time in local date/time format, or Never. Failed/running scans do not replace completed results. |
| Changed Files; Latest scan per folder | Sum of added, modified, deleted, renamed and permission changes from each target's latest completed scan. Click the count to open Scan Results without selecting a specific scan. |
| Critical; High | Finding-row counts linked to those latest completed scans. Click to open the corresponding severity in Vulnerabilities. Review/verification decisions do not remove these counts; multiple scanners can contribute equivalent findings. Missing scanner results can yield zero. Destination scan scope/retained filters can differ from Dashboard scope. |
| Baseline Age | Currently the newest active baseline creation timestamp across folders, or No baseline. It does not display elapsed age and need not refer to the folder with Last Scan. |
| By Monitored Folder | Lists all registered folders alphabetically, including folders without completed scans. Setup identifies disabled folders, missing baselines, first scans needed, or first scans completed. Open selected folder navigates to the selected folder in Monitored Folders. |
| Folder; Last Scan; Changed; Critical; High | Saved folder name, its latest completed scan time, and that scan's change/severity totals. Select a row to filter Recent Changes only. |
| Recent Changes; All monitored folders | Changed rows from latest scans, sorted newest scan first then folder name/path. The grid defaults to 10 rows per page. |
| Folder: {name} | Active filter caption. Matching folder changes are shown without the global 15-row cap. |
| Show all folders | Appears while a folder is selected. Clears selection; Refresh also clears it. Selection is not saved as a preference. |
| Recent Changes: Folder | Display name from the recorded scan. |
| Recent Changes: When | Local scan completion time (fallback start), not the exact file-edit time. |
| Recent Changes: Type | ADDED, MODIFIED, DELETED, RENAMED or PERMISSIONS. Unchanged files are excluded. |
| Recent Changes: Path | Recorded relative path, read-only. Use Scan Results and View diff to inspect edits. No Dashboard row action opens a diff or restores files. |

When no folders are registered, summary counts and empty tables are hidden in favor of the setup card. When no changes are available, Recent Changes distinguishes folders without a completed integrity scan from completed scans reporting no changes. Empty results do not prove safety or establish that a baseline is missing. Dashboard has no page-specific load/error banner; a failed refresh must not be treated as new scan evidence.

Current limitation: folder filtering compares display names without case sensitivity; duplicate names can mix results. Confirm the actual target and scan in Scan Results. Table data is read-only. Dashboard has no search field, pagination, column chooser or per-row action menu.

The [detailed Dashboard inventory](ui-reference/DASHBOARD.md) records all controls, source evidence and outstanding acceptance checks. The [application audit tracker](APP_DOCUMENTATION_AUDIT.md) tracks the remaining pages.


## 16. Monitored Folders: controls and registration

Monitored Folders manages **local roots**. FTP and GitHub flows first download a local working copy. This page checks files when scans run; it does not continuously watch files or upload them to the source server.

| Control | Behavior and prerequisites |
| --- | --- |
| Refresh | Reloads targets, baseline readiness, reminders and scanner availability/choices. Restores selection when possible. Does not scan/download. |
| Add Folder → Local Folder | Registers an existing local directory. Name and valid Folder are required. Browse suggests a name if blank. Store baseline copies defaults checked and affects future captures; no copies/baseline are created by registration. |
| Add Folder → FTP / FTPS Server | Supports FTP/explicit FTPS, **not SFTP**. Downloads files before registering the local copy. |
| Add Folder → GitHub Repository | Downloads an archive snapshot, **not a Git clone or pull**. |
| Create Baseline | Requires selected target and no busy operation. Opens trust/copy confirmation, then capture progress. Existing baseline history remains. |
| Scan Now → Scan Selected Folder | Requires selected Enabled target with active baseline. Compares local files, then applicable selected security scanners. Does not first download remote sources. |
| Scan Now → Scan All Folders | Sequentially scans all enabled targets with active baselines, each with its own scanner choices; opens the last scan's results. Current availability bug: on a page with no eligible rows the command can be disabled despite eligible targets on another page. |
| Actions → Open in Explorer | Opens selected local root; double-clicking a data row does the same. |
| Actions → Link source profiles… | Choose saved FTP/GitHub profiles, optional FTP remote path, then Save links. (None) removes association. Saving does not test connection, transfer files or create a job. |
| Actions → Sync from FTP… | Downloads into selected root, potentially overwriting matching files; does not change baseline. Offers a scan afterward. |
| Actions → Enable / Disable monitoring | Saves eligibility state while retaining root files, history and baselines. Enabled alone does not create a baseline or job. |
| Actions → Remove folder… | Yes in Confirm Remove deletes the target, related scan/baseline/restore-operation records and stored baseline directories. **Monitored root files remain, but saved restore copies/history are lost.** Disable instead if you want to pause and retain history. |

There is no general **Edit folder/name/path/exclusions** action on this page. Do not use removal as a harmless edit operation.

### Table, selection and scanner settings

| Column / control | Meaning |
| --- | --- |
| Name; Folder | Saved display name and absolute local root; read-only. |
| Baseline | Saved baseline timestamp or None, optionally (review recommended). Active-baseline readiness is checked separately. |
| Last Scan | Saved local date/time or Never. |
| Scanners | Saved scanner names or None (integrity only). |
| Status | Enabled or Disabled. |
| Agent schedule | Editable inclusion flag; saves automatically. Defaults checked for new targets. Manual scans unaffected. It does not create jobs, set times or install/start Agent; scheduled work still needs proper job/service setup and an enabled target with active baseline. |
| Security scanners for: {name} | Per-target scanner checkboxes above table; shown for installed/permitted tools. Save automatically for manual scans and Agent jobs. No selections means integrity only. They do not filter old findings or install tools. |
| Rows per page; First / Prev / Next / Last | Default 10; sizes 10, 20, 25, 50, 100, 200. Page size resets to first page; boundary navigation disabled. No search field on this page. |
| Bottom status | Current action/save/cancellation/error feedback. Check Audit Log or scan history for durable records. |

Avoid changing Agent schedule during another operation: its busy-state save handler can skip persistence without undoing a temporary checkbox display change. Refresh to confirm. A scanner-choice save failure restores previous choices and reports an error.

### Registration exclusions and baseline trust

Local registration always adds default exclusions: `.git`, `node_modules`, `bin`, `obj`, `logs`, `temp`, `*.log`, `*.tmp`, `*.cache`. Additional exclusions uses one trimmed rule per line. Matching is case-insensitive after slash normalization; leading `*` matches suffixes, and other entries match paths/directory prefixes/segments. It is not a full glob or regex language.

**Monitoring exclusions** affect baseline/integrity enumeration. **Download exclusions** skip transfer items. New manual FTP downloads and new FTP profiles prefill `*.jpg`, `*.jpeg`, `*.png`, `*.gif`, `*.webp`, `*.svg`, `*.ico`, and `*.avif` to avoid downloading large image collections. Remove any of these patterns to include those files. Existing FTP profiles keep their saved exclusions, including an empty list; excluded files are not part of the downloaded monitoring copy. GitHub download exclusions do not become additional monitor exclusions. No general post-registration exclusion editor is present here.

Readiness text distinguishes no selection, baseline required, baseline active and review recommended after a security fix. The blue first-scan notice offers Create Baseline. Information icons explain why a trusted reference is needed. The review reminder's **Review changes** runs an integrity-only scan and opens Scan Results; it does not mark expected or replace a baseline.

In **Create baseline**, inspect the target name/path and SECURITY REVIEW counts/source/guidance. **Keep file copies for restore** starts from the target preference; without copies, hashes detect changes but cannot reconstruct old contents. If review is recommended, confirm **I reviewed file changes and security decisions, and trust the current files. Accepted risks remain unresolved vulnerabilities.** before Create baseline becomes enabled. This is separate from the stricter Scan Results reviewed-baseline workflow. Capture uses a generated timestamp label. Cancel before capture creates nothing; cancellation during capture requests stopping.

After FTP/GitHub registration, **Folder added** offers **Create baseline** or **Later**. Later keeps the imported target/files without a baseline. Local registration currently does not offer this follow-up; select the target and create its baseline explicitly.

### FTP connection, download and sync

Choose **Saved profile** or **Enter connection manually**. Expand **Connection details** to enter **Host**, **Port** (default 21, valid 1–65535), **Username**, masked **Password**, **Passive mode** (checked initially) and **Use FTPS (explicit)** (unchecked initially). Host/username/valid port are required; server authentication may require a password. Manual entries do not save a new profile. Editing connection details invalidates connection and requires **Connect** again.

Under **Remote source**, use **Up**, **Refresh** and double-click directories. The **currently open folder and subfolders** are downloaded; selecting an individual file is not source confirmation. Under **Local destination**, choose read-only **Download into** using **Browse**, supply a **Monitored folder name**, and optionally separate **Monitoring exclusions** and **Download exclusions**. **Download and add folder** becomes enabled after verified connection/source selection; remaining fields validate on click.

For **Sync from FTP**, the local root is fixed and Browse/name/registration controls are hidden. **Download to monitored folder** overwrites matching paths, leaves local extras and baseline unchanged, then offers an integrity scan. Ensure Enabled and active baseline before accepting; the offer currently does not recheck command availability. **No** keeps downloaded changes without scanning.

Transfers have no separate overwrite preview or rollback; choose a disposable/dedicated destination for testing. Progress shows discovery, downloaded/skipped counts and current path; **Cancel** requests stopping and can leave partial files. FTP import currently does not automatically link the selected profile after registration; save links explicitly. A manual connection edit during sync can retain an earlier saved association—review it before automated work.

### GitHub import and progress

**Repository URL** starts at `https://github.com/`, **Branch** at `main`; blank branch falls back to main. **Repository access** defaults **Public - no token**; **Private - GitHub token** requires an entered or saved token. **Test connection** resolves repository/branch access and reports a commit; it does not download/register.

A **Saved GitHub profile (optional)** fills URL/access/branch/download exclusions. URL/access are locked to profile; branch remains editable for this import without updating saved defaults. **Using saved profile token** indicates reuse. The current UI hides token entry when a saved token exists; edit the profile under Settings → Sources to replace it. Never include tokens in yAI. The token-help link opens the official guide; the app creates no token itself.

Choose **Local folder** through **Browse**, enter **Monitored folder name** (suggested from URL if blank), and optionally **Download exclusions**. **Import and add folder** resolves a commit, imports its archive, overwrites matching files, registers the target and saves chosen profile association. There is no empty-directory requirement or overwrite confirmation in this implementation. The whole dialog, including **Cancel**, is disabled during import; errors can leave partial files. Later registration failure does not roll back the download.

Baseline/integrity progress shows file counts/current path and **Cancel** while locking the main owner. Security progress adds scanner statuses, phase, summary, elapsed time, overall progress, **View Log** and **Cancel Scan**, changing to **Close** on completion. Cancel is a stop request, not an undo. Cancelling Scan All Folders retains earlier completed records. Failed/skipped scanners are not evidence of safety.

The [complete control reference](ui-reference/MONITORED_FOLDERS.md) includes exact XAML labels/tooltips, defaults, field-help keys, source evidence, open defects and acceptance checklist. This documentation describes current behavior; pending UI tests are listed separately.


## 17. Ask yAI: help, evidence and response modes

For product instructions, ask naturally: **how to add SMTP**, **where to add SMTP** and **how to update SMTP** lead to setup, location and saved-settings guidance. Reviewed help answers immediately without loading a model. yAI recognizes supported feature names and intent patterns; it does not understand every possible wording. For a shared label such as **Delete** or **Refresh**, name its page. If asked to clarify, select the offered topic or add the feature/task.

For questions about actual results, use Ask yAI from the selected finding or supported scan/file action. Review included details and uncheck sensitive fields before Ask. Opening the window alone sends no question. Excerpts and diffs are limited snapshots; omissions are marked. Standalone chat does not inspect other files, the screen or the database. New conversation clears its in-memory context.

| Mode | Current behavior |
| --- | --- |
| Automatic | Uses Fast with thinking off, including attached findings and follow-ups. Reviewed help and supported scan facts can answer without Ollama. |
| Fast | Requests thinking off; ordinary generated answers have a 512-token output limit. Approved code proposals have a 2,400-token limit. |
| Deep Analysis | Manually selected extended reasoning. Choose a shared reasoning/output budget of 512, 1024, 2048 or 4096 tokens; default 4096. Reasoning can exhaust the budget before an answer. |

The response-mode information icon explains the choice and limits. Reviewed help and finding explanations are available without a model. Deep can take several minutes on CPU. Cancel stops waiting and clears incomplete drafts. For a selected file, **View diff** in Scan Results opens the comparison without Ollama. If the attachment has no readable diff, the default question returns the recorded change and review status directly. After a model answer, **Request details** shows its timing.

An Auto fix finding starts with **Explain this in plain English.** If Semgrep reports **No changes made**, use **Review manual fix** when offered. For a manual finding, open **Suggest fix with yAI** and check **Review included details** before selecting **Propose**. The app uses a reviewed replacement when the pattern matches. For eligible findings without a match, it can ask the local model in Fast mode and retry once with check feedback. A draft that fails checks is withheld with a reason. **Review code comparison** shows the exact replacement range. **Copy replacement** supports manual editing. **Review and fix** writes after confirmation, backup and a freshness check. Test the affected behavior and use **Verify fix** to rerun the reporting scanner. Review the integrity changes before trusting a new baseline.

Model timing shows loading, input processing and generation when available. A first request may need model loading. A CPU/GPU residency label is not a utilization measure or quality score. Product-help matching improves speed and accuracy for instructions; it does not train the model or certify its code fixes.

## 18. Reports and Audit Log

Reports requires a completed integrity scan. Double-clicking a scan generates HTML; double-clicking a saved report opens that existing file. Target filters both lists, with independent pagers. Delete report confirms removal of that selected file, preserving its scan/baseline and any companion findings JSON. Use Vulnerabilities exports for independent security-only results. Generating a report does not run scanners or send email.

Audit Log is read-only. Agent activity only and Event type reload automatically; typing Search text requires Search/Refresh to update the table. Export CSV uses the current filter/text values and up to 5,000 newest matching events, not only the displayed page. View details shows saved event context and does not rerun it. Check filters before exporting, especially after editing Search without refreshing.

## 19. Settings: saves, updates and status

Settings sections are separate forms; navigation does not save pending edits. Header Refresh reloads local AI information on Ask yAI; elsewhere it reloads profiles/scanners/Agent/email and update information. A release update requires confirmation before download/launch; the downloaded file is compared to the manifest SHA-256. That checksum stage is not an independent publisher-signature verification. IntegrityGuard closes when launching the installer.

In Security, Ready means detected and enabled, not proof of a current vulnerability database or successful scan. Install first opens a guide; a separate offered helper/vendor action performs installation. Scanner locations are read-only account-specific detections. Trivy and Dependency-Check data Update actions do not rescan projects. Dependency-Check data maintenance requires its tool, Java, an effective NVD key and no conflicting update.

For the NVD key, Request key opens NIST; Save key stores a newly entered value and clears the field. Blank retains a saved key. Key saved on this PC does not establish provider validity. Remove clears the app-saved copy, not the provider account/key or separate configuration/environment sources. Never paste keys into Ask yAI.

### Settings Sources profile scope

FTP and GitHub profiles are shared connections; editing one changes future workflows for linked folders, not already downloaded files. Deleting a profile confirms removal and clears its folder links, while retaining local files, baselines and scans. Configure each folder’s FTP remote path separately through Link source profiles. Saving a profile is not a download or connection test.

FTP defaults to port 21, Passive mode on and explicit FTPS off; there is no SFTP support or Test connection button in this profile editor. Blank password retains an existing protected password. GitHub private profiles retain a stored token when left blank; entering one replaces it on Save. Saving Public clears that profile’s stored token. Token saved is not proof of valid repository access. Test connection uses current input or the saved credential and resolves access without saving or downloading an archive. Cancel discards pending edits. Never share credentials in Ask yAI.

### Settings Agent control scope

Agent has **Jobs** and **Desktop behavior** tabs. Service startup, saving a job and queuing **Run job now** are separate actions. Each monitored folder has at most one valid job; duplicate-folder jobs block execution. **Next automatic run** is recorded engine state and **Automatic jobs** counts enabled non-conflicting jobs, not successful runs. Jobs execute sequentially while the computer and engine are available.

New jobs are manual-only by default. Choose Local files or FTP download; FTP needs a saved profile/remote root, changes working files rather than the baseline, and skips scanning on download failure. Daily/Weekdays use local HH:mm; Every N hours accepts 1–168. **Save job** does not run it or create a trusted baseline. **Remove** disables future runs without a separate confirmation and does not stop a run already in progress. **View details** and its paged history show recorded evidence, not a request to rerun.

Desktop behavior toggles save per Windows account. Minimize-to-tray and completion popups do not enable schedules or email. Closing Desktop exits it; the installed Agent service continues independently, while the development Agent stops. A missing popup is not proof that a job did not run; check result/history.

### Settings Email save and delivery scope

SMTP uses STARTTLS; port 465/implicit TLS and OAuth are not supported by this flow. Enter a hostname, permitted sender and 1–20 recipients (semicolons recommended). **Save email settings** validates and stores shared settings with administrator approval; it does not test the provider. Blank password retains an existing saved password while username stays nonblank. Clearing username and saving clears its stored password for a relay that permits network-based authentication. **Password saved** is not a login-success indicator.

**Send test email** always uses saved settings, not pending edits, and works with automatic notifications off. SMTP acceptance is not guaranteed inbox delivery. Automatic rules apply to Agent job summaries without attachments; they are separate from manual Desktop scans and tray alerts. Failure does not change scan results or trigger automatic delivery retries. Credentials/access and provider delivery require a dedicated live acceptance test.

### Settings License status scope

**Activate license** validates and saves an issued key for the Windows account; nonblank input only enables the attempt. Rejected new input leaves the saved license unchanged. **Refresh status** rechecks the saved key locally and does not renew, import unsaved text or validate portal delivery. Details show expiry in UTC. Read/access errors are separate from an invalid key. IntegrityGuard is free. Until a key is activated, adding a folder, creating a baseline, running a scan, checking for vulnerabilities, and starting an Agent job wait. For 14 days after expiry, those actions still start. After that grace period, they need a renewed key. Saved folders, scan history, restore, and Ask yAI stay available, and a scan already running finishes.

Offline activation and portal reporting are separate. Accepted activation queues a report containing the signed key, app version, activation-event ID and random installation identifier to the configured HTTPS portal while Desktop runs. Deferred reporting does not revoke valid local activation; later startup can resume pending work. Full keys are not part of activation audit details and should never be pasted into Ask yAI. License signatures and Windows publisher/code-signing verification are different checks.

### Settings Ask yAI setup and model scope

**Setup** manages the local runtime; **System & models** manages supported candidates, installed metadata and the assistant choice. Checking setup metadata, opening an installer, downloading a model and choosing **Use this model** are separate actions. Selection is saved by name/digest for the Windows account; an updated/missing digest requires explicit reselection. Installed models outside the supported catalog may be listed without enabled management actions.

**Update model** pulls changes for that tag only; **Remove model** affects the shared runtime and other apps using that model, while preserving scan records. Hardware/readiness figures and compatibility labels do not guarantee GPU support, speed or correct fixes. File size is not full RAM demand, and custom model storage can use a different drive.

Settings **Cancel** requests cancellation of the active app operation. It does not close an already launched external installer, undo a completed runtime action or necessarily remove cached layers. Leaving the view also requests cancellation. Refresh afterward to verify model/selection state. Package downloads contact providers without sending scan records; actual Ask requests use a separate approved-context flow.

### Help, About and shared-window scope

Help searches bundled field/workflow documentation as you type. Start here shows featured tasks; group buttons browse categories, while nonblank typing clears the selected group. Click a topic for full instructions. **User guide** opens a rendered local guide in the browser; it does not run a model or search live project data. Generic **Ask yAI** opens the assistant without automatically attaching the visible finding; use the selected-item action for evidence.

About **Copy version** copies the installed version. **View license & notices** opens the software notices file, not customer activation. **Product website**, **Register** and **Support** open the official site, registration and support pages. They do not activate a license or donate. The optional donation link opens an external page without submitting payment. Update notices direct to the separate Settings workflow. Sidebar Expand/Collapse changes presentation only; page selection does not start scans or save every form.

Tray Open/double-click restores Desktop; tray Exit/main Close exits it. Installed Agent service execution is independent; the development engine stops with Desktop. Notification Close/X only dismisses a card. **View scan results** navigates to its scan or **View activity** to Audit Log when no scan is available. Cards can time out and are not a complete replay of history; inspect saved results/job details for outcomes.

### Shared progress and confirmation scope

Progress labels describe the active operation. **Cancel** requests cooperative cancellation; **Cancelling** is not immediate completion or rollback. Completed downloads/files may remain after stopping a transfer. Some indeterminate Please wait windows have no cancellation control. The owner page can be disabled while progress is open.

Security progress lists per-scanner outcomes. **View Log** only opens collected messages. After completion/cancellation the action becomes **Close**; some workflows wait for review/dismissal before returning. Complete does not mean every scanner succeeded. Failed/skipped checks cannot establish a vulnerability is absent.

Read each confirmation’s action and button labels. OK can merely acknowledge an error or approve an OK/Cancel request, depending on the dialog. Closing/Escape is not affirmative approval. Automated Fix approval differs from read-only AI comparison/copying. Errors, timeouts and cancellations do not prove all prior writes were rolled back; inspect operation outcomes/history and available backups before retrying or recovery.

## 20. Installation, upgrades and uninstall

Desktop is required by setup; Agent files, service registration and initial service start are separate choices. The installed Agent is optional for manual scans. An existing-service upgrade requires its Agent component and currently starts that service after upgrade even if it was previously stopped. Confirm the resulting service state and jobs.

Application binaries and shared data have different locations. The Agent schedule is preserved when present; uninstall is not a shared-data wipe and does not explicitly remove separately installed scanners, Ollama or its models. Back up important data before upgrading or separate cleanup. An installation error is not a guarantee of rollback. Verify service removal after uninstall.

Check for updates obtains release information; downloading alone does not finish installation. Follow setup and Windows prompts, then check version, data, Agent state and a representative scan. Installer publisher/signature verification is separate from customer-license activation.


## Current findings after repairing a sample

Vulnerabilities defaults to **Current findings — latest successful checks**. **All scanners** includes demo sample matches with their rule’s severity badges, identified by the Demo scanner name. Run the reporting scanner again after a repair. A successful no-match check removes that issue from the current view for that folder/scanner; failure or cancellation does not clear its last known evidence. Choose **Scan history — combined findings** or a dated scan to inspect older detections.

Demo now checks current files using declared limited sample rules, rather than replaying entries because a file exists. Legacy manifests without live checks cannot verify a repair. A missing demo pattern is scoped evidence, not whole-file safety. The rule definitions and scanner log identify the limited check scope; use suitable real tools and project tests for broader confidence.

Sample repair workflow: scan SecurityDemoSite, select a finding, ask yAI for advice, review and edit the affected file, then choose Verify fix. A successful no-match check removes the issue from Current findings and adds a Verified manual-fix entry to Fix history. Failed, cancelled or still-detected checks do not confirm a fix. Reintroducing the vulnerable pattern makes a later scan report it again.

## Repair-quality improvements

Ask yAI now checks bounded visible behavior-loss signals before accepting a replacement. Removed HTML forms/controls, certain route declarations or a vanished query-execution path can hold the proposal for revision. These checks are conservative, have finite source-pattern coverage and can flag an equivalent refactor for review. A clean result does not prove functional equivalence.

Add repair context includes a Behavior to preserve field and a What context would help? checklist. Supply known relevant callers, output intent, normal/failure behavior and project versions; leave unknown details blank. For merge / Object.assign findings the Behavior contract is required before Propose. No related files are read automatically and nothing is sent until Ask.

Set up validation offers a test-plan checklist and an optional original/candidate functional comparison. It is off by default, including in older profiles. When enabled, select a functional-test command, review the two-run confirmation and require both original and candidate runs to pass. Attack reproduction and targeted scanner evidence remain separate. Only temporary copies are patched; selected commands run as your account and can have effects outside those copies.

See REPAIR_QUALITY_EVALUATION.md for the authored static case suite, executable SQLite repair exercise, reproducible commands and limits. These are guard/runtime fixture evaluations, not measurements of every local model or programming language. Product help also accepts more complete conversational wrappers and explicit benefit/requirement questions while preserving specific reviewed procedures and unknown qualifiers.


## Reviewing repairs and changed context

Code comparison now pairs changes with blank alignment rows and synchronized scrolling. Its header shows scope and change counts; How to read this comparison holds detailed instructions. Copy replacement copies code, not line numbers or alignment spacers.

An attached code snapshot does not automatically change when its file is edited. Update attached code lets you inspect a new snapshot before including it. Cancel retains the old snapshot; inclusion clears the old answer/conversation/proposal without sending a model request or changing source. Freshness checks apply only to the already attached bounded file, not a project-wide scan. Excluded code is not automatically reread; product help remains available.

Review validation results lists Passed, Failed and Not run separately, with a next action for each check and command output for the exact validated proposal. Not run is missing evidence. Revised code needs fresh validation; no status proves the entire application safe.


Ask yAI opens at 1000 × 820 device-independent units, capped to the available desktop work area. The compact Ask, Cancel, New conversation and Open Settings buttons share a wrapping toolbar with Response mode. Update attached code uses a comparison icon. Update attached code, Remove context and Add repair context sit together in the Included context header. Review included details and the current file-snapshot status share the next row; expanding details shows the included fields. Proposal actions use the standard outlined icon buttons below the answer. Request details expands to show timing, model performance and conversation-memory information; cited sources remain visible separately. The validation summary remains visible above its actions.


In Review validation results, choose Set up validation beside Close to go directly to the existing setup flow for the current proposal. The results window closes first. Cancelling setup preserves the proposal; saving setup returns to Ask yAI, where Validate project copy reviews and runs configured checks. Opening setup does not run checks or request a model response.

### Incomplete file reads and safe recovery

Unreadable files and missing file metadata make an integrity scan incomplete. They are reported as errors, not confirmed deletions. Readable changes can still appear, but reverting changes requires a completed, error-free integrity scan with a baseline. Resolve the read errors and scan again.

Baseline capture fails on file read errors and keeps the existing baseline active. Restore with **Remove added files** checks enumeration before changing files; an enumeration failure stops the operation. Check the recorded restore outcome before assuming recovery succeeded.

### Renew your free license

Open **Settings → License → Renew free license**, or https://integrityguard.ysaai.com/Renew. Enter your registered email and complete CAPTCHA. Existing eligible users receive a verification link valid for 30 minutes; open it and choose **Confirm renewal**. Renewal opens 30 days before expiry or afterward and preserves remaining days. Paste the emailed replacement under **Settings → License → Activate license**. Renewal updates your existing registration, without adding a new registered user. New users must register first. The form uses the same public response for known and unknown email addresses.

Requests are limited to one per registered address per 15 minutes, plus form rate limits. Opening a link does not issue a key; confirmation uses a single-use token. Registering again resends a valid saved key without extending it. If renewal succeeded but email delivery failed, registering again can resend the renewed key. Contact Support for delivery problems or exceptions.

### Registration email verification and form limits

Registration first sends a verification link, valid for 30 minutes and usable once. Open it and choose **Confirm email** to create the registration and issue the initial free key. Opening the link alone changes nothing. Unverified requests are excluded from registered-user counts. Existing users also verify before recovering a saved key; recovery does not extend expiry. CAPTCHA and request limits apply.

Public email addresses must include a domain such as `example.com`; `abckfsfsd` and `abc@mouse` are rejected. Format checks cannot prove that a mailbox exists or belongs to the sender; the registration verification email establishes access. Name/company limits are 100/150 characters, email 254, support subject 150 and support message 4,000. Names support international characters and ordinary punctuation.
