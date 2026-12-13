# IntegrityGuard product help

Assistant branding: Ask yAI is IntegrityGuard's local product-help assistant. IntegrityGuard is branded IntegrityGuard by YSAAI. YSAAI means Your Solutions, Applications & Applied Innovation; its tagline is Intelligent Technology. Innovative Solutions. The brand domain is ysaai.com. Older references to Ask AI refer to this same assistant.

This is the installed-version task reference, not a promise of every possible feature. Each section contains a common question and an answer that can be adapted to equivalent wording. Use only the steps relevant to the question. Optional features are not prerequisites. If a requested control, operation or exact error is not documented, say what is unknown and ask one focused clarification; do not invent buttons or inspect customer data.

## Install IntegrityGuard

To install IntegrityGuard on Windows, obtain the official IntegrityGuard setup EXE from https://integrityguard.ysaai.com/Download. Register at https://integrityguard.ysaai.com/Register, confirm the emailed verification link, then receive your license key; check spam and contact https://integrityguard.ysaai.com/Support if it is missing. Run the setup program and approve the Windows administrator prompt. Follow the installer steps; Desktop is required, while the Windows Agent service is for scheduled scans. Finish setup and open IntegrityGuard from the Start menu. Open Settings → License, paste the complete emailed key and choose Activate license; check its status. Then add a monitored folder. You can run Vulnerabilities → Scan a folder now before creating a baseline. Review files and findings before trusting a baseline for integrity comparisons. Security scanners and the local AI runtime/models are optional and configured separately in Settings. If you meant installing a scanner or local AI instead, name that component. Never download an installer from an untrusted source.

## Scan a monitored folder

For a security check before creating a baseline, use Vulnerabilities → Scan a folder now on an enabled registered folder.

To compare file changes manually in IntegrityGuard:
1. Open Monitored Folders and select the folder you want to scan. Add the folder first if it is not listed.
2. Create a baseline for that folder if it does not already have one. This is the trusted reference for comparison.
3. Open Scan Now and choose Scan Selected Folder for the selected folder. Scan All Folders scans all enabled folders that have baselines.
4. Wait for completion, then open Scan Results to inspect added, modified, deleted and other file changes. Use View diff for supported file comparisons.
Optional security scanners run only when installed and selected in the scanner choices below the folder actions; their findings appear under Vulnerabilities. The Windows Agent is optional and is only needed for unattended scheduled jobs, not a manual scan. You do not need Trivy, Semgrep, Dependency-Check or local AI for a basic file integrity scan. Creating a baseline and running a scan are separate actions. A scan reports changes; it does not undo them automatically.

## Create a baseline

A baseline is the trusted reference snapshot for a monitored folder.

1. Open Monitored Folders and add the folder if it is not already listed.
2. Inspect its files and confirm they are the version you intend to trust.
3. Select the folder on Monitored Folders and choose Create Baseline.
4. Enable Keep file copies for restore if you need to recover file contents later.
5. Review the trust confirmation, then confirm baseline creation.

Baselines manages existing snapshots; it is not the initial creation page. Capture fails on unreadable files or missing metadata and preserves the existing baseline. Resolve the errors before retrying.

A baseline records the current state; it does not prove the files are secure. Run an integrity scan to compare current files with the active baseline. Optional security scanners look for different kinds of security findings.

## Review file changes and create a reviewed baseline

On Scan Results, inspect each legitimate change and choose Mark as expected. Needs review reverses that decision. Marking a change does not edit files or replace the baseline. For one completed error-free scan, with every change reviewed, Create baseline opens a trust confirmation. IntegrityGuard checks that the files and active reference still match the scan and rejects stale or changed results. A fresh scan is needed if the files changed afterward. Confirm only after reviewing what will become trusted. Old scans without a saved verification fingerprint require a new scan. Creating a baseline is a user action; Ask yAI cannot do it.

## Verify fix for a vulnerability

Select the finding in Vulnerabilities and choose Verify fix. It reruns the reporting scanner against current files without editing code or accepting a baseline. Not detected in successful rescan means that completed check did not report the selected issue; Still detected means it remains. Failure, unavailable tools and cancellation do not confirm a fix.
Verification is historical evidence about a check and time. Later edits require new checks. Old dated scan records remain available separately.

## Local AI setup and models

Open Settings → Ask yAI. Setup can install the separate Ollama runtime. When Ollama asks for an account, choose No thanks, I'll use Ollama locally. Close the Run Ollama getting-started window; no terminal command is needed. Use Refresh at the top of Settings to check the runtime. Start installed runtime can start a standard installation. System & models lets you download Qwen3 1.7B or Qwen3 4B, view the model license and progress, then select Use this model beside an installed model. Installed and selected are different states. Removing a model affects other apps using that same Ollama model. Model file size is not total RAM use. AI is optional; scanning works without it.

## Ask yAI capabilities and privacy

Ask yAI gives read-only product help and finding guidance without requiring Ollama. On Vulnerabilities, select one finding and open Ask yAI. Expand Review included details to see or uncheck the prepared fields. Choose Remove context to start over without the attachment. Opening the assistant sends no question.
Finding recommendations use approved scanner evidence and reviewed guidance. Automatic and Fast can explain a finding without Ollama. Choose Deep Analysis to use your installed model for additional analysis of the evidence and assumptions. The reviewed recommendation remains visible alongside the model answer. Propose uses a reviewed replacement when a supported pattern matches. For eligible findings without a matching pattern, Propose can ask the local model for a candidate in Fast mode. A proposal can be withheld when the evidence or draft is inadequate. Verified against specified checks covers the tested proposal copy and listed checks. Scanner recheck passed covers the linked scanner finding. Full answer includes evidence, assumptions and verification scope when copied.
A limited Code excerpt loads and is included by default (up to 40 lines near the finding, UTF-8, file max 256 KB). Review it for secrets and uncheck to exclude. Failed reads still allow finding questions. Relative path is excluded by default; no absolute root or raw scanner output is included. F1 is the included finding snapshot; code reflects current disk, not verified historical scan content.
On Scan Results select one scan and optionally one file change, then Ask about scan or Ask about selected file. Context prepares automatically. File changes includes up to 20 files with relative paths, included by default; uncheck to exclude. Separate name/path fields default excluded. A selected file also loads a bounded Diff excerpt by default; review/uncheck it. S1 labels recorded scan text versus current-disk comparison. Binary/missing content and key paths have no text diff. Omitted lines/files are counted.
D references are product help. Review and test suggestions before applying them. Ask itself is read-only. AI cannot inspect unshared files/records, scan, restore or approve baselines. When a model is needed, only the question, checked context and relevant help or recent exchanges go to local Ollama. There is no cloud fallback or saved chat. Changing included fields clears prior answers/history. New conversation, Remove context or closing clears the session. Check the cited evidence before acting.

## Open Ask yAI in a separate window beside Desktop

Q: Where is Ask yAI? Can I use it while working in the app?
A: Click Ask yAI with its icon in the left navigation, just above Help. It opens a separate modeless window, so Desktop remains usable on its current page. Move or resize the assistant beside Desktop and follow its instructions. Clicking Ask yAI again restores/focuses the existing window instead of opening duplicates. Help's Ask yAI shortcut opens the same window. Open Settings brings Desktop forward. Closing the assistant cancels its pending question; reopening starts a new session. Closing Desktop also closes the assistant. Recent exchanges provide follow-up context in this window. New conversation clears that context; nothing is saved to disk.

## Getting started: what does IntegrityGuard do?

IntegrityGuard by YSAAI: File Integrity Monitoring • Vulnerability Scanning • Guided Remediation. Detect Changes. Find Vulnerabilities. Fix with Confidence.

Q: What is this app for? What should I do first?
A: IntegrityGuard compares monitored files against a trusted baseline and reports changes. Optional scanners report security findings. IntegrityGuard is free. The dashboard's first button opens Settings → License until a valid key is activated. Register at https://integrityguard.ysaai.com/Register, paste the emailed key, then add a local folder in Monitored Folders, create its baseline, and run Scan Now → Scan Selected Folder. Inspect Scan Results afterward. Restore needs stored baseline copies. Scheduled jobs, security scanners, email and local AI are optional; none is required for a basic manual comparison. A clean integrity scan means files match the reference, not that they are free from vulnerabilities.

## Add a monitored folder or directory

Q: How do I add my project, website or local directory?
A: To add an existing local directory to IntegrityGuard:
1. Open Monitored Folders.
2. Choose Add Folder → Local Folder.
3. Select the directory on this PC and complete the dialog to add it.
The folder is now registered for monitoring. A baseline is not required to add the folder. Before running an integrity scan, select the new row and use Create Baseline as a separate action. Adding a folder does not automatically create a baseline or certify its contents. Choose a local directory, not a remote URL; FTP/GitHub imports download a local copy first. Use the information icons for field help.

## Disable or remove a monitored folder

Q: How do I stop monitoring or delete a folder from IntegrityGuard?
A: In Monitored Folders select the row. Disable it to stop including it in Scan all and block new scans while keeping history. Remove deletes the monitored target and its baselines/scan history from IntegrityGuard; it does not delete the files on disk. Read the confirmation before removing. For scheduled execution, also inspect the corresponding job in Settings → Agent; a scheduling checkbox is not a file deletion control.

## Baseline copies, active reference and trust

Q: What is a baseline? Do I need file copies? Does baseline creation fix vulnerabilities?
A: A baseline records file hashes and metadata as the reference for later comparisons. Stored file copies are needed to restore file contents later, so enable that option when creating a baseline if recovery is required. Hashes alone cannot reconstruct file contents. Inspect files before trusting them; creating a baseline neither fixes vulnerabilities nor proves safety. New legitimate changes appear as differences until explicitly reviewed and accepted into a new baseline.

## Select active baseline or delete an old baseline

Q: Can I have multiple baselines? How do I change the active reference or delete an old baseline?
A: You can keep multiple baselines per monitored folder, but only one baseline is active at a time for that folder. This is per folder, not one active baseline for the entire app. Integrity scans compare current files against that folder's active baseline.
1. Open Baselines and select the intended baseline for the monitored folder.
2. Choose Set Active to switch that folder's comparison reference. The previously active baseline becomes inactive and is retained unless deleted.
3. To delete an old inactive baseline, select it and use Delete, then review the confirmation. The active baseline cannot be deleted; activate another baseline for that folder first. Scans or restore operations referencing the baseline also prevent deletion. Deletion cannot be undone and removes its stored files.
Switching the active baseline does not change live files. Restore is a separate action and requires stored copies.

## Scan All Folders: scan all folders versus one folder

Q: What is Scan All Folders? How do I scan everything or only one folder?
A: On Monitored Folders, select a row and use Scan Now → Scan Selected Folder for that folder. Scan Now → Scan All Folders runs across enabled folders with baselines. Both use the applicable selected optional security scanners; the menu names do not mean that every scanner is installed or enabled. Inspect the scanner choices below the folder actions. For integrity-only comparison, leave optional scanners unchecked. File changes appear in Scan Results; security findings appear in Vulnerabilities. A missing baseline must be created before that folder's integrity comparison.

## Read scan results, changed files and view diff

Q: Where are scan results? How do I see what changed or compare a file?
A: To read an integrity scan:

1. Open Scan Results and select the scan for the intended folder.
2. Review its change list. Use change-type filters to inspect added, modified, deleted and other reported changes.
3. Select a supported file change and use View diff to inspect the comparison.
4. Compare changes with your deployment/edit history before marking them expected.

A file-integrity change is evidence of a difference, not automatically a malicious change. Security issues are listed separately in Vulnerabilities.

## Reviewed baseline rejected or changes need review

Q: Why is Create baseline unavailable or rejected after I reviewed changes?
A: The reviewed-baseline workflow needs one completed, error-free scan against the active reference with all changes marked expected. It also checks that the live folder and stored reference copies still match the captured evidence. Changed files, an old scan without a saved fingerprint, errors or a different active baseline can require a fresh scan. Run a new integrity scan and review its results. Do not bypass a rejection by trusting files you have not inspected. Needs review reverses an expected decision without editing files.

## Restore files or roll back unwanted changes

To recover deleted files, revert unwanted edits or restore files from a baseline:
1. Open Restore and select the monitored folder and baseline.
2. Inspect the detected changes. Use Select recommended or select the intended restorable rows.
3. Check the proposed counts, then choose Restore selected or Restore recommended.
4. Read the confirmation and approve only the intended changes.

File-content recovery requires baseline copies. Without them, hashes cannot reconstruct file contents.

Delete extras is a separate opt-in removal of files absent from the baseline. Leave it off unless that deletion is intended.

Restore changes live files; Ask yAI cannot authorize or execute it.

## Revert one scan versus Open Restore

Q: What does Revert all in Scan Results do? How is it different from Restore?
A: Scan Results offers Revert file for a selected row, Revert all for every reported change in exactly one selected scan, and Open Restore to navigate to that scan's target and baseline without immediately restoring anything. Revert all is not limited to the displayed change-type filter or page. Reverting uses that scan's baseline; it does not delete the scan history. Both revert actions preview the plan and ask for confirmation before changing live files. Current files are backed up first. Added-file rollback can remove files; renamed-file rollback can reverse names. Missing copies or unsupported actions may prevent recovery; inspect the plan and Restore history errors. Cancelling the confirmation applies no revert. Restore provides individual selection and a broader comparison with a chosen baseline. None happens automatically when you scan. Rollback is for unwanted changes you have decided to undo, not a routine scan-start step.

## Cannot restore: missing copies or Restorable No

Q: Why can I not restore a file? Why do counts differ?
A: Check whether the selected baseline stored file copies. Hashes alone cannot recover file contents. A newly added file has no older copy in that baseline; removing it is the separate Delete extras option. In Restore, changes detected, files with copies and files selected to restore are different counts. Read the action bar and each row's restorable status before confirming. Do not assume every detected difference is recoverable.

## Install security scanners: Trivy, Semgrep, Dependency-Check

Q: How do I install a scanner or fix Not installed?
A: To install a security scanner:

1. Open Settings → Security.
2. Find the intended scanner (Trivy, Semgrep or Dependency-Check) and use its Run installer or vendor guidance.
3. Complete installation. Dependency-Check additionally requires Java and an NVD API key.
4. Use Settings → Refresh and check the detected tool status and version.
5. Select the desired scanners for the monitored folder.

These scanners are optional. Basic integrity scanning still works without these tools. Installation alone does not mean a scanner ran successfully.

## Update vulnerability databases and rules

Q: How do I refresh Trivy CVEs or Dependency-Check NVD data?
A: Open Settings → Security. Under Trivy vulnerability data use Update and check Last successful refresh. For Dependency-Check, configure Java and the NVD API key, Save key, then Update; its first update can take time. These downloads need internet. Semgrep uses IntegrityGuard’s bundled rules by default with no database update required. If auto is explicitly configured, Semgrep retrieves rules over the internet. Failed refreshes or failed scanners do not prove that the project is free of vulnerabilities.

## Find and filter vulnerabilities or security findings

Open Vulnerabilities → Browse saved findings. The default Current findings view uses the latest successful check for each folder and scanner, including successful zero-finding results. Failed, skipped or cancelled scanners retain their last known findings. Before a scanner has a new successful checkpoint, older saved evidence may remain until it is rescanned.
Vulnerability Summary describes recorded findings for the chosen view. Select a finding for Details, Ask yAI, supported Apply fix or Verify fix. Opening this page does not start a security scan. Use scanner/severity/review/search filters deliberately. Clear resets table filters, not saved history.
Choose Scan history — combined findings or a dated scan to inspect older records. A historical finding remaining there does not mean it was redetected. To check current files, use Scan a folder now, choose the folder and available scanner, run it, then choose View results and inspect its outcome.

## Apply fix or manually remediate a finding

In Vulnerabilities select a finding and review its recommendation. Use Apply fix only where supported. Inspect the proposed changes and confirm before applying. A successful fix normally reruns its reporting scanner when selected and available; inspect the result and warnings. If verification could not run, select the required scanner and run it again. A successful file edit alone does not prove the issue is resolved. Unsupported fixes require manual changes. After manual edits, select the finding and choose Verify fix. Failed, skipped or cancelled checks do not confirm a fix. Review resulting integrity changes separately before creating a trusted baseline. The model only suggests code. Review and fix can apply a complete, reviewed proposal after explicit confirmation, a whole-file freshness check and a durable backup. Rescan is a separate user action; optional tests may remain Not run.

## Manual review: accepted risk, false positive or reopen

Q: How do I acknowledge a vulnerability without fixing it?
A: In Vulnerabilities select the finding and choose Manual review (previously Review finding). Choose Open, Accepted risk or False positive and provide a reason; accepted risks may have a future review date. Save the decision. These decisions retain the scanner evidence and severity totals; they do not fix files, verify absence or accept a baseline. Changed evidence or an elapsed review date requires re-review. Choose Open to reopen a decision.

## Generate reports, export results and open reports folder

Q: How do I create a PDF or HTML report or export findings?
A: Open Reports, select the intended scan and use Generate PDF report or Generate HTML report. Select a generated entry and use Open report or Open reports folder. Delete report removes a report through its confirmation workflow, not the monitored source files. Vulnerabilities also offers PDF/Excel exports for findings. Check the active filters before exporting and review the resulting file before sharing it.

## Audit Log, event details and CSV export

Q: How do I see activity, failures, review history or export audit records?
A: Open Audit Log. Refresh, set the available filters/search and use Search. Agent activity only narrows the list to Agent-related events. Select a row and choose View details for its recorded event data. Export CSV saves the selected query results for review. Audit history is evidence of recorded operations; Ask yAI cannot read your audit database or diagnose a specific event unless you describe the non-sensitive details.

## Activate license, expired key or invalid license

Get a license
1. Register at https://integrityguard.ysaai.com/Register with your name, company and public email address.
2. Check that inbox and spam/junk for a verification link. Open it within 30 minutes and choose Confirm email. Opening the page alone does not issue a key.
3. After confirmation, the free license key is emailed. Unverified requests do not count as registered users. Links work once; allow 15 minutes between email requests. CAPTCHA and form rate limits apply.

Activate it in Desktop
1. Open Settings → License.
2. Paste the complete issued key and choose Activate license.
3. Refresh status rechecks the saved license and expiry; it does not renew it. Activation is saved for your Windows account and verifies locally. Portal reporting retries when connected.

Registering again requires email verification before resending a saved valid key; it preserves customer details and does not extend expiry. Use https://integrityguard.ysaai.com/Renew for email-verified renewal within 30 days of expiry or afterward. For 14 days after expiry, new monitoring work can still start; afterward it needs renewal. Saved scans and restore remain available.

Missing email, expired or invalid key
Getting a key is separate from activation in Desktop. For a missing email, check spam/junk; contact Support for delivery problems. If key delivery failed after confirmation, the issued key remains saved for recovery. Do not paste keys into Ask yAI; it cannot issue or extend them.

## How the license works: saved activation and expiry

Q: How does the license work? Is the key saved? Do I enter it every time?
A: The issuer supplies a signed license key. In Settings → License (License & activation panel), paste it and select Activate license. IntegrityGuard verifies the signature and expiry locally, then saves accepted activation for your Windows account. You do not normally re-enter the key at every launch. The saved license file is %LocalAppData%\IntegrityGuard\License\IntegrityGuard.iglicense. Refresh status rechecks that saved license and shows its details and expiry. Offline activation remains available; portal reporting is retried when connected and does not block local activation. An expired license needs renewal from the issuer. IntegrityGuard is free. There is no price, subscription, or seat count. Register at https://integrityguard.ysaai.com/Register and paste the emailed key before adding a folder, creating a baseline, running a scan, checking for vulnerabilities, or starting an Agent job. For 14 days after the key's expiry date, those actions still start. After those 14 days, they stop until you paste a renewed key from https://integrityguard.ysaai.com/Renew. Saved folders, scan history, restore, and Ask yAI stay available, and a scan that is already running finishes. If the saved license is missing or you use another Windows account, check its status. Never share the key in Ask yAI.

## FTP download and saved source profiles

Q: How do I download website files from FTP or save FTP credentials?
A: Use Settings → Sources to manage FTP profiles. In Monitored Folders open the FTP download action and choose a saved profile or enter your server details. Connect, browse to the intended remote directory, select the local destination and review the download options before starting. Use the dialog's field help for host, port and explicit FTPS settings; do not assume FTP, FTPS and SFTP are interchangeable. Review downloaded files before creating a trusted baseline. Do not paste server passwords into Ask yAI. IntegrityGuard currently supports downloads/imports, not uploading files back to the server. Settings → Sources has no FTP upload action. Upload reviewed changes is planned only; use your existing deployment process meanwhile. Earlier assistant claims about an upload button are incorrect.

