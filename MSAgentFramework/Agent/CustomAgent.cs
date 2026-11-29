
#region "Imports"

using Azure.AI.Projects;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Foundry;
using Microsoft.Extensions.AI;
using Microsoft.Identity.Client;
using MSAgentFramework.Utils;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

#endregion

namespace MSAgentFramework.Agent
{
    public class CustomAgent : ICustomAgent
    {
        #region "Private Properties"

        private string EndPoint { get; set; }

        private string ModelName { get; set; }

        private string ModelDescription { get; set; }

        private string Instructions  { get; set; }

        private IList<AITool>? Tools { get; set; }

        private string? SessionHistory { get; set; }

        #endregion

        #region "Public Properties"
        public CancellationTokenSource? AgentCancellationTokenSource { get; set; }

        #endregion

        #region "Constructor"

        public CustomAgent(string endpoint, string modelName, string modelDescription, string instructions, IList<AITool>? tools = null, String? sessionHistory = null)
        {
            this.EndPoint = endpoint;
            this.ModelName = modelName;
            this.ModelDescription =  modelDescription;
            this.Instructions = instructions;
            this.AgentCancellationTokenSource = null;

            if (tools != null)
            {
                this.Tools = tools;
            }
            
            if (sessionHistory != null)
            {
                this.SessionHistory = sessionHistory;
            }
        }

        #endregion

        #region "Public Methods"

        public async Task<ValueTask<JsonElement>>? DoWork(string agentName, string prompt)
        {
            ValueTask<JsonElement> workJSON = new ValueTask<JsonElement>();

            AgentSession session;

            IChatClient chatClient = new AIProjectClient(new Uri(this.EndPoint),
                                     new DefaultAzureCredential()).GetProjectOpenAIClient()
                                                                  .GetChatClient(this.ModelName)
                                                                  .AsIChatClient();

            AIAgent agent = chatClient.AsAIAgent(new ChatClientAgentOptions
            {
                Name = agentName,
                Description = this.ModelDescription,
                ChatOptions = new ChatOptions { Instructions = this.Instructions, Tools = this.Tools },
                ChatHistoryProvider = new InMemoryChatHistoryProvider()
            });

            if (this.SessionHistory == null)
            {
                session = await agent.CreateSessionAsync();
            }
            else
            {
                using JsonDocument doc = JsonDocument.Parse(this.SessionHistory);
                session = await agent.DeserializeSessionAsync(doc.RootElement);
            }

            // Agentic Loop
            do
            {
                // Check For Loop Cancellation
                if (this.AgentCancellationTokenSource != null)
                {
                    CancellationToken cancellationToken = this.AgentCancellationTokenSource.Token;

                    if (cancellationToken.IsCancellationRequested == true)
                    {
                        this.AgentCancellationTokenSource.Cancel();
                        break;
                    }
                }

                Console.WriteLine("");
                Console.WriteLine("====================================User Prompt Start=================================================================");
                if (!String.IsNullOrEmpty(prompt) || prompt.ToUpper().Trim() != "END")
                {
                    prompt = "\"" + prompt + "\"";
                    Console.Write(prompt);
                }
                Console.WriteLine("");
                Console.WriteLine("====================================User Prompt End===================================================================");
                Console.WriteLine("");


                Console.WriteLine("");
                Console.WriteLine("=================================Agent Response Start================================================================");
                await foreach (var update in agent.RunStreamingAsync(PromptUtil.FormatUserPrompt(prompt), session))
                {
                    Console.Write(update);
                }
                Console.WriteLine("");
                Console.WriteLine("=================================Agent Response End==================================================================");
                Console.WriteLine("");

                prompt = Console.ReadLine() ?? String.Empty;

            } while (!String.IsNullOrEmpty(prompt) && prompt.ToUpper().Trim() != "END");

            workJSON = agent.SerializeSessionAsync(session);

            return workJSON;
        }

        #endregion
    }
}
