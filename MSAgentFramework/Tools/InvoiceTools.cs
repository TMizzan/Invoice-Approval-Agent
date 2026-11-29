
#region "Imports"

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using MSAgentFramework.Types;

#endregion

namespace MSAgentFramework.Tools
{
    public sealed class InvoiceTools
    {
        [Description("Verify vendor name for invoice, totals line items, and determine if invoice can be approved.")]
        public InvoiceVerificationResult ValidateInvoice([Description("The vendor name to verify.")] string vendorName,
                                                         [Description("The invoice line items to total and validate.")] decimal[] lineItems)
        {
            decimal invoiceMaxAmount = 200.00m;
            string[] validVendors = { "ASG", "TPM", "WFB" };

            InvoiceVerificationResult invoiceVerificationResult = new InvoiceVerificationResult 
            {
                VendorName = vendorName,
                IsVendorVerified = validVendors.Contains(vendorName, StringComparer.OrdinalIgnoreCase),
                LineItems = lineItems
            };

            if ((lineItems != null) && (lineItems.Length != 0) && (lineItems.All(item => item >= 0)))
            {
                invoiceVerificationResult.InvoiceTotal = lineItems.Sum();
                invoiceVerificationResult.IsWithinLimit = invoiceVerificationResult.InvoiceTotal <= invoiceMaxAmount;
            }

            return invoiceVerificationResult;
        }
    }
}
