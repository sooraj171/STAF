using System;
using System.Reflection;
using System.Net.Mail;
using System.Xml;
using System.Text;
using System.IO;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using SATF;
using Microsoft.Extensions.Configuration;

namespace STAF.CF
{
    public class CommonAction
    {
        public static IWebDriver driver;

        // Enter mailfrom mailto mailSubject mailBody as html and Attachmentpath if available: Sooraj
        public static void SendEmail(string mailFrom, string mailTo, string mSubject, string mhtmlBody, string mAttachmentPath,TestContext context=null)
        {

            mailTo = mailTo == null ? "" : mailTo;
            mailFrom = mailFrom == null ? "" : mailFrom;
            if (mailTo.Trim() != "" && mailFrom.Trim() != "")
            {

                string[] to = mailTo.Split(';');


                MailAddress AddressFrom = new MailAddress(mailFrom);
                MailMessage MyMail = new MailMessage();
                MyMail.From = AddressFrom;
                foreach (var mId in to)
                {
                    MyMail.To.Add(mId);
                }

                MyMail.IsBodyHtml = true;
                MyMail.Subject = mSubject;
                MyMail.Body = mhtmlBody;
                if (mAttachmentPath.Trim() != "")
                {
                    string[] attach = mAttachmentPath.Split(';');

                    foreach (var att in attach)
                    {
                        MyMail.Attachments.Add(new Attachment(att));
                    }
                }
                string StrSmtpHost = "";
                int IntSmtpPort = 0;
                bool boolDefMailCred = true;

                if (AppConfig.GetConfig() != null)
                {
                     StrSmtpHost = AppConfig.GetConfig().GetSection("Email:SmtpHost").Value;
                     IntSmtpPort = Convert.ToInt32(AppConfig.GetConfig().GetSection("Email:SmtpPort").Value);
                     boolDefMailCred = Convert.ToBoolean(AppConfig.GetConfig().GetSection("Email:UseDefaultCred").Value);

                }
                else 
                {
                     StrSmtpHost = context.Properties["smtphost"] == null ? "" : context.Properties["smtphost"].ToString().ToLower();
                     IntSmtpPort = Convert.ToInt32(context.Properties["smtpport"] == null ? 0 : context.Properties["smtpport"].ToString().ToLower());
                     boolDefMailCred = true;
                }

                SmtpClient MySmtpClient = SetMailServer(StrSmtpHost, boolDefMailCred, IntSmtpPort);

                try
                {
                    MySmtpClient.Send(MyMail);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Exception caught in Sending Email(): {0}",
                    ex.ToString());
                }
            }

        }

        public static string EmailBody(string path)
        {
            //string strfulltext = System.IO.File.ReadAllText(path);
            string[] lines = System.IO.File.ReadAllLines(path);

            StringBuilder msgBody = new StringBuilder();
            foreach (string line in lines)
            {
                msgBody.AppendLine(line);
            }
            msgBody.Replace("</body>", "");
            msgBody.Replace("</html>", "");
            msgBody.AppendLine("</body>");
            msgBody.AppendLine("</html>");

            return msgBody.ToString();
        }

        public static string zipMailFiles(string path)
        {

            string zipPath = path + @"\detailresult.zip";
            //ZipFile.CreateFromDirectory(path + @"\Detailed", zipPath);
            return zipPath;

        }

