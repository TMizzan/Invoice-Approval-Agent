
#region "Imports"

using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.EnvironmentVariables;

#endregion

namespace MSAgentFramework.Utils
{
    public static class AppSettingUtil
    {
        static IConfigurationRoot config = new ConfigurationBuilder().AddJsonFile("appsettings.json")
                                                                     .AddEnvironmentVariables()
                                                                     .Build();

        public static string GetSetting(string key)
        {
            IConfigurationSection section = config.GetRequiredSection("Settings");
            return section[key] ?? String.Empty;
        }
    }
}
