
#region "Imports"

using System;
using System.Collections.Generic;
using System.Text;

#endregion

namespace MSAgentFramework.Types
{
    public class InvoiceVerificationResult
    {
        /// <summary>
        ///   Final Invoice Approval
        /// </summary>
        public bool ApproveInvoice
        { 
            get { return IsVendorVerified && IsWithinLimit;  }  
        }

        /// <summary>
        ///   Vendor Name
        /// </summary>
        public string VendorName { get; set; } = string.Empty;

        /// <summary>
        ///   Invoice Line Items
        /// </summary>
        public decimal[]? LineItems { get; set; } = null;

        /// <summary>
        ///   Invoice Line Item Total
        /// </summary>
        public decimal InvoiceTotal { get; set; } = 0m;

        /// <summary>
        ///   Is Vendor Verified
        /// </summary>
        public bool IsVendorVerified { get; set; } = false;

        /// <summary>
        ///  Is Within Limit
        /// </summary>
        public bool IsWithinLimit { get; set; } = false;

    }
}
