# IntegrityGuard literal interface reference

Source-declared control labels and hover help for this build. Use the canonical task guide for actions, prerequisites and side effects. A listed control may be disabled, conditional, a template example or hidden in the current state. This reference cannot see the user’s current screen or data. Name the page and control when asking about an ambiguous label such as Refresh, Save, Cancel, Clear or Update. Dynamic values are not inferred.

## MainWindow controls — reference 1

- TextBlock — Text: IntegrityGuard
- TextBlock — Text: by YSAAI

## AddMonitoredFolderDialog controls — reference 1

- Window — Title: Add Monitored Folder
- TextBlock — Text: Add Monitored Folder
- FieldLabelWithHelp — Label: Name
- FieldLabelWithHelp — Label: Folder
- Button — Content: Browse...
- CheckBox — Content: Store baseline copies
- FieldLabelWithHelp — Label: Additional exclusions (one per line)
- IconTextButton — Label: Cancel; IsCancel=True
- Button — Content: Add Folder

## AgentJobDetailsDialog controls — reference 1

- Window — Title: Job details
- TextBlock — Text: Job details
- TextBlock — Text: Status updates automatically while this window is open.
- TabItem — Header: Overview
- TextBlock — Text: STATUS
- TextBlock — Text: SCHEDULE (LOCAL TIME)
- TextBlock — Text: NEXT RUN
- TextBlock — Text: LAST RUN
- TextBlock — Text: WORKFLOW
- TextBlock — Text: LATEST RESULT
- TabItem — Header: Run history
- IconTextButton — Label: Refresh history
- TextBlock — Text: Past runs and Agent events for this job. Select an event to view its full details.
- DataGridTextColumn — Header: When (local)
- DataGridTextColumn — Header: Event
- DataGridTextColumn — Header: Message
- IconTextButton — Label: View event
- IconTextButton — Label: Previous
- IconTextButton — Label: Next
- IconTextButton — Label: Close

## AgentJobEditorDialog controls — reference 1

- Window — Title: Scheduled job
- TextBlock — Text: Each job acts only on its selected folder. FTP downloads update local files but never replace the trusted baseline.
- TextBlock — Text: Job details
- TextBlock — Text: Job name
- TextBlock — Text: Monitored folder
- TextBlock — Text: Before scanning
- TextBlock — Text: Saved FTP profile
- TextBlock — Text: Remote root (for example /wwwroot)
- TextBlock — Text: Manage credentials under Settings → Sources. Passwords are not stored in job definitions.
- CheckBox — Content: Run this job automatically
- TextBlock — Text: Runs at the schedule below while the computer is awake and the Agent is running. Leave off to run manually.
- TextBlock — Text: Schedule
- TextBlock — Text: Daily / weekday time
- TextBox — ToolTip: 24-hour local time; used for Daily and Weekdays.
- TextBlock — Text: Interval (hours)
- TextBox — ToolTip: Used for Every N hours; 1–168 hours.
- CheckBox — Content: Run this folder's selected security scanners; ToolTip: Choose scanners for this folder on Monitored Folders. Global scanner settings still control availability.
- TextBlock — Text: If download fails: skip scanning and record the failure. Use the existing trusted baseline; downloads never replace it.
- IconTextButton — Label: Save job
- IconTextButton — Label: Cancel

## AgentNotificationWindow controls — reference 1

- Window — Title: IntegrityGuard notification
- Button — ToolTip: Dismiss notification
- TextBlock — Text: IntegrityGuard
- IconTextButton — Label: Close
- IconTextButton — Label: View scan results

## AiCodeReviewDialog controls — reference 1

- Expander — Header: How to read this comparison
- IconTextButton — Label: Close; IsCancel=true
- IconTextButton — Label: Copy replacement; ToolTip: Copy the entire right-hand replacement code without line numbers or diff markers. This does not edit files or verify the fix.

## AiFindingContextDialog controls — reference 1

- Window — Title: Share finding with Ask yAI
- TextBlock — Text: Review the selected finding
- TextBlock — Text: Only checked details will be sent to local Ollama when you ask. A limited code excerpt loads automatically and is selected by default. Review it and uncheck anything sensitive before attaching; code may contain secrets. No file is modified and no raw scanner output is loaded.
- TextBlock — Text: Attaching starts a new conversation. Ask yAI explains this snapshot; it cannot run fixes or verify current files. No question is sent by attaching alone.
- IconTextButton — Label: Retry loading code excerpt
- TextBlock — Text: Loading a code excerpt for review. It will be selected by default; nothing is sent automatically.
- IconTextButton — Label: Attach selected details
- IconTextButton — Label: Cancel

## AiRepairContextDialog controls — reference 1

- TextBlock — Text: Use extra context when the finding excerpt is missing relevant information. Every field is optional. Add only details you know; leave others blank. Exclude passwords, keys, connection secrets and unrelated code. Including details clears the previous answer and conversation. Nothing is sent until you press Ask, and no files are changed.
- TextBlock — Text: Optional details for a better fix
- TextBlock — Text: Use this when the code excerpt is missing relevant information. Fill in only what you know; you can leave any field blank.
- Expander — Header: What context would help?
- TextBlock — Text: Including details clears the previous answer and conversation. Nothing is sent until you press Ask. No files are changed. Do not include secrets.
- IconTextButton — Label: Cancel; IsCancel=true
- IconTextButton — Label: Include these details

## AiSourceDialog controls — reference 1

- Window — Title: Product documentation
- IconTextButton — Label: Close

## AiUpdatedCodeDialog controls — reference 1

- TextBlock — Text: This is the latest code from your file. Choose Include updated code to let yAI use it for your next question. Including clears the previous answer, conversation and proposal. Your file is unchanged; nothing is sent until you press Ask.
- IconTextButton — Label: Cancel; IsCancel=true
- IconTextButton — Label: Include updated code

## AiValidationResultsDialog controls — reference 1

- IconTextButton — Label: Set up validation; ToolTip: Open validation setup for this proposal. No checks or model requests run during setup.
- IconTextButton — Label: Close; IsCancel=true
- Expander — Header: Command output (untrusted diagnostic text)

## AiValidationSetupDialog controls — reference 1

- TextBlock — Text: Setup reads project file names and searches for installed tools. It never runs commands. Suggestions are optional; custom tools work for any language. Saving a profile does not validate a fix. When you run validation later, commands execute as your Windows user in temporary project copies, not an OS sandbox.
- Expander — Header: What should the checks prove?
- TextBlock — Text: All programming languages are supported through your project's own tools.
- TextBlock — Text: seconds (1–120)
- Expander — Header: Check requirements
- TextBlock — Text: Unselected checks remain Not run. Save now; run later from Validate project copy after confirming the commands.
- Target-typed control (semantic type unresolved) — Text: 60; MaxLength=3
- CheckBox — Content: Also run functional tests on the original copy to check preserved behavior
- TextBlock — Text: Not included
- TextBlock — Text: Choose a project folder and the source file affected by the finding.
- IconTextButton — Label: Back
- IconTextButton — Label: Continue
- TextBlock — Text: Set up validation
- IconTextButton — Label: Cancel
- TextBlock — Text: Project location
- TextBlock — Text: Use the folder containing the build configuration and the source you want to check.
- IconTextButton — Label: Browse…
- TextBlock — Text: Executable
- TextBlock — Text: Arguments