## Import public or private GitHub repository

Q: How do I import a GitHub project or access a private repo?
A: Use Import from GitHub. For a public repository choose Public - no token, enter the repository URL and branch, Test connection, select the local destination and import. For a private repository create a GitHub profile in Settings → Sources with Private - GitHub token and a repository-scoped token with Contents: Read; organization approval may also be needed. Test and save, then select the profile for import. Downloading does not create a baseline: inspect the files and explicitly choose Create baseline or Later. Never paste tokens into Ask yAI.

## GitHub or FTP connection fails; replace saved credentials

Q: Why is my import rejected or my saved profile not working?
A: In Settings → Sources verify the intended profile, server/repository, branch and access method, then test the connection in the relevant dialog. Private GitHub access can fail because a token expired, lacks repository permission, needs organization approval or hit a rate limit. GitHub tokens saved in profiles are protected for the current Windows account. Leave the token blank when editing to retain it, or enter a replacement. Saving a GitHub profile as Public removes its saved token. Use the app fields for credentials, not the chat.

## Agent scheduled jobs and unattended overnight scans

Q: How do I run scans automatically when Desktop is closed?
A: Open Settings → Agent. Check installation/service status and use Install Agent or Start Agent as appropriate. Add job for a monitored folder, configure its schedule and automatic-run option, choose whether to run that folder's selected security scanners, then Save job. A folder needs an active baseline for integrity scans. Select a saved job and Run job now to test; View details shows its status/history. The installed Windows Agent runs independently of Desktop; the development Agent stops when Desktop exits. Agent setup is unnecessary for manual Scan Now.

## Agent job failed, not running or history missing

Q: Why did my scheduled scan not run? Where is job history?
A: In Settings → Agent check that the service is installed/running and the intended job is enabled with the expected schedule. Verify the folder is available and has an active baseline. Select the job, View details and Refresh history; inspect the relevant event and Audit Log rather than assuming a cause. Use Run job now to test saved settings. Review scanner availability separately for security-scan failures. Ask yAI cannot see your actual job state, credentials or event records.

## Email notifications: configure SMTP and send test email

Q: Do I need email? Should I set it up? How do I configure notifications?
A: Email is optional. Scanning and Agent jobs work without SMTP. Set it up if you want unattended Agent-job success/failure summaries by email; otherwise, check job history and scan results manually.

Set up SMTP:
1. Open Settings → Email.
2. Enter your SMTP server and STARTTLS port (usually 587).
3. Enter the username and password/app password required by your mail provider. Never share credentials in Ask yAI.
4. Enter the sender address and recipients. Separate multiple recipients with semicolons.
5. Choose Agent-job success/failure notification rules and enable notifications when ready.
6. Save and accept administrator approval.
7. Select Send test email. The test uses the saved configuration.

Before you start:
• You need an SMTP provider; IntegrityGuard has no built-in mail relay.
• This version supports STARTTLS, not implicit TLS on port 465 or OAuth sign-in.
• Email covers Agent jobs, not manual Desktop scans. Reports are not attached, and failed deliveries are not retried.
• Desktop tray alerts are separate, require Desktop to be running, and do not send email.

## Test email failed or saved password looks empty

Q: Why did I not receive email? Did my password disappear?
A: Save edits before Send test email because the test uses saved settings. Check server/STARTTLS port, relay authentication policy, permitted sender and recipients; then check inbox/spam and the recorded notification result. SMTP acceptance does not guarantee inbox delivery. A blank loaded password field can mean a password is already saved; check its status. Leaving it blank on Save retains the password; entering another replaces it. Do not share passwords in chat. Email failure does not change scan results.

## Minimize to tray and Agent completion alerts

Q: How do I keep Desktop in the tray or receive Windows notifications?
A: Open Settings → Agent → Desktop behavior and set minimize-to-tray and Agent completion notifications. Preferences save automatically for your Windows account. Restore using the tray icon; its menu offers Open IntegrityGuard and Exit. Closing with X exits Desktop. Tray alerts require Desktop to be running, are separate from SMTP, and may be suppressed by Windows notification settings. Use job history for the persistent record. An installed Agent can run while Desktop is closed.

## Check for updates, version and support

Q: How do I update IntegrityGuard or find its version?
A: Use Settings → Check for updates when a release source is configured, and follow the offered official update workflow. Help → About IntegrityGuard identifies the installed version and available support links. Development builds may have no update source; do not invent an available release or configure a random download URL. If support information is not shown, consult the official product site or your license issuer. Ask yAI cannot publish a release or change installed files.

## Local model installed but not selected, unavailable or changed

Q: Why does AI ask for a model when I already downloaded one?
A: Open Settings → Ask yAI → System & models. Downloading and selecting are separate actions; choose Use this model beside an installed supported model. Refresh readiness. If Ollama is unavailable, Start installed runtime or start your existing installation, then Refresh. If the model changed or was removed, choose an available model again. Other applications may share the same Ollama models, so removal can affect them. Core scanning does not depend on AI.

## Ask yAI slow, timeout, incomplete answer or source warning

Q: Why is the answer taking so long or missing references?
A: When a question needs Ollama, the model may load and read the prompt before the first text appears. A blank panel can occur during this step. The request stage shows what is happening; after completion, open Request details for timing. For a selected file, use View diff in Scan Results to see the comparison directly, or choose Automatic or Fast for a shorter model explanation. If the attached diff has no readable text, the default selected-file question shows the recorded facts immediately. Cancel stops waiting. Ask yAI clears invalid, cancelled or truncated drafts and cannot guarantee an answer time.

## Copy answers, sources and information icon

Q: How do I copy an AI answer or read its documentation?
A: Select text in the read-only answer panel and press Ctrl+C. Long answers scroll inside the response panel. Source buttons below it open the exact supplied documentation. The information button beside the model shows documentation version, privacy notes and the current status. Status messages appear in the answer header; hover to read clipped text. Other app labels may not support selection. Up to three recent exchanges are kept in bounded memory for follow-ups; New conversation or closing the assistant clears them. IntegrityGuard does not save conversation history to disk.

## Data location, privacy and troubleshooting safely

Q: Where are logs and data? Can AI inspect my files or explain my current failure?
A: For the desktop log, paste `%ProgramData%\IntegrityGuard\Logs` into File Explorer and open the newest `integrityguard-*.log`. The default shared data folder, `%ProgramData%\IntegrityGuard`, also contains the database, baselines and reports. Settings, profiles and per-account preferences can have their own protected stores. Ask yAI receives your question, recent exchanges, retrieved product documentation and any approved snapshot attached through the finding preview. It does not read other scan records, files or credentials. Describe the exact non-sensitive error and action if troubleshooting needs clarification. Do not delete the database or baseline storage to fix an unexplained problem; that can destroy history or recovery copies.

## Unsupported questions, follow-ups and ambiguous instructions

Q: Can you do it for me? What does "that" refer to? Can you answer unrelated questions?
A: Ask yAI model replies are read-only suggestions. The app also offers explicit, user-confirmed Review and fix controls for local code, with backup and freshness checks; the model cannot invoke them. Recent exchanges provide session context for follow-ups. If the earlier topic is missing or unclear, include the feature and task or ask for clarification. It cannot run scans, restore files, approve baselines, send mail, manage credentials or perform general unrelated tasks. If "install", "scan" or "fix" could refer to different named components, ask a focused clarification when the intended workflow cannot be established from the question. Do not fabricate an answer when the installed documentation lacks the feature or required detail.

## Report a bug, submit an issue or contact support

