# STAF

**Simple Test Automation Framework** for C# — Selenium UI tests, API tests, HTML reporting, Excel checks, SQL Server helpers, and accessibility scans in one NuGet package.

[![NuGet 4.4.7](https://img.shields.io/badge/NuGet-4.4.7-blue?style=flat-square&logo=nuget)](https://www.nuget.org/packages/STAF.UI.API)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![MSTest 4.5.3](https://img.shields.io/badge/MSTest-4.5.3-5C2D91?style=flat-square)](https://www.nuget.org/packages/MSTest.TestFramework)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg?style=flat-square)](https://opensource.org/licenses/MIT)

**Package:** [STAF.UI.API](https://www.nuget.org/packages/STAF.UI.API)  
**Current version:** 4.4.7  
**Target:** .NET 10 or later  
**Test framework:** MSTest

STAF gives a test project a shared lifecycle: start the browser or API context, find elements with waits, write pass/fail/warn/info steps to HTML, and roll results into an assembly summary. Parallel MSTest runs keep per-test state isolated.

```bash
dotnet add package STAF.UI.API
```

Need a working solution, runsettings, and optional MCP / AI tooling? Start from **[STAF.Selenium.Tests](https://github.com/sooraj171/STAF.Selenium.Tests)**.

---

## Contents

1. [What's new in 4.4.7](#whats-new-in-447)
2. [Quick start](#quick-start)
3. [What you can test](#what-you-can-test)
4. [Project layout and namespaces](#project-layout-and-namespaces)
5. [UI tests](#ui-tests)
6. [API tests](#api-tests)
7. [Reporting](#reporting)
8. [Configuration](#configuration)
9. [Excel, database, and accessibility](#excel-database-and-accessibility)
10. [Parallel runs](#parallel-runs)
11. [Upgrade notes](#upgrade-notes)
12. [Samples and MCP](#samples-and-mcp)
13. [Dependencies](#dependencies)
14. [License](#license)

---

## What's new in 4.4.7

Bug-fix release. Existing APIs stay compatible. Added: `HtmlResult.TC_ResultCreation(..., exception)` and `CommonAction.GetResultSummaryHtml()`.

- Failed steps always fail the test, even if a screenshot cannot be taken.
- Exception text is written into the HTML report.
- Reports HTML-encode user text and are UTF-8.
- Large runs keep a complete summary. Use `CommonAction.GetResultSummaryHtml()` for the email body.
- Per-test result files are named `{FullyQualifiedTestClassName}.{TestName}_{8-char id}.html`.
- Remote/grid runs honor `remote` or an `http(s)://` `driverPath`.
- `AppConfig.GetConfig()` caches `appsettings.json` after the first successful load.
- Excel compare disposes workbooks, handles empty sheets, and reports expected vs actual values.

### 4.4.6

This release refreshes dependencies. The public API is unchanged: `TestBaseClass`, `TestBaseAPI`, `PageBaseClass`, `BrowserDriver`, `ReportResult`, `ExcelDriver`, `DbHelper`, and `AxeAccessibility`.

**Updated packages**

- Selenium.WebDriver and Selenium.Support: **4.55.0**
- MSTest.TestFramework: **4.5.3**
- Microsoft.Data.SqlClient: **8.0.0**
- Microsoft.Extensions.Configuration.Json: **11.0.1**
- System.Security.Cryptography.Pkcs: **11.0.1**
- Microsoft.Bcl.Cryptography: **11.0.1** (now a direct reference)
- ClosedXML **0.105.1** and Deque.AxeCore.Selenium **4.14.0** were already current

**SqlClient 8.** `Microsoft.Data.SqlClient` 8.0.0 requires .NET 10, which this package already targets. Connection defaults changed: omitted `MultiSubnetFailover` is now `true` for eligible TCP connections, and pool wait time counts against `Connect Timeout`. If a suite depends on the 7.1 defaults, set the documented SqlClient `AppContext` switches before opening a connection. Details: [SqlClient release notes](https://learn.microsoft.com/sql/connect/ado-net/microsoft-data-sql-client-release-notes).

**Security pins.** SqlClient 8.0.0 still restores `Microsoft.Bcl.Cryptography` 10.0.15, which is covered by [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg). Version 4.4.6 references **11.0.1** directly so restore uses the patched build. `System.Security.Cryptography.Pkcs` stays a direct **11.0.1** reference.

**MSTest alignment.** Consuming test projects that pin `MSTest.TestFramework` or `MSTest.TestAdapter` must move **both** packages to **4.5.3** or later. An older pin fails restore with **NU1605**.

---

## Quick start

### Requirements

- .NET 10 SDK
- Visual Studio 2022 or later, or VS Code with the C# extension
- Chrome or Edge for UI tests
- MSTest (included through this package)

### 1. Add the package

```bash
dotnet add package STAF.UI.API
```

### 2. Point the test project at run settings

In Visual Studio: **Test** → **Configure Run Settings** → **Select Solution Wide runsettings File**, then choose `testrunsetting.runsettings`.

From the CLI:

```bash
dotnet test --settings testrunsetting.runsettings
```

### 3. Write a UI test

```csharp
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpenQA.Selenium;
using STAF.CF;

[TestClass]
public class LoginTests : TestBaseClass
{
    [TestMethod]
    public void LoginButtonIsVisible()
    {
        driver.Navigate().GoToUrl(TestContext.Properties["url"].ToString());

        var page = new PageBaseClass(driver, TestContext);
        var loginButton = page.FindAppElement(By.Id("loginButton"), "Login button");

        loginButton.ReportElementIsDisplayed(
            driver, TestContext, TestContext.TestName, "Login button is displayed");
    }
}
```

`TestBaseClass` starts the browser from run settings, creates the per-test HTML report, and quits the driver in cleanup.

### 4. Write an API test

```csharp
using Microsoft.VisualStudio.TestTools.UnitTesting;
using STAF.CF;

[TestClass]
public class StatusTests : TestBaseAPI
{
    [TestMethod]
    public void StatusEndpointReturnsOk()
    {
        ReportResultAPI.ReportResultPass(TestContext, "API", "Status check passed");
    }
}
```

`TestBaseAPI` uses the same reporting lifecycle without starting a browser.

---

## What you can test

| Goal | How STAF helps |
|------|----------------|
| Browser UI | `TestBaseClass` + `PageBaseClass` with Chrome or Edge, local or remote |
| HTTP / API | `TestBaseAPI` with the same HTML reporting as UI tests |
| Step evidence | `ReportResult` / `ReportResultAPI` write Pass, Fail, Warn, and Info |
| Run summary | Assembly cleanup merges per-test HTML into `ResultTemplateFinal.html` |
| Spreadsheets | `ExcelDriver` reads, writes, and compares workbooks |
| SQL Server | `DbHelper` runs queries from `appsettings.json` connection strings |
| Accessibility | `AxeAccessibility` runs axe-core against a page, selector, or element |
| Parallel CI | Per-test `AsyncLocal` state, per-file report locks, MSTest method-level workers |

---

## Project layout and namespaces

| Namespace | Types |
|-----------|--------|
| `STAF.CF` | `TestBaseClass`, `TestBaseAPI`, `PageBaseClass`, `BrowserDriver`, `ReportResult`, `ReportResultAPI`, `HtmlResult`, wait helpers |
| `STAF.CF.Excel` | `ExcelDriver`, `ExcelCompareStatus` |
| `STAF` | `DbHelper`, `TestReportGenerator` |
| `SATF` | `AppConfig` |
| `SATF.Accessibility` | `AxeAccessibility` |

Copy `appsettings.json` and `testrunsetting.runsettings` into the test project and set them to copy to the output directory.

---

## UI tests

### Base classes

| Type | Role |
|------|------|
| `TestBaseClass` | UI test fixture. Creates the driver, starts the HTML report, and cleans up. |
| `PageBaseClass` | Finds elements with a wait and writes the result to the report. |
| `BrowserDriver` | Builds Chrome or Edge, local or remote. Override `SetChromeOptions()` or `SetEdgeOptions()` to change arguments. |

### Find elements

```csharp
var page = new PageBaseClass(driver, TestContext);

page.FindAppElement(By.Id("loginButton"));
page.FindAppElement(By.Id("loginButton"), "Login button");
page.FindAppElement(form, By.CssSelector("button[type=submit]"), "Submit");
```

Each call waits up to 10 seconds, then records Pass or Fail.

### Browser options

```csharp
protected override ChromeOptions SetChromeOptions()
{
    var options = new ChromeOptions();
    options.AddArguments("start-maximized");
    return options;
}
```

Set `headless=true` in run settings for CI. STAF applies headless arguments **after** your override, so existing option methods stay valid.

### Waits and tabs

| Member | Use |
|--------|-----|
| `waitForFindElement` | Find an element with an explicit timeout |
| `SeleniumWaitConditions` | Selenium 4 predicates for `WebDriverWait` |
| `waitForElementExist` / `waitForElementNotExist` | Wait until an element is attached, or until it is gone |
| `WaitForElementDisapper` | Wait until a locator is no longer present |
| `WaitForDocumentReady` | Wait for document ready and jQuery idle (default 30 seconds) |
| `CloseAllTabsExceptCurrent` | Close every tab except the current one |
| `getTotalTabsCount` | Return the number of open tabs |

---

## API tests

Inherit `TestBaseAPI` and log steps with `ReportResultAPI`:

```csharp
ReportResultAPI.ReportResultPass(TestContext, "Orders", "GET /orders returned 200");
ReportResultAPI.ReportResultFail(TestContext, "Orders", "Payload mismatch", exceptionText);
ReportResultAPI.ReportResultWarn(TestContext, "Orders", "Deprecated header present");
ReportResultAPI.ReportResultInfo(TestContext, "Orders", "Using sandbox environment");
```

---

## Reporting

### Step results

```csharp
ReportResult.ReportResultPass(driver, TestContext, "Login", "Dashboard loaded");
ReportResult.ReportResultFail(driver, TestContext, "Login", "Error banner shown", exceptionText);
```

Failed UI steps capture a screenshot when the driver can take one. The report embeds the image and also writes the PNG next to the per-test HTML. If the screenshot cannot be taken, the row still records FAIL and notes that the screenshot is unavailable. The optional last argument is written into the HTML row. A FAIL step always fails the test, including when no report file is active.

### Element checks

```csharp
element.ReportElementExists(driver, TestContext, testName, "Element exists", ProdceedFlag: true);
element.ReportElementIsDisplayed(driver, TestContext, testName, "Element is displayed", ProdceedFlag: true);
element.ReportElementIsEnabled(driver, TestContext, testName, "Element is enabled", ProdceedFlag: true);
```

`ProdceedFlag: true` records the failure and lets the test continue. `false` fails immediately.

### Assembly summary

Each test writes its own result file named `{FullyQualifiedTestClassName}.{TestName}_{8-char id}.html`, so same-named methods in different classes and data-driven rows never share a file. After the run, assembly cleanup merges per-test HTML into `ResultTemplate.html` and writes `ResultTemplateFinal.html`. Those files land under `TestContext.TestRunDirectory` when the test host provides it (typically `TestResults`); otherwise they fall back to the test assembly directory.

`CommonAction.GetResultSummaryHtml()` returns a one-line-per-test HTML summary suitable for email.

### Custom HTML

```csharp
TestReportGenerator.GenerateTestReport(@"C:\out\login_report.html", myTestResultData);
```

Give each process a unique `filePath` when reports can be generated at the same time.

---

## Configuration

### Run settings

`testrunsetting.runsettings` ships with the framework source and the sample project.

| Parameter | Purpose |
|-----------|---------|
| `browser` | `chrome` or `edge` |
| `driverPath` | Local driver folder, or remote hub URL when using a grid |
| `remote` | `true` to run against the hub in `driverPath` with `RemoteWebDriver`, `false` to force local. Leave empty to auto-detect from an `http(s)://` `driverPath` |
| `url` | Application under test |
| `project` | Optional label written into the per-test report header |
| `headless` | `true` for CI agents |
| `killOrphanChromedrivers` | Default `false`. Set `true` only on an isolated agent if you still need assembly-level cleanup of every `chromedriver` process |
| `useemail`, `mailto`, `mailfrom`, `smtphost`, `smtpport` | Optional result email |

MSTest parallelization in the sample file uses 4 workers at method scope. `ResultsDirectory` defaults to `.\TestResults`.

### appsettings.json

`AppConfig.GetConfig()` looks for `appsettings.json` in this order and uses the first match:

1. `AppContext.BaseDirectory`
2. The executing assembly directory
3. `Directory.GetCurrentDirectory()`

The first successful load is cached for the life of the process. A missing file is not cached, so a later call can still find `appsettings.json`. File reload watching is off.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=AppDb;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "Email": {
    "Username": "",
    "Password": "",
    "UseDefaultCred": "false",
    "SmtpHost": "smtp.example.com",
    "SmtpPort": 587
  }
}
```

---

## Excel, database, and accessibility

### Excel

```csharp
using STAF.CF.Excel;

var excel = new ExcelDriver();
ExcelCompareStatus result = excel.CompareFiles(
    "expected.xlsx", "actual.xlsx", sheetIndex1: 1, sheetIndex2: 1);

if (!result.IsMatching)
{
    // result.Messages lists the differences
}
```

Also available: `GetExcelWorkbook`, `GetExcelCellData`, `SetExcelCellData`, `GetExcelRowCount`, `GetExcelColumnCount`. Dispose a workbook returned by `GetExcelWorkbook`. `CompareFiles` disposes the workbooks it opens. Empty sheets report 0 rows and 0 columns.

### Database

```csharp
using STAF;

DbHelper.VerifyConnection();
int userCount = DbHelper.ExecuteScalar<int>("SELECT COUNT(*) FROM Users");
var rows = DbHelper.GetDataAsList("SELECT Id, Name FROM Users");
```

`DbHelper` reads `ConnectionStrings:DefaultConnection` unless you pass another name. Other methods: `OpenConnection`, `ExecuteQuery`, `ExecuteNonQuery`.

### Accessibility

```csharp
using SATF.Accessibility;

var axe = new AxeAccessibility(driver);
axe.AnalyzePage();
axe.AnalyzePageAndSaveHtml("axe-report.html");
axe.AnalyzeCssSelector("#main");
axe.AnalyzeWithConfigurator(builder => builder.Include(".modal"));
```

`AnalyzeElement` requires the element to have an `id`. Use `AnalyzeCssSelector` when it does not.

---

## Parallel runs

- Per-test result path and fail flag live in `AsyncLocal`, so workers do not overwrite each other.
- Each test writes a unique HTML file, so same-named methods and data-driven rows do not share a report.
- HTML append locks one report file at a time, so different tests can write concurrently.
- Merged summary HTML is appended to `ResultBodyAccumulator.txt`. Blocks that cannot be written to that file stay in memory and are still merged at assembly cleanup.
- `ReportResult` and `ReportResultAPI` resolve the report from the active test context, then fall back to `Environment.GetEnvironmentVariable(TestContext.TestName)` for custom startup paths.

Keep `killOrphanChromedrivers` off on shared machines. The default cleanup quits the driver that belongs to the current test.

---

## Upgrade notes

| Topic | Action |
|-------|--------|
| .NET | Consume 4.4.7 from a .NET 10+ test project. |
| MSTest | Align `MSTest.TestFramework` and `MSTest.TestAdapter` to 4.5.3 or later. |
| SqlClient | Review 8.0 connection defaults if you use `DbHelper` or open SQL connections yourself. |
| ChromeDriver cleanup | Process-wide `chromedriver` kill stays off unless `killOrphanChromedrivers=true`. |
| Report location | Publish `TestResults` (or your `ResultsDirectory`). Aggregate files follow `TestRunDirectory` when the host provides it. |
| Result file names | Per-test HTML files are now `{FullyQualifiedTestClassName}.{TestName}_{8-char id}.html`. Prefer the files attached through `TestContext.AddResultFile` over `{TestName}.html`. |
| Result email body | Use `CommonAction.GetResultSummaryHtml()`. The `resultbody` / `resultbodyfinal` environment variables are no longer written. |
| Remote runs | Put the hub URL in `driverPath`. Leave `remote` empty to auto-detect, or set `remote=true` / `remote=false`. |
| Headless CI | Prefer `headless=true` in run settings. |
| `TestReportGenerator` | Call `GenerateTestReport(filePath, results)` with a unique path in parallel jobs. |
| Public API | Existing entry points remain: `TestBaseClass`, `TestBaseAPI`, `CommonAction.setStartUpValues` / `setCleanUpValues`, `ReportResult`, `HtmlResult`, and parameterless `SetChromeOptions` / `SetEdgeOptions`. Added: `HtmlResult.TC_ResultCreation(..., exception)` and `CommonAction.GetResultSummaryHtml()`. |

---

## Samples and MCP

This repository is the **STAF.UI.API** framework source. The MCP server and editor rules live in the implementation repository so you can attach them to a real test project.

| Piece | Where |
|-------|--------|
| NuGet package | [STAF.UI.API](https://www.nuget.org/packages/STAF.UI.API) |
| Sample solution, MCP server, editor rules | [STAF.Selenium.Tests](https://github.com/sooraj171/STAF.Selenium.Tests) |

The sample repository references this package and adds:

- An MCP server for Selenium + STAF that you can attach to Cursor, VS Code, or Visual Studio
- Editor rules such as `.cursor/rules`, `.github/copilot-instructions.md`, and `.mcp.json`
- Working samples for UI, API, Excel, database, reporting, accessibility, and parallel runs

```bash
git clone https://github.com/sooraj171/STAF.Selenium.Tests
cd STAF.Selenium.Tests
dotnet restore
dotnet build
```

MCP setup, tool list, and troubleshooting are in `MCPAgent/README.md` in that repository.

---

## Dependencies

**STAF.UI.API 4.4.7** references:

| Package | Version | Role |
|---------|---------|------|
| Selenium.WebDriver | 4.55.0 | Browser automation |
| Selenium.Support | 4.55.0 | Waits and support types |
| MSTest.TestFramework | 4.5.3 | Test lifecycle and assertions |
| Microsoft.Data.SqlClient | 8.0.0 | SQL Server access for `DbHelper` |
| Microsoft.Bcl.Cryptography | 11.0.1 | Patched cryptography build used by SqlClient |
| System.Security.Cryptography.Pkcs | 11.0.1 | PKCS / CMS support used by SqlClient |
| Microsoft.Extensions.Configuration.Json | 11.0.1 | `appsettings.json` |
| ClosedXML | 0.105.1 | Excel read, write, and compare |
| Deque.AxeCore.Selenium | 4.14.0 | Accessibility scans |

---

## License

MIT License

**Author:** Sooraj Ramachandran  
**Copyright (c) 2026 Sooraj Ramachandran**

- NuGet: [STAF.UI.API](https://www.nuget.org/packages/STAF.UI.API)
- Samples and MCP: [STAF.Selenium.Tests](https://github.com/sooraj171/STAF.Selenium.Tests)

This software is provided as-is, without warranty of any kind.
