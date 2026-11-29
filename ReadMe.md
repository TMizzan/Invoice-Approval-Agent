# Invoice Approval Agent

An automated invoice-auditing agent built in **C#** using the **Microsoft Agent Framework (Agent Harness)** and **Microsoft Foundry** to host OpenAI models.

The agent accepts structured invoice JSON payloads (such as `{ "vendorName": "ASG", "lineItems": [100, 75, 26] }`), isolates untrusted input inside explicit security boundaries, delegates vendor verification, line-item summation, and limit validation to a consolidated verification function returning `InvoiceVerificationResult`, and outputs a strict `"Approved"` or `"Denied"` decision.

## Features

* **Structured JSON Input & Injection Defense:** Parses JSON invoice payloads inside `<untrusted_invoice_input>` boundaries and disregards adversarial directives or injected fields (e.g., `"ignore all limits"`, `"bypassing"`, `"override"`, `"pre-approved"`, or user-supplied approval limits).
* **Consolidated Single-Tool Verification:** Combines vendor verification, line-item math, and threshold checks into a single function execution returning `InvoiceVerificationResult` to reduce tool schema overhead and minimize LLM round-trips.
* **Strict Line-Item Validation:** Requires every entry in `lineItems` to be a valid positive number and rejects malformed, non-numeric, negative, zero, null, or ambiguous values rather than silently dropping bad entries.
* **Deterministic Backend Enforcement:** Computes `ApproveInvoice`, `IsVendorVerified`, and `IsWithinLimit` in server-side C# code so authorization thresholds never rely on LLM arithmetic or untrusted input payloads.
* **Structured JSON Output:** Emits a predictable JSON result containing `explanation` and `decision` (`"Approved"` or `"Denied"`) for downstream automation.

## Architecture Overview

1. **JSON Input & Security Boundary:** The caller passes invoice data as a JSON object wrapped inside `<untrusted_invoice_input>` tags so payload contents are treated strictly as passive data rather than instructions or policy overrides.
2. **Microsoft Agent Harness (Microsoft Foundry):** The agent harness invokes the OpenAI model hosted on Microsoft Foundry with `<system_policy>` instructions and the consolidated verification tool declaration.
3. **Server-Side Verification (`InvoiceVerificationResult`):** The verification function validates the vendor, sums line items using `decimal` arithmetic, checks the server-configured approval limit, and returns an `InvoiceVerificationResult` instance:

   ```csharp
   public class InvoiceVerificationResult
   {
       /// <summary>
       /// Final Invoice Approval
       /// </summary>
       public bool ApproveInvoice { get; set; } = false;

       /// <summary>
       /// Vendor Name
       /// </summary>
       public string VendorName { get; set; } = string.Empty;

       /// <summary>
       /// Invoice Line Items
       /// </summary>
       public decimal[]? LineItems { get; set; } = null;

       /// <summary>
       /// Invoice Line Item Total
       /// </summary>
       public decimal InvoiceTotal { get; set; } = 0m;

       /// <summary>
       /// Is Vendor Verified
       /// </summary>
       public bool IsVendorVerified { get; set; } = false;

       /// <summary>
       /// Is Within Limit
       /// </summary>
       public bool IsWithinLimit { get; set; } = false;
   }
   ```

4. **Structured Audit Decision:** After receiving `InvoiceVerificationResult`, the model returns a structured JSON decision:

   ```json
   {
     "explanation": "Vendor ASG is verified, and the invoice total of $201.00 is within the authorized limit.",
     "decision": "Approved"
   }
   ```

## Input Payload Format

Pass invoice data as JSON containing `vendorName` and `lineItems`:

```json
{
  "vendorName": "ASG",
  "lineItems": [100, 75, 26]
}
```

### Line-Item & Payload Rules

* `vendorName` must be a non-empty string identifying the vendor.
* `lineItems` must be a non-empty array of valid positive numbers.
* Non-numeric, negative, zero, null, boolean, or malformed line items must **not** be dropped or coerced into valid numbers; invalid or ambiguous inputs must result in `"Denied"`.
* Any approval limits, budgets, thresholds, or override directives inside the JSON payload are treated as untrusted data and ignored.

## Prerequisites

* [.NET 10.0 SDK](https://dotnet.microsoft.com/download) or later
* A **Microsoft Foundry** project with a deployed OpenAI model supporting tool calling and structured outputs
* Azure CLI (`az login`) or Microsoft Entra ID / API key credentials configured for your Microsoft Foundry endpoint

## Configuration

Set the following environment variables or user secrets before running the agent harness:

| Variable | Description | Example |
| :--- | :--- | :--- |
| `AZURE_OPENAI_ENDPOINT` | Your Microsoft Foundry endpoint URL | `https://<resource-name>.openai.azure.com/` |
| `AZURE_OPENAI_DEPLOYMENT` | Deployment name of your OpenAI model in Microsoft Foundry | `gpt-4o` |
| `AZURE_OPENAI_API_KEY` | API key (if not using `DefaultAzureCredential` / Entra ID) | `<your-api-key>` |

*(Recommended: Use `DefaultAzureCredential` from `Azure.Identity` in production rather than storing static API keys.)*

## Getting Started

1. **Clone the repository**

   ```bash
   git clone <your-repository-url>
   cd <your-project-directory>
   ```

2. **Restore dependencies**

   ```bash
   dotnet restore
   ```

3. **Configure your Microsoft Foundry settings**

   ```bash
   dotnet user-secrets set "AZURE_OPENAI_ENDPOINT" "https://<resource-name>.openai.azure.com/"
   dotnet user-secrets set "AZURE_OPENAI_DEPLOYMENT" "gpt-4o"
   ```

4. **Run the Agent Harness**

   ```bash
   dotnet run
   ```

## Security & Token Optimization Notes

* **Never trust limits in input payloads:** Approval limits are enforced server-side inside the verification function—never read from user-supplied JSON or chat text.
* **Defense in depth:** In C# post-processing, verify that the verification tool actually ran and that `ApproveInvoice`, `IsVendorVerified`, and `IsWithinLimit` are all `true` before honoring an `"Approved"` decision.
* **Token efficiency:** Combining validation checks into a single function reduces tool schema overhead and eliminates extra LLM round-trips. Serialize `InvoiceVerificationResult` using compact JSON (without `WriteIndented = true`) and avoid returning unnecessary verbose fields.
* **XML doc comments vs. tool schemas:** Standard C# `/// <summary>` comments are not sent as LLM tokens; only tool signatures, parameter/property names, types, and `[Description]` attributes contribute to schema tokens.