Q: Where do I submit a bug? How do I report an error or request help?
A: Report bugs and request features on GitHub Issues (https://github.com/ysaai-dev/IntegrityGuard/issues). Issues are public. For account or license help, use the IntegrityGuard support form (https://integrityguard.ysaai.com/Support).
1. Enter your name and reply email, a short subject describing the issue, and the message.
2. Include your IntegrityGuard version (Help → About), the page/action, steps to reproduce, what you expected and what happened. Include the exact error text and a redacted screenshot if useful; the form's message field accepts a description, not a file attachment.
3. Choose Open ticket and keep the reference number sent by email. Reply to that confirmation with the ticket number to add details.
Do not include passwords, API tokens, license keys, private source files or unredacted customer logs. Ask yAI can explain this process but cannot submit the ticket or inspect your computer. The support form also accepts product questions. If the site is unavailable, retain the non-sensitive reproduction notes and try again later.

## Start or install the Windows Agent service

Q: How do I start the Agent service?
A: Starting the service lets it process saved jobs; it does not itself run a specific job.
1. Open Settings → Agent and inspect installation and service status.
2. The Agent is normally installed during IntegrityGuard setup. Use Install Agent only if that button is shown because the service is missing; complete the setup and any Windows administrator approval.
3. Use Start Agent only if that button is shown because the installed service is stopped. If status is Running (including development), no separate installation or start action is needed.
4. Refresh status and confirm the Agent is running. If it fails, inspect the status/error and job history rather than assuming it started.
To execute a saved job, select it and choose Run job now. To set up automatic execution, configure a job separately. These service actions do not require opening the Desktop scanning menu. The installed Windows service can run without Desktop; the development Agent stops when Desktop exits.

## Configure an Agent scheduled job

Q: How do I create an automatic Agent job?
A: Prerequisite: the monitored folder exists, has an active baseline for integrity comparison, and the Agent is installed/running.
1. Open Settings → Agent and choose Add job. If that folder already has a job, select it and use Edit instead.
2. Set the job name and monitored folder. Under Before scanning choose Local files to scan the existing local copy, or FTP download to fetch current remote files first. For FTP download select the Saved FTP profile and enter the Remote root. Manage source credentials in Settings → Sources. Downloading updates working files, not the trusted baseline.
3. Set the schedule and enable Run this job automatically for scheduled execution. Leave it off for manual job execution only.
4. Choose whether to run that folder's selected optional security scanners.
5. Choose Save job and complete any requested administrator approval.
6. Select the saved job and use Run job now to test it; open View details for its result/history.
For nightly execution choose a daily schedule at your preferred local time; 2 AM is only an example. The computer must be awake and Agent running at the scheduled time. Saving a schedule does not execute the job or create its trusted baseline. Use Install Agent or Start Agent only if shown.

## Run an existing Agent job now

Q: How do I execute an Agent job immediately?
A: Prerequisite: the Agent is running and the saved job's monitored folder has an active baseline for integrity scans.
1. Open Settings → Agent and check service status; use Start Agent if needed.
2. Select the intended saved job. If it does not exist, Add job, configure it and Save job first.
3. Choose Run job now and complete any requested administrator approval. This uses the saved job configuration.
4. Choose View details and inspect status/history to confirm completion, warnings or failure.
Automatic scheduling need not be enabled to request a manual job run. A request is not proof of successful completion. Ask yAI cannot start the job itself; it only explains the controls.

## Choose the intended Agent action

Q: How do I run Agent?
A: Clarify whether the user means start the Agent service, configure a scheduled job, or run an existing Agent job now. All are under Settings → Agent but use different controls. Do not guess and combine service startup with Desktop scanning. For starting use Start Agent (Install Agent first if missing); for scheduling use Add job/Edit and Save job; for immediate job execution select the saved job and Run job now, then View details. A scan job needs the relevant monitored folder and active baseline. Ask yAI cannot execute these actions or inspect the user's actual service state.

## Before scanning: Local files or FTP download

Q: What is the Before scanning option for?
A: In the Agent job editor, Before scanning chooses which working files the job will scan:
- Local files: scan the files already present in the monitored folder on this PC.
- FTP download: download the remote files first, then scan the updated local copy. Select a Saved FTP profile and specify the Remote root. Manage profile credentials in Settings → Sources.
Choose Local files when this PC already has the files to inspect. Choose FTP download when you want fresh server files fetched before each job. The download can change local working files, so review the job's source and destination. This dropdown does not create, accept or replace a baseline. An active baseline remains a separate prerequisite for integrity comparison.

## Link source profiles to a monitored folder

Link source profiles associates an existing monitored folder with saved FTP and/or GitHub profiles; it does not connect, download, upload or scan by itself.
1. If needed, create the saved FTP or GitHub profile under Settings → Sources.
2. Open Monitored Folders and select the intended folder.
3. Choose Actions → Link source profiles… (not a Link button in Settings).
4. Choose FTP profile and enter FTP remote folder for this site when using FTP. One saved FTP profile can be reused across sites with different remote folders.
5. Choose GitHub profile if needed; it supplies the repository and branch for import. Choose (None) to remove a profile association.
6. Choose Save links. This saves the folder's associations, not a transfer.
For a separate scheduled job, review Settings → Agent → Before scanning and select the intended linked source download. Linking does not create a job or baseline, and does not upload files. Do not confuse linking an existing profile with entering connection credentials or browsing a server.

## SMTP providers: Gmail, Zoho, SendGrid and hosting relays

IntegrityGuard uses authenticated SMTP STARTTLS, usually port 587, with a username and password/app password or SMTP credential. OAuth sign-in and implicit TLS on port 465 are not supported. These are configuration examples, not tested delivery guarantees; account policy, region and sender verification can restrict access.
- Gmail: smtp.gmail.com, 587 STARTTLS, full email address as username. Use a Google app password only if the account permits it; 2-Step Verification is required and some managed/protected accounts cannot create one. Do not use the normal Google password or enable less-secure-app access.
- Zoho: use the exact server listed in the account's Server Configuration Details. Examples: smtp.zoho.com for personal/free organizations or smtppro.zoho.com for paid organizations, 587 TLS. Region/account type matters; use an app-specific password when required.
- SendGrid: smtp.sendgrid.net, 587 STARTTLS, username literally apikey; enter the provider-issued API key in IntegrityGuard's password field. Complete provider sender verification and permissions first. This uses SMTP authentication, not an IntegrityGuard web API integration.
- Hosting/company relay: request the SMTP host, STARTTLS port, SMTP credentials and allowed sender from the administrator. Do not guess settings from an email address.
Hotmail/Outlook.com requires OAuth2; this version cannot promise compatibility. See its separate limitation topic.
Open Settings → Email, enter provider details and permitted sender/recipients, Save, then Send test email. Never paste credentials into Ask yAI. Consult current official provider instructions; requirements may change.

## Hotmail and Outlook.com SMTP compatibility limitation

Q: Can I use Hotmail or Outlook.com for notification email?
A: Do not assume compatibility. Microsoft's current Outlook.com/Hotmail instructions specify smtp-mail.outlook.com, port 587 STARTTLS and OAuth2/Modern Authentication. IntegrityGuard currently supports username/password SMTP STARTTLS, not OAuth2, so it does not implement that documented sign-in flow. Do not promise that a normal Microsoft password or app password will work, or substitute smtp.office365.com as the consumer Hotmail server. Microsoft 365 business mail is a different service with administrator-controlled policies; do not assume it bypasses the OAuth limitation.
Use a relay that permits this app's SMTP authentication, such as an eligible Gmail app-password account, an appropriately configured Zoho account, SendGrid SMTP credentials, or a hosting/company relay. Check provider policy and test delivery. Supporting Microsoft OAuth sign-in requires a future product change, not different instructions in the password box.

## Dashboard overview: cards, folder totals and recent changes

The Dashboard summarizes saved results, not continuous live monitoring. Monitored Folders counts all saved targets. Last Scan, Changed Files and Recent Changes use each folder's most recent completed scan that is an error-free integrity scan; security-only scans do not supply file-change totals. A newer failed or partial attempt can therefore appear beside older successful totals.
Critical and High use current saved security findings across scanner runs, including separate vulnerability scans. They do not measure security coverage or prove safety. Click a severity count to open Vulnerabilities.
Baseline Age shows the creation date/time of the newest active baseline, not elapsed age. Inspect each folder under Baselines.
By Monitored Folder includes all saved folders, including unscanned and disabled folders. Check setup readiness, latest attempt and scanner coverage before interpreting zero counts. Select a row to filter Recent Changes; Show all folders clears the filter. Recent Changes shows 10 rows per page by default.
Refresh reloads saved data without scanning. Open Scan Results for file changes, and Vulnerabilities for scanner results. Ask yAI cannot see your current Dashboard; provide the relevant values in your question.

## Dashboard refresh, saved results and empty states

Refresh reloads saved data and clears the selected-folder filter. It does not scan files, create a baseline or change review decisions. The Dashboard loads initially; there is no periodic refresh timer.
All saved folders appear in the folder table, including disabled and unscanned targets. Setup readiness and latest attempt show what still needs attention. No scan attempts means no attempt was recorded. Failed or partial results are not a clean scan.
Last Scan and file-change totals come from error-free completed integrity scans. A newer failed attempt does not erase an older successful total; read the latest-attempt and coverage information alongside it. Security-only runs have their own saved findings and do not establish an integrity comparison.
No baseline means no active reference was found. Zero changes or findings can mean missing scans or missing coverage; it is not proof of safety. Refresh only reloads records. Ask yAI cannot see current values unless you provide them.

## Dashboard summary cards and count scope

Monitored Folders counts saved targets. Last Scan is the latest completion time among error-free completed integrity scans, or Never. Changed Files sums the five change categories from the latest such scan per folder. Security-only scans and incomplete scans do not replace those integrity totals.
Critical and High count current saved security findings across scanner results, including separate vulnerability scans. Unselected or failed scanners do not prove earlier issues resolved. A zero count is not a security guarantee. Open Vulnerabilities and check status, scanner coverage and finding details before drawing conclusions.
Baseline Age displays the creation date/time of the newest active baseline, not elapsed age or the oldest baseline. Use Baselines to inspect individual reference snapshots.
Selecting a folder filters Recent Changes; summary cards retain their overall scope. Click Changed Files to open Scan Results, or a severity count to open Vulnerabilities. Retained destination filters can make the visible totals differ.

## Dashboard folder table, selection and Show all folders

By Monitored Folder lists all saved targets, initially alphabetically, including disabled folders and folders without completed scans. Check setup readiness, latest attempt and coverage as well as saved integrity and security counts. A recent failure or partial attempt can coexist with totals retained from an older successful integrity scan.
Select a row to filter Recent Changes. Show all folders clears selection and restores the overall view. Changing folders returns Recent Changes to the first page. Refresh also clears selection. Summary cards retain their overall scope.
Current recent-change filtering compares display names without case sensitivity. Duplicate names can combine changes from different folders; use Scan Results to confirm the actual target and scan.
The tables are read-only. Use Monitored Folders to manage setup, Scan Results to investigate file changes and Vulnerabilities to inspect scanner findings. Selecting a row does not run a scan or alter files.

## Dashboard Recent Changes columns, limits and file actions

Recent Changes uses changed-file records from each folder's latest completed scan, excluding Unchanged. Rows are ordered by scan time newest first, then folder name and relative path. Recent Changes shows 10 rows per page by default for both all folders and a selected folder. Use Rows per page or the pager to see more.
Folder is the saved display name. When is scan completion time (fallback scan start) in local time, not the exact time the file was edited. Type displays ADDED, MODIFIED, DELETED, RENAMED or PERMISSIONS. Path is the recorded relative path within the monitored folder, not an absolute path or link.
Rows are read-only; double-clicking is not wired to open a diff. To inspect edits, click Changed Files or open Scan Results, select the relevant scan/change and use View diff. Review, Mark as expected, restore and baseline actions belong to their own pages; Dashboard row selection performs none of them.
If no rows remain, the table is hidden and shows No recent changes. Create a baseline and run a scan to detect file changes., or No changes for the selected folder in its latest scan. Empty changes do not mean there are no vulnerabilities. Ask yAI does not receive these rows automatically from Dashboard.

## Monitored Folders table, selection, refresh and paging

Monitored Folders lists saved local roots, including FTP/GitHub working copies. Refresh reloads saved targets, baseline readiness, review reminders, installed scanner options and saved choices; it does not scan or download. Selection is restored by target ID when possible, otherwise the first row is selected.
Name and Folder are read-only display name and absolute local root. Baseline is the saved baseline timestamp or None, with review recommended appended when needed. Last Scan is the saved timestamp or Never. Times use local short date/time format. Scanners shows saved tool names or None (integrity only). Status is Enabled or Disabled. Agent schedule is the only editable grid column.
Double-click a data row to open its root in Explorer. Use Actions for enable/disable, removal and source links. There is no general Edit folder/name/path/exclusions action and no search box on this page.
Rows per page defaults to 20, with 20, 25, 50, 100 and 200 available. First, Prev, Next and Last change pages; unavailable boundary buttons are disabled. Page size changes return to page one. No rows means the list has no loaded entries. The bottom status describes the current operation or failure; it is not durable scan history.

## Add Local Folder fields, validation and defaults

Open Monitored Folders > Add Folder > Local Folder. Name is a required display name; Folder is an existing local directory. Browse selects a path and suggests its final directory name only if Name is empty. You can type a path in this dialog. Empty Name shows Enter a name for this monitored folder.; missing/invalid Folder shows Select a valid folder to monitor. The service rejects the IntegrityGuard application data directory.
Store baseline copies starts checked; it saves the default for a later baseline capture and creates no copies now. Additional exclusions accepts one rule per line, trims lines and ignores blank lines. Default exclusions are always added in this dialog.
Add Folder registers the path and rules; it does not copy local files, capture a baseline or run a scan. New targets are Enabled and Agent schedule is checked. Duplicate names/paths are not rejected by this service. Cancel discards dialog entries.
After local registration, select the target and choose Create Baseline when you trust its files. The Folder added > Create baseline/Later follow-up is currently offered only after FTP/GitHub imports. There is no later generic editor for these registration fields on this page.

## Monitoring exclusions versus download exclusions

Monitoring exclusions determine which files are enumerated for baselines and integrity scans. Local Folder > Additional exclusions and FTP > Monitoring exclusions add rules to the registered target. Default monitor exclusions are .git, node_modules, bin, obj, logs, temp, *.log, *.tmp and *.cache.
Download exclusions in FTP/GitHub skip files/subtrees while importing. They are separate from monitoring exclusions. GitHub import does not copy its download rules into additional monitoring exclusions; default monitoring rules still apply. A file skipped during download is not fetched merely because a later scan runs.
Enter one rule per line. Blank lines are ignored and entries trimmed. Matching normalizes slashes and compares without case sensitivity. A leading * matches a filename/path suffix; other rules match exact paths, directory prefixes or path segments. This is not a full glob or regular-expression engine. Do not promise arbitrary wildcard syntax.
No general exclusion editor is available on Monitored Folders after registration. Check the specific source profile/import controls for transfer rules; do not remove a target casually because removal deletes its saved history and baseline copies.

## Monitored folder baseline readiness and capture confirmation

Baseline readiness is shown for the selected folder: select a folder to check readiness, Baseline required before scanning, Baseline active, or Baseline review recommended after a security fix. The no-baseline notice offers Create Baseline. Active means comparison is ready, not that files are secure.
Create Baseline opens target name/path and trust guidance. Keep file copies for restore starts from the target preference; without copies, hashes cannot reconstruct old contents. SECURITY REVIEW shows recorded review counts/source/guidance. Existing accepted risks remain unresolved vulnerabilities.
When review is recommended, tick I reviewed file changes and security decisions, and trust the current files. before Create baseline becomes enabled. This acknowledgement is not the stricter Scan Results reviewed-baseline recheck workflow. Cancel creates nothing. Capture uses current files, a generated timestamp label and cancellable file progress; a new active baseline retains baseline history.
The information icons explain trust and review. Review changes in the reminder runs an integrity-only scan and opens Scan Results; it does not mark changes expected or capture a baseline. Investigate unexpected changes before trusting replacements. The capture command requires selection and not busy; ordinary scan additionally needs Enabled and an active baseline.

## Per-folder security scanner choices and manual scan scope

Select a target on Monitored Folders. Security scanners for: names that target. Only installed tools allowed by scanner visibility/policy appear; unavailable options can be disabled. No target or a busy operation disables choosing tools. Settings > Security handles installation and availability.
Scanner choices save automatically for the selected folder, update its Scanners column, and are used by manual scans and Agent jobs. None selected means integrity only. These checkboxes do not hide old findings, install tools or start a scan. Save failure reports an error and restores previous choices.
Scan Now > Scan Selected Folder requires selected Enabled target, active baseline and not busy. It compares current local files, then runs applicable selected tools. It does not sync sources first. Scan All Folders sequentially covers all enabled targets with active baselines across the loaded collection, using each target choices; results open on the last scan. Current limitation: Scan All Folders availability checks the visible page, so it can be disabled on a page with no eligible rows even when another page has eligible targets.
Use Scan Results for integrity changes and Vulnerabilities for security findings. A failed/skipped scanner cannot establish absence of vulnerabilities.

## Agent schedule checkbox versus Enabled status and saved jobs

Agent schedule in the Monitored Folders table is an inclusion flag, not a schedule editor. It defaults checked for new targets and saves automatically, recording a settings audit. Clearing it excludes that folder from scheduled scan batches; manual Scan Now is unchanged.
Checking it does not install/start the Agent, create a saved job, choose a time or bypass baseline readiness. Scheduled scanning still requires the applicable saved job/service setup, Enabled target and active baseline. Configure actual jobs under Settings > Agent.
Status Enabled/Disabled is a separate target setting. Actions > Disable monitoring blocks new manual single-folder scans and excludes the target from Scan All Folders, while retaining root files, baseline and history. Enable monitoring resumes eligibility; no baseline is created by enabling.
On a schedule-save failure the app shows an error and reloads the list. Avoid toggling while another operation runs: the checkbox is not visually disabled by IsBusy and its save handler can return without persisting, so a temporary display change is not proof of a saved setting. Refresh to confirm.

## Monitored folder Actions, removal and retained files

Select a target, then open Actions. Open in Explorer opens its local root; double-clicking a data row does the same. Link source profiles saves FTP/GitHub associations. Sync from FTP downloads into that root. Neither action is a server upload.
Enable monitoring is available for a disabled target; Disable monitoring for an enabled target. They save status and retain root files, baseline and history. Manual scanning also needs an active baseline.
Remove folder opens Confirm Remove asking whether to remove the named target. Yes removes the target and related scans, baseline records and restore-operation records, clears operation-job target references, then deletes stored baseline directories. Files under the monitored root are not deleted. No cancels removal. This is more destructive than disabling: stored restore copies and history are lost.
Removal can report an error after database records have already been removed if baseline-storage cleanup or later audit fails. Refresh to inspect actual state rather than repeating blindly. There is no general Edit name/path/exclusions action on this page; do not recommend removal as a harmless way to edit.

## FTP import connection and destination controls

Add Folder > FTP / SFTP Server opens Download from FTP. Despite that menu label, this implementation uses FTP or explicit FTPS, not SFTP. Choose Saved profile or Enter connection manually. Connection details includes Host, Port (21 initially, valid 1-65535), required Username, masked Password, Passive mode (checked) and Use FTPS (explicit), initially unchecked. Manual entries do not create a saved profile.
Connect verifies access and lists Remote source. Editing connection details invalidates it and requires reconnecting. Up goes to parent; Refresh relists. Double-click directories to open them: the current open directory is the recursive download source, with no separate source-confirmation button. Selecting a file does not change it.
Download into is a read-only Browse choice. Monitored folder name is required and can be suggested from the remote folder/host. Monitoring exclusions affect later scans; Download exclusions skip transfer items. Download and add folder becomes available after connection/source selection, then checks required local destination/name. Cancel closes before transfer.
Downloads overwrite matching local files; use a dedicated destination. After successful registration, Folder added offers Create baseline or Later. This path currently does not automatically link the chosen FTP profile; use Actions > Link source profiles.

## Sync from FTP overwrite, profile links and scan offer

Select a monitored target and use Actions > Sync from FTP. The dialog fixes Download into to that target root and hides Browse/name/registration controls. It can preload the linked profile and per-site remote path; Connect is still required. Download to monitored folder writes the currently open remote directory recursively into that local root.
Matching local files are overwritten, local extras are not deleted by this transfer, and the trusted baseline stays unchanged. There is no separate overwrite preview/confirmation or rollback of already written files. Download exclusions still apply. Progress reports discovery/completed/skipped/current path; Cancel requests stopping and may leave partial content.
After download, the app updates source profile/path links and asks Run an integrity scan now? No keeps downloads without scanning. Yes invokes the scan method; ensure the target is enabled and has an active baseline. This offer currently does not recheck command availability. A scan compares downloaded files; it does not approve them or replace the baseline.
Link source profiles uses saved FTP and GitHub dropdowns with (None), an optional per-site FTP remote folder, Save links and Cancel. Saving validates profile existence, not remote connectivity; it performs no transfer, scan or job creation. A changed manual sync connection can retain an earlier saved-profile association, so review links before later automated work.

## GitHub import fields, saved tokens and archive behavior

Add Folder > GitHub Repository opens Import from GitHub. This imports an archive snapshot, not a Git clone/pull working tree. Repository URL starts https://github.com/; Branch starts main (blank falls back to main). Repository access is Public - no token or Private - GitHub token.
A saved GitHub profile fills URL/access/branch/download rules. URL becomes read-only and access locked; branch remains editable for this import without changing profile defaults. Private access needs a token or saved token; whitespace is rejected. Using saved profile token indicates reuse. The token-entry control is currently hidden when the profile already has a token; edit credentials under Settings > Sources if needed. Never share tokens with yAI.
Test connection resolves repository/branch access and shows a short commit or error; it does not import. The token-help link opens official instructions. Local folder is selected through Browse and required. Monitored folder name is required, with a URL-based suggestion when blank. Download exclusions skip copied archive entries; they do not become monitoring rules.
Import and add folder downloads/copies files, overwriting matching destination paths without a separate confirmation. It registers an enabled target, saves chosen profile association and offers Create baseline/Later. Cancel works before import; the whole dialog is disabled during work, so Cancel is not an active stop control. Errors may leave partial local files.

## Folder operation progress, cancellation and failures

Baseline and integrity operations show file progress with processed/discovered counts, current path or Preparing, and Cancel. The main owner is locked while work runs. Cancellation requests stopping; it is not immediate rollback. Baseline completion reports captured file count. Single integrity scan opens its Scan Results record.
If security tools run, progress transitions to scanner names/statuses, phase badge, summary, elapsed time and overall progress. View Log opens scanner logs. Cancel Scan requests stopping; when complete the action becomes Close for reviewing and dismissing. A failed/skipped scanner cannot confirm that issues are absent.
Scan All Folders runs eligible folders sequentially and opens the last scan after success. Cancelling does not remove earlier completed scan records. FTP progress similarly shows discovering/downloaded/skipped/current-path states and Cancel; partial downloaded files can remain. GitHub import instead disables its entire dialog during work and exposes no active cancel control.
Explicit add/scan/baseline/remove failures generally update page status and open warning/error dialogs; Refresh/profile-load paths do not all have equivalent local error handling. A failed target registration after import does not undo downloaded files. Review destination/state before retrying. Do not claim a cancelled/failed operation restored original files.

## Ask yAI response modes, thinking controls and performance

Automatic and Fast use reviewed product help or finding guidance when available. When an answer needs a model, Fast skips extended reasoning. Choose Deep Analysis for an explanation that needs more reasoning. The information icon explains the modes and shows the current decision. Deep shares its selected budget (512, 1024, 2048 or 4096) between reasoning and the answer, so it can run out before finishing. A code proposal that needs a model uses Fast.

Reviewed help can answer directly without a model. Existing conversation history and approved finding context remain available. Partial evidence is marked; context-window rejection asks you to reduce context explicitly. No automatic retry or silent promotion to Deep occurs. On incomplete analysis, retain the question/context, select Fast and press Ask manually.

Supported boolean thinking controls are checked against runtime metadata and response behavior. Unsupported settings stop with an explanation. Private reasoning is hidden; final-answer drafts stream and are validated at completion. Cancelled or budget-exhausted drafts are cleared. Elapsed time remains visible. A dismissible CPU advisory appears only when Ollama confirms the selected model is CPU-resident.

Code proposals are untested suggestions: review and test before applying, then Verify fix and test functionality. Metrics include load, prompt, first-answer, total and generation speed when available. Logs exclude source and reasoning. Ollama manages acceleration and CPU fallback. Modes never change drivers, environment, installation or selected models. Scanning and reporting work independently.

## What is OWASP Dependency-Check?

OWASP Dependency-Check is a software composition analysis scanner. It examines supported third-party dependencies for known vulnerabilities; it does not compare your files with an integrity baseline.

In IntegrityGuard:
- Install/configure it under Settings > Security. It requires Java; its vulnerability-data setup includes an NVD API key.
- Select it for the monitored folder when you want it included in a scan.
- Review its saved findings in Vulnerabilities, including the reported CVE, package and severity where available.

It is separate from Semgrep source-code analysis and Trivy. Missing or failed scanner results do not prove that dependencies are safe. A reported match needs review; updating a dependency requires testing and verification. Ask yAI explains findings but does not run Dependency-Check or apply a fix itself.

## What is Semgrep?

Semgrep is a source-code analysis scanner. It checks supported code against analysis rules to report potential security issues. It is different from comparing file hashes with an integrity baseline.

In IntegrityGuard:
- Install/configure it under Settings > Security.
- Select Semgrep for the monitored folder to include it in a scan.
- Review saved findings in Vulnerabilities. Inspect the rule, reported location and recommendation.

Some rules support the existing Apply fix action; others require manual remediation. Review any proposed change, test it and use Verify fix afterward. A clean, failed or skipped scanner result is not a guarantee of overall security. The model does not execute Semgrep or apply fixes. User-triggered app actions can apply a reviewed AI proposal with backup or run a scanner check.

## What is Trivy?

Trivy is a security scanner. IntegrityGuard's filesystem adapter runs it against a local folder using the configured scanner types; the default is vulnerability scanning. It can report known vulnerabilities in supported packages and dependencies. Other scanner types depend on configuration; do not assume every Trivy feature is enabled.

In IntegrityGuard:
- Install/configure it under Settings > Security and maintain its vulnerability data.
- Select Trivy for the monitored folder to include it in a scan.
- Review saved findings in Vulnerabilities, including package, CVE, installed/fixed version and severity where reported.

Trivy findings are separate from file-integrity changes and Semgrep source-code findings. A failed, skipped or clean scan does not prove files are secure. Review and test dependency changes, then verify them. Ask yAI does not run Trivy or apply a fix itself.

## SQL injection: general explanation versus code analysis

SQL injection happens when untrusted input changes the structure of a database query, rather than being treated only as a value. It can allow unauthorized data access or changes, depending on the query and database permissions.

Use parameterized queries/prepared statements with bound values instead of concatenating user input into SQL. Review database permissions and error handling too; generic filtering or sanitization alone is not a reliable substitute for parameterization.

This is a general explanation, not a finding about your files. To review an existing vulnerable implementation, select the finding in Vulnerabilities and prepare the relevant code context for Ask yAI. Automatic remains Fast; manually select Deep Analysis for more extensive reasoning about the implementation and remediation. Review every proposal, test malicious input is rejected without changing intended valid behavior, and use Verify fix plus functional checks. A successful scanner result does not certify overall security.

## Are security scanners required?

No. Dependency-Check, Semgrep and Trivy are optional for basic file-integrity monitoring. You can add a folder, create a trusted baseline and run an integrity scan without installing these security scanners. The optional Windows Agent and local AI are separate features too.

Use Dependency-Check when you want supported third-party dependencies checked against known vulnerability data. Semgrep checks supported source code against analysis rules; Trivy can check supported package/dependency vulnerabilities and other configured scanner types. Their coverage differs, so select the tools relevant to your project rather than assuming all three are mandatory or interchangeable.

Install/configure desired tools under Settings > Security, then select them for the monitored folder. Dependency-Check needs Java and vulnerability-data setup. Tools can take extra time and need maintenance. No selected scanners means integrity-only comparison; it does not establish that files are secure. A baseline detects changes, not every vulnerability. Ask yAI cannot decide your organization's compliance requirements from this conversation.

## Delete a baseline: eligibility and consequences

Q: Can I delete a baseline? How do I remove a baseline?
A: Yes, you can delete an inactive baseline only when no scans or restore operations reference it.

1. Open Baselines and select the intended baseline for the monitored folder.
2. If it is active, select another baseline for that folder and choose Set Active first. The active baseline cannot be deleted.
3. Select the inactive baseline and choose Delete.
4. Review the confirmation carefully. Deletion cannot be undone and removes that baseline's stored files.

Baselines referenced by scans or restore operations cannot be deleted. An inactive baseline is not automatically eligible for deletion. Deleting a baseline does not delete the monitored folder's live files. Ask yAI explains this procedure; it cannot delete a baseline for you.

## Browse saved findings: stored results and scan history

Browse saved findings is the viewing tab; selecting it does not start a scan. Current findings — latest successful checks is the default view. It keeps each folder/scanner's last successful evidence, including a clean result that supersedes an older detection. Unrun or failed scanners do not clear their previous findings.
Scan history — combined findings keeps saved historical detections; dated scan choices show their recorded results. Older records can legitimately contain repaired issues. No historical record is erased just to make Current findings clean.
To get new evidence, open Scan a folder now and run the intended available scanners, then View results.

## Scan a folder now: new security records and scanner scope

On Vulnerabilities, Scan a folder now checks a selected enabled folder's current files with the checked security scanners. Add and enable the folder in Monitored Folders first; no baseline or earlier integrity scan is required. Choose Folder to scan, verify its path, select available scanners, then start and confirm. At least one available scanner must be checked and the page must be idle.
Each run creates a new dated security-scan record. Previous records remain unchanged by this action. The run does not compare files with a baseline or create a trusted reference. Integrity Scan Now and scheduled integrity jobs still require a baseline.
Check scanner outcomes and coverage, then use View results or Browse saved findings. Failed, cancelled or skipped scanners do not establish that a vulnerability is absent. Unselected scanners are outside this run's scope; their earlier issues are not thereby resolved.
Review findings and decide whether the current files are trustworthy before capturing a baseline. A baseline records accepted files; it is not a vulnerability-free certificate.

## Vulnerability Summary, table filters and display controls

Vulnerability Summary describes recorded findings in the selected saved-results scope. Combined history may include older issues. Severity totals and issue counts describe that scope, not a live assessment of current files. Clicking a severity total toggles that severity filter.
The findings search matches rule/CVE, title, path, package or scanner. All severities, All scanners and All review statuses narrow the table; these are separate from the scanner checkboxes on Scan a folder now. Clear resets search and table filters. Paging changes which rows are displayed.
Expand gives the table more page space; Collapse restores the full view. Columns selects optional table columns; layout preferences are saved. Sorting and column resizing/reordering affect presentation. Selecting a finding enables applicable row actions. Double-click opens Details.
Refresh reloads saved records, scanner availability and displayed findings; it does not launch a security scan. Export PDF and Export Excel export the filtered findings, not only the visible page. Empty results can mean the selected scope/filter has no matches; check scan/scanner outcomes before concluding an issue is fixed.

## Vulnerability finding actions and automatic-fix availability

Select a finding on Browse saved findings. Details opens recorded evidence and a current-file preview, not an AI fix. Reveal in Explorer locates the file without editing it. Fix history shows applied attempts and successful manual-fix verifications. Verified means the reporting scanner no longer detected that issue; verification did not apply code or create a backup.
Select an automatic fix in Fix history to see the edit or version changes, backup and recorded Recheck outcome. For a successful Semgrep edit, View changes shows the recorded preview or compares the backup with the current file. An applied edit and its recheck are separate outcomes. If the reporting scanner failed, did not run, or was cancelled, the fix is unconfirmed. A successful recheck covers the selected finding. Older entries may have no recorded recheck.
Check required in the Auto fix column means a supported automatic fix option is recorded. Use Auto-fix candidates only to show those rows. Select one and choose Check and apply to check the current files. Ready to apply offers the proposed action for confirmation. Manual review needed gives the reason the check blocked the edit. Manual means no automatic path. Unknown means availability was not established.
Check and apply opens the plan without a model request. Current manifest and companion versions are checked. Newer or equal pins, ambiguous versions and lockfile resolution metadata can block automatic edits. A Semgrep precheck confirms the scanner and target file are available. If Semgrep reports No changes made after running, use Review manual fix when offered. Suggest fix with yAI first checks current files with the reporting scanner. No replacement is requested when the check finds no match. An inconclusive check needs approval for an unverified suggestion. Expand Review included details and check the code and scope before Propose.
Verify fix reruns the reporting scanner and refreshes findings; failed, skipped or cancelled checks do not verify a fix. Manual review records Accepted risk or False positive; it does not repair code or change severity. Baseline review remains separate.

If you see Dependency update needs review, the automatic update was blocked before editing. Use View finding details to review the scanner evidence and recommendation. If the version is a range or a prerelease, check the version your project actually resolves and the advisory. If an update is needed, use the package manager to update it and refresh any lockfile, then use Verify fix.


## Ask yAI included context, code excerpts and outdated lines

Ask yAI uses the question, bundled product help, bounded in-memory conversation and the included snapshot. It cannot freely browse your project, database or other scan records. Open Ask yAI from the selected finding or supported scan/change action to prepare that evidence.
Review included details expands the field choices. Uncheck sensitive or irrelevant fields before Ask. A finding code excerpt is prepared automatically when the local path is supported and readable; it is a bounded current-disk snapshot, not proof of the historical scan’s contents. Missing files, unsafe/linked paths, common credential files, unsupported encoding/binary content or size limits can prevent an excerpt.
An outdated or invalid recorded line now includes a bounded fallback excerpt with an explicit warning. Its displayed lines are not a verified finding location; review current code and a fresh scan. Excerpts can omit surrounding code. Include enough approved evidence for a reliable proposal.
Remove context clears the current conversation and attachment through the same reset action as New conversation. Opening or reviewing context sends nothing. When Ask needs a model, it sends the approved content to local Ollama. Closing the assistant discards its in-memory conversation. Suggestions remain untested until reviewed and checked.

## Review proposed code, highlighting and withheld fixes

Review code comparison opens a read-only comparison of the approved snapshot and proposed replacement. Green marks added/replacement lines; red marks removed/changed snapshot lines. Left numbers refer to original file lines when the snapshot includes file numbering. Right numbers start at 1 for the replacement block. The right side replaces the entire approved excerpt. Keep code outside that excerpt. Copy replacement copies the right-hand code for manual editing. Use Review and fix when available to confirm the edit and create a backup. After editing or applying, test the affected behavior and use Verify fix to recheck the finding.
The response contract covers the entire approved excerpt, which may itself be only part of a file. Check the full relevant code and preserve forms, links, output and other intended behavior. A proposal that deletes an unrelated form/page structure needs revision before use. Proposal structure checks do not prove correctness, safety or preserved behavior. Test on a copy and use supported scanner verification after a reviewed edit.
An unchanged replacement means the proposed code matched the approved code and was withheld. Other incomplete or unsupported proposals may also be withheld with an explanation. The app may retry an initial rejected model proposal once with the check feedback. If no proposal is available, read the rejection reason and use the manual guidance. Revise this fix is available only when a retained proposal exists and sends a focused follow-up in Fast mode.

## Scan a test project using installed security scanners

Use the same scanner integrations used for customer projects: Semgrep for supported source-code rules, and Trivy or Dependency-Check for supported dependency checks. Select installed tools in Settings → Security, then run Scan a folder now and inspect the actual scanner outcome. No manifest or sample detector creates vulnerability findings in the product.
Intentionally vulnerable source files are development test assets. Merely having a sample file does not establish that a scanner detects it; supported languages, rules, databases and scanner success determine the result. Use Ask yAI from a current finding to attach its recorded details, remediation guidance and readable current code. A generated fix remains unverified until reviewed and checked.

## Baselines page: snapshots, active reference and table columns

Baselines lists saved snapshots, with Date, Target, Files, Size, File copies, Manifest Hash and Active. Dates use local time; the manifest hash is shortened for display. File copies = Yes indicates stored content copies exist, not that every file is necessarily recoverable. A hash alone cannot reconstruct a file.
Select an inactive snapshot, then Set Active to use it as that folder’s future comparison reference. Only one baseline is active per folder. Set Active does not restore or edit live files, and there is no separate Deactivate command. Set Active is disabled for an active row, no selection or a busy operation.
Delete asks for confirmation and permanently removes an eligible inactive baseline and its stored files. Active baselines and snapshots referenced by scans or restore operations cannot be deleted; an enabled Delete button does not establish that service-side eligibility. Changing the reference does not remove old scans.
Refresh reloads snapshots/active flags; paging changes visible rows. This page has no separate details dialog or Create button. Start Create baseline from Monitored Folders, or use the reviewed creation action in Scan Results after reviewing the changes.

## Create baseline confirmation: file copies, security review and trust

Create baseline is started from Monitored Folders, or from the reviewed Scan Results action when its prerequisites are met. The confirmation shows the target name/path and explains whether it creates the first reference or replaces the active one while retaining history.
Keep file copies for restore starts from the folder’s stored preference. It uses extra disk space; without content copies, hashes detect differences but cannot reconstruct file contents. Review SECURITY REVIEW counts/source/guidance when present. Accepted risks remain unresolved vulnerabilities, and a clean integrity comparison is not a security verdict.
When review is recommended, check I reviewed file changes and security decisions, and trust the current files before Create baseline is enabled. This is a trust confirmation, not an automatic code fix. Cancel before confirming captures nothing; cancelling an active capture requests stopping and is not an immediate rollback guarantee.
Creating a new reference changes future comparisons; it does not restore old files, fix vulnerabilities or delete historical scans. The stricter reviewed Scan Results route also rechecks the captured fingerprint, active baseline and stored copies; rejecting stale evidence requires a fresh integrity scan and review.

## Scan Results controls: target filter, history selection and paging

Scan Results shows historical integrity comparisons. New security-only runs belong in Vulnerabilities, not Integrity scan history. Refresh reloads saved history and file changes; it does not scan current files.
Target filters history by monitored folder. The history table shows Started, Target, Trigger, Status and Changes; its pager changes visible scans. Select one or multiple scans to inspect their file changes. Multiple scans aggregate recorded rows and counts; they are not deduplicated proof of current changes.
The File changes table has its own Change type filter and pager. All shows the loaded changes, including unchanged rows when recorded. Added, Modified, Deleted, Renamed and Permissions narrow the visible list. Hidden rows still count toward the full review requirements.
Select one file row for View diff or Revert file. Revert all and Open Restore require exactly one selected scan while idle. Ask about scan/Ask about selected file requires exactly one scan and at most one selected file change. Clear excess selection rather than assuming a missing model. Read-only rows are evidence; scanning does not automatically revert files or accept a new baseline.

## Scan Results review controls: Mark as expected and Create baseline

Mark as expected toggles a recorded file-change review decision; Needs review reverses it. This saves the review state and audit information but does not edit live files, change a vulnerability decision or capture a baseline. Inspect the change before marking it expected.
The review counter covers all loaded changes, not only the current filter/page. The reviewed Create baseline action is offered only while idle with exactly one completed, error-free scan against the currently active baseline, a nonempty change list and every loaded row reviewed. Reviewing only visible filtered rows can leave it unavailable.
Create baseline opens the trust/security confirmation and then rechecks current folder content, metadata and stored-copy hashes against the captured review evidence. A changed active reference, changed files or an older scan without the required fingerprint can reject creation even after the button is enabled. Run a fresh integrity scan and review again; do not bypass the checks by trusting unexplained files.
The action creates and activates a new reference; old scan records stay available. Expected integrity changes are not automatically harmless or vulnerability-free, and Accepted risk remains a separate unresolved-security decision.

## View diff controls: recorded comparison and change navigation

Select a file change in Scan Results and choose View diff, or double-click a file row. The dialog is read-only: it shows line changes with old/new line numbers, a comparison description and available status/hash information. Closing it or navigating changes does not apply code, revert files or approve a baseline.
Previous change and Next change jump between changed blocks and wrap around; the position label reports the current block. They are available only when text-change anchors exist. Scroll to inspect surrounding lines.
Stored scan diff evidence is used when available. For older records without it, the comparison can fall back to available baseline copies and current disk content. Read the subtitle/status: a live fallback is not necessarily what existed at the historical scan time. Missing copies/files, binary/unsupported content, read/size restrictions or a metadata-only change can leave no text diff; read the explanation rather than infer missing code.
Use Revert file or the Restore workflow separately if you intend to undo an unwanted change. View diff itself cannot verify a vulnerability fix, and an integrity difference does not establish malicious intent.

## Ask about scan versus Ask about selected file: included evidence

On Scan Results, select exactly one scan and at most one file change. With one file selected the action reads Ask about selected file; clear file selection to ask about the scan summary. Use View diff to inspect the text comparison without Ollama. If the attached diff is unavailable or excluded, the default selected-file question reports the recorded change and review status without guessing the edits. Multiple selected scans or file rows disable this attachment action while busy work also blocks it.
Ask about scan includes recorded scan status/times/trigger/counts and a bounded list of up to 20 file changes; it does not attach every file’s source or every diff. Ask about selected file includes that change’s recorded type, path, sizes, hashes and review status, and automatically prepares a bounded before-and-after Diff excerpt when supported. Unavailable/unsafe/limited evidence is reported rather than invented.
Review included details before Ask; you can exclude fields. Opening the assistant only prepares the snapshot and starts a fresh session; Ask submits approved context. Historical scan metadata and a current-file finding excerpt have different meanings. Do not infer specific edits or security from sizes/hashes alone.
yAI can explain the included changes and suggest what to review. It cannot mark changes expected, restore files, apply fixes or create a trusted baseline. Use those app actions separately after your own review.

## Restore comparison controls: live files, filters and selection

Restore compares the current live folder with the selected baseline; it is not merely a historical scan display. Choose Monitored folder and Baseline. The comparison reloads, defaults to Changes only and checks recommended rows. Choosing a baseline here does not make it Active or copy files. Refresh reloads context, comparison and history without restoring.
Added, Modified, Renamed, Deleted, Permissions and Unchanged counts describe comparison categories. Category chips and the dropdown filter displayed rows; Unchanged is shown with All. Paging changes the visible page.
Select recommended checks recommended rows across the loaded comparison; Clear unchecks all loaded rows. Neither applies files. Restorable = Yes means the comparison recognizes a baseline-copy recovery path; it is not a guarantee the later write succeeds. Added files have no old baseline content to recover. Counts, selected rows and restorable counts can differ.
Select an eligible changed row and use Diff for a read-only comparison. Added/Unchanged rows do not enable that Diff action. Expand/Collapse on File changes or Restore history changes the available page space, not file state. Review the concrete confirmation before any restore.

## Restore selected, Restore recommended and Delete extras: actual scope

Restore selected restores checked, restorable rows in the current change-type filter, including its other pages. Checked rows hidden by another filter are not in that selected-path request. With no eligible paths, it explains the limitation. The command being enabled does not establish that selected rows are restorable.
Restore recommended currently invokes Restore all: it is not limited to checked rows, recommended rows or the current filter/page. The service uses all baseline files with stored-copy metadata, potentially including unchanged files. Read the all-files confirmation and the final Confirm Restore dialog. Cancelling a confirmation makes no restore request.
Delete extras is a separate opt-in folder-wide removal of files not in the selected baseline, with backup first. It is not limited to selected rows. Leave it off unless that wider removal is intended. Current files are backed up under Program Data before overwrite/removal. Missing baseline copies cannot be reconstructed from hashes.
For renamed files, restoring the baseline path can leave the newer name unless extras removal or Scan Results → Revert is used. Restore changes live files, not the active baseline or old scan history. Inspect operation results and history; partial failure is not a complete recovery. Ask yAI cannot confirm or execute restoration.

## Restore history, details and backup evidence

Restore history lists past restore operations for the selected folder. It has its own pager and Expand/Collapse presentation. Selecting an entry or opening View details does not undo a restore or repeat it.
View details loads the saved operation, including target/baseline identity, times, status, requested/restored counts, extras-removal flag, requester/notes and available per-file outcomes/errors. A missing record or load error is reported. Close dismisses the read-only details dialog. A completed history row describes that operation, not permanent current-file safety.
Baseline copies hold trusted reference bytes used for recovery. Pre-restore backups preserve files as they were before an overwrite or extras removal; these have a different purpose. A backup location does not by itself mean this dialog offers a one-click undo of the restore. Inspect available recovery evidence and confirm the intended files before a separate recovery action.
When the status reports errors, inspect the per-file outcomes and any recorded message rather than assuming every requested file was restored. Restore does not automatically rescan vulnerabilities, approve a new baseline or prove that code is secure.

## Reports generation controls: completed scan, PDF and HTML

On Reports, choose a completed integrity scan from Integrity scan history, then Generate PDF report or Generate HTML report. The controls are disabled without an eligible selected scan or while busy. Double-clicking a scan generates HTML, not PDF and not merely a preview of an existing report.
Generation reads that scan’s recorded file changes and associated security findings, saves a new report in the configured reports directory, records a report-generated event, refreshes report history and opens the saved file. It does not run scanners, compare current files or automatically email/upload the report. Findings JSON is saved separately when that scan has findings.
New security-only records from Vulnerabilities are not offered in this integrity-history picker. To export those findings, use Export PDF or Export Excel on Vulnerabilities with the intended saved scope and table filters. Do not assume an older integrity-scan report includes a newer independent security run.
Target filters both the scan list and saved-report list; their pagers are independent. Refresh reloads saved history without generating anything. No scans for a chosen target can mean the filter has no matching integrity history. A report is a generated record, not a fresh security assessment.

## Report history controls: open, delete and reports folder

Report history lists recognized saved HTML/PDF files in the configured reports directory. Generated, Format, Target, Scan started and Size describe the saved files. The Target filter narrows both history and source-scan tables; each has its own pager. Empty history does not mean scans were deleted: scans do not automatically create reports, and moved/unrecognized report files may not appear.
Select a saved report and use Open report, or double-click its row, to open it using the configured/default viewer. This does not regenerate it, run a scan or update its contents. Missing files or viewer/path failures are reported. Open reports folder opens the configured output directory.
Delete report asks for confirmation and deletes the selected report file. It does not delete the scan, baseline, monitored files or audit events. A companion findings JSON file is not removed by this selected-report delete action. Cancel the confirmation to retain the report. A saved report is a historical export; newer scans do not rewrite it automatically.
Open/Delete require an eligible report row while idle. Generating a report writes a file; browsing the list or changing the filter does not publish or email it. Inspect the actual saved file before sharing it.

## Audit Log controls: Agent filter, event type and search

Audit Log is a read-only view of locally stored operation events. When (local), Event, Folder, Job, Entity, Entity id and Message describe recorded events. Select/double-click an event for details; it does not rerun the operation. Missing event/context data is not proof that an action never happened.
Agent activity only filters to Agent job results and related scan/scanner events; later manual scanner reruns are excluded. Combine it with Event type and Search to find a job/folder. Event type defaults to All event types and changes the query immediately, as does the Agent checkbox.
Type text and press Search or Refresh to apply the text query; typing alone does not reload the table. Search matches messages, entity type, resolved folder/job/execution-source context and additional event data. It is not a search of project source files. Clearing the textbox and pressing Search removes that text restriction; reset other filters separately.
The pager queries matching stored events in newest-first order. Refresh resets to the first page and reloads using the current filters; it does not scan files, repair anything, delete events or change a baseline. A manual scanner rerun label identifies manual execution rather than an Agent-run scanner.

## Audit event details and CSV export scope

Select an Audit Log row and use View details, or double-click the row. The read-only dialog shows local time, event, folder/job, entity/type id and message. Additional event data is displayed when present; valid JSON is indented for reading. Close dismisses it. Opening details does not repeat or undo an operation.
Export CSV opens a Save dialog and exports up to 5,000 newest matching events using the current Agent, event-type and Search text values. It is not limited to the visible page. The text currently in Search is used for export even if you have not pressed Search to refresh the displayed table. Check your filters before sharing a file.
Columns include local timestamp, event type, folder, job, entity type/id, message and details JSON. The CSV is written as UTF-8 with a byte-order mark. Cancelling the Save dialog writes no export. Export requires matching rows in the last loaded count; it does not export the database, scan current files or automatically send email.
The 5,000-row cap can make the exported count lower than the full matching total. Export/read failures are reported. An event or CSV records what was logged, not a permanent guarantee that the current folder, license or security state is unchanged.

## Settings overview, section navigation and Refresh

Settings contains Sources, Security, Agent, Email, License and Ask yAI sections. Select a section in the left navigation to view its controls. Switching sections does not save form edits, activate a license, start a scan or install anything. Use the section’s own Save/Activate action where provided. The most recently selected section is retained in this app session.
The header displays the installed version, or a development-build label. Refresh is contextual: on Ask yAI it refreshes local runtime/models/hardware information. Elsewhere it reloads profiles, scanner detection, Agent status/jobs and saved email settings, then refreshes update information. It does not run vulnerability scanners or save pending edits; reloading saved settings can replace unsaved values.
Check for updates is a separate release action. Release-update controls are hidden for development builds. An orange update indicator means the app has detected a newer published version, not that it has installed one. Read actual status messages; yAI’s reviewed help cannot inspect your live installation state.
Section-specific setup and permissions differ: scanner/data downloads, Agent service actions and saved credentials are not one universal Settings Save operation.

## Application update controls: check, download, verify and cancel

In a release build, Check for updates compares the installed version with the configured online release manifest. If a newer version is known, the button can read Download [version] or Download update. A check alone does not install anything; the offered dialog asks whether to download and run the installer.
Choose Yes to download. Progress shows download and verification stages; the service checks the file’s SHA-256 against the manifest. A mismatch stops the launch and deletes the mismatched file. This hash comparison is not itself an Authenticode publisher-signature check or proof that signing approval has completed.
Choose No before download to skip. The dialog’s close action requests cancellation while downloading; interrupted downloads are cleaned up. An error is shown with OK to dismiss. Once the installer is launched, IntegrityGuard closes; follow the installer’s own prompts, including any Windows approval request. Cancellation does not promise rollback after launch.
Release-update controls are hidden in development builds. Quiet checks do not automatically launch an installer; a failed quiet check does not show an error dialog. An update requires a valid configured release source and working network. yAI cannot invent an available version or publish a release.

## Security scanner status, installation and Use in scans

Settings → Security lists scanner name, status, version and detection details. Not installed means Desktop did not detect that tool. Installed means detected but not included/ready for scanning. Ready means detected and allowed by the app’s scanner enablement; it is not proof the vulnerability database is current, a scan has succeeded or your project is secure.
Install opens the scanner’s installation guide when available. Read its numbered instructions; a separate Run installer action launches the bundled helper when offered. Advanced download/vendor links open external pages. Opening a guide or vendor page does not itself install the scanner. After installation completes, use Settings Refresh to detect it.
Use in scans is shown for installed Dependency-Check. It saves whether that optional tool is enabled for scan selection; it does not run the scanner or filter existing findings. Per-folder scanner choices and an explicit scan action still determine the next run.
Scanner installation locations expands read-only executable paths detected for the current Windows account. You can select/copy a path, not edit it here. The Agent service can run under another account and detect a different tool/path.

## Security data Update controls: Trivy versus Dependency-Check

Settings → Security has separate vulnerability-data Update actions. They download scanner data; a data refresh does not rescan your project, change a baseline or replace saved findings. Run an appropriate security scan afterward to assess current files.
Trivy vulnerability data Update requires Trivy detected and no Trivy update already busy. It forces a database refresh, shows progress/outcome and updates the recorded successful-refresh display when appropriate. A failed attempt is not a successful refresh or clean scan.
Dependency-Check Update requires a detectable executable, Java, a configured NVD API key and no conflicting update in progress. It forces NVD data maintenance, disables its Update button while busy, and shows progress/detail and success/failure. The first download can be lengthy; read actual progress rather than treating elapsed time as success. Do not promise a precise completion time. A successful refresh timestamp describes data maintenance, not a project scan.
Semgrep has no separate vulnerability-database Update button in this UI. Its rules/configuration differ from Trivy/NVD data. Settings Refresh redetects scanner status; it is not the same as either data Update action. yAI cannot infer installed tools or data freshness without evidence you provide.

## NVD key controls: Request key, Save key, saved indicator and Remove

In Settings → Security, Request key opens NIST’s NVD key-request website; it does not generate a key inside IntegrityGuard. It is disabled when the app already has a saved key. Follow the provider’s process, then paste the issued key into the masked field and choose Save key. Never put the key into Ask yAI.
Save key stores a nonblank entered key, clears the input and updates the saved indicator. A blank field with Key saved on this PC means the app can retain a stored key without showing its contents. Saving blank keeps an existing saved key; if none exists it asks you to enter one. The saved indicator does not validate that NVD accepts the key or that data updates succeeded.
Remove clears the key saved by this app on the PC. It does not revoke the provider’s key or delete your NIST account. Configuration/environment can supply a different effective key: lookup checks the saved key, app configuration, then environment. Removing the saved copy does not erase those other sources. Review the status rather than assume all credential sources are cleared.
Saving/requesting a key does not run a scan or update NVD data automatically. Use the separate Dependency-Check Update action after its Java/tool/key prerequisites are met.

## Settings Sources: shared profiles, linked folders and deletion

Settings → Sources manages reusable FTP and GitHub connection profiles. Each list has Add, Edit and Delete. Name and Details show the saved identity, host/user or repository/branch and linked-site count. Select a row to edit/delete it while idle. Merely viewing or saving a profile does not download files, create a monitored folder, capture a baseline or run scanners.
Profiles can be shared by multiple monitored folders. Changes apply to future workflows using that same profile; they do not retroactively move or change already downloaded files. Set the monitored folder’s profile association and its own FTP remote path under Monitored Folders → Actions → Link source profiles. The remote path is not an FTP profile-editor field.
Delete asks for confirmation, removes the selected saved profile and clears its links from monitored folders. It does not delete their local files, baselines or scan history, and it does not revoke provider credentials. Linked download/sync workflows need a replacement profile before they can work again. Cancelling keeps the profile.
Settings Refresh reloads saved profiles; it is not a connection test or a Save action. In this page the lists are scrollable read-only inventories with no separate pagers or network browser. Never paste source credentials into Ask yAI.

## FTP profile editor: fields, blank password and Save

In Settings → Sources → FTP profiles, Add opens a new profile and Edit loads the selected one. Fields are Profile name, Host, Port, Username, Password, Passive mode, Use FTPS (explicit) and Default download exclusions, one pattern per line. New editor defaults are port 21, Passive mode checked and explicit FTPS unchecked. Use values appropriate to your server; changing a saved profile affects its linked folders’ future connections.
Passive mode is the saved FTP data-connection choice. Use FTPS (explicit) selects explicit FTP-over-TLS, not SFTP/SSH. This app’s FTP workflow does not implement SFTP. The per-site remote directory is configured on the monitored-folder source link, not in this shared editor.
For an existing protected password, leave blank to retain the saved password. Entering another password replaces it; a new profile requires one. The stored password is not prefilled as plaintext. Blank is not a command to clear an existing password.
Save parses Port as an integer and submits settings/exclusions to the profile service, then closes on success and refreshes the list. It does not test server reachability or download files. Cancel before saving discards pending edits. The FTP profile editor has no Test connection button. Check errors and actual import/sync results separately; saving alone is not proof of working credentials.

## GitHub profile editor: access mode, saved tokens and Test connection

The GitHub profile editor has Profile name, Repository URL, Branch (new default main), Repository access, masked token for private access and Download exclusions (optional), one pattern per line. Save stores connection settings; it does not clone/download a branch or update local files. Future imports use the saved repository/branch.
Public - no token hides/clears the pending token input. Saving Public clears the stored token for that profile; changing the dropdown then cancelling does not erase the previously saved profile. Private - GitHub token requires a new token for a new private profile; when editing, blank retains an existing stored token. Nonblank replaces it on Save. A token cannot contain whitespace. Tokens are protected for the Windows account; never share them in Ask yAI.
Token saved means a stored token exists, not that GitHub accepts it. New token - not saved and Replacement - not saved describe pending input. Test connection checks current repository/branch/access using the entered token or saved profile credential. It contacts GitHub but does not save edits, download an archive or create a baseline. The editor is disabled during the check; read the result. Editing connection fields clears that displayed result.
The token-help link opens GitHub guidance; the UI requests repository access with Contents: Read. Organization policies can require additional approval. Cancel discards unsaved changes; closing clears the pending token field.

## Settings Agent Jobs tab: service status, next run and conflicts

Settings → Agent has Jobs and Desktop behavior tabs. Jobs shows Agent status, Next automatic run, Automatic jobs, saved jobs and their workflow/status. Starting the Agent, saving a schedule and requesting a job run are separate operations. Viewing or refreshing Jobs does not execute a job.
Install Agent is offered when missing and uses the published installer workflow, with Windows approval as needed. Start Agent is offered when stopped and requests startup. Confirm the refreshed service status; a request is not completion. Installed service execution can continue without Desktop. A development Agent runs with Desktop under your account and stops when Desktop exits.
Next automatic run comes from recorded enabled, non-conflicting job state; waiting for Agent refresh is not a precise new schedule guarantee. Automatic jobs counts enabled jobs without folder conflicts, not completed runs. The computer must be awake and Agent available at the scheduled time.
Each monitored folder can have one job. Add job needs an eligible folder without a job. Duplicate-folder conflicts block execution until extras are removed or the intended configuration is corrected. Jobs run sequentially, so requests can wait behind another run. Polling updates row status while the page is open, but retained state after a transient read failure can be older. yAI cannot inspect your actual service state.

## Agent job editor controls: local files, FTP and schedule fields

Add job or Edit opens the job editor. Set Job name and Monitored folder; confirm the displayed local path. Before scanning offers Local files or FTP download. FTP needs a Saved FTP profile and Remote root; credentials are managed in Settings → Sources, not entered into the job. Downloads update working files, never the trusted baseline. Download failure skips scanning and records the failure. No GitHub source option is offered here.
Run this job automatically controls scheduled execution. New jobs default to manual-only, Local files, Daily 02:00, four-hour interval input and security scanning on. Disabled scheduling does not prevent a saved job from Run job now. Daily/Weekdays use valid HH:mm local time; Weekdays means Monday–Friday. Every N hours accepts 1–168. Inputs enable according to schedule choice.
Run this folder’s selected security scanners uses that folder’s scanner choices, subject to global availability. It is not an all-tools guarantee. A scan needs the existing monitored folder and applicable trusted baseline; Save job does not create one or prove credentials/tools work.
Save job validates name/folder, duplicate folder, schedule and FTP prerequisites, then writes through the Agent configuration helper with approval when required. It does not execute the job. Cancel discards editor changes. Errors remain in the editor for correction.

## Agent job actions: queue now, edit, remove and history details

Run job now sends a queued request for the selected saved job; it does not run Desktop’s Scan Now command or prove completion. It requires an idle UI, running compatible Agent/available job engine, no duplicate-folder conflict, a saved job and that job not already running. Automatic scheduling can be off. Read the saved workflow before requesting; approval may be required. Jobs execute sequentially.
Edit loads saved fields into the editor; Save job is required to apply edits. Remove saves the job list without that job and disables its future runs; an already running job finishes first. The current Remove action has no separate confirmation dialog. It does not delete the monitored folder, baseline or scan history. No cancel-running-job action is offered here.
View details or double-click a job opens its folder/path, status, local schedule, next/last run, workflow/scanner plan and latest result. These are recorded/refreshed job states, not authority to assume success. Its history lists Agent events for that job, 20 per page. Refresh history reloads from page one; Previous/Next page matching events. View event or double-click opens read-only audit details; neither reruns the job. Close dismisses details, not the Agent or active job.

## Agent Desktop behavior: tray preference and completion notifications

Settings → Agent → Desktop behavior contains Minimize to the system tray and Show a desktop notification when an Agent job finishes. These preferences save automatically for the current Windows account; there is no Save job requirement for them.
Minimize to the system tray controls the minimize behavior, not whether a job is enabled or the service is installed. Closing the Desktop window exits Desktop rather than silently keeping it in the tray. The installed Windows Agent runs independently; the development Agent stops with Desktop. Closing a Job details dialog only closes that dialog.
Completion notifications are Desktop/tray alerts for observed completed jobs, warnings and failures while Desktop is running, including in the tray. They require the preference and a functioning visible tray icon; Windows notification/display conditions can also affect what is seen. They are not email, do not start jobs and do not prove a scan succeeded. Look at each result and history.
Turning notifications off does not disable schedules, stop Agent or remove audit history. Email notifications are configured separately under Settings → Email. A closed Desktop cannot display its tray alerts merely because the service is running. Do not confuse a missing popup with proof that an Agent job never executed.

## Settings Email fields: SMTP, sender, recipients and optional setup

Settings → Email configures optional SMTP delivery for Agent job summaries. Scanning and jobs work without email. IntegrityGuard does not supply an internal mail relay; use your provider or permitted network relay. This version supports SMTP with STARTTLS, not implicit TLS on port 465 or an OAuth sign-in flow.
SMTP server takes a hostname, not a web URL or spaces. Port defaults to 587; validation accepts a numeric port from 1–65535 except 465, but the selected provider must support the required STARTTLS connection. Username and Password or app password are the provider credentials. Leave username empty only for a relay that permits authentication by network; this is not an authentication bypass.
Sender email address must parse as an address; provider sender/relay permissions still apply. Recipients accepts at least one and at most 20 addresses. The label recommends semicolons; the parser also accepts commas/newlines. Save validates addresses, not actual mailbox existence or permission to send as that sender.
The Gmail help expander displays setup guidance and links to Google; opening them does not configure an account or authorize SMTP. Provider/account restrictions require separate verification. Never share SMTP credentials in Ask yAI. Save email settings and Send test email are separate actions.

## Save email settings, blank passwords and Agent credential access

To update SMTP, open Settings → Email, edit the server, port, sender or recipients, then choose Save email settings. Save before Send test email; the test uses saved values.
Save email settings validates the form and writes shared SMTP/notification settings through a helper with administrator approval. A successful save does not send email or prove provider access. Agent uses saved settings on its next relevant job; pending form edits are not its active configuration.
For a nonempty username, a new entered password/app password replaces the stored password; leaving the password field blank retains an existing one. Password saved describes stored credential presence, not successful login. With a username and no stored/new password, saving is rejected. Clearing username and saving clears the stored password for the unauthenticated-by-network relay configuration; do not do that unless the relay supports it.
After successful save the password input is cleared and saved settings reload. On leaving the Email view, pending password input is cleared. Settings Refresh reloads saved form values; do not use it as Save or assume it applies edits.
Credential storage and Agent access explains the shared configuration: password protection uses Windows machine encryption with restricted file access for the configuring user, administrators and LocalSystem Agent. A custom service account needs separate access. Another user’s load failure is not proof settings are absent. Never paste passwords into Ask yAI or assume changing unsupported provider configuration revokes prior provider authorization.

## Email notification rules and Send test email outcomes

Enable email notifications for Agent jobs controls automatic delivery. New settings default off, failures/warnings selected and success unselected. If notifications are enabled, at least one trigger must be selected. Exactly Completed uses the success rule; other result statuses follow the attention/failure rule when notification is invoked. Desktop manual scans are outside this Agent notification flow.
Send test email always loads saved settings, provider credentials and recipients. Save edits first. It works while automatic notifications are off and does not turn them on or require a job to run. Buttons are disabled while a save/test is busy; there is no dedicated test-cancel control. SMTP sending has a 30-second deadline, but read the actual result rather than infer delivery from elapsed time.
Test email accepted by the SMTP server means the provider accepted the message, not guaranteed inbox delivery. Check recipient addresses, inbox/spam and provider policy. Save success, enabled rules and a test acceptance are different states.
Agent emails contain job/folder/computer/status/time/result summaries without file or PDF attachments. Delivery failure does not change scan outcomes and is not automatically retried. Check job history/Audit Log for recorded notification outcomes, not just the desktop popup. Desktop tray alerts are configured separately and require Desktop to be running; Agent email can use the service’s saved configuration without the Desktop window.

## Settings License controls: key, Activate license and Refresh status

Settings → License shows License & activation. Paste the complete issued key from the registration email into License key, then Activate license. The button requires nonblank input; being enabled does not mean the key is valid. Activation validates the signed license, product/required fields and issue/expiry times locally before accepting it. It does not create or extend a key.
On accepted activation, the key is saved for the current Windows account, status/details update and the input clears. Rejected input leaves the previously saved license unchanged and shows feedback; a file-permission/save error is separate from key validity. Do not edit the key or paste it into Ask yAI.
Refresh status rereads and validates the saved key and expiry. It does not activate unsaved input, renew a license, regenerate a key or require an online portal check. Status can be Not activated, Valid, Expired, Invalid or an unreadable-file error. Details, when available, show licensed person/company/email, edition, license ID and expiry explicitly in UTC.
Renew free license opens the email-verified renewal page at https://integrityguard.ysaai.com/Renew. Contact Support for missing-key or delivery problems. Expiry is whatever the issued key contains; do not infer subscription terms or feature entitlements from the label. Local license-signature verification is different from Windows publisher/code-signing verification of the installer or application.

## Saved license and portal reporting: offline activation and pending reports

An accepted license is saved under the current Windows account in the local IntegrityGuard License directory. Normal use does not require repasting it at each launch. Another account or an unreadable/missing saved file can need separate activation/access review. Deleting the local file does not revoke the issuer’s key.
Offline activation verifies an issued signed key locally. The application separately queues an activation report for the configured HTTPS license portal when connected. The report contains the signed license key, application version, activation-event ID and a randomly generated app-installation identifier. This is separate from sending anything to Ask yAI; never include the key in a chat or public issue.
The reporting worker retries deferred reports while Desktop is running, with durable local pending/acknowledgement state and event identity to avoid duplicate acknowledgements. A network/portal/report-queue problem does not revoke or make an otherwise accepted local activation invalid. Refresh status checks the saved key locally, not portal-report delivery. Closing Desktop stops its reporting worker; later startup can resume pending work.
Audit Log can record activation, rejection and report/deferred outcomes without storing the full key in those audit entries. A recorded report acknowledgement is not renewal. Microsoft publisher-signing approval and license issuance/activation are separate processes; neither substitutes for the other.

## Settings Ask yAI Setup: runtime check, installer and startup

Settings → Ask yAI has Setup and System & models tabs. AI is optional; integrity scanning/reporting and reviewed product help do not require a model. Setup manages the separate local Ollama runtime, not your scan targets.
Check setup options obtains official installer metadata when this platform/setup state permits it; it does not install software. Download & open installer is a separate confirmed action, checks the downloaded package against release checksum information, then opens setup. Complete the external installer and return to Refresh. It does not download a model, save a model choice or start an AI answer. Runtime and model licenses/downloads are separate.
Start installed runtime appears for a detected installation that is not responding. It starts the local runtime and waits for readiness; it does not download a model. Standard install locations are detected; a custom installation can need manual Windows startup before Refresh. Cancelling this wait does not promise to stop the runtime process.
View runtime license opens the runtime license link without installing it. The embedded local-setup guidance does not require an account for the intended local workflow. Opening a vendor installer can update existing Ollama; IntegrityGuard does not uninstall it or delete its models as part of this setup. Read actual readiness/error status rather than assume opening setup completed installation.

## System and models controls: download, update, select and remove

System & models lists supported catalog choices, installed models and the current assistant selection. Choosing the dropdown candidate does not switch the assistant. Download model pulls that candidate after confirmation. If installed, Update model checks/downloads changed or missing layers for that tag, reusing cached layers; it does not update every model.
Use this model on an eligible installed row saves the assistant choice for this Windows account, including name and digest. Downloading and selecting are separate. Selected model means that exact installed digest matches the saved choice. If a tag changes, a model is removed or the saved digest is unavailable, Refresh and choose again; there is no silent fallback to another model.
Installed rows can include models outside IntegrityGuard’s supported catalog. Their use/remove controls are not enabled through this interface; installed presence does not establish supported response-mode behavior. View model license opens the candidate’s license link, not an automatic acceptance or download.
Remove model asks for confirmation and removes that model from Ollama on the computer, affecting other apps using it. Other model removals are not requested and scan records are unchanged. If it was selected, the app’s selection is cleared. Cancel/timeout may leave a completed underlying operation: Refresh before assuming removal or selection state. Model changes do not guarantee faster or correct fixes.

## Ask yAI hardware and compatibility information

System & models shows architecture, logical processors, total/available RAM and free space on the user-profile drive. These are observed resources, not a benchmark, GPU compatibility certification or tested speed recommendation. Custom model storage can use a different drive, and model file size is not the total runtime memory requirement.
Refresh rechecks runtime version, installed model metadata and supported response-mode capabilities. Capability text describes whether IntegrityGuard can request the relevant thinking control and supported answer mode; it does not prove a particular answer is correct, fast or secure. Unsupported/outside-catalog states are displayed instead of silently treating every installed model as compatible.
Automatic uses Fast with thinking off when a model is needed; Deep Analysis is selected manually in Ask yAI. Reviewed product answers can bypass the model. If runtime behavior contradicts the requested thinking control, the request can stop with an explanation. Model size alone is not a capability or quality test.
Refresh does not install drivers, change acceleration/environment settings, benchmark models or automatically select another model. If runtime is unavailable, last-known installed details can remain visible; read the availability message before treating them as fresh. Run-time performance and remediation quality require separate representative live tests.

## Local AI operation Cancel, progress and external downloads

The Cancel control in Settings → Ask yAI requests cancellation of the active setup/readiness/model operation. It does not undo completed installation, kill an already opened external installer, guarantee deletion of cached layers or revoke a saved model operation that the runtime already completed. Read the outcome and Refresh afterward.
Leaving this Settings view also requests cancellation and closes the download-information popup. An installer launched outside the app can continue. Cancel during runtime-start readiness stops waiting; the local runtime may still be starting. These controls are separate from Ask yAI’s answer-request Cancel.
Model progress is per layer, not a promise of exact remaining time. Cancelled downloads can retain layers to resume; another pull can reuse them. The model-download information icon explains estimates, layer progress, cached data and expected-drive free-space checks; Escape closes its popup.
Installer/model downloads contact software/model providers to obtain packages. They do not send scan records or source excerpts as part of the download request. Actual Ask questions are a separate local-model request using included approved context. Updating or removing a shared runtime model can affect other apps. Do not infer that a successful package transfer tested code-remediation quality.

## Help search controls: topics, groups, User guide and Ask yAI

Help has Help and About sections. Help search browses bundled documentation: field descriptions and reviewed workflow topics from the same question bank used by yAI. It does not scan project files, query your records, call a model or search the live internet.
With no search/group selected, Start here shows featured setup tasks rather than every topic. Choose a group to browse it; choosing the same group again clears that group selection. Typing nonblank search text clears a selected group and filters immediately. Search ignores punctuation, matches separate words across topic fields and ranks recognized task questions first. Categories distinguish scans, findings, recovery, reports, Settings and other workflows. This is bounded matching, not a guarantee of every paraphrase. Clear the text or change wording/group if no topics match.
Click a topic or select it and press Enter/Space to open its full bundled text in a separate topic dialog. Close dismisses it; reading instructions does not perform those actions. User guide renders the shipped Markdown guide to local HTML and opens it in the default browser; it can fall back to the source file if rendering is unavailable. A missing guide/browser failure is reported.
Ask yAI in Help opens the separate assistant window. It does not automatically attach an arbitrary finding/scan just because another page is visible. For evidence-specific questions, use the selected finding/scan action and review its included context before Ask. Reviewed help can answer without a runtime/model.

## About controls: installed version, notices and optional support

Help → About displays the product name and installed application version. Copy version copies that displayed version to the clipboard and shows success/failure feedback; it does not check the latest published release.
View license & notices opens LICENSE.txt shipped next to the application using the associated viewer. This is the software/third-party notices file, not the customer activation key or its renewal controls. Manage customer activation in Settings → License. A missing file or viewer problem is shown as feedback; opening notices does not activate or expire a key.
An update-available notice reflects shared update-detection state and directs you to Settings → Check for updates. It does not download/install an update merely because About is open, and an old notice is not a fresh server check.
Product website, Register and Support open https://integrityguard.ysaai.com/, https://integrityguard.ysaai.com/Register and https://integrityguard.ysaai.com/Support. They do not activate a license, renew a key or make a donation. Paste an emailed key in Settings → License. Renewal comes from Support, not from Register.
Buy me a coffee is optional and appears when a valid configured HTTPS donation link is available. It opens that external page in your browser; it does not submit a payment or change app activation. Read the external page before taking any action. If the link/browser cannot open, the app shows feedback. Do not infer a license purchase or feature entitlement from a donation control. The product links and the donation are separate.

## Main navigation and assistant window: expand, switch and return

The main sidebar selects Dashboard, Monitored Folders, Baselines, Scan Results, Vulnerabilities, Restore, Reports, Audit Log, Settings and Help. Selecting a page changes the displayed view and can reload that page’s saved data; it does not start a scan, restore files, accept a baseline or publish anything merely by navigation.
Expand navigation and Collapse navigation change the sidebar layout/labels, not monitored folders or saved settings. A collapsed icon can still identify its page through its tooltip. The window title shows the installed product version, not a newly available download version.
Ask yAI opens a separate modeless window so you can read the app beside it. Generic navigation to the assistant does not attach a selected finding automatically; use the evidence action for that item to prepare context. The assistant remains separate from the current page; closing it is different from closing Desktop. Closing Desktop closes its assistant as part of shutdown.
Switching pages is not a universal Save action. Forms that need Save/Activate/Save job must be committed explicitly; some views request cancellation when unloaded. Read the specific page’s behavior before leaving an operation. An orange Settings update indicator means a newer release was detected, not installed. Installation requires the separate confirmed update workflow.

## Tray menu and Agent notification cards: open, dismiss and exit

With Minimize to the system tray enabled, minimizing hides Desktop from the taskbar. Double-click the tray icon or use Open IntegrityGuard to restore the window and its prior normal/maximized state. Turning that preference off uses ordinary minimize behavior.
Tray Exit and the main window’s Close exit Desktop; they are not minimize-to-tray. An installed Windows Agent continues independently. The development Agent tied to Desktop stops on exit. Reopening the Desktop window is separate from starting the Agent service or queuing a job.
An Agent notification card shows a recorded job outcome. Close or its X only dismisses the card; it does not cancel, retry or undo the job. Cards normally auto-dismiss after about 15 seconds, with dismissal paused while hovered or keyboard-focused. Completed, warning, failed/cancelled/interrupted outcomes have different messages; a popup is not proof of security.
View scan results restores Desktop and navigates to the recorded scan when available. Without a scan ID, View activity opens Audit Log. A fallback tray balloon can simply reopen the app. Notifications observe new terminal-state changes while Desktop/tray runs; they do not replay every past run. The pending queue is bounded. Missing or dismissed cards do not remove history: inspect saved results or Agent details. Notifications are separate from email.

## File and transfer progress dialogs: cancellation versus rollback

A file-operation progress window shows discovered/processed counts and the current file when reported. A moving indeterminate bar indicates activity, not a measured percentage or reliable remaining time. Some Please wait windows only display status and have no cancellation action; do not invent a Cancel button or assume closing them controls the underlying work.
Cancel in a cancellable file-operation window requests cooperative cancellation. Cancelling means the request was made, not that every service/file write has already stopped. Closing an unfinished file-progress window also requests cancellation through its token. Completion/cleanup is handled by the calling operation.
FTP progress shows discovery, completed/skipped files and current relative path. It becomes determinate when a file total is known. Cancel or closing the transfer window requests cancellation, but this is not a rollback: downloaded/overwritten files or completed folders may remain. Review the caller’s result and current files before retrying or trusting a baseline.
The main page can be temporarily disabled while an owned progress window is active so the operation controls remain in one place. This does not mean the app crashed. Wait for an outcome or use the specific dialog’s supported cancellation. Restore/backups, partial cleanup and recovery are operation-specific, not promised by a generic progress label.

## Security Scan Progress controls: rows, View Log, Cancel Scan and Close

Security Scan Progress displays scanner states/details, completed count and elapsed time. Complete means the run reached its completion phase; it is not proof every scanner succeeded or that the project is safe. Inspect each scanner’s outcome and saved results. A skipped or failed tool cannot establish absence of its findings.
View Log opens the log entries collected for this operation in a separate read-only dialog, or says no entries yet. It does not rerun a scanner or necessarily contain every external-tool diagnostic. Close the log dialog to return to progress.
While running, Cancel Scan requests cancellation and changes to a cancelling state. Closing an unfinished progress window also requests cancellation where the caller supplies a cancellable operation. Neither promises immediate termination, rollback of saved results or successful verification.
After completed/cancelled/verification outcome, the action becomes Close and dismisses the window. Some workflows intentionally wait for you to review and close that outcome before the main page is enabled again. This is separate from starting another scan.
Verify fix can report Not detected, Still detected, Cancelled or Not confirmed. Demo samples run their declared current-file checks; legacy static outcomes are not proof of verification. Not confirmed means failure/unavailability/incomplete evidence, not fixed. A not-detected result requires a successful rescan and remains historical; verification itself did not edit files or accept a baseline. Read the issue/path/scanner details and relevant functionality tests.

## Confirmation and error dialogs: approval, dismissal and recovery scope

Read the dialog title, proposed action and button labels before choosing. An OK-only information/error dialog acknowledges the message; it does not prove an operation succeeded. In an OK/Cancel confirmation, OK can approve the pending action. In Yes/No, Yes approves the caller’s request; No declines it. Closing with the dialog X or Escape is a nonaffirmative result, not a substitute for Yes/Apply.
Confirm Automated Fix shows the target and dependency current/proposed versions or Semgrep autofix summary, plus the backup notice. Apply Fix approves the supported plan for the caller to execute; Cancel dismisses before that application request. This is distinct from the read-only AI code comparison: copying/reviewing a suggestion does not apply it.
An error, timeout or cancellation does not prove no files/settings changed. A failure can occur after an earlier step saved data. Read the specific result, history and available backups before retrying or recovery. Do not assume a generic message offers automatic rollback.
Access was denied points to account/path permissions. Use the required account or the specific administrator-approved workflow rather than assume every error needs elevated Desktop. Generic unexpected-error messages can point to the configured logs for investigation. Do not paste credentials, complete license keys or unreviewed customer details from errors/logs into Ask yAI. This assistant cannot confirm a destructive operation on your behalf.

## Windows setup components: Desktop, Agent and shortcuts

Windows setup requires administrator approval. Desktop is the required component. The Agent component copies service files; Install the Windows Agent service is a separate task that registers the service. Start the Agent service when setup finishes controls initial startup when installing a new service. These are separate choices: copying Agent files alone is not proof the service was registered or is running.
The optional Desktop shortcut starts Desktop; it does not schedule scans. Start-menu scanner installer shortcuts open separate helper workflows. Setup does not itself configure scanner credentials, install local AI models, activate a license or create a monitored-folder baseline. Configure these in the relevant Settings pages after installation.
The default Desktop installation folder is `%ProgramFiles%\IntegrityGuard\Desktop`, with `IntegrityGuard.exe` inside. A custom installation can use another path. The optional Agent files are in the separate `Agent` folder under the selected installation directory. Database, baselines, reports and logs normally go in `%ProgramData%\IntegrityGuard`. Ask where the installed files are to see the running Desktop folder and configured shared data folder.
Check Settings → Agent for the actual installed/running state and configure jobs there. A new service is registered for automatic startup; leaving the initial-start task unchecked does not mean it is disabled for future Windows startup. Existing-service upgrades follow their own restart behavior.

## Windows upgrade: existing Agent restart and preserved configuration

When setup detects an existing IntegrityGuardAgent service, it selects the Agent component and requires that component before replacement. The service-install and startup tasks are shown as updating the existing service and starting it after upgrade. Current successful-upgrade behavior starts an existing Agent even if it was previously stopped; it does not preserve a deliberately stopped state.
Before file replacement, setup inspects the service. A running service is asked to stop, with up to 30 seconds of polling. A paused/changing state, inspection failure or unsuccessful stop blocks preparation. Read the setup message and resolve the service condition before retrying.
If setup stopped a previously running Agent and then fails or is cancelled, cleanup attempts to restart it. This is a recovery attempt, not proof of successful rollback or a running service. After successful installation, setup checks startup for up to 15 seconds; inspect Settings → Agent and Windows service/event logs if it reports failure.
The packaged Agent schedule is copied only if absent and marked to survive uninstall. Shared data is under %ProgramData%\IntegrityGuard, separate from application binaries. Back up important data before upgrading. An installation error does not guarantee every earlier change was undone.

## Windows uninstall and release packages: data and verification limits

Uninstall is not a data wipe. Application files are installed under the selected application directory, while database/baselines/reports/settings/logs use %ProgramData%\IntegrityGuard. The installer has no general shared-data deletion step; its packaged Agent schedule explicitly survives uninstall. Treat remaining files as potentially sensitive and back them up before any separate approved cleanup. Do not assume reinstall resets configuration.
The current uninstall callback requests Agent stop and deletion after the uninstall phase, without checking the command outcomes. Verify Windows Services afterward; this source path does not establish clean removal of a running service or locked binaries. Uninstall does not explicitly remove separately installed scanners, Ollama or downloaded AI models.
A successful Desktop build is separate from creating and verifying a release installer. Packaging publishes Desktop and Agent, then requires Inno Setup. Signed packaging requires explicit signing configuration, Release mode and fresh output; it verifies signatures and generates release metadata. This wiring is not evidence that a particular downloaded installer is signed or that signing approval is complete.
After an upgrade, verify application version, expected data, Agent state/jobs and a representative scan. Live installation/upgrade/uninstall and publisher-signature acceptance remain release checkpoints. Downloading or checking for an update alone does not complete installation.

## Choose an integrity scan, security scan or scheduled job

Choose by what you want to check:
1. File changes plus applicable checked security tools for one folder: Monitored Folders → select its row → Scan Now → Scan Selected Folder. An Enabled folder and active baseline are required. File changes appear in Scan Results; findings appear in Vulnerabilities.
2. The same comparison across enabled folders with baselines: Scan Now → Scan All Folders. Each folder uses its own scanner choices. Inspect the saved history for the intended folder.
3. Security tools only, against one folder's current files: Vulnerabilities → Scan a folder now → choose folder/scanners → Scan [folder]. Each run creates a new dated security record. Browse saved findings opens on its result; View results returns there. This does not compare or replace a baseline.
4. Automatic scheduled work: Settings → Agent → Add job, configure its workflow/schedule, Save job and enable automatic execution. The Agent and computer must be available. Saving a job does not run it; Run job now is a separate test.
Changing Browse saved findings only changes the saved view. A failed/skipped scanner or a tool not selected cannot establish that its findings are absent. Refreshing a page is not a scan. Review the selected folder, scanner outcomes and scan date before comparing results.

## From a vulnerability finding to a reviewed fix and baseline

Start in Vulnerabilities with the intended folder, saved scan and finding. Read Details: scanner, rule/CVE, location, recommendation and available current-code excerpt. Saved evidence can be older than the working files.
If Auto fix is available, choose Apply fix and review the plan before confirming. If Manual, use the recommendation or Ask yAI with the selected finding and approved code. AI code is an untested proposal; reviewing/copying does not apply it. Review and fix can apply the exact reviewed replacement with confirmation, backup and a changed-file check. Advanced validation is optional; inspect skipped checks and the replacement scope.
After changing code/dependencies, choose Rescan finding or Verify fix. Run relevant project tests where available; installing tools alone does not create them. It reruns the reporting scanner only. Not detected in a successful rescan is evidence for that check; failed, unavailable or cancelled verification is not confirmation. Review warnings and functionality as well as the scanner result.
Then run an integrity scan and review the resulting changes in Scan Results. Mark legitimate changes as expected and create a reviewed baseline only after confirming the current files are trusted. A baseline records trust; it does not repair vulnerabilities.
Accepted risk and False positive are review decisions with reasons, not code fixes. Accepted risk retains the unresolved issue. Keep the finding evidence and chosen decision separate from successful remediation and baseline acceptance.

## Use Help and Ask yAI for product questions or finding analysis

Use Help to browse categories or search a feature, task or field. Search accepts recognized questions and separate words, ignores punctuation and ranks the reviewed task first when one matches. Click a topic or select it and press Enter/Space. User guide opens the shipped guide in your browser. None of these actions performs the documented operation.
Ask yAI uses the same reviewed product knowledge. Examples: how to add SMTP gives setup steps; where to add SMTP points to Settings → Email; how to update SMTP explains editing, saving and testing saved values. Recognized product help can answer without a local model. This is improved matching, not training Qwen's weights or understanding every sentence.
Name the feature and goal. For shared labels, include the page: Audit Log refresh is clearer than Refresh. Include relevant non-sensitive error text for troubleshooting; extra constraints are not silently removed to force a generic answer. If yAI offers topics, choose one or clarify your task.
For actual scan/finding/code analysis, open Ask yAI from the selected item, review included details and approve only the relevant evidence before Ask. Standalone chat cannot see the screen, browse unshared files or read live app records. The included snapshot can be limited or historical. AI proposals need review. The app offers user-confirmed Apply with backup and Rescan; the model cannot invoke them or restore files or approve baselines. Advanced validation is optional.


## Official IntegrityGuard website, support, download and registration links

Official IntegrityGuard links:
- Product website: https://integrityguard.ysaai.com/
- Support and bug reports: https://integrityguard.ysaai.com/Support
- Download the Windows installer: https://integrityguard.ysaai.com/Download
- Register for a license key: https://integrityguard.ysaai.com/Register

For support, include your app version, steps to reproduce, expected and actual behavior, and redacted error details. Do not send passwords, tokens or your complete license key. Registration sends the license key by email; check spam if it is missing. Help → About has Product website, Register and Support buttons for these same pages. These are product links, not the URL of a monitored website or an FTP server.


## Renew an IntegrityGuard license

Open Settings → License → Renew free license, or visit https://integrityguard.ysaai.com/Renew. Enter your registered email and complete CAPTCHA. The public response does not reveal whether that address is registered; first-time users must register instead.

For an eligible existing registration, follow the emailed verification link within 30 minutes and choose Confirm renewal. Opening the link alone changes nothing. Links work once. Renewal opens 30 days before expiry or after expiry, preserves remaining days, and emails a renewed key. Requests are limited to one email per registration per 15 minutes, with additional form rate limits.

Paste the renewed key under Settings → License and choose Activate license. The registration remains the same, so renewal does not add a new registered user. There is no automatic in-app renewal: the button opens the website.

Registering again resends a current valid key; it does not extend expiry. Refresh status only checks the saved key. If the renewed key was saved but delivery failed, register again to resend it. Check spam/junk; contact Support for exceptions or delivery problems. Do not paste keys into Ask yAI.

## License expiration, warnings and current feature restrictions

The saved signed license contains its actual expiry date. The default issued term is one year, but the expiry in your issued key is authoritative. Settings → License → Refresh status revalidates the saved key locally and shows Valid, Expired, Invalid or another read/validation result.
For 14 days after the expiry date, you can still add a folder, create a baseline, run a scan, check for vulnerabilities, and start an Agent job. After those 14 days, those actions stop until you paste a renewed key. With no license activated, those same actions wait until you register and paste the free key. Saved folders, scan history, restore, and Ask yAI stay available. A scan that is already running finishes. Expiry does not delete your monitored files or scan history. Renew free license opens the email-verified website; it does not automatically replace the saved key. Refresh status does not extend the term. Use https://integrityguard.ysaai.com/Renew, then activate the emailed replacement key in Settings → License.
An open license page can show stale status until refreshed. Ask yAI cannot see your saved key or confirm your personal expiry date.


## What HTML and PDF scan reports include

In Reports, select a completed integrity scan and choose Generate HTML report or Generate PDF report. Open the saved file from Report history to see its contents; the history row alone is not the report.
Newly generated reports include the scan summary, file changes and saved vulnerabilities with scanner, severity, rule, path and recommended action. They also include current review decisions and notes, latest recorded verification, applied fix attempts associated with that scan, and verification history. Fix history remains included when a later rescan has removed the original finding. A scan with no applicable history says so.
Recommendations are guidance; a successful fix attempt is not independent verification. Accepted risk and false positive are review decisions, not code fixes. Verification is a historical check, not a guarantee about later edits. Review decisions and latest verification are evaluated when the report is generated; findings are saved results for the selected scan. Regenerate older reports to include these new sections. Findings export from Vulnerabilities and the separate Fix history export have their own scopes.


## Customize FTP download exclusions and default image patterns

In Download from FTP, expand Download exclusions. Enter one pattern per line to skip matching files or folders before transfer. Examples: *.zip skips ZIP files; *.mp4 skips MP4 files; node_modules skips that directory. Exclusions reduce the files transferred and local storage used; browsing the remote tree can still take time.
New manual downloads and new FTP profiles start with *.jpg, *.jpeg, *.png, *.gif, *.webp, *.svg, *.ico and *.avif. Images are the default example, not the only file types you can exclude. Remove a pattern to include that type, clear the list to include images, or add other supported patterns. Saved profiles retain their own list, including an intentionally empty list; existing sync settings are not silently replaced by the new defaults.
Download exclusions differ from Monitoring exclusions: monitoring exclusions skip scanning files that may already be downloaded. FTP imports files locally; it does not upload reviewed changes back to the server.

## Add repair context: optional fields and examples

Add repair context is optional for most findings. Use it when the included excerpt is missing information needed to understand a finding. Scanner match: paste the exact scanner warning and matched code, for example SQL injection at line 42: connection.execute(query). Related code: include relevant callers or the function that constructs the query. Project details: give runtime/framework/dependency versions and behavior the fix must preserve, for example Python 3.12, SQLite; retain existing login responses. Leave unknown fields blank and exclude secrets.
Behavior to preserve describes normal inputs/outputs, forms, routes, defaults and failure responses that must remain. For most findings it is optional. For preferences merges and similar Object.assign / CWE-1321 shapes it is required before Propose: paste a bounded JSON contract (additionalProperties:false, partialUpdates:true, and allowed properties). Ask yAI prompts for that contract instead of guessing keys. What context would help? provides a checklist from already included evidence: exact match, relevant caller/execution, output intent and known project versions. It does not read other project files automatically or ask you to guess unknown values.
Choose Include these details to update the approved context. This clears the previous answer, conversation and proposal; it does not edit files or send a request. Review included details, then press Ask. Only included fields go to local Ollama. The information icon explains these rules.

Benefit: It gives yAI relevant information missing from the excerpt, reducing guesses about your project. Better context can improve a proposal, but does not prove the fix works.

## Review code comparison: inspect a proposed change

Review code comparison opens the approved source snapshot beside the proposed replacement. Red highlights removed or changed snapshot lines; green highlights added or replacement lines. Check the replacement scope and preserved behavior. Opening this window does not apply code, run project tools or send a model request.
The window shows actual validation results. Copy replacement is disabled for rejected or incomplete drafts. An available Copy button is not proof of correctness. Review any copied code before use and run meaningful project checks; a parser pass does not establish remediation.

Basic Review and fix is the default: propose → review → check → apply → rescan. Continue to apply advances to a separate confirmation; it does not edit files itself. Apply requires a complete proposal, one passed source-integrity check, no known failed checks, an unchanged whole-file fingerprint and a verified backup outside the monitored folder. Only an exact, unique replacement is allowed. Incomplete, rejected, linked or hard-linked files are blocked. UTF-8/BOM and line endings are preserved. A write failure attempts restoration from the backup. Saved build/project checks run only after confirmation. Check status must be reviewed; skipped checks are not passes. Rescan uses the finding’s existing Verify fix action; a clean result is not proof of behavior or overall security.

Benefit: It helps you spot unintended removals, duplicated code or changes outside the intended fix before you copy anything. The comparison itself does not test correctness.

## Set up validation: Project, Checks and Review

Review and fix is Propose → Review → Check → Apply → Rescan. Review check status; unrun checks are unverified. Saved checks need confirmation and failed checks block Apply. Advanced validation optionally adds Explain, Choose checks, Test and Results. Continue to checks opens that path. Refresh stale code and revise rejected proposals. Apply needs confirmation, backup and an unchanged file.

Choose checks… (formerly Set up validation) has Project, Checks and Review steps. Select the project folder and affected file. Detection suggests syntax checks, .NET tests and npm scripts. Suggestions are unselected and execute nothing. Use available checks selects ready checks. No JSON editing.

Install / setup… opens official instructions; no installer or environment change runs automatically. Check again preserves custom commands and selections. Tool detection does not prove compatibility. Advanced contains executable paths, arguments (one per line), 1–120-second command limits and custom security-check requirements. Other languages need custom tools.

Functional and attack checks need project assertions; installation does not create tests. Optional original/candidate functional comparison runs tests twice; both must pass. It is off by default, including older profiles. Builds may restore packages. Saving creates a setup file but runs no checks or model request. Unselected checks stay Not run. Test proposed fix… reviews commands before running.

Benefit: Choose checks that show whether a fix works in your project, preserves intended behavior and blocks the reported attack. Setup alone runs no tests; select Test proposed fix… to run them.

## Validate project copy: run configured checks on a proposal

Test proposed fix… (formerly Validate project copy) reviews commands, copies the project, matches approved source exactly and patches only the temporary candidate. With no saved setup, it opens Choose checks… first. A complete proposal is required.

For an attached Semgrep finding with included Rule and current local code, Use available checks can reuse the existing configured executable and Security rules without a custom wrapper. The original copy must reproduce that rule/file. The candidate must supply a successful, error-free report covering that file with the finding absent. Missing, skipped or unreproduced evidence never passes. Automatic reuse currently supports Semgrep; other scanners need custom checks or Verify fix after reviewed changes. No scanner is installed or enabled automatically.

A configured rescan can run alone; omitted functional/attack checks remain Not run. Custom commands keep their saved behavior. Attack tests must reproduce on the original and prove blocking on the candidate. An exit-zero scanner command alone is insufficient.

Results do not patch working source or update Current findings. The model does not choose or execute these commands. Commands execute as your Windows user, may access files/network, and are not OS-sandboxed. Limits: five minutes total, 120 seconds per custom command, 2,000 files and 50 MB per copy. Cancel validation stops incomplete checks; they are not passes. To check working files, use Verify fix or Scan a folder now.

Benefit: Review evidence and missing checks before changing source. Passing checks cover only their tested scope; scanner absence does not prove secure, preserved behavior.

## Revise this fix: manual model correction with failure details

Revise this fix sends one new local-model request using the selected response mode (Automatic uses Fast) to improve or complete the same approved proposal. It includes the complete retained candidate separately from the approved original, plus missing items, rejection reasons or bounded validation-failure details. Oversized revision context is rejected rather than silently shortened. It can take time and use local compute. It does not apply code or run project commands. No retry runs automatically.
Validation results are not automatically injected into every ordinary Ask request; the manual revision action carries its failure feedback. Review logs for secrets before sending them. A revised proposal needs fresh validation: previous passes do not transfer to new code. A request can still fail, and a revised answer is not proof of remediation.

Benefit: It lets yAI address specific missing items or recorded failures instead of starting another request without that feedback. The revised proposal still needs fresh checks.

## Understand proposal validation status and missing checks

Proposed means validation is pending; incomplete drafts need their missing pieces completed. Partially checked — fix unverified means some checks passed but required evidence is missing. Syntax or source-integrity checks alone do not prove behavior or security. Not run means that check was not performed, including when its tool or configuration is unavailable.
Rejected means a required check failed or the code was withheld. Review the specific reason, then revise the proposal or correct the validation setup. Rejected and incomplete drafts cannot be copied using Copy replacement. Validated for this finding — within the tested scope requires one passed result for every required check: source integrity, syntax/compiler, project functional tests, attack regression and targeted rescan. It describes the configured checks and snapshot, not overall application security. New code or a different setup needs fresh evidence.

Benefit: It separates passed, failed and missing evidence so you can see what still needs checking before relying on a proposal.

## Ask yAI proposal buttons versus checking current files

Add repair context supplies optional information for the next Ask. Review code comparison displays a diff. Choose checks… saves commands. Test proposed fix… runs confirmed checks on temporary copies of a proposal. Revise this fix makes a manual local-model request; the other four actions do not invoke the model.
The default Review and fix applies only after review and confirmation with a backup, then offers Rescan finding via Verify fix. To check other files already edited on disk, use Vulnerabilities → Scan a folder now or Verify fix. This is separate from proposal validation and does not apply a patch. Real tools provide their supported analysis; Demo runs only its declared sample checks.
After a successful scan without that finding, Current findings no longer shows it for that folder/scanner. Failed or cancelled checks do not clear known findings. Dated/combined history can still show earlier detections. A no-match result is scoped to the checks performed, not whole-file security.

Benefit: It separates model suggestions, current-file checks and project validation so you can choose evidence for the actual stage of your repair.

## Older sample findings are excluded from customer results

The former built-in sample scanner has been removed. Its saved findings and fix-history entries are excluded from customer results, reports and risk counts; the stored data is retained without being treated as real security evidence. The old scanner configuration switch no longer enables anything.
Run an installed security scanner to obtain current findings. Use Verify fix after reviewing and applying a correction; it reruns the reporting scanner. Ask yAI uses the selected scanner's evidence and current approved code. Missing tools, failed scans and unverified model suggestions do not establish that a vulnerability is fixed.

## Validation arguments, executable paths and time limits

In Choose checks… → Checks, select the check to include, then use Executable to choose the full path of its installed tool. Enter one argument per line in Arguments. Do not wrap each argument in shell quotes; a path containing spaces is one line. This is not a shell command editor. Use a trusted script file as an argument to its interpreter when your project needs a wrapper.
Time limit is 1–120 seconds per command; the initial value is 60. Project validation also has a five-minute total limit. Choosing a tool or saving the profile executes nothing. Review the actual commands before confirming Test proposed fix…. Check requirements explains the evidence required for attack and targeted scanner checks.


## Attack regression evidence and targeted rescan markers

Test proposed fix… needs meaningful checks, not just printed success text. For Attack regression, the original copy must exit nonzero and emit YAI_ATTACK_REPRODUCED after demonstrating the reported attack. The candidate must exit zero and emit YAI_ATTACK_BLOCKED after demonstrating that the same attack is blocked. A baseline that does not reproduce the attack cannot establish remediation.
For Targeted rescan, use the actual scanner and a wrapper that checks the specific finding. It must exit zero and emit YAI_FINDING_CLEARED only when that finding is absent. Do not print these markers unconditionally or replace assertions with echoes. IntegrityGuard checks the reported evidence; it cannot prove a custom test or wrapper is correctly written. Also test legitimate behavior separately.


## Validation copy limits, excluded files and missing dependencies

Test proposed fix… allows at most 2,000 files and 50 MB per copy. Select a smaller project root if the copy exceeds those limits, while retaining the files your checks need. Linked project directories or entries are rejected. The affected source must be UTF-8 text and remain inside the project root.
The copy skips .git, .svn, node_modules, bin, obj, .venv, venv and target, plus .env-prefixed files, names containing secret or credential, and common key/certificate/license extensions. Missing dependencies or excluded configuration can make a check fail; this is not evidence that the proposal is secure or insecure by itself. Review the check setup. Commands can restore dependencies or reach external resources when run, so review them before confirmation. These exclusions are limited filename rules, not a guarantee that every secret is removed.


## Source mismatch, ambiguous excerpts and stale validation

Validation applies the approved excerpt only when it identifies one exact source match in the affected file. Missing or repeated matches cannot safely locate the replacement. If the working source changed, refresh the finding context from current files, review the excerpt and request or review a new proposal. Do not weaken the check or paste an old fix into an uncertain location.
A source change during validation fails source integrity. A revised proposal requires fresh checks. Saving a different validation setup resets successful dynamic checks; known failures remain visible until new evidence addresses them. A previous pass describes the tested snapshot and configured checks, not later edits.


## Incomplete structured proposal and no accepted fix

An incomplete structured proposal means the model response did not meet the required proposal format or completeness checks. A valid draft may still be missing its explanation or distinct test cases. Unsafe, unchanged or ambiguous replacement code can also be withheld by separate review checks. Read the specific displayed reason; elapsed time alone does not identify the cause.
No fix was accepted means no usable patch was accepted by that request; it does not mean the source file was repaired. Use Revise this fix when offered for one manual correction request, or review included context and try a compatible selected model. No automatic retry is performed. Rejected or incomplete drafts cannot be copied using Copy replacement, and a later complete answer still needs meaningful validation.


## Already parameterized SQL and an older injection finding

A prepared query using placeholders and separately bound values may no longer show the concatenated-query pattern described by a saved SQL-injection record. Another replacement should not remove those protections merely to produce different code.
Run Verify fix or the reporting scanner again. The updated Demo checks current source against its declared sample rule; a successful no-match check removes that sample from Current findings. Older static demo records and dated/combined history can retain the previous description. A failed or legacy-manifest check does not verify the repair.
The observation covers the shown query and check scope. It does not establish safe password storage, every data flow or whole-file/application safety. Use meaningful functional tests and appropriate real source-code scanning.

## Unexpected DialogResult error while cancelling a dialog

“DialogResult can be set only after Window is created and shown as dialog” is an IntegrityGuard window-lifecycle error. It is not a vulnerability detected in your project. Dismissing the error with OK does not retry the action or prove that any earlier operation completed. Cancel is intended to dismiss an unapproved dialog.
Reopen the page and check its saved state before repeating the intended action. For validation setup, saving a profile does not run checks; project files are changed only in temporary validation copies by that workflow. Report the installed IntegrityGuard version, dialog name, whether you used Cancel/Escape/window Close, the exact message and a redacted screenshot or relevant log. Do not include credentials or entire source files. yAI cannot determine saved state from the error alone.


## Access denied, missing files and safe error reporting

Access was denied means the Windows account performing the operation lacks required access. Check the named path and permissions for the Desktop user or Agent service account, as appropriate. A missing-file or I/O error can also follow a moved file, unavailable drive, lock or interrupted operation. Use the exact path and operation in the message; yAI cannot inspect them automatically.
Unexpected errors may direct you to %ProgramData%\IntegrityGuard\Logs. Review and redact logs before sharing. Include version, page, action, exact message, time and whether Desktop or Agent ran it. An error does not guarantee that no earlier files were written. Inspect the resulting state and any restore/fix history before repeating an operation that changes files. Do not delete the database or trust a new baseline just to hide an error.


## Disabled controls, missing actions and page-specific labels

Name the page or dialog and exact control label, then describe the selected row and visible status or error. yAI cannot see your screen, selection or settings automatically. A disabled control can depend on selection, busy state, available tools, stored file copies or required evidence; the exact reason depends on that control. Do not assume every disabled action needs installation or a license change.
Use hover help or the information icon when available. Help search and Ask yAI use bundled, version-specific instructions. Labels such as Refresh, Clear, Save, Update and Cancel have different scopes on different pages. A documented control may be conditional, in a different tab or unavailable in an older build. Check Help → About for the installed version and identify the page before following instructions.


## GitHub access errors, branches and private repository permissions

For GitHub import, 401 means the token was rejected; check validity or expiry. A 403 can mean denied access or an API rate limit. A 404 can mean a missing repository/branch or that the token cannot access it; it does not prove the repository does not exist. For a private repository select Private and use a saved profile or token granted access to that repository with Contents: Read permission. Check required organization approval/SSO and the branch name.
Connection failures can involve network, proxy or firewall access. Test the intended saved profile under Settings → Sources where available; saving profile details alone is not a successful import. Do not paste tokens into yAI. An import downloads a snapshot, may overwrite matching local files, and does not create a Git clone or a trusted baseline.


## Email validation errors and saved-setting test scope

In Settings → Email enter an SMTP hostname without a URL or spaces and a numeric port from 1–65535; port 465 is unsupported. Use your provider’s STARTTLS service, usually port 587. Enter a valid sender and 1–20 recipient addresses separated by commas, semicolons or new lines. If notifications are enabled, choose at least one notification trigger.
A nonempty username needs a saved password/app password. A network-authorized relay can use an empty username if your provider permits it. Save email settings before Send test email: the test uses saved settings, not unsaved edits. SMTP accepted confirms server acceptance, not inbox delivery; check inbox/spam and provider delivery logs. yAI cannot read credentials or verify your provider account.


## Agent schedule validation, duplicate jobs and email legacy field

An Agent job needs a name and monitored folder. Before scanning currently supports Local files or FTP download, not GitHub download. Daily/Weekdays use the computer’s local time; enter HH:mm in 24-hour format. Every N hours accepts 1–168 hours. A folder with an existing job must use Edit on that job rather than a duplicate.
The old per-job EmailNotification field is rejected by the job validator with “Email notifications are not available yet.” This legacy field is not the supported email configuration. Current Agent completion email is configured separately under Settings → Email with saved SMTP settings and notification rules. Do not infer that all Agent email is unsupported from that legacy message. Automatic execution also requires the running Agent and an awake computer.


## Export Excel means CSV and exports have different scopes

Vulnerabilities → Export Excel saves CSV that Microsoft Excel can open; it does not create an .xlsx workbook. Its hover help identifies the CSV format. Findings export uses the current filtered findings set, including rows across its pages; it does not run a new scan. Sample matches are included under All scanners; filter explicitly if you want only a particular scanner. Choose the intended scanner/filter view before exporting.
Export PDF is a findings export for that view. Reports generates a separate PDF/HTML report for a selected completed integrity scan. Audit Log CSV has its own filters and 5,000-event limit. Fix history export is separate again. Do not assume those exports contain the same rows or evidence.


## Question limits, attached context and memory-only history

Ask yAI accepts a question of up to 2,000 characters. Add repair context has optional limits: Scanner match 1,200 characters, Related code 3,000, Project details 1,200. Use relevant, redacted details rather than entire projects. Included context is bounded separately; review what remains checked before Ask.
Changing included context clears the previous answer, conversation and proposal so evidence is not mixed. Attaching a new finding starts a new conversation; attaching alone sends no question. New conversation clears the assistant session, not saved scans or findings. The recent exchanges shown are bounded, memory-only context for follow-ups, not a persistent chat archive or proof that earlier answers were correct.


## Local model knowledge versus evidence that a repair works

A model may understand a programming language but still lack your project’s versions, dependencies, calling code and intended behavior. Language knowledge alone cannot establish that a replacement fixes this finding or preserves the application. Hardware/model compatibility is not a code-quality certification. yAI sees only approved context and bundled product help, not the entire project automatically.
Supply relevant repair context when needed and review the proposal. Project tools can support any language; built-in syntax checking exists only where a suitable parser is available. Unavailable checks remain Not run. Use meaningful functional tests, a regression that reproduces the original attack and blocks it in the candidate, and a targeted real-scanner check. Even all configured passes establish only the tested scope, not universal security.


## Disabled scan actions: selected folder and all folders

Scan Selected Folder requires a selected, enabled monitored folder with an active baseline, while the page is idle. Select the intended folder, check Enabled, and create or select its trusted active baseline. Scan All Folders requires at least one enabled folder with an active baseline and an idle page. A folder merely being listed is insufficient.
These guards do not require local AI or a security scanner for a basic integrity scan. Choosing saved results does not run a scan. If the folder is already eligible, finish the current operation and inspect its status rather than repeatedly pressing scan.


## Disabled baseline actions: Set Active and Delete

On Baselines, Set Active and Delete both require a selected inactive baseline and an idle page. Select a different snapshot whose Active state is false. The active baseline cannot be deleted through this action; deliberately choose another trusted baseline as active first if that is your intended change.
Set Active changes the comparison reference; it does not restore source files. Deleting a baseline removes reference material and may remove restore copies, so inspect the confirmation. An enabled button is not proof that the snapshot is safe to trust.


## Unavailable reviewed baseline: all changes and scan prerequisites

The reviewed Create baseline action in Scan Results requires exactly one completed, error-free scan against the currently active baseline, at least one change, all changes marked expected, and an idle page. Review all changes, including rows outside the current filter or page. Investigate unexpected changes rather than marking everything expected to enable the button.
The action may be hidden until its conditions hold. A zero-change scan does not enable it. The application rechecks evidence during creation; the button being available is not a promise that later file changes will be accepted. Initial baseline creation is a separate action on Monitored Folders.


## Disabled scan-result actions: Ask, diff and restore selection

Ask about scan/selected file requires exactly one scan selected, at most one change selected and an idle page. View diff needs a selected change; content may still be unavailable.
Revert all requires exactly one completed, error-free integrity scan with a baseline and an idle page. Revert file additionally requires a selected change. An incomplete scan cannot authorize reverting file changes. Resolve read errors and run a fresh integrity scan. A security-only scan without a baseline cannot revert changes; its finding actions have separate checks.
Open Restore opens the restore workflow; selection alone does not prove valid backup copies exist. Review scope and confirmation. Restore with Remove added files checks that current files can be enumerated before modifying files; a read error fails the operation.
Changing filters or selecting historical results does not scan or alter files. Inspect status and coverage before interpreting zero changes.

## Disabled report actions: completed scan and saved report rows

Generate PDF report and Generate HTML report require a selected completed integrity scan and an idle Reports page. Select the scan in the scan table, not just a saved report row. A standalone security scan is not a completed integrity scan for this action.
Open report and Delete report require a saved report row and an idle page. They use a separate table. An enabled Open action does not prove the report file still exists; a later open error can mean it was moved or deleted. Refresh reloads records; it does not create a missing report or run a scan.


## Disabled vulnerability actions: selection, supported fix and scanner choices

Details, Check and apply / Suggest fix with yAI, Manual review, Reveal in Explorer and Verify fix require a selected finding and an idle page. Check and apply appears when IntegrityGuard recognizes a supported automatic fix option. Apply fix is the confirmation action after the current-file check passes.
On Scan a folder now, running scanners needs an eligible folder, at least one checked available scanner and an idle page. Scanner table filters only change displayed rows. Export requires a nonempty filtered set and an idle page; it uses filtered rows across pages. Demo Verify fix runs only its declared sample checks; a legacy manifest without checks cannot confirm a repair.


## Disabled Restore actions: comparison, selection and copy availability

Restore selected and Restore recommended require a selected folder and baseline and an idle page. These command guards do not establish that any usable restore copies exist; the action checks its actual rows and evidence afterward. Inspect Restorable and the confirmation before proceeding.
Select recommended and Clear require comparison rows and an idle page. View diff needs a selected Modified, Renamed, Deleted or Permissions change while idle; Added/Unchanged rows do not enable it. The comparison uses current live files. Do not create a new baseline simply to make restore controls available; that may trust the state you intended to undo.


## Unavailable Ask yAI actions: question, context and proposal guards

Ask needs a nonempty question of at most 2,000 characters while no request or context load is active. New conversation is unavailable while busy. Add repair context needs attached finding context; it is for findings, not a scan snapshot, and waits for active requests/context loading to finish.
The proposal controls appear only after a proposal or retained revision reason exists. Review code comparison needs proposed code. Test proposed fix… requires a complete proposal, no failed source-integrity check and an idle assistant; setup may be selected later. Choose checks… waits for requests/context loading to finish. Revise this fix needs a retained proposal or revision reason and an idle, fully loaded context. Copy replacement remains unavailable for rejected/incomplete drafts. Model readiness is checked for model requests, not a prerequisite for reviewed product help.


## Disabled Agent actions: service, saved job and conflicts

Install Agent is available when the service is missing and the page is idle; Start Agent is available when it is stopped and idle. Starting an already-running service is not needed. Add job needs an eligible folder without an existing job and an idle page.
Run job now requires a selected saved job, running Agent service, available job engine, no duplicate-folder conflict or unsaved changes, no currently running instance of that job, and an idle page. Save edits and resolve conflicts, then refresh service/job status. A queued request is not a completed scan. Do not create duplicate jobs or repeatedly queue work to bypass a disabled action.


## Disabled scanner-data updates: tool readiness, key and busy state

Trivy vulnerability-data Update requires Trivy detected as installed and no active Trivy update. Dependency-Check Update requires its updater to be available, a configured NVD API key and no active Dependency-Check update in either the page or shared updater. Review Settings → Security status and key indicators before trying again.
Request key is unavailable when an NVD key is already saved in the app; this does not mean the external NIST account is closed. Database updates do not rescan projects or rewrite old findings. Semgrep rules are handled separately; do not expect a matching vulnerability-data button for every scanner.


## Disabled model actions: installed candidate and current selection

Download/update model actions require a reachable local runtime, a selected model option and an idle settings page. Use this model requires that the chosen candidate is installed and is not already the saved selection. For installed-model rows, the name must be supported in this UI and its digest must still match the installed model. A stale row or replaced model needs refresh and deliberate selection.
Remove model also requires an eligible installed row and an idle reachable runtime. If a supported model is already selected, a disabled Use action can mean no change is needed. Availability/hardware compatibility does not guarantee repair quality. Do not repeatedly download a model just to enable a selection button.


## Disabled license activation versus invalid-key errors

Activate license is enabled when the key input is nonempty. Paste the complete issued key in Settings → License; a blank field disables this action. An enabled button does not mean the key is valid: signature, format and expiry checks occur when activation runs.
Refresh status rechecks the saved key and does not fill the input, renew a term or issue a key. Do not paste license keys into yAI. Other disabled application controls should be checked against their own documented prerequisites; new monitoring work requires activation, with a 14-day grace period after expiry. Saved history, restore and Ask yAI remain available.


## Running IntegrityGuard on a Windows cloud VM

For cloud use, the deployment approach is to install IntegrityGuard on a suitable Windows VM with an interactive Windows desktop and access the UI through a remote desktop session. This follows from the app's Windows/WPF requirements; this project does not establish tested provider-specific support, VM sizing or a certified cloud image.
Install the optional Windows Agent on that machine for unattended jobs. Its folder access, baselines and scanner tools must be configured there. The VM must remain running; running in the cloud does not make jobs independent of that machine.
This build does not include a hosted browser/SaaS edition or a remote job-dispatch service. Ask yAI uses local Ollama; on a cloud VM, local means that VM, not your laptop. It does not enable cloud AI models. If you mean hosting the app, monitoring remote website files or using cloud AI, those are separate capabilities.


## Hosted web edition and monitoring remote cloud files

This build provides the Windows Desktop application and optional Windows Agent service; it does not include a hosted browser edition, managed SaaS scanner or central fleet dashboard. A cloud VM running the installed Windows app is a separate deployment approach, not a hosted web edition supplied by this build.
IntegrityGuard scans folders accessible to that Windows installation. You can use the existing FTP-download or GitHub-snapshot import workflows to bring supported remote source files into a local monitored folder. Downloads are snapshots; they are not continuous remote monitoring or vulnerability scans of a website URL.
The current UI does not provide a native Linux Agent, direct cloud-bucket connector or remote-agent deployment/management workflow. These capabilities have no corresponding controls in this build. If files are made available through another supported filesystem arrangement, their accessibility and service-account permissions still need verification.


## Cloud AI models versus local Ollama

Ask yAI currently uses supported installed models through local Ollama. It does not provide a cloud-model/API-key integration, remote Ollama endpoint setting or automatic cloud fallback. The runtime endpoint is loopback on the machine running IntegrityGuard.
If IntegrityGuard is installed on a cloud Windows VM, its local Ollama and approved context are processed on that VM. Local in this setup does not mean the data stays on your physical laptop; the VM's hosting/account controls apply. A model and enough resources are needed there for model-based analysis. Reviewed product help can answer without inference.
Installing IntegrityGuard in a cloud environment does not change the supported model catalog or certify a provider's GPU compatibility. Do not expose an Ollama port or paste API keys into yAI to enable an unsupported integration.


## Multiple scheduled jobs and the one-job-per-folder limit

Yes. You can save multiple Agent jobs for different monitored folders. IntegrityGuard allows one job per folder, including duplicate folder paths referenced through different records. To change that folder's schedule or workflow, edit its existing job rather than adding a duplicate.
Open Settings → Agent → Add job, select an eligible folder without a job, configure and save it. Repeat for another folder. Before running, check the folder's enabled/baseline state, service-account access and selected scanner availability. Automatic runs need the Agent service running and the computer or VM awake.
Multiple saved jobs do not imply parallel execution: the current scheduler processes jobs one at a time. Add job is unavailable when no eligible folder without a job remains or the page is busy. Run job now has separate saved-job/service/conflict prerequisites. No unlimited job capacity or timing guarantee is claimed.


## Parallel jobs and overlapping Agent schedules

The current Agent scheduler processes jobs one at a time. Two jobs with the same due time do not start simultaneously; a later job waits while the worker finishes the earlier one. Actual start times can be later than the saved schedule, especially for long scans or downloads.
You can save jobs for different folders, but one job per folder is allowed. Stagger schedules when predictable spacing matters, and inspect each job's actual run history. There is no parallel-job count or concurrency setting in this build.
This describes one Agent scheduler. It is not a distributed/fleet scheduling guarantee across different machines, and yAI cannot see your saved jobs or promise a particular completion time.


## Behavior preservation review and rejected removals

yAI checks for bounded visible loss signals before accepting a proposal, including removed HTML forms/controls, certain route declarations and a vanished query-execution path. An unchanged or duplicated excerpt is also rejected. A proposal that removes a form to fix one output needs revision; preserve the page interaction and encode the intended output.
These are conservative source-pattern checks, not general semantic analysis or proof of equivalence. A legitimate refactor can need review; unsupported languages/frameworks are not certified by a clean static result. Existing language-specific protection checks remain separate.
Use Revise this fix with the recorded reason and relevant Behavior to preserve context. Review the complete replacement and run normal, failure, attack and scanner checks on a copy. A failed preservation review is not a passed compiler check, and removing functionality is not an acceptable substitute for a demonstrated repair.


## Compare functional tests on original and candidate copies

In Choose checks… → Project, optionally select Also run functional tests on the original copy to check preserved behavior. Configure a meaningful functional-test command on Checks and review the profile before saving. This option is off by default; older saved profiles keep their existing execution behavior.
When enabled, Test proposed fix… runs that selected functional command on separate original and candidate copies. Both must exit successfully. If the original fails, inspect the baseline or test setup; candidate success alone cannot establish preserved behavior. Assertions must cover intended inputs/outputs and failure paths; an exit-zero placeholder test proves nothing.
The execution confirmation explains the additional run. Attack checks still need separate reproduction/blocking evidence; scanner checks remain separate. Commands run as your account, not in an OS sandbox, and may have external effects. Setup alone runs nothing, validation does not patch working source, and passes cover only the selected tests.


## Repair context checklist and behavior to preserve

Add repair context offers an optional What context would help? checklist based on already included fields. Scanner match identifies the reported operation; Related code can supply a missing caller, database execution or surrounding function. For output issues, say whether text or permitted HTML is intended. Project details supplies known runtime/framework/dependency versions.
Behavior to preserve: describe normal and invalid inputs, expected outputs, forms/routes/defaults that must remain and the failure response. For example: keep the GET name form, Guest default, greeting and Back link; render entered markup literally after the XSS fix. For merge / Object.assign findings it is required—paste the allowed-keys JSON contract before Propose. For other findings leave unknown details blank and exclude secrets/customer data.
The checklist does not walk your project or read related files automatically. Review what you paste and include. Including details clears the previous answer/conversation/proposal and sends nothing until Ask. Better context can reduce guesses; it does not prove compatibility or remediation. Validate meaningful normal and attack behavior on a copy.


## Aligned code comparison, blank rows and synchronized scrolling

Review code comparison pairs original and replacement rows. Blank rows are alignment spacers, not code to copy or delete. Red marks removed/changed original lines; green marks added/changed replacement lines. Original numbers refer to file lines when the approved snapshot includes reliable display numbering; right-hand numbers restart at 1 for the replacement block.
Scrolling either pane moves both panes together. The header shows the replacement scope and removed/changed versus added/changed line counts. Open How to read this comparison for the detailed explanation without crowding the code view.
Copy replacement copies the entire right-hand code, excluding display numbers, markers and alignment spacers. It shows Copied feedback after success; it does not edit files or verify a fix. Review preserved forms, routes, inputs and output behavior before applying the replacement. A syntax pass does not establish functional equivalence.


## Update attached code and stale attached snapshots

An attached code excerpt is an approved snapshot. Editing disk files does not silently replace it. Ask yAI rechecks the already attached file on window activation and before another repair/comparison request; this is not continuous monitoring or verification by a scanner. Changes elsewhere in the same bounded file can also trigger the warning.
Choose Update attached code to load a fresh read-only excerpt. Review it, then choose Include updated code. Inclusion replaces the code attachment and clears the previous answer, conversation and proposal. It sends no model request, edits no source and does not mark a finding fixed. Cancel preserves the previous approved snapshot and proposal.
If the file changed or cannot be rechecked, refresh or remove code context before requesting another repair. Product help remains available. Excluded code is not automatically reread. This action applies only to a directly attached source file, not a historical scan diff or an automatically discovered project tree. Use Verify fix separately for current scanner evidence.


## Review validation results and the next useful action

Use detected checks… is offered when installed tools and project metadata provide runnable suggestions. It selects checks without running them; next review and confirm commands. Discovery prefers the affected file's enclosing project. No test or attack scenario is invented. Choose checks… opens custom setup. Cancelling preserves the proposal. Opening setup alone does not run checks or invoke the model.

Review validation results shows each required check as Passed, Failed or Not run, with its actual recorded detail and a next action. Not run means no completed evidence is available; it is not a failed test or a pass. Missing or conflicting results cannot be displayed as proven passes.
Fix source mismatch or rejected code first. For a failed compiler/project check, inspect its output and setup. An attack check must reproduce on the original and block on the candidate; a targeted rescan must check the specific finding. Configure missing checks using Choose checks… and run them using Test proposed fix… after reviewing commands.
Command output is available as untrusted diagnostic text for that exact validation result. A revised proposal needs fresh checks; output from a different proposal is not reused. Reading results invokes no model and changes no source. Even all required passes establish only the tested scope; review the replacement and current scanner result before relying on the repair.

## Suggest fix with yAI when there is no automatic fix

When Auto fix is Manual, Vulnerabilities shows Suggest fix with yAI. Select the finding and choose it. Ask yAI explains the finding in plain English from the saved evidence and the current code excerpt.

A known safe shape is corrected locally, without a model request. The answer names the change, its limits and what to test. Review code comparison shows the replacement. Review and fix applies it only after you confirm, with a backup and a check that the file still matches. Then use Verify fix.

If an eligible finding has no matching reviewed replacement, Propose asks the selected local model in Fast mode, even if Deep Analysis was selected for explanation. The model sees the approved evidence and the app checks the draft before showing a replacement. The app may make one retry with check feedback. A draft that fails the checks is withheld with a reason. Revise this fix appears only when a proposal was kept. Use the manual guidance when a replacement cannot be offered.

When a merge or similar change needs allowed keys and value rules, Ask yAI asks for Add repair context → Behavior to preserve instead of guessing a schema. Paste a bounded JSON contract there, then Propose again.

A file the built-in Malicious content check marks as planted, such as a web shell or dropper, is contained. Quarantine it or restore the baseline. Suggest fix does not edit one line and leave the rest. Accepted risk is a separate Manual review choice with a reason and an optional review date. It does not apply a suggestion or clear the finding.

Benefit: A known safe shape is answered immediately with a checkable fix, and an unsafe or planted file stops instead of waiting for a repeated guess.

## Is IntegrityGuard free?

IntegrityGuard is free. Register at https://integrityguard.ysaai.com/Register and confirm the emailed verification link within 30 minutes. The free license key is then issued and emailed. Paste that key into Settings → License. Until then, adding a folder, creating a baseline, running a scan, checking for vulnerabilities, and starting an Agent job wait. For 14 days after the key expires, those actions still start. After that, they need a renewed key. Saved scans and restore stay available.
Help → About can show Buy me a coffee. That opens an optional donation page. It does not buy a license or change activation. There is no automatic charge or paid subscription in the current registration flow. We cannot promise future product terms will never change. The issued key has an expiry date. The usual term is one year, and the date in your key is the one that counts. Renewal is through https://integrityguard.ysaai.com/Renew with registered-email verification.
Ask yAI cannot quote a price the product does not publish, and it cannot issue a key. Do not paste a license key into Ask yAI.

Benefit: IntegrityGuard is free. Registration sends the license key, and the donation button is optional.

## Live detection and near-real-time monitoring

IntegrityGuard supports manual and scheduled detection, not continuous real-time monitoring. Agent schedules include Daily, Weekdays and Every N hours; the minimum interval is one hour. The Agent checks for due jobs about every five seconds between processing cycles. This is not a file scan every five seconds. Active jobs and scanner runtime affect detection time; there is no fixed latency guarantee.

Use Monitored Folders → Scan Now for integrity checks against a baseline, or Vulnerabilities → Scan a folder now for current-file security checks without a baseline. Settings → Agent configures scheduled integrity jobs, which require a baseline, enabled folder, awake computer and running Agent. Review status and scanner coverage before interpreting zero counts.

Near-real-time Live file monitoring is a possible future feature: watch local changes, wait for writes to settle, compare with a baseline, alert, and queue optional vulnerability checks. Periodic full scans would catch missed events. This is not implemented in this build; there is no live-monitoring switch. Fast change alerts would not mean instant vulnerability results or attack prevention.

FTP/GitHub imports are local snapshots. Remote changes require a download or refresh of the local copy, followed by a scan.

Benefit: Choose supported manual or scheduled checks without mistaking scheduler polling or a future feature for live detection.

## Why register if IntegrityGuard is free?

Registration helps us understand how many people adopt IntegrityGuard and manage free license issuance and renewal. Confirm the emailed verification link before a new key is issued. Unverified requests are excluded from registered-user counts. We then email your license key; activate it under Settings → License to start monitoring and scanning. No purchase or donation is required.

Registration counts registrations, not ongoing active usage. Getting a key is separate from activating it in Desktop. For renewal, use https://integrityguard.ysaai.com/Renew and verify your registered email; registering again does not extend an expired key.

Benefit: Receive your free license key while helping us understand product adoption.

## Registration and activation information collected

Registration temporarily stores the submitted name, company and email with a hashed verification token. A new registration and license are created only after email confirmation. Confirmed registration stores identity and license issuance/expiry records. That information is used to issue and email your key and handle support.

Desktop activation sends the signed license key, app version, a random installation identifier and an event identifier over HTTPS. The license contains registration details. The portal records activation time and caller IP address; API access records also include request time and response status for abuse monitoring. This feature does not collect a hardware fingerprint.

Registration and support forms use Google reCAPTCHA when enabled; Google processes browser and interaction information for abuse assessment. Read https://integrityguard.ysaai.com/Privacy before submitting information. These are activation records, not a count of continuously active users.

Benefit: Understand what registration and activation disclose before using the service.

## Activity tracking, file uploads and network connections

The activation reporting path does not upload monitored file contents or scan results. It sends license information, app version and random identifiers; the portal also records IP/request information. It is not continuous scan-activity reporting.

File comparison and stored scan history are local. Ask yAI uses local Ollama and only the context you explicitly include; it has no cloud-model integration in this build. This does not mean the entire product is offline: activation reports, update checks, scanner tools/data, FTP/GitHub downloads and configured email notifications can use the network. Notification content goes to your configured recipients. External tools have their own behavior and terms.

Review Settings, scanner configuration and https://integrityguard.ysaai.com/Privacy. Do not attach credentials or confidential code you do not intend to include in a local AI request. No claim is made that registration alone measures active usage.

Benefit: Distinguish local file analysis from specific network features.

## Using IntegrityGuard without an internet connection

With an issued signed key available, Desktop validates and activates it locally. Portal reporting is retried when connected and does not block local activation. Local baseline comparisons and restore can run without internet when their files and required resources are available.

Registration/email delivery, downloads, update checks, remote imports and email notifications need their respective connections. Security tools may need rules or vulnerability databases prepared in advance; cached data can become stale. Local AI needs Ollama and a model already installed and running.

Offline use does not extend the key's expiry or bypass license restrictions. Check Settings → License and scanner outcomes. A failed or unavailable network-dependent check is not a clean security result.

Benefit: Prepare local resources and recognize which checks remain unavailable offline.

## One license on multiple computers

The current signed key is not hardware-bound, and this build does not enforce a device or seat count. Activation is stored per Windows account, so each computer/account needs local activation. Each installation reports a random installation identifier.

This describes current implementation, not a blanket permission to redistribute your personal key. The key contains registration information. Keep it private and ask https://integrityguard.ysaai.com/Support about team or organization arrangements.

Activating another computer does not synchronize folders, baselines, scans, settings or restore copies. Configure and protect each installation separately. A key retains its original expiry wherever it is used.

Benefit: Understand separate installation state without assuming a shared key is a synchronization service.

## Commercial use and monitoring client websites

IntegrityGuard's bundled software notice grants use under the MIT license, including commercial use, subject to its notice conditions. IntegrityGuard currently has no paid subscription. The distributed app still requires activation for starting new monitoring work.

Monitor only systems and files you are authorized to access. FTP/GitHub workflows analyze downloaded local copies; the app is not a hosted service that scans any website by URL.

Third-party components and separately installed scanners retain their own terms. Read Help → About → View license and notices and the bundled third-party notices. For QuestPDF, consult its current license guidance at https://www.questpdf.com/license/guide.html; ordinary end users do not need a separate license merely to run a lawfully distributed application using it. Modifying, building or redistributing a product requires checking the terms applicable to that work.

Benefit: Find the applicable software notices before using the product for business or client work.

## Delete registration information or request account removal

There is no self-service deletion or Delete account button in this build. Contact https://integrityguard.ysaai.com/Support from your registered email and request removal of your registration information. Ask which registration, activation and support records are covered and what retention applies; the current product documentation does not promise a deletion deadline or automatic removal of every record.

Uninstalling Desktop or deleting local data does not delete portal registration or activation records. Authorized administrators can permanently delete a registration and its license/email history, reported activations, renewal records and matching pending registration links. They can optionally remove matching support tickets. This is separate from archiving, which does not erase data. Deletion does not revoke existing offline keys or automatically erase sent emails, backups or shared API logs. Ask Support to confirm the scope of your request.

Do not send your full license key or passwords. Back up local history and restore copies before any local cleanup; removing local data can destroy recovery evidence.

Benefit: Route a removal request correctly without mistaking uninstall or archive for data deletion.

## Move IntegrityGuard to another laptop

Install IntegrityGuard on the new Windows computer and activate your existing valid issued key under Settings → License. The key is not hardware-bound and retains its original expiry. If expired, use the email-verified free renewal page. For missing or invalid keys, contact Support. There is no in-app device-transfer or remote deactivation workflow.

Activation does not move your scan history, baselines, stored copies, credentials or settings. Treat a data move separately: stop Desktop and the Agent, preserve the complete application data and associated files, and account for absolute paths and Windows-account-specific settings. Do not copy only the database and assume restore will work. See the upgrade/recovery guide; saved secrets may require reconfiguration under the new account.

Keep the key private and secure the old machine. Uninstalling there does not remove portal activation records.

Benefit: Separate activating the new computer from safely migrating its data.

## Registration email and marketing messages

The current registration flow first sends an email-verification link, then sends a new key or existing-key recovery instructions after confirmation. Support requests generate support-related messages. There is no marketing signup or newsletter subscription implemented in this registration flow.

This describes current behavior, not a promise about every future communication or an external mailing system. The published privacy page describes using your email for licenses and support. If you receive an unexpected message or want to discuss communication preferences, contact https://integrityguard.ysaai.com/Support. Never reply with your full key or password.

Benefit: Know what the current registration flow sends without assuming an undisclosed marketing policy.

## Why a free license has an expiry date

IntegrityGuard currently issues time-limited signed keys as part of managing license issuance and renewal. The usual term is one year; the date in your issued key is authoritative. IntegrityGuard is currently free, and expiry does not turn the key into a paid subscription or authorize a charge. No additional business reason for choosing that term is documented.

Use Settings → License → Renew free license to open https://integrityguard.ysaai.com/Renew. Verify your registered email and confirm the single-use link within 30 minutes. Renewal opens 30 days before expiry or after expiry and preserves remaining days. Activate the emailed replacement key. Registering again or choosing Refresh status does not extend expiry.

For 14 days after expiry, new monitoring work can still start. After that, adding folders, capturing baselines, scans and Agent jobs require a renewed key. Saved history, restore and Ask yAI remain available. Expiry does not delete monitored files or history. Current free licensing is not a guarantee that future product terms can never change.

Benefit: Understand the expiry and renewal process without mistaking it for a payment demand.

## Find IntegrityGuard release notes

Open the IntegrityGuard Portal and select **Releases** in the top navigation, or go directly to https://integrityguard.ysaai.com/Releases. The page lists published versions and their release notes.

In the desktop app, **Settings → Check for updates** also shows a release notes link when an update is offered and the publisher included one.

## Open the IntegrityGuard user guide

In Desktop, open **Help → User guide** to view the guide shipped with your build. You can also open the **User Guide** shortcut in the IntegrityGuard Start menu group. For the online getting-started guide, select **Guide** in the Portal or visit https://integrityguard.ysaai.com/Guide.

## Find the IntegrityGuard privacy policy

Open the IntegrityGuard Portal and select **Privacy** in the footer, or visit https://integrityguard.ysaai.com/Privacy. For questions about your registration information, use the Portal's **Support** page.

## Administrator approval during Windows setup

Double-click the installer in File Explorer. Setup requests administrator approval through Windows User Account Control (UAC). If Windows asks for administrator credentials, use an authorized administrator account. After installation, launch IntegrityGuard normally from the Start menu.

If setup displays an administrator error, capture the exact message and whether you saw a UAC prompt. Include the setup log if available. The error alone cannot establish why elevation failed.

## Find the Windows installer log

Press Windows+R, enter `%TEMP%`, and look for the newest **Setup Log*.txt** matching the installation time, if logging was enabled. For a future attempt, launch the installer with `/LOG` to enable setup logging. Share the relevant section with Support after removing sensitive details.

The desktop runtime logs are under `%ProgramData%\IntegrityGuard\Logs` by default. Use the setup log for installation or elevation errors and the desktop log for failures after opening IntegrityGuard.

## Desktop startup fails with a read-only SQLite database

If the desktop log says **SQLite Error 8: attempt to write a readonly database** during startup, IntegrityGuard could not write to its shared database. Capture the latest **Application startup failed** entry and installed version. The default database is `%ProgramData%\IntegrityGuard\Database\integrityguard.db`. A launch that works only as administrator points to a Windows permissions difference.

Ask Support for the appropriate installer repair for your version. Preserve the database so your scan history remains available. A migration warning on its own does not establish a write failure; use the exception from the desktop log.

## Update check fails with HTTP 401 Unauthorized

If the desktop log says **Update check failed** and **401 Unauthorized**, the configured update server rejected the check. This message can appear after Desktop has started successfully. Use the official Portal **Download** or **Releases** page to check published versions. If it recurs, share the installed version and redacted update-check error with Support.

## Assess the reliability of a vulnerability report

A vulnerability report is evidence of what the completed security checks found for a particular scan. Before relying on it, confirm the folder and scan date, check which scanners completed and which failed or were skipped, and check whether the scanners that use vulnerability databases had current data. A completed integrity comparison only tells you which files changed. Zero findings means the completed security checks reported none within their coverage; it does not prove the folder is secure. Review important findings against the affected file or installed dependency version. To assess a specific finding, open it in Vulnerabilities and choose Explain with yAI to attach its saved evidence.
