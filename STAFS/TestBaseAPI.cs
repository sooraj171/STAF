using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpenQA.Selenium;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace STAF.CF
{
    [TestClass]
    public class TestBaseAPI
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
            currTestName = TestContext.TestName.ToString();
            currResultFile = CommonAction.setStartUpValues(TestContext);
            //string endPoint = TestContext.Properties["browser"].ToString();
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

            bool failed = TestRunState.IsFailed();
            TestRunState.Clear();
            if (failed)
            {
                Assert.Fail();
            }
        }
    }
}