        public static void LoadAppEnvVariables(string path)
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(path);
            XmlNodeList parent = doc.GetElementsByTagName("appData");
            foreach (XmlNode node in parent[0].ChildNodes)
            {
                Environment.SetEnvironmentVariable(node.Name, node.InnerText.ToString());
            }

        }

        public static void updateEnvVal(string TagName, string value)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.Load(DirectoryUtils.BaseDirectory + "\\EnvVal.xml");
                var resVal = doc.GetElementsByTagName(TagName);

                if (resVal.Count > 0)
                {
                    resVal.Item(0).InnerText = value;
                }
                else
                {
                    XmlNode root = doc.DocumentElement;
                    XmlElement elem = doc.CreateElement(TagName);
                    elem.InnerText = value;
                    root.AppendChild(elem);
                }

                doc.Save(DirectoryUtils.BaseDirectory + "\\EnvVal.xml");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Updating Environment Value Failed: " + ex.Message);
            }

        }

        public static string setStartUpValues(TestContext currTestName)
        {
            string resultFile = "";
            try
            {
                string runDir = currTestName.TestRunDirectory ?? DirectoryUtils.BaseDirectory;
                string fileStem = GetResultFileStem(currTestName);
                resultFile = Path.Combine(runDir, fileStem + ".html");
                TestRunState.BeginTest(currTestName, resultFile);
                string project = TestContextPropertyHelper.GetString(currTestName, "project", null);
                string StrProject = string.IsNullOrEmpty(project) ? "TestSteps" : "TestSteps:" + project;
                HtmlResult.TC_ResultStartTime(StrProject, fileStem, runDir);
            }
            catch (Exception)
            {
                return resultFile;
            }
            return resultFile;
        }

        /// <summary>
        /// Builds a unique, file-system-safe name (without extension) for a test's result file:
        /// "{FullyQualifiedTestClassName}.{TestName}_{suffix}". The class name keeps same-named methods in
        /// different classes apart; the suffix keeps data-driven rows and parallel runs apart.
        /// </summary>
        internal static string GetResultFileStem(TestContext context)
        {
            string className = context.FullyQualifiedTestClassName;
            string name = string.IsNullOrEmpty(className) ? context.TestName : className + "." + context.TestName;
            return HtmlResult.ToSafeFileName(name, 120) + "_" + Guid.NewGuid().ToString("N")[..8];
        }

        private static readonly object _resultLock = new object();

        // Summary lines ("TestName: PASS/FAIL") for the optional result email. Kept in memory rather than in a
        // process environment variable, which Windows caps at 32,767 characters.
        private static readonly StringBuilder _resultSummary = new StringBuilder();

        // Per-test HTML blocks that could not be appended to the accumulator file; AssemblyCleanup still includes them.
        private static readonly StringBuilder _pendingResultBody = new StringBuilder();

        /// <summary>HTML summary (one line per completed test) suitable for a result email body.</summary>
        public static string GetResultSummaryHtml()
        {
            lock (_resultLock)
            {
                return "<html>" + Environment.NewLine + "<body>" + Environment.NewLine
                    + "<p><font color=#000080 size=4>Automation Test Result Status :</font></p>" + Environment.NewLine
                    + _resultSummary.ToString()
                    + "</body>" + Environment.NewLine + "</html>" + Environment.NewLine;
            }
        }

        internal static string GetPendingResultBody()
        {
            lock (_resultLock)
            {
                return _pendingResultBody.ToString();
            }
        }

        internal static void ResetResultState()
        {
            lock (_resultLock)
            {
                _resultSummary.Clear();
                _pendingResultBody.Clear();
            }
        }

        /// <summary>Returns the report table from a per-test result file so it can be embedded in the combined report.</summary>
        private static string ExtractReportTable(string contents)
        {
            int start = contents.IndexOf("<table", StringComparison.OrdinalIgnoreCase);
            int end = contents.LastIndexOf("</table>", StringComparison.OrdinalIgnoreCase);
            if (start < 0 || end < start)
                return contents;
            return contents.Substring(start, end - start + "</table>".Length);
        }

        public static void setCleanUpValues(string currresultFile, TestContext currTestContext, string totTime)
        {
            string currTestName = currTestContext.TestName;

            string contents = "";
            if (!string.IsNullOrEmpty(currresultFile) && File.Exists(currresultFile))
            {
                HtmlResult.TC_EndTime(currresultFile);
                currTestContext.AddResultFile(currresultFile);
                contents = ExtractReportTable(File.ReadAllText(currresultFile));
            }
            else
            {
                Console.WriteLine("setCleanUpValues: result file missing: " + currresultFile);
            }
            string encodedName = System.Net.WebUtility.HtmlEncode(currTestName ?? string.Empty);

            lock (_resultLock)
            {
                bool failed = TestRunState.IsFailed();

                StringBuilder resBody = new StringBuilder();
                resBody.AppendLine("<div class=\"gs\">");
                resBody.AppendLine("<div class=\"g\">");
                resBody.AppendLine("<div class=\"g-h " + (failed ? "failed" : "passed") + "\">" + encodedName + "</div>");
                resBody.AppendLine("<div class=\"g-c\">");
                resBody.AppendLine("<div class=\"g\">");
                resBody.AppendLine(contents + "</div></div></div></div>");

                if (failed)
                {
                    _resultSummary.AppendLine(@"<p><font face=Verdana size=2>" + encodedName + ": <b><font face=Verdana size=2 color=#FF0000>FAIL</font></b></p>");
                    Environment.SetEnvironmentVariable("OverallFailFlag", "yes");
                }
                else
                {
                    _resultSummary.AppendLine(@"<p><font face=Verdana size=2>" + encodedName + ": <b><font face=Verdana size=2 color=#008000>PASS</font></b></p>");
                }

                string accumulatorPath = Environment.GetEnvironmentVariable("resultAccumulatorPath")
                    ?? Path.Combine(DirectoryUtils.BaseDirectory, "ResultBodyAccumulator.txt");
                try
                {
                    File.AppendAllText(accumulatorPath, resBody.ToString(), new UTF8Encoding(false));
                }
                catch (Exception ex)
                {
                    _pendingResultBody.Append(resBody);
                    Console.WriteLine("setCleanUpValues: Could not append to accumulator: " + ex.Message);
                }
            }

            // Do not Clear() here — TestCleanup must read IsFailed() afterward for Assert.Fail().
        }

        public static SmtpClient SetMailServer(string StrSMTPHost, bool UseDefaultCred, int SMTPPort=0,string UserName="",string Password="")
        {


            SmtpClient smtpClient = new SmtpClient(StrSMTPHost);
            smtpClient.EnableSsl = true;
            if (SMTPPort!=0)
                smtpClient.Port = SMTPPort;
            if (UseDefaultCred)
            {
                smtpClient.UseDefaultCredentials = UseDefaultCred;
            }
            else 
            {
                UserName = AppConfig.GetConfig().GetSection("Email:Username").Value;
                Password = AppConfig.GetConfig().GetSection("Email:Password").Value;
                smtpClient.Credentials = new NetworkCredential(UserName, Password);
            }
            return smtpClient;
        }
        


    }

    public static class WebDriverExtensions
    {
        public static IWebDriver CloseAllTabsExceptCurrent(IWebDriver driver)
        {
            try
            {
                int tabCnt = getTotalTabsCount(driver);

                if (tabCnt > 1)
                {
                    var mainWin = driver.CurrentWindowHandle;

                    driver.WindowHandles.Where(w => w != mainWin).ToList()
                        .ForEach(w =>
                       {
                           driver.SwitchTo().Window(w);
                           driver.Close();
                       });
                }
            }
            catch
            {
                //ReportResult.ReportResultFail("CloseAllTabsExceptCurrent", "Failed to Close all open tabs. ");
            }
            return driver;
        }

        public static int getTotalTabsCount(IWebDriver driver)
        {
            int cnt = 0;

            try
            {
                List<string> windowLs = new List<string>(driver.WindowHandles);
                cnt = windowLs.Count;
            }
            catch
            {
                //CommonAction.ReportResultFail("getTotalTabsCount", "Failed to get list of all tabs");
                return 0;
            }
            return cnt;
        }
        public static IWebElement waitForFindElement(this IWebDriver driver, By by, int timeoutInSeconds)
        {
            if (timeoutInSeconds > 0)
            {
                var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(timeoutInSeconds));
                return wait.Until(SeleniumWaitConditions.ElementExists(by));
            }
            return driver.FindElement(by);
        }

        public static bool waitForElementExist(this IWebDriver driver, IWebElement elmObject, int timeoutInSeconds)
        {
            if (elmObject == null || timeoutInSeconds <= 0)
                return false;
            try
            {
                var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(timeoutInSeconds));
                return wait.Until(_ =>
                {
                    try
                    {
                        // Presence in the DOM (hidden elements still count as existing)
                        return elmObject.TagName != null;
                    }
                    catch (StaleElementReferenceException)
                    {
                        return false;
                    }
                    catch (NoSuchElementException)
                    {
                        return false;
                    }
                });
            }
            catch (WebDriverTimeoutException)
            {
                return false;
            }
        }

        public static bool waitForElementNotExist(this IWebDriver driver, IWebElement elmObject, int timeoutInSeconds)
        {
            if (elmObject == null)
                return true;
            if (timeoutInSeconds <= 0)
                return true;
            try
            {
                var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(timeoutInSeconds));
                return wait.Until(_ =>
                {
                    try
                    {
                        return elmObject.TagName == null;
                    }
                    catch (StaleElementReferenceException)
                    {
                        return true;
                    }
                    catch (NoSuchElementException)
                    {
                        return true;
                    }
                });
            }
            catch (WebDriverTimeoutException)
            {
                return false;
            }
        }

        public static bool WaitForElementDisapper(IWebDriver driver, By element, int timeoutInSeconds)
        {
            try
            {
                int tempTO = 0;
                string flgFind = "n";
                while (timeoutInSeconds >= tempTO)
                {
                    try
                    {
                        //WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(3));
                        //IWebElement temp = wait.Until<IWebElement>(d => d.FindElement(By.XPath("//div[@class='subline inc']")));
                        IWebElement temp = driver.FindElement(element);

                        if (temp != null)
                        {
                            tempTO = tempTO + 1;
                        }
                    }
                    catch (NoSuchElementException)
                    {
                        flgFind = "y";
                        return true;
                    }
                    catch (StaleElementReferenceException)
                    {
                        flgFind = "y";
                        return true;
                    }
                }

                if (timeoutInSeconds == tempTO && flgFind == "n")
                {
                    return false;
                }

                return false;

            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Wait for browser ready state and Jquery Ready State
        /// </summary>
        /// <param name="driver"></param>
        /// <returns>true</returns>
        public static bool WaitForDocumentReady(this IWebDriver driver, int timeoutSeconds = 30)
        {
            if (driver == null)
                return false;
            var jse = (IJavaScriptExecutor)driver;
            try
            {
                var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(timeoutSeconds));

                if ((bool)jse.ExecuteScript("return window.jQuery != undefined"))
                {
                    wait.Until(_ => (bool)jse.ExecuteScript("return jQuery.active == 0"));
                    wait.Until(_ => (bool)jse.ExecuteScript("return document.readyState == 'complete'"));
                }
                else
                {
                    wait.Until(_ => (bool)jse.ExecuteScript("return document.readyState == 'complete'"));
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

    }


   
    public static class DirectoryUtils
    {
        public static string BaseDirectory
        {
            get
            {
                string name = Assembly.GetExecutingAssembly().Location;
                name = Path.GetDirectoryName(name);
                //
                // Support for unit testing on the desktop. CodeBase returns a path with "file:\" at the start
                // under windows, but not under Windows CE. The code that uses this property expects
                // the path without the file:\ at the start.
                //
                if (System.Environment.OSVersion.Platform != PlatformID.WinCE)
                {
                    if (name.StartsWith(@"file:\"))
                        name = name.Remove(0, 6);
                }
                return name;
            }
        }
    }
}
