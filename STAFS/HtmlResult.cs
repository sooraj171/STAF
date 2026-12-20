using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpenQA.Selenium;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Text;

namespace STAF.CF
{
    public class HtmlResult
    {
        private static readonly ConcurrentDictionary<string, object> FileLocks = new ConcurrentDictionary<string, object>(StringComparer.OrdinalIgnoreCase);

        // Explicit UTF-8 (no BOM) so the bytes on disk match the charset declared in the report header.
        private static readonly Encoding ReportEncoding = new UTF8Encoding(false);

        private static object GetLockForPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return FileLocks.GetOrAdd("_empty_", _ => new object());
            try
            {
                string full = Path.GetFullPath(path);
                return FileLocks.GetOrAdd(full, _ => new object());
            }
            catch
            {
                return FileLocks.GetOrAdd(path, _ => new object());
            }
        }

        private static StreamWriter OpenWriter(string path, FileMode mode)
            => new StreamWriter(File.Open(path, mode, FileAccess.Write, FileShare.ReadWrite), ReportEncoding);

        private static string Encode(string value) => WebUtility.HtmlEncode(value ?? string.Empty);

        public static void TC_ResultStartTime(string strProject, string strFileName, string RelativePath)
        {
            string htmlPath = Path.Combine(RelativePath, strFileName + ".html");
            lock (GetLockForPath(htmlPath))
            {
                using (StreamWriter streamWriter = OpenWriter(htmlPath, FileMode.Create))
                {
                    BuildHtmlString(streamWriter, strProject);
                    streamWriter.Flush();
                }
            }
        }

        public static void TC_ResultCreation(IWebDriver driver, string strFilename, string strModuleName, string strDesc, string strResult, string strLinkFile)
            => TC_ResultCreation(driver, strFilename, strModuleName, strDesc, strResult, strLinkFile, string.Empty);

        /// <summary>
        /// Appends a step row to the per-test HTML report. On FAIL the step is marked failed first and a
        /// screenshot is attached on a best-effort basis (a null or crashed driver never hides the failure).
        /// </summary>
        public static void TC_ResultCreation(IWebDriver driver, string strFilename, string strModuleName, string strDesc, string strResult, string strLinkFile, string exception)
            => WriteResultRow(driver, true, strFilename, strModuleName, strDesc, strResult, strLinkFile, exception);

        public static void TC_ResultCreation(string strFilename, string strModuleName, string strDesc, string strResult, string strLinkFile)
            => WriteResultRow(null, false, strFilename, strModuleName, strDesc, strResult, strLinkFile, string.Empty);