## AiValidationSetupDialog controls — reference 2

- TextBlock — Text: One argument per line; leave out shell quotes.
- TextBlock — Text: Time limit
- TextBlock — Text: Project
- TextBlock — Text: Source file
- TextBlock — Text: Functional tests will run on BOTH the original and candidate copies. Both must pass; this executes the selected test command twice.

## AskAiView controls — reference 1

- Button — ToolTip: About local answers and documentation
- TextBlock — Text: Ask yAI
- TextBox — ToolTip: For example: How do I create a baseline? Press Ctrl+Enter to ask.; MaxLength=2000, IsReadOnly={Binding IsBusy}, AcceptsReturn=True
- Thumb — ToolTip: Drag up or down to resize the question box. When focused, use Up or Down.
- IconTextButton — Label: Ask
- IconTextButton — Label: Cancel
- IconTextButton — Label: New conversation; ToolTip: Clear the question, answer, and session context
- IconTextButton — Label: Open Settings
- TextBlock — Text: Response mode
- ComboBox — ToolTip: Automatic and Fast send think:false: 512 tokens for ordinary answers, 2,400 for code proposals. Deep Analysis is manually selected and uses the shared budget shown here. Ollama manages acceleration.
- TextBlock — Text: Shared token budget
- ComboBox — ToolTip: Shared by private reasoning and final answer. Exhausting it may produce no answer; incomplete code is withheld.
- Button — Content: ×; ToolTip: Dismiss this CPU information for this model in this window
- TextBlock — Text: Deep Analysis may take several minutes when running on the CPU. Fast mode provides quicker responses, while Deep Analysis allows more extensive reasoning.

## AskAiView controls — reference 2

- IconTextButton — Label: Update attached code; ToolTip: Use this after editing your file. Preview and include the latest code before asking yAI again. Including it clears the previous answer, proposal and conversation. Your file is unchanged.
- IconTextButton — Label: Remove context; ToolTip: Clear the attached context, answer and conversation.
- IconTextButton — Label: Add repair context; ToolTip: Optional: provide the exact scanner message, related code or project details. Including details clears the previous answer and conversation. Nothing is sent until you press Ask.
- TextBlock — Text: Some included evidence is a shortened field or limited code excerpt. Review the full relevant code before treating a proposal as a complete fix.
- TextBlock — Text: An automatic fix is recorded as available. In Vulnerabilities, choose Apply fix and review the proposed change before confirming. Ask yAI can explain the issue; no fix is applied here.
- TextBlock — Text: Review included details
- TextBlock — Text: Only checked fields go to local Ollama when you press Ask. Code, diffs and file lists may contain sensitive details; review or exclude them. Changing inclusions clears prior answers and conversation context. No files are modified.
- TextBlock — Text: Preparing your answer…
- IconTextButton — Label: Full answer; ToolTip: Open this answer in a larger window. Maximize that window to read the whole answer. Nothing is changed.

## AskAiView controls — reference 3

- TextBlock — Text: The local model may be loading, processing context or analysing the evidence. Final-answer text appears as it becomes available; private reasoning is not displayed.
- TextBlock — Text: You can cancel at any time.
- IconTextButton — Label: Review code comparison; ToolTip: Compare the approved source snapshot with the proposed replacement and see added or removed lines. Opens a review window; no files are changed and no model request is sent.
- IconTextButton — Label: Review validation results; ToolTip: See what passed, failed or did not run, with a next step for every check and retained command output.
- IconTextButton — Label: Set up validation; ToolTip: Choose the project and configure build, test and scanner commands. Saving creates a setup file. No checks or model requests run during setup.
- IconTextButton — Label: Validate project copy; ToolTip: After your confirmation, run the configured checks against temporary project copies. See which checks passed, failed or did not run. The app does not patch the working source. Requires a complete proposal.
- IconTextButton — Label: Cancel validation; ToolTip: Stop the current validation run and its active command. Incomplete checks do not count as passes. The app does not apply changes to the working source.

## AskAiView controls — reference 4

- IconTextButton — Label: Revise this fix; ToolTip: Send one new request to the local model to improve or complete this proposal, using available rejection or validation details. Revised code needs fresh validation. No files are changed.
- Expander — Header: Request details

## AskAiWindow controls — reference 1

- Window — Title: Ask yAI - IntegrityGuard

## AskAiAnswerWindow controls — reference 1

- Window — Title: Full answer
- TextBlock — Text: Same answer as Ask yAI. Select the text to copy it. Use the window's maximize button to fill the screen. Nothing is changed.
- IconTextButton — Label: Close; IsCancel=True

## AuditEventDetailsDialog controls — reference 1

- Window — Title: Audit event details
- IconTextButton — Label: Close; IsCancel=True

## AuditLogView controls — reference 1

- TextBlock — Text: Audit Log
- IconTextButton — Label: Refresh; ToolTip: Reload audit events from the local database.
- CheckBox — Content: Agent activity only; ToolTip: Show Agent job results and their scan/scanner events. Later manual scanner reruns are excluded. Combine with Search to find a job or folder.
- TextBlock — Text: Event type:
- TextBlock — Text: Search:
- IconTextButton — Label: Search; ToolTip: Case-insensitive search across message, folder, job, entity type and stored details. Press Enter or Search.
- IconTextButton — Label: Export CSV; ToolTip: Save the currently loaded rows to a CSV file for compliance or SIEM import.
- IconTextButton — Label: View details; ToolTip: Show the selected audit event (or double-click a row). Pretty-printed JSON when extra fields were stored.
- DataGridTextColumn — Header: When (local)
- DataGridTextColumn — Header: Event
- DataGridTextColumn — Header: Folder
- DataGridTextColumn — Header: Job
- DataGridTextColumn — Header: Entity
- DataGridTextColumn — Header: Entity id
- DataGridTextColumn — Header: Message
- TextBlock — Text: Select an event and choose View details, or double-click a row.

## BaselinesView controls — reference 1

- TextBlock — Text: Baselines
- IconTextButton — Label: Refresh; ToolTip: Reload baseline snapshots and active flags from the database.
- IconTextButton — Label: Set Active; ToolTip: Select a row, then make that snapshot the active baseline for its monitored folder (scans compare against it).
- IconTextButton — Label: Delete; ToolTip: Select a non-active baseline row to remove it permanently. Switch active first if needed.
- TextBlock — Text: Select a baseline in the table. There is no separate “deactivate”—choose Set Active on another snapshot for the same folder, or delete old ones after they are not Active. You cannot delete the active baseline.
- DataGridTextColumn — Header: Date
- DataGridTextColumn — Header: Target
- DataGridTextColumn — Header: Files
- DataGridTextColumn — Header: Size
- DataGridTextColumn — Header: File copies
- DataGridTextColumn — Header: Manifest Hash
- DataGridTextColumn — Header: Active

