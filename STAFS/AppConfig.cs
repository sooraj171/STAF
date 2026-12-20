using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace SATF
{
    public static class AppConfig
    {
        // Built once after the file is found. reloadOnChange is off so repeated callers (DbHelper, SendEmail)
        // do not each leak a FileSystemWatcher. A miss is not cached, so a later call can still find the file.
        private static IConfigurationRoot _cachedConfig;
        private static readonly object ConfigLock = new object();

        /// <summary>
        /// Loads appsettings.json from the first location that contains the file:
        /// AppContext.BaseDirectory, the executing assembly directory, then current working directory.
        /// After a successful load the configuration is cached for the lifetime of the process; returns null when no file is found.
        /// </summary>
        public static IConfigurationRoot GetConfig()
        {
            var cached = _cachedConfig;
            if (cached != null)
                return cached;

            lock (ConfigLock)
            {
                if (_cachedConfig != null)
                    return _cachedConfig;

                var built = BuildConfig();
                if (built != null)
                    _cachedConfig = built;
                return built;
            }
        }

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
