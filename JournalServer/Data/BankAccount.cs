using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JournalServer.Data
{
    public class BankAccount
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Введите название счёта.")]
        public string? Name { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Выберите отдел.")]
        public int DepartmentId { get; set; }
        public Department? Department { get; set; }
        [Range(0, 1000000000, ErrorMessage = "Остаток не может быть отрицательным.")]
        public decimal StartBalance { get; set; }

        // Текущий остаток. В базе не хранится, его считает сервис.
        [NotMapped]
        public decimal Balance { get; set; }

        [NotMapped]
        public string Label => Department?.Name + " — " + Name;
    }
}
