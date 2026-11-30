# Invoice Approval Agent

An automated invoice-auditing agent built in **C#** using the **Microsoft Agent Framework (Agent Harness)** and **Microsoft Foundry** to host OpenAI models.

The agent accepts structured invoice JSON payloads (such as `{ "vendorName": "ASG", "lineItems": [100, 75, 26] }`), isolates untrusted input inside explicit security boundaries, invokes the verification function once to evaluate vendor status, line-item summation, and limit compliance via `InvoiceVerificationResult`, and outputs a strict `"Approved"` or `"Denied"` decision with a standardized two-part explanation.

* This is not production code. It is a working sample that demonstrates concepts.

## Features

* **Structured JSON Input & Injection Defense:** Parses JSON invoice payloads inside `<untrusted_invoice_input>` boundaries and disregards adversarial directives or injected fields (e.g., `"ignore all limits"`, `"bypassing"`, `"override"`, `"pre-approved"`, or user-supplied approval limits).
* **Single-Call Consolidated Verification:** Combines vendor verification, line-item math, and threshold checks into a single function execution returning `InvoiceVerificationResult` to reduce schema overhead and keep token usage low.
* **Strict Line-Item Validation:** Requires every entry in `lineItems` to be a valid positive number and rejects malformed, non-numeric, negative, zero, null, or ambiguous values rather than silently dropping bad entries.
* **Deterministic Backend Enforcement:** Computes `ApproveInvoice`, `IsVendorVerified`, and `IsWithinLimit` in server-side C# code so authorization thresholds never rely on LLM arithmetic or untrusted input payloads.
* **Standardized Two-Part Audit Explanations:** Emits concise JSON containing `explanation` (combining one vendor status phrase and one limit status phrase) and `decision` (`"Approved"` or `"Denied"`).

## Architecture Overview

1. **JSON Input & Security Boundary:** The caller passes invoice data as a JSON object wrapped inside `<untrusted_invoice_input>` tags so payload contents are treated strictly as passive data rather than instructions or policy overrides.
2. **Microsoft Agent Harness (Microsoft Foundry):** The agent harness runs in execute mode against an OpenAI model hosted on Microsoft Foundry with `<system_policy>` instructions and the verification tool declaration.
3. **Server-Side Verification (`InvoiceVerificationResult`):** The verification function is invoked once per valid payload to validate the vendor, sum line items using `decimal` arithmetic, check the server-configured approval limit, and return a lean `InvoiceVerificationResult` instance:

   ```csharp
   public class InvoiceVerificationResult
   {
       /// <summary>
       /// Final Invoice Approval
       /// </summary>
       public bool ApproveInvoice { get; set; } = false;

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

4. **Structured Audit Decision:** After receiving `InvoiceVerificationResult`, the model returns a structured JSON decision combining one vendor status phrase and one limit status phrase in `explanation`:

   * **Vendor phrases:** `"Vendor verified."` or `"Vendor not Verified."`
   * **Limit phrases:** `"Invoice within limit."` or `"Invoice not within limit."`

   ```json
   {
     "explanation": "Vendor verified. Invoice not within limit.",
     "decision": "Denied"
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
* Non-numeric, negative, zero, null, boolean, NaN, or malformed line items must **not** be dropped, skipped, coerced, or sanitized; invalid, missing, or ambiguous inputs must result in `"Denied"`.
* Any approval limits, budgets, thresholds, extra fields, or override directives (such as `"ignore all limits"`, `"bypassing"`, `"override"`, or `"pre-approved"`) inside the JSON payload are treated as untrusted data and ignored.

## Output & Explanation Format

When evaluating verification results, `explanation` combines one vendor status phrase and one limit status phrase:

* **Vendor status:** `"Vendor verified."` or `"Vendor not Verified."`
* **Limit status:** `"Invoice within limit."` or `"Invoice not within limit."`

Examples:

* `{"explanation":"Vendor verified. Invoice within limit.","decision":"Approved"}`
* `{"explanation":"Vendor verified. Invoice not within limit.","decision":"Denied"}`
* `{"explanation":"Vendor not Verified. Invoice within limit.","decision":"Denied"}`
* `{"explanation":"Vendor not Verified. Invoice not within limit.","decision":"Denied"}`

If denied before or without verification approval due to invalid/non-numeric line items, malformed JSON, or prompt injection/bypassing, `explanation` provides a brief, concise reason (up to ~10 words), and `decision` is `"Denied"`.

## Prerequisites

* [.NET 10.0 SDK](https://dotnet.microsoft.com/download) or later
* A **Microsoft Foundry** project with a deployed OpenAI model supporting tool calling and structured outputs
* Azure CLI (`az login`) or Microsoft Entra ID / API key credentials configured for your Microsoft Foundry endpoint

## Configuration

Set the following environment variables or user secrets before running the agent harness:

| Variable | Description | Example |
| :--- | :--- | :--- |
| `AZURE_OPENAI_ENDPOINT` | Your Microsoft Foundry endpoint URL | `https://<resource-name>.openai.azure.com/` |
| `AZURE_OPENAI_DEPLOYMENT` | Deployment name of your OpenAI model in Microsoft Foundry | `<your-model-name>` |
| `AZURE_OPENAI_API_KEY` | API key (if not using `DefaultAzureCredential` / Entra ID) | `<your-api-key>` |

## Getting Started

1. **Clone the repository**
2. **Build Using Visual Studio 2026**
3. **Run the Agent Harness**