## CreateBaselineDialog controls — reference 1

- Window — Title: Create baseline
- TextBlock — Text: Create baseline
- CheckBox — Content: Keep file copies for restore
- TextBlock — Text: Uses additional disk space. Without copies, IntegrityGuard can detect changes but cannot restore file contents from this baseline.
- TextBlock — Text: Create a baseline only after confirming these files are trusted. Large folders may take a while.
- TextBlock — Text: SECURITY REVIEW
- TextBlock — Text: I reviewed file changes and security decisions, and trust the current files. Accepted risks remain unresolved vulnerabilities.
- IconTextButton — Label: Cancel; IsCancel=True
- IconTextButton — Label: Create baseline

## DashboardView controls — reference 1

- TextBlock — Text: IntegrityGuard
- TextBlock — Text: File Integrity Monitoring • Vulnerability Scanning • Guided Remediation
- IconTextButton — Label: Refresh
- TextBlock — Text: Monitored Folders
- Button — ToolTip: Open Monitored Folders
- TextBlock — Text: Last Scan
- TextBlock — Text: Changed Files
- Button — ToolTip: Open Scan results
- TextBlock — Text: Latest scan per folder
- TextBlock — Text: Critical
- Button — ToolTip: Open Vulnerabilities (Critical)
- TextBlock — Text: High
- Button — ToolTip: Open Vulnerabilities (High)
- TextBlock — Text: Baseline Age
- TextBlock — Text: By Monitored Folder
- TextBlock — Text: Counts use each folder's most recent completed scan. Select a row to filter recent changes.
- DataGridTextColumn — Header: Folder
- DataGridTextColumn — Header: Last Scan
- DataGridTextColumn — Header: Changed
- DataGridTextColumn — Header: Critical
- DataGridTextColumn — Header: High
- TextBlock — Text: Recent Changes
- Button — Content: Show all folders
- DataGridTextColumn — Header: When
- DataGridTextColumn — Header: Type
- DataGridTextColumn — Header: Path

## FileDiffDialog controls — reference 1

- IconTextButton — Label: Previous change
- IconTextButton — Label: Next change
- IconTextButton — Label: Close; IsCancel=True

## FindingRemediationConfirmDialog controls — reference 1

- Window — Title: Apply fix
- TextBlock — Text: Confirm Automated Fix
- TextBlock — Text: Review the proposed change before modifying the file.
- TextBlock — Text: Target file
- TextBlock — Text: Dependency
- TextBlock — Text: Current version
- TextBlock — Text: Proposed version
- TextBlock — Text: Action
- TextBlock — Text: Semgrep autofix
- TextBlock — Text: Backup before modification
- Run — Text: IntegrityGuard will save a backup before applying the change. Review and rescan the modified files afterward.
- Run — Text: Backups: %ProgramData%\IntegrityGuard\RemediationBackups
- IconTextButton — Label: Cancel; IsCancel=True
- IconTextButton — Label: Apply Fix

## FindingReviewDialog controls — reference 1

- Window — Title: Manual review
- TextBlock — Text: Manual review
- TextBlock — Text: Decision
- ComboBoxItem — Content: Open
- ComboBoxItem — Content: Accepted risk
- ComboBoxItem — Content: False positive
- TextBlock — Text: Reason (required)
- TextBlock — Text: Review risk by (optional)
- TextBlock — Text: Accepted risk means the issue is understood and intentionally retained. False positive means you determined the finding does not apply. Choose Open to reopen a decision.
- TextBlock — Text: Applies to this folder, scanner, rule/CVE, file and line/package across rescans. Changed file evidence or an elapsed risk review date requires re-review. These decisions do not fix files or accept a baseline.
- IconTextButton — Label: Cancel; IsCancel=True
- IconTextButton — Label: Save decision

## FolderAddedDialog controls — reference 1

- Window — Title: Folder added
- TextBlock — Text: Folder added
- TextBlock — Text: Download complete. Create a trusted baseline to begin integrity scanning. First verify that the downloaded files are the version you intend to trust.
- IconTextButton — Label: Later; IsCancel=True
- IconTextButton — Label: Create baseline

## FtpDownloadDialog controls — reference 1

- Window — Title: Download from FTP
- TextBlock — Text: Download from FTP server
- TextBlock — Text: Connect, open the remote folder you want, then download its contents to your computer.
- TextBlock — Text: Downloads overwrite files in the monitored folder. Your trusted baseline stays unchanged. Scan afterward to review changes.
- TextBlock — Text: 1  Connection
- TextBlock — Text: Saved profile
- ComboBox — ToolTip: Manage saved connections in Settings → Sources.
- Expander — Header: Connection details
- FieldLabelWithHelp — Label: Host
- FieldLabelWithHelp — Label: Port
- TextBox — Text: 21
- FieldLabelWithHelp — Label: Username
- FieldLabelWithHelp — Label: Password
- CheckBox — Content: Passive mode
- CheckBox — Content: Use FTPS (explicit)
- IconTextButton — Label: Connect
- TextBlock — Text: Choose a saved profile or enter connection details.
- TextBlock — Text: 2  Remote source
- IconTextButton — Label: Up
- IconTextButton — Label: Refresh
- TextBlock — Text: /
- TextBlock — Text: Double-click to open a folder. The open folder is the download source.
- TextBlock — Text: 3  Local destination
- FieldLabelWithHelp — Label: Download into
- IconTextButton — Label: Browse
- FieldLabelWithHelp — Label: Monitored folder name
- Expander — Header: Monitoring exclusions (optional)

## FtpDownloadDialog controls — reference 2

- TextBox — ToolTip: One pattern per line, applied to monitored scans after download.; AcceptsReturn=True
- TextBlock — Text: After download, create a trusted baseline before the first integrity scan.
- Expander — Header: Download exclusions (optional)
- TextBlock — Text: One pattern per line, such as images, *.jpg, or *.zip. Matching items are not downloaded. New downloads start with image exclusions; remove any pattern to include those files.
- TextBlock — Text: Download source: connect to choose a remote folder.
- IconTextButton — Label: Cancel; IsCancel=True
- IconTextButton — Label: Download and add folder; ToolTip: Connect and open the source folder, then choose a local destination.

## FtpOperationProgressWindow controls — reference 1

- Window — Title: FTP Download
- TextBlock — Text: Downloading from FTP...
- IconTextButton — Label: Cancel

## FtpProfileEditorDialog controls — reference 1

