using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace NZFTC_EmployeeSystem.Models
{
    /// <summary>
    /// Money someone spent on work and wants back.
    /// Inherits from BaseRequest like LeaveRequest does, so it goes from
    /// Pending to Approved or Rejected in the same way.
    /// </summary>
    public class ExpenseClaim : BaseRequest
    {
        public string Category { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime SpentOn { get; set; }

        // File name inside the Receipts folder, or null when there is no receipt
        public string? ReceiptFile { get; set; }

        // Filled in when an admin approves or rejects the claim
        public int? HandledByUserId { get; set; }
        public DateTime? HandledDate { get; set; }
        public string? AdminNote { get; set; }

        [ForeignKey("HandledByUserId")]
        public virtual User? HandledByUser { get; set; }

        public override string GetRequestSummary()
        {
            return $"{Category}: {Amount:C} on {SpentOn:dd/MM/yyyy} - Status: {Status}";
        }

        public override string GetRequestType()
        {
            return "Expense Claim";
        }
    }
}
