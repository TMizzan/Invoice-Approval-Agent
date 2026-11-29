using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace MSAgentFramework.Types
{
    public class Invoice
    {
        [JsonPropertyName("vendorName")]
        public required string VendorName { get; set; }

        [JsonPropertyName("lineItems")]
        public required decimal[] LineItems { get; set; }
    }
}