- Window — Title: FTP profile
- TextBlock — Text: Profile name
- TextBlock — Text: Host
- TextBlock — Text: Port
- TextBox — Text: 21
- TextBlock — Text: Username
- TextBlock — Text: Password
- CheckBox — Content: Passive mode
- CheckBox — Content: Use FTPS (explicit)
- TextBlock — Text: Default download exclusions (one per line)
- TextBox — ToolTip: New profiles start with image exclusions. Remove patterns to download those files. Existing profiles keep their saved list.; AcceptsReturn=True
- IconTextButton — Label: Cancel; IsCancel=True
- IconTextButton — Label: Save

## GitHubImportDialog controls — reference 1

- Window — Title: Import from GitHub
- TextBlock — Text: Import from GitHub
- TextBlock — Text: Import a public or private repository, then create a trusted baseline before scanning.
- TextBlock — Text: 1  Repository
- TextBlock — Text: Saved GitHub profile (optional)
- TextBlock — Text: Using profile settings · Branch can be changed for this import.; ToolTip: Edit repository and access defaults in Settings → Sources.
- FieldLabelWithHelp — Label: Repository URL
- TextBox — Text: https://github.com/
- FieldLabelWithHelp — Label: Branch
- TextBox — Text: main
- TextBlock — Text: Repository access
- ComboBoxItem — Content: Public - no token
- ComboBoxItem — Content: Private - GitHub token
- TextBlock — Text: Using saved profile token
- Expander — Header: GitHub access token
- TextBlock — Text: For this import only. To remember a token securely, create a private GitHub profile under Settings > Sources. Grant Contents: Read access to this repository.
- IconTextButton — Label: Test connection
- TextBlock — Text: 2  Local destination
- FieldLabelWithHelp — Label: Local folder
- IconTextButton — Label: Browse
- FieldLabelWithHelp — Label: Monitored folder name
- Expander — Header: Download exclusions (optional)
- IconTextButton — Label: Cancel; IsCancel=True
- IconTextButton — Label: Import and add folder

## GitHubProfileEditorDialog controls — reference 1

- Window — Title: GitHub profile
- TextBlock — Text: GitHub profile
- TextBlock — Text: Save a repository connection for imports and folder workflows.
- TextBlock — Text: Profile name
- TextBlock — Text: Repository URL
- TextBlock — Text: Branch
- TextBox — Text: main
- TextBlock — Text: Repository access
- ComboBoxItem — Content: Public - no token
- ComboBoxItem — Content: Private - GitHub token
- TextBlock — Text: GitHub access token
- TextBlock — Text: No token saved
- TextBlock — Text: Use a fine-grained token for this repository with Contents: Read permission. Tokens are encrypted for your Windows account.
- IconTextButton — Label: Test connection
- Expander — Header: Download exclusions (optional)
- TextBlock — Text: Skip matching files or folders; enter one pattern per line.
- IconTextButton — Label: Cancel; IsCancel=True
- IconTextButton — Label: Save

## HelpAboutView controls — reference 1

- TextBlock — Text: ABOUT THE APPLICATION
- TextBlock — Text: by YSAAI
- TextBlock — Text: File Integrity Monitoring • Vulnerability Scanning • Guided Remediation
- TextBlock — Text: Detect Changes. Find Vulnerabilities. Fix with Confidence.
- TextBlock — Text: YSAAI — Your Solutions, Applications & Applied Innovation
- TextBlock — Text: Intelligent Technology. Innovative Solutions.
- TextBlock — Text: INSTALLED VERSION
- IconTextButton — Label: Copy version; ToolTip: Copy the installed version number
- TextBlock — Text: An update is available. Open Settings → Check for updates to download the latest version.
- TextBlock — Text: License & third-party notices
- IconTextButton — Label: View license & notices; ToolTip: Open the application license and third-party notices
- TextBlock — Text: Manage your customer license and activation in Settings → License.
- TextBlock — Text: Support IntegrityGuard
- TextBlock — Text: If IntegrityGuard helps you, an optional donation supports its continued development.
- IconTextButton — Label: Buy me a coffee; ToolTip: Open PayPal in your default browser
- TextBlock — Text: Optional · Opens PayPal in your browser

## HelpSearchView controls — reference 1

- TextBlock — Text: Search help topics
- IconTextButton — Label: User guide; ToolTip: Open the installed user guide.
- TextBlock — Text: Follow the setup journey, browse a workflow, or search for a field. Select a topic to read the full instructions.
- TextBlock — Text: Try “how to add SMTP”, Verify fix, or Agent schedule…
- TextBlock — Text: Start here
- TextBlock — Text: No topics match. Try a feature name, such as SMTP, Agent schedule or Restore.

## HelpTopicDialog controls — reference 1

- Window — Title: Help topic
- IconTextButton — Label: Close

## HelpView controls — reference 1

- TextBlock — Text: Help
- Button — Content: Ask yAI ↗; ToolTip: Open local product help in a separate window

## ModernMessageDialog controls — reference 1

- Window — Title: Message
- IconTextButton — Label: No
- IconTextButton — Label: Yes
- IconTextButton — Label: OK

## MonitoredFoldersView controls — reference 1

- TextBlock — Text: Monitored Folders
- IconTextButton — Label: Refresh; ToolTip: Reload the folder list, baseline status, and last scan times from the database.
- ToolbarMenuButton — Label: Add Folder; ToolTip: Register a folder to monitor. You need a baseline before scans can detect changes.
- Button — ToolTip: Choose a directory on this PC. IntegrityGuard stores its path and watches it on each scan.
- TextBlock — Text: Local Folder
- TextBlock — Text: Monitor files on this computer.
- Button — ToolTip: Download a remote tree into a new local folder, then monitor that local copy (Settings → FTP profiles).
- TextBlock — Text: FTP / FTPS Server
- TextBlock — Text: Download remote files, then monitor the local working folder.
- Button — ToolTip: Clone or pull a repository into a local folder and register it for monitoring.
- TextBlock — Text: GitHub Repository
- TextBlock — Text: Import from a repository, then monitor the downloaded snapshot.
- IconTextButton — Label: Create Baseline; ToolTip: Scan the selected folder and save file hashes/metadata as the active baseline (required before integrity scans).
- ToolbarMenuButton — Label: Scan Now; ToolTip: Choose one folder or all enabled folders. Each scan compares files to its active baseline and runs that folder’s checked, available security scanners.

## MonitoredFoldersView controls — reference 2