        // Not a public TC_ResultCreation overload: a (string x6) signature would make existing
        // TC_ResultCreation(null, ...) driver calls ambiguous.
        internal static void WriteResultRow(IWebDriver driver, bool captureScreenshot, string htmlReportPath, string strModuleName, string strDesc, string strResult, string strLinkFile, string exception)
        {
            if (string.IsNullOrEmpty(strResult))
                strResult = "Not Executed";
            string resultKey = strResult.ToLowerInvariant();

            // Record the failure before any I/O or screenshot work so nothing downstream can swallow it.
            if (resultKey == "fail")
                TestRunState.SetFailed();

            if (string.IsNullOrEmpty(strModuleName))
                return;

            string screenshotHtml = null;
            string screenshotError = null;
            if (resultKey == "fail" && captureScreenshot)
                screenshotHtml = TryCaptureScreenshot(driver, htmlReportPath, strModuleName, out screenshotError);

            lock (GetLockForPath(htmlReportPath))
            {
                using (StreamWriter streamWriter = OpenWriter(htmlReportPath, FileMode.Append))
                {
                    streamWriter.WriteLine("<tr class='result' bgcolor='#80D8FF'>");
                    streamWriter.WriteLine("<td width='200'>");
                    streamWriter.WriteLine("<p align='center'><font face='Verdana' size='2'>" + Encode(strModuleName) + "</font></p></td>");
                    streamWriter.WriteLine("<td width='400' nowrap>");
                    streamWriter.WriteLine("<p align='center'><font face='Verdana' size='2'>" + Encode(strDesc) + "</font></p></td>");
                    streamWriter.WriteLine("<td width='200'>");
                    string actual = resultKey switch
                    {
                        "pass" => "As Expected",
                        "fail" => "Not As Expected",
                        "warning" => "Warning",
                        "info" => "Information",
                        _ => "Not Run"
                    };
                    streamWriter.WriteLine("<p align='center'><font face='Verdana' size='2'>" + actual + "</font></p>");
                    if (!string.IsNullOrEmpty(exception))
                        streamWriter.WriteLine("<pre class='exception' style='white-space:pre-wrap;font-size:11px;text-align:left'>" + Encode(exception) + "</pre>");
                    if (!string.IsNullOrEmpty(screenshotError))
                        streamWriter.WriteLine("<p class='screenshot-error'><font face='Verdana' size='1'>Screenshot unavailable: " + Encode(screenshotError) + "</font></p>");
                    streamWriter.WriteLine("</td>");
                    streamWriter.WriteLine("<td height='23' width='200'>");
                    string encodedResult = Encode(strResult);
                    switch (resultKey)
                    {
                        case "pass":
                            streamWriter.WriteLine("<p align='center'><a href=\"" + Encode(strLinkFile) + "\"><b><font face='Verdana' size='2' color='#008000'>" + encodedResult + "</font></b></a></p></td>");
                            break;
                        case "fail":
                            streamWriter.WriteLine("<p align='center'>" + (screenshotHtml ?? string.Empty) + "<b><font face='Verdana' size='2' color='#FF0000'>" + encodedResult + "</font></b></p></td>");
                            break;
                        case "warning":
                            streamWriter.WriteLine("<p align='center'><b><font face='Verdana' size='2' color='#ff9933'>" + encodedResult + "</font></b></p></td>");
                            break;
                        case "info":
                            streamWriter.WriteLine("<p align='center'><b><font face='Verdana' size='2' color='#ffffff'>" + encodedResult + "</font></b></p></td>");
                            break;
                        default:
                            streamWriter.WriteLine("<p align='center'><b><font face='Verdana' size='2' color='#FF0888'>" + encodedResult + "</font></b></p></td>");
                            break;
                    }
                    streamWriter.WriteLine("</tr>");
                    streamWriter.Flush();
                }
            }
        }

        /// <summary>Returns an &lt;img&gt; tag with the embedded screenshot, or null (with <paramref name="error"/> set) if it could not be taken.</summary>
        private static string TryCaptureScreenshot(IWebDriver driver, string htmlReportPath, string strModuleName, out string error)
        {
            error = null;
            try
            {
                if (driver is not ITakesScreenshot takesScreenshot)
                {
                    error = driver == null ? "no WebDriver instance" : "driver does not support screenshots";
                    return null;
                }

                Screenshot image = takesScreenshot.GetScreenshot();
                string screenshotDir = Path.GetDirectoryName(htmlReportPath);
                if (string.IsNullOrEmpty(screenshotDir))
                    screenshotDir = Directory.GetCurrentDirectory();
                string pngName = Path.GetFileNameWithoutExtension(htmlReportPath) + "_" + ToSafeFileName(strModuleName) + "_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + "_" + Guid.NewGuid().ToString("N")[..8] + ".png";
                string pngPath = Path.Combine(screenshotDir, pngName);
                image.SaveAsFile(pngPath);
                return "<img class=\"screenshot img-circle\" src=\"data:image/png;base64," + image.AsBase64EncodedString + "\" width=\"304\" height=\"236\"/>";
            }
            catch (Exception ex)
            {
                error = ex.Message;
                Console.WriteLine("HtmlResult: could not capture screenshot for '" + strModuleName + "': " + ex.Message);
                return null;
            }
        }

        /// <summary>Replaces characters that are invalid in file names (and path separators) with '_'.</summary>
        internal static string ToSafeFileName(string value, int maxLength = 80)
        {
            if (string.IsNullOrEmpty(value))
                return "_";
            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(value.Length);
            foreach (char c in value)
                sb.Append(Array.IndexOf(invalid, c) >= 0 || c == ':' || c == '/' || c == '\\' || char.IsControl(c) ? '_' : c);
            string safe = sb.ToString().Trim().TrimEnd('.');
            if (safe.Length == 0)
                safe = "_";
            return safe.Length > maxLength ? safe.Substring(0, maxLength) : safe;
        }

