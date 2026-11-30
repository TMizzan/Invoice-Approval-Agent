
#region "Imports"

using Azure.AI.OpenAI;
using Azure.AI.Projects;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Foundry;
using Microsoft.Extensions.AI;
using Microsoft.Identity.Client;
using MSAgentFramework.Utils;
using System;
using System.ClientModel;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

#endregion

namespace MSAgentFramework.AgentHarness
{
    public class CustomAgentHarness //: ICustomAgentHarness
    {
        #region "Private Properties"

        private string EndPoint { get; set; }

        private string APIKey { get; set; }

        private string ModelName { get; set; }

        private string ModelDescription { get; set; }

        private string Instructions { get; set; }

        private IList<AITool>? Tools { get; set; }

        private string? SessionHistory { get; set; }

        #endregion

        #region "Public Properties"

        public CancellationTokenSource? AgentCancellationTokenSource { get; set; }

        #endregion

        #region "Constructor"

        public CustomAgentHarness(string endpoint, 
                                  string apiKey,
                                  string modelName,
                                  string modelDescription,
                                  string instructions, 
                                  IList<AITool>? tools = null, 
                                  String? sessionHistory = null)
        {
            this.EndPoint = endpoint;
            this.APIKey = apiKey;
            this.ModelName = modelName;
            this.ModelDescription = modelDescription;
            this.Instructions = instructions;
            this.AgentCancellationTokenSource = null;
            this.Tools = (tools != null) ? tools : null;
            this.SessionHistory = (sessionHistory != null) ? sessionHistory : null;
        }

        #endregion

        #region "Public Methods"

        public async Task<ValueTask<JsonElement>>? DoWork(string agentName, string prompt)
        {
            ValueTask<JsonElement> workJSON = new ValueTask<JsonElement>();

            AgentSession session;

            ApiKeyCredential apiKeyCredential = new ApiKeyCredential(this.APIKey);

            AzureOpenAIClient azureClient = new Azure.AI.OpenAI.AzureOpenAIClient(new Uri(this.EndPoint), apiKeyCredential);

            IChatClient chatClient = azureClient.GetChatClient(this.ModelName).AsIChatClient();

            AIAgent agent = chatClient.AsHarnessAgent(new HarnessAgentOptions
            {
                Name = agentName,
                Description = this.ModelDescription,
                HarnessInstructions = "Use tools deliberately and report approval results.",
                ChatOptions = new ChatOptions { Instructions = this.Instructions, 
                                                Tools = (this.Tools != null) ? this.Tools : null, 
                                                Temperature = 0.2f },
                DisableWebSearch = true,
                DisableFileMemory = true,
                DisableTodoProvider = true,
                DisableAgentSkillsProvider = true,
                AgentModeProviderOptions = new AgentModeProviderOptions { DefaultMode = "execute" }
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

            Console.WriteLine("");
            Console.WriteLine("====================================User Prompt Start=================================================================");
            Console.Write(prompt);
            Console.WriteLine("");
            Console.WriteLine("====================================User Prompt End===================================================================");
            Console.WriteLine("");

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
                Console.WriteLine("=================================Agent Response Start================================================================");
                await foreach (var update in agent.RunStreamingAsync(PromptUtil.FormatUserPrompt(prompt), session))
                {
                    Console.Write(update);
                }
                Console.WriteLine("");
                Console.WriteLine("=================================Agent Response End==================================================================");
                Console.WriteLine("");

                Console.WriteLine("");
                Console.WriteLine("====================================User Prompt Start=================================================================");
                prompt = Console.ReadLine() ?? String.Empty;
                Console.WriteLine("====================================User Prompt End===================================================================");

            } while (!String.IsNullOrEmpty(prompt) && prompt.ToUpper().Trim() != "END");

            workJSON = agent.SerializeSessionAsync(session);

            return workJSON;
        }

        #endregion
    }
}