- Button — ToolTip: Scans the selected folder only: file integrity plus its checked, available security scanners. No scanners checked means integrity only.
- TextBlock — Text: Scan Selected Folder
- TextBlock — Text: Selected folder only — integrity and checked security scanners.
- Button — ToolTip: Scans all enabled folders with active baselines. Each folder uses its own checked, available security scanners.
- TextBlock — Text: Scan All Folders
- TextBlock — Text: All enabled folders with active baselines — integrity and each folder’s checked security scanners.
- ToolbarMenuButton — Label: Actions; ToolTip: Folder utilities, remote sync, enable/disable monitoring, or remove a target.
- Button — ToolTip: Open the selected folder’s root path in Windows File Explorer.
- TextBlock — Text: Open in Explorer
- TextBlock — Text: Open the selected folder on this computer.
- Button — ToolTip: Attach FTP and/or GitHub profiles from Settings and set per-site remote paths for sync/import.
- TextBlock — Text: Link source profiles…
- TextBlock — Text: Connect FTP or GitHub profiles for this folder.
- Button — ToolTip: Download updates from the linked FTP profile into this folder (does not run an integrity scan automatically).
- TextBlock — Text: Sync from FTP…
- TextBlock — Text: Refresh the local copy from the remote server.

## MonitoredFoldersView controls — reference 3

- Button — ToolTip: Resume scans and monitoring for this folder (still requires an active baseline to scan).
- TextBlock — Text: Enable monitoring
- TextBlock — Text: Include this folder in scans again.
- Button — ToolTip: Stop including this folder in “Scan all” and block new scans until re-enabled. Existing history is kept.
- TextBlock — Text: Disable monitoring
- TextBlock — Text: Pause scans; history and baselines are kept.
- Button — ToolTip: Remove the monitored target from IntegrityGuard. Does not delete files on disk. Baselines and scan history for this target are removed.
- TextBlock — Text: Remove folder…
- TextBlock — Text: Unregister this target; files on disk are not deleted.
- Button — ToolTip: When should I create a new baseline?
- TextBlock — Text: Create a baseline before your first scan
- TextBlock — Text: A baseline is a trusted snapshot used to detect file changes. Verify this folder contains the files you trust, then select Create Baseline. Manual and scheduled scans require an active baseline.
- IconTextButton — Label: Create Baseline
- TextBlock — ToolTip: Unchecked = integrity (FIM) only. Scan results shows file changes; use Vulnerabilities for findings.

## MonitoredFoldersView controls — reference 4

- TextBlock — Text: Choices save automatically for the selected folder and are used by manual scans and Agent jobs. No scanners selected means integrity only.
- DataGridTextColumn — Header: Name; IsReadOnly=True
- DataGridTextColumn — Header: Folder; IsReadOnly=True
- DataGridTextColumn — Header: Baseline; IsReadOnly=True
- DataGridTextColumn — Header: Last Scan; IsReadOnly=True
- DataGridTextColumn — Header: Scanners; IsReadOnly=True
- DataGridTextColumn — Header: Status; IsReadOnly=True
- DataGridCheckBoxColumn — Header: Agent schedule
- TextBlock — Text: Double-click a folder to open it in Explorer. More options are available from Actions.

## OperationProgressWindow controls — reference 1

- Window — Title: Operation Progress
- TextBlock — Text: The main window is locked until this finishes. Use Cancel to stop the operation.
- IconTextButton — Label: Cancel

## PlaceholderView controls — reference 1

- TextBlock — Text: This section will be implemented in a subsequent phase.

## RemediationHistoryDialog controls — reference 1

- Window — Title: Applied fix history
- TextBlock — Text: Applied fix history
- IconTextButton — Label: Export PDF
- IconTextButton — Label: Export Excel
- TextBlock — Text: Each row is an applied fix attempt or a successful manual-fix verification. Verified means the selected issue was not detected by its scanner. Manual verification creates no backup; applied-fix backups are under ProgramData\IntegrityGuard\RemediationBackups.
- DataGridTextColumn — Header: When
- DataGridTemplateColumn — Header: Result
- DataGridTextColumn — Header: Target
- DataGridTextColumn — Header: Scanner
- DataGridTextColumn — Header: Location
- DataGridTextColumn — Header: Rule
- DataGridTextColumn — Header: Kind
- Expander — Header: Selected fix details; ToolTip: Expand to view the selected fix message, backup location, and user.
- TextBlock — Text: Location is under the monitored folder (e.g. requirements.txt = Python pip dependencies; package.json = npm; composer.json = PHP).
- IconTextButton — Label: Reveal in Explorer
- IconTextButton — Label: Close; IsCancel=True

## ReportsView controls — reference 1

- TextBlock — Text: Reports
- IconTextButton — Label: Refresh; ToolTip: Reload scans and saved report history.
- IconTextButton — Label: Generate PDF report; ToolTip: Build a PDF report for the selected completed scan (typical choice for sharing or printing).
- IconTextButton — Label: Generate HTML report; ToolTip: Build an HTML report for the selected scan (includes changes and security findings).
- TextBlock — Text: Target:
- TextBlock — Text: Generate new report
- TextBlock — Text: Select a completed scan below, then use Generate PDF or Generate HTML.
- TextBlock — Text: Integrity scan history
- DataGridTextColumn — Header: Started
- DataGridTextColumn — Header: Target
- DataGridTextColumn — Header: Trigger
- DataGridTextColumn — Header: Status
- DataGridTemplateColumn — Header: Changes
- TextBlock — Text: No scans for this target. Run an integrity scan from Monitored Folders, or choose All targets.
- TextBlock — Text: Select a scan and choose Generate HTML report, or double-click a row.
- TextBlock — Text: Report history
- TextBlock — Text: Saved HTML and PDF reports on disk. Select a row to open or delete.
- IconTextButton — Label: Open report; ToolTip: Open the selected saved report. Select a row in the grid below.

## ReportsView controls — reference 2

- IconTextButton — Label: Delete report; ToolTip: Delete the selected saved report from disk. Select a row in the grid below.
- IconTextButton — Label: Open reports folder; ToolTip: Open the folder where saved HTML/PDF reports are stored on disk.
- DataGridTextColumn — Header: Generated
- DataGridTextColumn — Header: Format
- DataGridTextColumn — Header: Scan started
- DataGridTextColumn — Header: Size
- TextBlock — Text: No saved reports yet. Select a completed scan above and generate HTML or PDF.
- TextBlock — Text: Select a saved report and choose Open report, or double-click a row.

## RestoreHistoryDetailDialog controls — reference 1

- Window — Title: Restore details
- TextBlock — Text: Restore details
- IconTextButton — Label: Close; IsCancel=True

## RestoreView controls — reference 1

- TextBlock — Text: Restore
- TextBlock — Text: ·
- TextBlock — Text: Compare the monitored folder with a baseline, select changes to restore, then review before applying.
- IconTextButton — Label: Refresh; ToolTip: Reload folders and baselines, then compare the live folder to the selected baseline again.
- TextBlock — Text: Monitored folder
- ComboBox — ToolTip: Choose which monitored folder on disk to restore.
- TextBlock — Text: Baseline
- ComboBox — ToolTip: Snapshot to compare against and restore from.
- TextBlock — Text: +
- TextBlock — Text: Added
- TextBlock — Text: Modified
- TextBlock — Text: Renamed
- TextBlock — Text: Deleted
- TextBlock — Text: Permissions
- TextBlock — Text: Unchanged
- ComboBox — ToolTip: Filter the file list
- IconTextButton — Label: Select recommended; ToolTip: Check modified, renamed, deleted, and permission rows that have baseline copies.
- IconTextButton — Label: Clear; ToolTip: Clear the checked rows.
- IconTextButton — Label: Diff; ToolTip: Compare the selected modified, renamed, deleted, or permission row with the baseline.
- CheckBox — ToolTip: Deletes files on disk that are not in the baseline. Those files are backed up before removal. Leave this off unless you want added files removed.
- TextBlock — Text: Delete extras

