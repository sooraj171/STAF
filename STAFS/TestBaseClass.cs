using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpenQA.Selenium;
using System;
using System.Diagnostics;
using System.Linq;

namespace STAF.CF
{
    [TestClass]
    public class TestBaseClass: BrowserDriver
    {
        protected IWebDriver driver;
        private TestContext testContext;

        public TestContext TestContext
        {
            get { return testContext; }
            set { testContext = value; }
        }

        public string currTestName;
        public string currResultFile;
        public static int exeCnt = 0;
        private Stopwatch stopwatch;

        [TestInitialize]
        public void TestInitialize()
        {
            stopwatch = Stopwatch.StartNew();
            currTestName = TestContext.TestName;
            currResultFile = CommonAction.setStartUpValues(TestContext);

            string brwType = TestContextPropertyHelper.GetString(TestContext, "browser", "chrome");
            string driverPath = TestContextPropertyHelper.GetString(TestContext, "driverPath", "");
            bool headless = TestContextPropertyHelper.GetBool(TestContext, "headless", false);
            bool isRemote = ResolveIsRemote(TestContext, driverPath);

            driver = GetBrowserDriverObject(brwType, driverPath, isRemote, headless);
        }

        /// <summary>
        /// Remote (Selenium Grid) mode is on when the runsettings parameter "remote" is true, or, when that
        /// parameter is absent, when "driverPath" is an http(s) hub URL. "remote=false" forces local mode.
        /// </summary>
        internal static bool ResolveIsRemote(TestContext context, string driverPath)
        {
            string remote = TestContextPropertyHelper.GetString(context, "remote", null);
            if (!string.IsNullOrWhiteSpace(remote))
                return TestContextPropertyHelper.GetBool(context, "remote", false);

            return Uri.TryCreate(driverPath?.Trim(), UriKind.Absolute, out Uri uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }


        [TestCleanup]
        public void TestCleanup()
        {
            currTestName = TestContext.TestName;
            stopwatch.Stop();
            string totTime = stopwatch.Elapsed.ToString(@"mm\:ss") + " Min:Sec";

            try
            {
                CommonAction.setCleanUpValues(currResultFile, TestContext, totTime);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during cleanup: {ex.Message}");
            }
            finally
            {
                try
                {
                    driver?.Quit();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error quitting WebDriver: {ex.Message}");
                }
            }

            bool failed = TestRunState.IsFailed();
            TestRunState.Clear();
            if (failed)
            {
                Assert.Fail();
            }
        }
    }
}
