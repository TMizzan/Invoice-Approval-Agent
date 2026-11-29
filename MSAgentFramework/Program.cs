
#region "Imports"

using System;
using System.ComponentModel;
using Azure.AI.Projects;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Agents.AI.Foundry;
using System.Text.Json;
using MSAgentFramework.Tools;
using MSAgentFramework.AgentHarness;
using MSAgentFramework.Utils;
using MSAgentFramework.Types;

#endregion

var endpoint = AppSettingUtil.GetSetting("AZURE_OPENAI_ENDPOINT") ?? throw new InvalidOperationException("Set AZURE_OPENAI_ENDPOINT.");
var apiKey = AppSettingUtil.GetSetting("AZURE_OPENAI_API_KEY");
var modelName = AppSettingUtil.GetSetting("AZURE_OPENAI_DEPLOYMENT") ?? "gpt-4o-mini";

Invoice invoice = new Invoice { VendorName = "ASG", LineItems = [100, 75, 26] };

string? prompt = JsonSerializer.Serialize(invoice);

var invoiceTools = new InvoiceTools();

IList<AITool> tools =
[
    AIFunctionFactory.Create(invoiceTools.ValidateInvoice)
];

CustomAgentHarness customAgent = new CustomAgentHarness(endpoint,
                                                        apiKey,
                                                        modelName,
                                                        "You are a expert financial analyst that can analyze and approve invoices under strict rules.",
                                                        PromptUtil.GetInvoiceAgentInstructions(),
                                                        tools,
                                                        null);

ValueTask<JsonElement>? sqlAgentSessionJson = await customAgent.DoWork("InvoiceAgent", prompt);

Console.WriteLine("");
Console.WriteLine("==========================================Session Start====================================================================");
Console.WriteLine(sqlAgentSessionJson);
Console.WriteLine("==========================================Session End======================================================================");
Console.WriteLine("");

Console.ReadLine();


