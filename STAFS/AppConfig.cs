using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace SATF
{
    public static class AppConfig
    {
        // Built once per process. reloadOnChange is off so repeated callers (DbHelper, SendEmail) do not each
        // leak a FileSystemWatcher.
        private static readonly Lazy<IConfigurationRoot> CachedConfig = new Lazy<IConfigurationRoot>(BuildConfig);

        /// <summary>
        /// Loads appsettings.json from the first location that contains the file:
        /// AppContext.BaseDirectory, the executing assembly directory, then current working directory.
        /// The configuration is read once and cached for the lifetime of the process; returns null when no file is found.
        /// </summary>
        public static IConfigurationRoot GetConfig() => CachedConfig.Value;

        private static IConfigurationRoot BuildConfig()
        {
            foreach (string basePath in GetSearchBasePaths())
            {
                if (string.IsNullOrEmpty(basePath) || !Directory.Exists(basePath))
                    continue;

                string configFilePath = Path.Combine(basePath, "appsettings.json");
                if (!File.Exists(configFilePath))
                    continue;

                var builder = new ConfigurationBuilder()
                    .SetBasePath(basePath)
                    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false);

                return builder.Build();
            }

            return null;
        }

        private static IEnumerable<string> GetSearchBasePaths()
        {
            var paths = new List<string>
            {
                AppContext.BaseDirectory
            };

            try
            {
                string location = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(location))
                {
                    string dir = Path.GetDirectoryName(location);
                    if (!string.IsNullOrEmpty(dir))
                        paths.Add(dir);
                }
            }
            catch
            {
                // ignored
            }

            paths.Add(Directory.GetCurrentDirectory());
            return paths;
        }
    }
}