## RestoreView controls — reference 2

- IconTextButton — Label: Restore selected; ToolTip: Restore only checked rows that have baseline copies.
- IconTextButton — Label: Restore recommended; ToolTip: Restore all restorable changes from baseline copies for this folder.
- TextBlock — Text: File changes
- DataGridTemplateColumn — Header: Status
- DataGridTextColumn — Header: Path; IsReadOnly=True
- DataGridTextColumn — Header: Size; IsReadOnly=True
- DataGridTemplateColumn — Header: Restorable
- TextBlock — Text: Recent restore operations
- TextBlock — Text: Past restore runs for this folder. Select a row and choose View details.
- DataGridTextColumn — Header: Started
- DataGridTextColumn — Header: Target
- DataGridTextColumn — Header: Status
- DataGridTextColumn — Header: Result
- DataGridTemplateColumn — Header: Details
- Button — Content: View details

## RunSecurityScannersDialog controls — reference 1

- Window — Title: Run Security Scanners
- TextBlock — Text: Run Security Scanners
- TextBlock — Text: Start security scanning?
- TextBlock — Text: The selected scanners will analyze this folder’s current files.
- TextBlock — Text: Target
- TextBlock — Text: Save results to
- TextBlock — Text: Starting findings
- TextBlock — Text: Selected scanners
- TextBlock — Text: New scan record
- IconTextButton — Label: Cancel; IsCancel=True
- IconTextButton — Label: Run Scanners

## ScannerInstallGuideDialog controls — reference 1

- Window — Title: Install scanner
- Button — ToolTip: Close

## ScansView controls — reference 1

- TextBlock — Text: Scan results
- IconTextButton — Label: Refresh; ToolTip: Reload scan history and file changes for the selected target filter.
- TextBlock — Text: Past integrity scans and file changes for each run. Select a scan to diff or revert files.
- TextBlock — Text: Target:
- TextBlock — Text: Integrity scan history
- DataGridTextColumn — Header: Started
- DataGridTextColumn — Header: Target
- DataGridTextColumn — Header: Trigger
- DataGridTextColumn — Header: Status
- DataGridTemplateColumn — Header: Changes
- TextBlock — Text: File changes
- IconTextButton — Label: Create baseline; ToolTip: Review security decisions and confirm trust. Files are checked again before the new baseline is activated.
- Run — Text: All integrity changes reviewed.
- Run — Text: Create a new baseline to trust these changes for future scans.
- TextBlock — Text: Change type:
- IconTextButton — Label: View diff; ToolTip: Compare the selected file change against the baseline (side-by-side diff).
- IconTextButton — Label: Revert file; ToolTip: Revert the selected row only: restore from baseline, remove an added file, or undo a rename. Current files are backed up first.

## ScansView controls — reference 2

- IconTextButton — Label: Revert all; ToolTip: With one scan selected above, roll back every change that scan reported (uses that scan’s baseline). Does not remove the scan from history. Backs up current files first.
- IconTextButton — Label: Open Restore; ToolTip: Jump to the Restore page for this target and baseline to review and restore files individually.
- DataGridTextColumn — Header: Type
- DataGridTextColumn — Header: Review
- DataGridTextColumn — Header: Path
- DataGridTextColumn — Header: Baseline Hash
- DataGridTextColumn — Header: Current Hash
- DataGridTemplateColumn — Header: Action
- Button — ToolTip: How reviewing changes and creating a baseline work
- TextBlock — Text: Double-click a row to view differences.

## SecurityScanLogDialog controls — reference 1

- Window — Title: Security scan log
- TextBlock — Text: Scanner activity for this run
- IconTextButton — Label: Close

## SecurityScanProgressWindow controls — reference 1

- Window — Title: Security Scan Progress
- TextBlock — Text: Security Scan Progress
- TextBlock — Text: Running
- TextBlock — Text: Scanning selected target for security vulnerabilities
- IconTextButton — Label: View Log
- IconTextButton — Label: Cancel Scan

## SettingsAgentView controls — reference 1

- TextBlock — Text: Agent & scheduling
- TextBlock — Text: Manage automated scans and folder workflows.
- TabItem — Header: Jobs
- TextBlock — Text: AGENT STATUS
- IconTextButton — Label: Install Agent
- IconTextButton — Label: Start Agent
- TextBlock — Text: NEXT AUTOMATIC RUN
- TextBlock — Text: AUTOMATIC JOBS
- IconTextButton — Label: Add job; ToolTip: Add a job for a monitored folder that does not already have one. Edit an existing job to change its schedule.
- IconTextButton — Label: Run job now
- IconTextButton — Label: View details
- IconTextButton — Label: Edit
- IconTextButton — Label: Remove
- TextBlock — Text: Jobs
- TextBlock — Text: Some folders have duplicate jobs. Keep the job you want and remove the extra one. Jobs for those folders will not run until the duplicate is resolved.
- DataGridTextColumn — Header: Job
- DataGridTextColumn — Header: Folder
- DataGridTextColumn — Header: Schedule (local time)
- DataGridTextColumn — Header: Next run
- DataGridTemplateColumn — Header: Status / activity
- DataGridTextColumn — Header: Last run
- TabItem — Header: Desktop behavior
- TextBlock — Text: Desktop behavior
- TextBlock — Text: Minimize to the system tray
- TextBlock — Text: Show a desktop notification when an Agent job finishes

## SettingsAgentView controls — reference 2

- TextBlock — Text: Changes save automatically for your Windows account. Notifications include completed jobs, warnings, and failures while Desktop is open or in the tray. Closing the window exits Desktop; an installed Windows Agent continues running independently.

## SettingsAiAssistantView controls — reference 1

- IconTextButton — Label: Cancel
- TabItem — Header: Setup
- TextBlock — Text: Ask yAI
- TextBlock — Text: Optional local AI. IntegrityGuard scanning works without it.
- TextBlock — Text: Set up Ollama below, then download and select a model under System & models to use Ask yAI. Downloads contact the software provider; no scan records or files are sent.
- TextBlock — Text: Set up Ollama
- TextBlock — Text: Use Ollama locally — no account required
- Run — Text: 1. Complete the Ollama installer.
- Run — Text: 2. On the Create an account screen, choose
- Run — Text: No thanks, I'll use Ollama locally
- Run — Text: .
- Run — Text: 3. On the
- Run — Text: Run Ollama
- Run — Text: getting-started screen,
- Run — Text: close that window
- Run — Text: . You don't need to run the terminal command.
- Run — Text: 4. Return to IntegrityGuard and select
- Run — Text: Refresh
- Run — Text: . If unavailable, select
- Run — Text: Start installed runtime
- IconTextButton — Label: Start installed runtime
- IconTextButton — Label: Check setup options; ToolTip: Check the official installer when Ollama is unavailable. Not needed while the runtime is running.
- IconTextButton — Label: View runtime license
- IconTextButton — Label: Download & open installer

