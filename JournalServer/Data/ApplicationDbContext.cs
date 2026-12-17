using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace JournalServer.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
    {
        public virtual DbSet<Department> Departments { get; set; }
        public virtual DbSet<BankAccount> BankAccounts { get; set; }
        public virtual DbSet<Operation> Operations { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<BankAccount>().Property(a => a.StartBalance).HasPrecision(18, 2);
            builder.Entity<Operation>().Property(o => o.Amount).HasPrecision(18, 2);

            // Restrict нужен, чтобы нельзя было удалить отдел или счёт, на которые есть ссылки
            builder.Entity<BankAccount>()
                .HasOne(a => a.Department).WithMany()
                .HasForeignKey(a => a.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Operation>()
                .HasOne(o => o.Account).WithMany()
                .HasForeignKey(o => o.AccountId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Operation>()
                .HasOne(o => o.ToAccount).WithMany()
                .HasForeignKey(o => o.ToAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Department>().HasData([
                new() { Id = 1, Name = "Продажи", Manager = "Иванов И." },
                new() { Id = 2, Name = "Снабжение", Manager = "Петрова А." },
                new() { Id = 3, Name = "Дизайн", Manager = "Сидоров К." },
                new() { Id = 4, Name = "Маркетинг", Manager = "Кузнецова Е." }
            ]);

            builder.Entity<BankAccount>().HasData([
                new() { Id = 1, DepartmentId = 1, Name = "Расчётный счёт", StartBalance = 150000 },
                new() { Id = 2, DepartmentId = 1, Name = "Касса", StartBalance = 20000 },
                new() { Id = 3, DepartmentId = 2, Name = "Закупки", StartBalance = 80000 },
                new() { Id = 4, DepartmentId = 3, Name = "Проекты", StartBalance = 40000 },
                new() { Id = 5, DepartmentId = 4, Name = "Реклама", StartBalance = 60000 }
            ]);

            builder.Entity<Operation>().HasData([
                new() { Id = 1, Type = OperationType.Income, Date = new DateTime(2026, 12, 3), AccountId = 1, Amount = 45000, Description = "Оплата по договору № 12", Status = OperationStatus.Done, CreatedBy = "система" },
                new() { Id = 2, Type = OperationType.Expense, Date = new DateTime(2026, 12, 5), AccountId = 3, Amount = 8200, Description = "Упаковка для заказов", Status = OperationStatus.Done, CreatedBy = "система" },
                new() { Id = 3, Type = OperationType.Income, Date = new DateTime(2026, 12, 8), AccountId = 2, Amount = 6700, Description = "Розничная продажа", Status = OperationStatus.Done, CreatedBy = "система" },
                new() { Id = 4, Type = OperationType.Transfer, Date = new DateTime(2026, 12, 9), AccountId = 1, ToAccountId = 3, Amount = 10000, Description = "Пополнение бюджета закупок", Status = OperationStatus.Done, CreatedBy = "система", ApprovedBy = "система" },
                new() { Id = 5, Type = OperationType.Expense, Date = new DateTime(2026, 12, 10), AccountId = 5, Amount = 15000, Description = "Реклама в соцсетях", Status = OperationStatus.Done, CreatedBy = "система" },
                new() { Id = 6, Type = OperationType.Transfer, Date = new DateTime(2026, 12, 12), AccountId = 1, ToAccountId = 4, Amount = 12000, Description = "Разработка каталога", Status = OperationStatus.Waiting, CreatedBy = "система" }
            ]);
        }
    }
}
