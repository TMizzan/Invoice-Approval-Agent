
#region "Imports"

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

#endregion

namespace MSAgentFramework.Agent
{
    public interface ICustomAgent
    {
        Task<ValueTask<JsonElement>>? DoWork(string agentName, string prompt);
    }
}
