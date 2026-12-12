# Third-Party Dependencies

| Package | Version | Purpose | License | Project |
|---------|---------|---------|---------|---------|
| CommunityToolkit.Mvvm | 8.4.0 | MVVM helpers for WPF | MIT | Desktop |
| Microsoft.EntityFrameworkCore | 10.0.0 | ORM | MIT | Infrastructure |
| Microsoft.EntityFrameworkCore.Sqlite | 10.0.0 | SQLite provider | MIT | Infrastructure |
| Microsoft.Extensions.Hosting | 10.0.0 | Generic host / DI | MIT | Desktop, Agent |
| Microsoft.Extensions.DependencyInjection | 10.0.0 | Dependency injection | MIT | Multiple |
| Microsoft.Extensions.Configuration.Json | 10.0.0 | JSON configuration | MIT | Desktop |
| Microsoft.Extensions.Logging | 10.0.0 | Structured logging | MIT | Multiple |
| Serilog.Extensions.Hosting | 9.0.0 | Serilog integration | Apache-2.0 | Desktop |
| Serilog.Sinks.File | 7.0.0 | File logging | Apache-2.0 | Desktop |
| Acornima | 1.8.0 | Parse JavaScript proposals and reviewed DOM transformations without executing code | BSD-3-Clause | Infrastructure |
| Devsense.Php.Parser | 8.6.19430 | Parse PHP proposals and reviewed SQL transformations without executing code | Apache-2.0 | Infrastructure |
| DiffPlex | 1.7.2 | Line-by-line text diff | Apache-2.0 | Infrastructure |
| QuestPDF | 2025.7.4 | PDF scan report export | QuestPDF Community (see below) | Reporting |
| FluentFTP | 52.1.0 | FTP/FTPS browse and download | MIT | Infrastructure |
| SharpVectors.Wpf | 1.8.4 | SVG rendering in WPF | BSD-3-Clause | Desktop |
| SQLitePCLRaw.* / lib.e_sqlite3 | 2.1.12–2.1.13 | Native SQLite for EF | Apache-2.0 | Infrastructure |
| FluentAssertions | 8.2.0 | Test assertions | Apache-2.0 | Tests |
| xUnit | 2.9.3 | Unit testing | Apache-2.0 | Tests |

## QuestPDF

IntegrityGuard sets `QuestPDF.Settings.License = LicenseType.Community` when building PDF exports.

QuestPDF **Community** is **free forever** if you qualify, including:

- Individuals
- FOSS-compatible projects
- Charities
- Academic institutions
- Businesses with **under USD 1M annual gross revenue**

If you do not qualify (for example, revenue above that threshold), you need a [QuestPDF paid license](https://www.questpdf.com/pricing.html) for commercial PDF use. Confirm current terms on the QuestPDF site before shipping.

## External Tools (not NuGet packages)

This source snapshot includes setup scripts for optional external scanners. Each scanner has its own license and distribution terms.

| Tool | Purpose | Required | If you bundle in your setup |
|------|---------|----------|-----------------------------|
| Semgrep | Static analysis | Optional | Review OSS/LGPL and edition; many products use BYO instead |
| Trivy | Vulnerability/secrets scanning | Optional | Apache-2.0 + NOTICE typical |
| OWASP Dependency-Check | Dependency CVE scanning | Optional | Apache-2.0 + NOTICE; NVD/data terms for DB updates |