## SettingsAiAssistantView controls — reference 2

- TextBlock — Text: Custom install? Start Ollama from Windows, then refresh. Cancel stops this download or wait; it doesn't close an installer already opened.
- TabItem — Header: System & models
- Expander — Header: This computer
- TextBlock — Text: GPU compatibility and model performance have not been assessed. CPU-only support and model recommendations need testing; model file size is not its total RAM requirement.
- TextBlock — Text: Local runtime & models
- ToggleButton — ToolTip: Model download and update information
- TextBlock — Text: Model downloads and updates
- TextBlock — Text: Download sizes are estimates, not RAM requirements. Progress is per layer. Cancel may retain cached layers for resuming. Free-space checks use the expected model drive; custom Ollama storage settings may differ.
- IconTextButton — Label: View model license
- TextBlock — Text: Automatic uses Fast (think:false) when a model is needed. Deep Analysis is manually selected. Boolean Qwen controls are checked against the runtime; a request that returns unexpected thinking is stopped. Model size does not establish compatibility or code-fix quality. No model is switched automatically.
- Expander — Header: Installed models — choose the model to use below
- IconTextButton — Label: Remove model

## SettingsEmailView controls — reference 1

- TextBlock — Text: Email notifications
- TextBlock — Text: Use your SMTP server or relay to send Agent job summaries. Email is optional.
- Expander — Header: Using Gmail? Setup instructions
- TextBlock — Text: 1. Turn on 2-Step Verification for your Google account.
- Run — Text: 2. Open
- Run — Text: , create one named IntegrityGuard, and copy the generated password without spaces.
- TextBlock — Text: 3. Use smtp.gmail.com and port 587. Enter your full Gmail address as both username and sender. Use the app password in the password field.
- TextBlock — Text: 4. Enter recipients, save your settings, then send a test email. No domain or DNS setup is needed.
- Run — Text: App passwords require 2-Step Verification and are unavailable with Advanced Protection; work or school accounts may restrict them.
- TextBlock — Text: 1. SMTP connection
- TextBlock — Text: SMTP server
- TextBlock — Text: Port
- TextBlock — Text: STARTTLS required (usually port 587). Implicit TLS on port 465 is not supported.
- TextBlock — Text: Username (leave empty only for a relay that permits it)
- TextBlock — Text: Password or app password
- TextBlock — Text: 2. Sender and recipients
- TextBlock — Text: Sender email address
- TextBlock — Text: Recipients (separate addresses with semicolons)
- TextBlock — Text: 3. When to notify

## SettingsEmailView controls — reference 2

- TextBlock — Text: Enable email notifications for Agent jobs
- TextBlock — Text: Send a summary after:
- TextBlock — Text: Failed jobs and jobs completed with scanner warnings
- TextBlock — Text: Successfully completed jobs
- TextBlock — Text: Emails include Agent job summaries without attachments. Save changes before sending a test; tests also work when automatic notifications are off.
- IconTextButton — Label: Save email settings
- IconTextButton — Label: Send test email; ToolTip: Uses the saved provider, settings and recipients, even when notifications are off. Save changes first.
- Expander — Header: Credential storage and Agent access
- TextBlock — Text: Saving shared email settings requires administrator approval. Credentials are encrypted and access is restricted to the configuring user and LocalSystem Agent; custom service accounts need separate access.

## SettingsLicenseView controls — reference 1

- TextBlock — Text: License & activation
- TextBlock — Text: Manage your IntegrityGuard license on this device.
- TextBlock — Text: LICENSE STATUS
- Label — Content: License key
- TextBlock — Text: Copy the complete key from your registration email and paste it below.
- TextBlock — Text: Activation is saved automatically for your Windows account.
- TextBlock — Text: Activation is reported to the license portal when connected. Offline activation remains available.
- IconTextButton — Label: Activate license
- IconTextButton — Label: Refresh status; ToolTip: Recheck the saved license and its expiry date

## SettingsSecurityView controls — reference 1

- TextBlock — Text: Semgrep and Trivy cover most checks. Dependency-Check is optional. Findings appear under Vulnerabilities.
- TextBlock — Text: Scanners
- DataGridTextColumn — Header: Scanner; IsReadOnly=True
- DataGridTextColumn — Header: Status; IsReadOnly=True
- DataGridTextColumn — Header: Ver.; IsReadOnly=True
- DataGridTextColumn — Header: Details; IsReadOnly=True
- Button — Content: Install
- CheckBox — Content: Use in scans; ToolTip: Run Dependency-Check during a full scan.
- Expander — Header: Scanner installation locations
- TextBlock — Text: Executable paths detected by Desktop for your current Windows account. Select a path to copy it. The Agent service may use a different account and detect different tools.
- TextBlock — Text: Trivy vulnerability data
- IconTextButton — Label: Update
- TextBlock — Text: Dependency-Check (optional)
- IconTextButton — Label: Request key
- TextBlock — Text: NIST NVD API key (speeds up Dependency-Check updates)
- TextBlock — Text: Key saved on this PC
- IconTextButton — Label: Save key
- IconTextButton — Label: Remove; ToolTip: Delete the key saved under ProgramData\IntegrityGuard\Config on this PC

## SettingsSourcesView controls — reference 1

- TextBlock — Text: Shared source profiles store FTP and GitHub details once. Many monitored sites can use the same profile; each site sets its own FTP remote folder under Action → Link source profiles…
- TextBlock — Text: FTP profiles
- IconTextButton — Label: Add; ToolTip: Create a reusable FTP/FTPS connection profile.
- IconTextButton — Label: Edit; ToolTip: Change the selected FTP profile (host, credentials, passive mode).
- IconTextButton — Label: Delete; ToolTip: Remove the selected FTP profile. Monitored folders keep local copies; links may break until reconfigured.
- DataGridTextColumn — Header: Name
- DataGridTextColumn — Header: Details
- TextBlock — Text: GitHub profiles
- IconTextButton — Label: Add; ToolTip: Create a GitHub profile (repo URL and optional token for private repos).
- IconTextButton — Label: Edit; ToolTip: Edit the selected GitHub profile.
- IconTextButton — Label: Delete; ToolTip: Remove the selected GitHub profile.

## SettingsView controls — reference 1

- TextBlock — Text: Settings
- IconTextButton — Label: Refresh