        public static void TC_EndTime(string strFilename)
        {
            lock (GetLockForPath(strFilename))
            {
                using (StreamWriter streamWriter = OpenWriter(strFilename, FileMode.Append))
                {
                    streamWriter.WriteLine("<tr>");
                    streamWriter.WriteLine("<td class='headBk' colspan='4'>");
                    streamWriter.WriteLine("<p align='justify'><b><font color='white' size='2' face='Verdana'>&nbsp;END TIME :&nbsp;&nbsp;" + DateTime.Now.ToString("MM / dd / yyyy T hh : mm : ss") + "&nbsp;</font></b></p>");
                    streamWriter.WriteLine("</td>");
                    streamWriter.WriteLine("</tr>");
                    streamWriter.WriteLine("</table>");
                    streamWriter.WriteLine("</blockquote>");
                    streamWriter.WriteLine("</body>");
                    streamWriter.WriteLine("</html>");
                    streamWriter.Flush();
                }
            }
        }

        private static void BuildHtmlString(StreamWriter streamWriter, string strProject)
        {
            string project = Encode(strProject);
            streamWriter.WriteLine("<!DOCTYPE html>");
            streamWriter.WriteLine("<html lang='en'>");
            streamWriter.WriteLine("<head>");
            streamWriter.WriteLine("<meta charset='utf-8'>");
            streamWriter.WriteLine("<meta http-equiv='Content-Type' content='text/html; charset=utf-8'>");
            streamWriter.WriteLine("<meta http-equiv='Content-Language' content='en-us'>");
            streamWriter.WriteLine("<title>" + project + "</title>");
            streamWriter.WriteLine("<style>");
            streamWriter.WriteLine(".result:hover { background-color: #FFF8C6; font-weight: bold;}");
            streamWriter.WriteLine(".headBk { background-color: #2962FF;} </style>");
            streamWriter.WriteLine("</head>");
            streamWriter.WriteLine("<body>");
            streamWriter.WriteLine("<blockquote>");
            streamWriter.WriteLine("<table border='2' bordercolor='#000000' id='table1' width='844' height='31' bordercolorlight='#000000'>");
            streamWriter.WriteLine("<tr>");
            streamWriter.WriteLine("<td colspan='4' class='headBk'>");
            streamWriter.WriteLine("<p align='center'><font color='yellow' size='4' face='Copperplate Gothic Bold'>&nbsp; Automation Script - " + project + "</font></p>");
            streamWriter.WriteLine("</td>");
            streamWriter.WriteLine("</tr>");
            streamWriter.WriteLine("<tr>");
            streamWriter.WriteLine("<td colspan='4' class='headBk'>");
            streamWriter.WriteLine("<p align='justify'><b><font color='white' size='2' face='Verdana'>&nbsp;START TIME:&nbsp;&nbsp;" + DateTime.Now.ToString("MM / dd / yyyy T hh : mm : ss") + "&nbsp;</font></b></p>");
            streamWriter.WriteLine("</td>");
            streamWriter.WriteLine("</tr>");
            streamWriter.WriteLine("<tr bgcolor='#448AFF'>");
            streamWriter.WriteLine("<td width='200'>");
            streamWriter.WriteLine("<p align='center'><b><font color='white' face='Arial Narrow' size='2'>Module Name</font></b></p></td>");
            streamWriter.WriteLine("<td width='400'>");
            streamWriter.WriteLine("<p align='center'><b><font color='white' face='Arial Narrow' size='2'>Description</font></b></p></td>");
            streamWriter.WriteLine("<td width='200'>");
            streamWriter.WriteLine("<p align='center'><b><font color='white' face='Arial Narrow' size='2'>Actual Result</font></b></p></td>");
            streamWriter.WriteLine("<td width='200'>");
            streamWriter.WriteLine("<p align='center'><b><font color='white' face='Arial Narrow' size='2'>Execution Status</font></b></p></td>");
            streamWriter.WriteLine("</tr>");
            // The table, blockquote, body and html are closed by TC_EndTime once all step rows are appended.
        }
    }


    public static class ReportElement
    {
        /// <summary>
        /// Verify Element is not null(Exists) and Report status to HTML result.
        /// </summary>
        /// <param name="element"></param>
        /// <param name="Driver"></param>
        /// <param name="context"></param>
        /// <param name="testName"></param>
        /// <param name="desc"></param>
        /// <param name="ProdceedFlag">if false it will stop test execution. Deafult is true</param>
        public static void ReportElementExists(this IWebElement element, IWebDriver Driver, TestContext context, string testName, string desc, bool ProdceedFlag = true)
        {
            try
            {

                if (element != null)
                {
                    ReportResult.ReportResultPass(Driver, context, testName, desc + " true");
                }
                else
                {
                    if (ProdceedFlag)
                    {
                        ReportResult.ReportResultFail(Driver, context, testName, desc + " false");
                    }
                    else
                    {
                        Assert.Fail();
                    }
                }
            }
            catch (Exception)
            {
                ReportResult.ReportResultFail(Driver, context, testName, desc + " false");
                if (ProdceedFlag == false)
                {
                    Assert.Fail(testName + " : " + desc + " false");
                }
            }
        }

        /// <summary>
        /// Verify Element is Displayed and Report status to HTML result.
        /// </summary>
        /// <param name="element"></param>
        /// <param name="Driver"></param>
        /// <param name="context"></param>
        /// <param name="testName"></param>
        /// <param name="desc"></param>
        /// <param name="ProdceedFlag"></param>
        public static void ReportElementIsDisplayed(this IWebElement element, IWebDriver Driver, TestContext context, string testName, string desc, bool ProdceedFlag = true)
        {
            try
            {

                if (element.Displayed)
                {
                    ReportResult.ReportResultPass(Driver, context, testName, desc + " true");
                }
                else
                {
                    if (ProdceedFlag)
                    {
                        ReportResult.ReportResultFail(Driver, context, testName, desc + " false");
                    }
                    else
                    {
                        Assert.Fail();
                    }
                }
            }
            catch (Exception)
            {
                ReportResult.ReportResultFail(Driver, context, testName, desc + " false");
                if (ProdceedFlag == false)
                {
                    Assert.Fail(testName + " : " + desc + " false");
                }
            }
        }

        /// <summary>
        /// Verify Element is Enabled and Report status to HTML result.
        /// </summary>
        /// <param name="element"></param>
        /// <param name="Driver"></param>
        /// <param name="context"></param>
        /// <param name="testName"></param>
        /// <param name="desc"></param>
        /// <param name="ProdceedFlag"></param>
        public static void ReportElementIsEnabled(this IWebElement element, IWebDriver Driver, TestContext context, string testName, string desc, bool ProdceedFlag = true)
        {
            try
            {

                if (element.Enabled)
                {
                    ReportResult.ReportResultPass(Driver, context, testName, desc + " true");
                }
                else
                {
                    if (ProdceedFlag)
                    {
                        ReportResult.ReportResultFail(Driver, context, testName, desc + " false");
                    }
                    else
                    {
                        Assert.Fail();
                    }
                }
            }
            catch (Exception)
            {
                ReportResult.ReportResultFail(Driver, context, testName, desc + " false");
                if (ProdceedFlag == false)
                {
                    Assert.Fail(testName + " : " + desc + " false");
                }
            }
        }

        public static IWebDriver GetWebDriverFromElement(IWebElement element)
        {
            IWebDriver driver = null;

            if (element.GetType().ToString() == "OpenQA.Selenium.Support.PageObjects.WebElementProxy")
            {
                driver = ((IWrapsDriver)element
                                 .GetType().GetProperty("WrappedElement")
                                 .GetValue(element, null)).WrappedDriver;
            }
            else
            {
                driver = ((IWrapsDriver)element).WrappedDriver;
            }
            return driver;
        }
    }
}
