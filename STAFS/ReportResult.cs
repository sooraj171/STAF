using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpenQA.Selenium;
using System;

namespace STAF.CF
{
    public class ReportResult
    {
        public static void ReportResultStatus(IWebDriver driver, TestContext context, string moduleName, string description, string result, string exception = "")
        {
            string resultHtmlPath = TestRunState.GetResultHtmlPath(context);
            MarkFailedIfFail(result);

            try
            {
                if (!string.IsNullOrEmpty(resultHtmlPath))
                {
                    HtmlResult.TC_ResultCreation(driver, resultHtmlPath, moduleName, description, result, "", exception);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in {moduleName} {description} {result}. Exception: {ex.Message}");
            }

            Console.WriteLine($"{moduleName} {description} {result} {exception}");
        }

        // A FAIL must fail the test even when no report file is active or writing the row throws.
        internal static void MarkFailedIfFail(string result)
        {
            if (string.Equals(result, "fail", StringComparison.OrdinalIgnoreCase))
                TestRunState.SetFailed();
        }

        public static void ReportResultPass(IWebDriver driver, TestContext context, string moduleName, string description, string exception = "")
            => ReportResultStatus(driver, context, moduleName, description, "PASS", exception);

        public static void ReportResultFail(IWebDriver driver, TestContext context, string moduleName, string description, string exception = "")
            => ReportResultStatus(driver, context, moduleName, description, "FAIL", exception);

        public static void ReportResultWarn(IWebDriver driver, TestContext context, string moduleName, string description, string exception = "")
            => ReportResultStatus(driver, context, moduleName, description, "WARNING", exception);

        public static void ReportResultInfo(IWebDriver driver, TestContext context, string moduleName, string description, string exception = "")
            => ReportResultStatus(driver, context, moduleName, description, "INFO", exception);
    }
    public class ReportResultAPI
    {
        public static void ReportResultStatus(TestContext context, string moduleName, string description, string result, string exception = "")
        {
            string resultHtmlPath = TestRunState.GetResultHtmlPath(context);
            ReportResult.MarkFailedIfFail(result);

            try
            {
                if (!string.IsNullOrEmpty(resultHtmlPath))
                {
                    HtmlResult.WriteResultRow(null, false, resultHtmlPath, moduleName, description, result, "", exception);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in {moduleName} {description} {result}. Exception: {ex.Message}");
            }

            Console.WriteLine($"{moduleName} {description} {result} {exception}");
        }

        public static void ReportResultPass(TestContext context, string moduleName, string description, string exception = "")
            => ReportResultStatus(context, moduleName, description, "PASS", exception);

        public static void ReportResultFail(TestContext context, string moduleName, string description, string exception = "")
            => ReportResultStatus(context, moduleName, description, "FAIL", exception);

        public static void ReportResultWarn(TestContext context, string moduleName, string description, string exception = "")
            => ReportResultStatus(context, moduleName, description, "WARNING", exception);

        public static void ReportResultInfo(TestContext context, string moduleName, string description, string exception = "")
            => ReportResultStatus(context, moduleName, description, "INFO", exception);
    }
}
