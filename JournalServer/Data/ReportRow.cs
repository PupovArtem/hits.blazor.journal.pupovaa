namespace JournalServer.Data
{
    public class ReportRow
    {
        public string Name { get; set; } = "";
        public decimal Start { get; set; }
        public decimal Income { get; set; }
        public decimal Expense { get; set; }
        public decimal Received { get; set; }
        public decimal Sent { get; set; }
        public decimal End => Start + Income - Expense + Received - Sent;
    }
}
