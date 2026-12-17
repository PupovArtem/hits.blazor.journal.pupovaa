using System.ComponentModel.DataAnnotations;

namespace JournalServer.Data
{
    public class Department
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Введите название отдела.")]
        public string? Name { get; set; }
        public string? Manager { get; set; }
    }
}