## StartupSplashWindow controls — reference 1

- Window — Title: IntegrityGuard by YSAAI
- TextBlock — Text: IntegrityGuard
- TextBlock — Text: by YSAAI
- TextBlock — Text: File Integrity Monitoring • Vulnerability Scanning • Guided Remediation
- TextBlock — Text: Detect Changes. Find Vulnerabilities. Fix with Confidence.
- TextBlock — Text: Starting…

## TargetSourceLinksDialog controls — reference 1

- Window — Title: Link source profiles
- TextBlock — Text: FTP profile
- TextBlock — Text: Shared credentials — one profile can link to many sites.
- TextBlock — Text: FTP remote folder for this site
- TextBlock — Text: GitHub profile
- TextBlock — Text: Repo + branch used for GitHub import on this site.
- IconTextButton — Label: Cancel; IsCancel=True
- Button — Content: Save links

## UpdateInstallDialog controls — reference 1

- Window — Title: Update available
- TextBlock — Text: Update available
- TextBlock — Text: ?
- IconTextButton — Label: No
- Button — Content: Yes
- Button — Content: OK

## VulnerabilitiesView controls — reference 1

- TextBlock — Text: Vulnerabilities; ToolTip: The grid shows findings already stored for the selected scan. Scanner checkboxes on Scan a folder now only control the next scan — they do not hide old rows. Use the Severity and Scanner column filters to narrow the table.
- IconTextButton — Label: Export PDF; ToolTip: Save the rows currently shown in the grid (table + column filters) as PDF
- IconTextButton — Label: Export Excel; ToolTip: Save as CSV — opens in Microsoft Excel with columns for each field
- IconTextButton — Label: Refresh
- TextBlock — Text: No saved findings in this view. To check current files, open Scan a folder now.
- TabItem — Header: Browse saved findings
- TabItem — Header: Scan a folder now
- TextBlock — Text: Show saved findings from:
- TextBlock — Text: Viewing saved findings only. Choosing a view does not start a scan.
- TextBlock — Text: Scan a folder’s current files
- TextBlock — Text: Folder to scan
- TextBlock — Text: Security scanners
- TextBlock — Text: Scans only this folder. Does not run a file integrity scan or change its baseline.
- TextBlock — Text: Each scan creates a new dated result for the selected scanners. Previous results remain unchanged.
- TextBlock — Text: No eligible folders? Complete an integrity scan for the folder first.
- IconTextButton — Label: View results

## VulnerabilitiesView controls — reference 2

- TextBlock — Text: Vulnerability Summary; ToolTip: Counts reflect findings for the selected scan scope. Severity totals include all distinct issues in that scope.
- TextBlock — Text: Distinct Issues
- TextBlock — Text: Scanners
- Button — ToolTip: Filter table to Critical severity (click again to clear)
- TextBlock — Text: Critical
- Button — ToolTip: Filter table to High severity (click again to clear)
- TextBlock — Text: High
- Button — ToolTip: Filter table to Medium severity (click again to clear)
- TextBlock — Text: Medium
- Button — ToolTip: Filter table to Low severity (click again to clear)
- TextBlock — Text: Low
- Run — Text: Scan history combines saved findings; older issues may be absent from the latest scan.
- TextBlock — Text: Vulnerability Findings
- IconTextButton — Label: Ask yAI; ToolTip: Open Ask yAI with the selected finding prepared. Review included details before pressing Ask.
- IconTextButton — Label: Details; ToolTip: Open finding details in a separate window (non-modal — open several at once). Double-click a row for the same action.
- IconTextButton — Label: Apply fix; ToolTip: Enabled when the selected row shows Auto fix = Yes (manifest bump or Semgrep autofix).
- IconTextButton — Label: Reveal in Explorer; ToolTip: Reveal the selected finding's file in Explorer

## VulnerabilitiesView controls — reference 3

- IconTextButton — Label: Manual review; ToolTip: Record an Open, Accepted risk or False positive decision with a reason. This does not edit code, verify a fix or change the baseline.
- IconTextButton — Label: Verify fix; ToolTip: After editing files manually, rerun only this finding's scanner. A failed or skipped scan cannot confirm a fix.
- IconTextButton — Label: Fix history
- ToolbarMenuButton — Label: Columns; ToolTip: Choose visible table columns (saved automatically)
- TextBlock — Text: Table columns
- TextBlock — Text: Toggle columns on or off. Changes apply immediately and are remembered.
- TextBlock — Text: MAIN
- CheckBox — Content: Finding
- CheckBox — Content: Rule / CVE
- CheckBox — Content: Findings as of
- CheckBox — Content: Package / CVE
- CheckBox — Content: Review status
- CheckBox — Content: Auto fix
- TextBlock — Text: OPTIONAL
- CheckBox — Content: Target; ToolTip: Hidden by default. Enable when you need the monitored folder name per row.
- CheckBox — Content: Location
- CheckBox — Content: File change
- CheckBox — Content: How to fix
- Run — Text: findings
- TextBox — ToolTip: Search rule, CVE, finding title, file path, package, or scanner
- TextBlock — Text: Search CVE, rule, title, file path…
- ComboBox — ToolTip: Filter by severity
- ComboBox — ToolTip: Filter by scanner

## VulnerabilitiesView controls — reference 4

- ComboBox — ToolTip: Filter by review decision. Open includes due or changed-evidence reviews.
- IconTextButton — Label: Clear; ToolTip: Clear search and table filters
- TextBlock — Text: Select a finding and choose Details, or double-click a row.
- TextBlock — Text: Last verification for the selected issue
- TextBlock — Text: Verify fix checks current files. It does not edit them or accept a baseline.
- TextBlock — Text: Combined history may include older findings. A previous check is not a permanent resolved status; verify again if the issue is reported in a newer scan.
- DataGridTemplateColumn — Header: Severity
- DataGridTemplateColumn — Header: Scanner
- DataGridTextColumn — Header: Target
- DataGridTextColumn — Header: Findings as of
- DataGridTextColumn — Header: Rule / CVE
- DataGridTextColumn — Header: Finding
- DataGridTextColumn — Header: Location
- DataGridTextColumn — Header: File change
- DataGridTextColumn — Header: Package / CVE
- DataGridTemplateColumn — Header: Auto fix
- DataGridTextColumn — Header: Review
- DataGridTextColumn — Header: How to fix

## VulnerabilityFindingDetailDialog controls — reference 1

- Window — Title: Vulnerability Details
- TextBlock — Text: Scanner:
- TextBlock — Text: Rule / CVE:
- TextBlock — Text: Target:
- TextBlock — Text: Scan:
- TextBlock — Text: Recorded description:
- TextBlock — Text: Recorded fix guidance
- TextBlock — Text: Recorded recommended actions
- TextBlock — Text: Integrity correlation
- IconTextButton — Label: Reveal in Explorer
- IconTextButton — Label: Close

