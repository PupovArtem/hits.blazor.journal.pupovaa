using System.ComponentModel.DataAnnotations;

namespace JournalServer.Data
{
    public class Operation
    {
        public int Id { get; set; }
        public OperationType Type { get; set; }
        public DateTime Date { get; set; } = DateTime.Today;
        [Range(1, int.MaxValue, ErrorMessage = "Выберите счёт.")]
        public int AccountId { get; set; }
        public BankAccount? Account { get; set; }
        public int? ToAccountId { get; set; }
        public BankAccount? ToAccount { get; set; }
        [Range(0.01, 1000000000, ErrorMessage = "Сумма должна быть больше нуля.")]
        public decimal Amount { get; set; }
        [Required(ErrorMessage = "Введите описание.")]
        public string? Description { get; set; }
        public OperationStatus Status { get; set; }
        public string? CreatedBy { get; set; }
        public string? ApprovedBy { get; set; }

        public string TypeName
        {
            get
            {
                if (Type == OperationType.Income) return "Доход";
                if (Type == OperationType.Expense) return "Расход";
                return "Перевод";
            }
        }

        public string StatusName
        {
            get
            {
                if (Status == OperationStatus.Waiting) return "Ожидает согласования";
                if (Status == OperationStatus.Rejected) return "Отклонён";
                return "Проведено";
            }
        }

        // Перевод можно изменить, пока по нему нет решения
        public bool CanEdit => Type != OperationType.Transfer || Status == OperationStatus.Waiting;

        // Проведённый перевод удалять нельзя
        public bool CanDelete => !(Type == OperationType.Transfer && Status == OperationStatus.Done);
    }
}
