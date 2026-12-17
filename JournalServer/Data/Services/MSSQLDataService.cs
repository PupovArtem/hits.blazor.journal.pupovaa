using JournalServer.Data.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace JournalServer.Data.Services
{
    public class MSSQLDataService(ApplicationDbContext context) : IDataService
    {
        // ---------- Отделы ----------

        public async Task<IEnumerable<Department>> GetDepartmentsAsync()
        {
            return await context.Departments.AsNoTracking().OrderBy(d => d.Name).ToArrayAsync();
        }

        public async Task<Department> GetDepartmentAsync(int id)
        {
            return await context.Departments.AsNoTracking().FirstAsync(d => d.Id == id);
        }

        public async Task SaveDepartmentAsync(Department department)
        {
            if (department.Id == 0)
            {
                await context.Departments.AddAsync(department);
            }
            else
            {
                context.Departments.Update(department);
            }
            await context.SaveChangesAsync();
        }

        public async Task DeleteDepartmentAsync(int id)
        {
            bool hasAccounts = await context.BankAccounts.AnyAsync(a => a.DepartmentId == id);
            if (hasAccounts)
            {
                throw new Exception("У отдела есть счета. Сначала удалите их.");
            }

            var department = await context.Departments.FirstAsync(d => d.Id == id);
            context.Departments.Remove(department);
            await context.SaveChangesAsync();
        }

        // ---------- Счета ----------

        public async Task<IEnumerable<BankAccount>> GetAccountsAsync()
        {
            var accounts = await context.BankAccounts.AsNoTracking()
                .Include(a => a.Department)
                .OrderBy(a => a.DepartmentId).ThenBy(a => a.Name)
                .ToListAsync();
            var operations = await context.Operations.AsNoTracking()
                .Where(o => o.Status == OperationStatus.Done)
                .ToListAsync();

            foreach (var account in accounts)
            {
                account.Balance = CountBalance(account, operations);
            }
            return accounts;
        }

        public async Task<BankAccount> GetAccountAsync(int id)
        {
            return await context.BankAccounts.AsNoTracking().FirstAsync(a => a.Id == id);
        }

        public async Task SaveAccountAsync(BankAccount account)
        {
            if (account.Id == 0)
            {
                await context.BankAccounts.AddAsync(account);
            }
            else
            {
                context.BankAccounts.Update(account);
            }
            await context.SaveChangesAsync();
        }

        public async Task DeleteAccountAsync(int id)
        {
            bool used = await context.Operations.AnyAsync(o => o.AccountId == id || o.ToAccountId == id);
            if (used)
            {
                throw new Exception("По этому счёту есть операции. Удалить его нельзя.");
            }

            var account = await context.BankAccounts.FirstAsync(a => a.Id == id);
            context.BankAccounts.Remove(account);
            await context.SaveChangesAsync();
        }

        // ---------- Операции ----------

        public async Task<IEnumerable<Operation>> GetOperationsAsync()
        {
            return await context.Operations.AsNoTracking()
                .Include(o => o.Account).ThenInclude(a => a!.Department)
                .Include(o => o.ToAccount).ThenInclude(a => a!.Department)
                .OrderByDescending(o => o.Date).ThenByDescending(o => o.Id)
                .ToArrayAsync();
        }

        public async Task<Operation> GetOperationAsync(int id)
        {
            return await context.Operations.AsNoTracking().FirstAsync(o => o.Id == id);
        }

        public async Task SaveOperationAsync(Operation operation, string user)
        {
            if (operation.Date > DateTime.Today)
            {
                throw new Exception("Дата не может быть в будущем.");
            }

            var account = await context.BankAccounts.FirstAsync(a => a.Id == operation.AccountId);

            if (operation.Type == OperationType.Transfer)
            {
                if (operation.ToAccountId == null)
                {
                    throw new Exception("Выберите счёт получателя.");
                }
                var toAccount = await context.BankAccounts.FirstAsync(a => a.Id == operation.ToAccountId);
                if (toAccount.DepartmentId == account.DepartmentId)
                {
                    throw new Exception("Перевод возможен только между разными отделами.");
                }
            }
            else
            {
                operation.ToAccountId = null;
            }

            // Расход и перевод нельзя делать, если на счёте не хватает денег
            if (operation.Type != OperationType.Income)
            {
                decimal balance = await GetBalanceAsync(account, operation.Id);
                if (balance < operation.Amount)
                {
                    throw new Exception("На счёте не хватает денег.");
                }
            }

            // Доход и расход проводятся сразу, перевод ждёт согласования
            var status = OperationStatus.Done;
            if (operation.Type == OperationType.Transfer)
            {
                status = OperationStatus.Waiting;
            }

            if (operation.Id == 0)
            {
                operation.CreatedBy = user;
                operation.Status = status;
                await context.Operations.AddAsync(operation);
            }
            else
            {
                var old = await context.Operations.FirstAsync(o => o.Id == operation.Id);
                old.Type = operation.Type;
                old.Date = operation.Date;
                old.AccountId = operation.AccountId;
                old.ToAccountId = operation.ToAccountId;
                old.Amount = operation.Amount;
                old.Description = operation.Description;
                old.Status = status;
            }
            await context.SaveChangesAsync();
        }

        public async Task DeleteOperationAsync(int id)
        {
            var operation = await context.Operations.FirstAsync(o => o.Id == id);
            if (!operation.CanDelete)
            {
                throw new Exception("Проведённый перевод удалить нельзя.");
            }

            context.Operations.Remove(operation);
            await context.SaveChangesAsync();
        }

        // ---------- Согласование переводов ----------

        public async Task ApproveAsync(int id, string user)
        {
            var operation = await context.Operations.FirstAsync(o => o.Id == id);
            if (operation.Status != OperationStatus.Waiting)
            {
                throw new Exception("По этому переводу уже принято решение.");
            }

            var account = await context.BankAccounts.FirstAsync(a => a.Id == operation.AccountId);
            decimal balance = await GetBalanceAsync(account, 0);
            if (balance < operation.Amount)
            {
                throw new Exception("На счёте отправителя не хватает денег.");
            }

            operation.Status = OperationStatus.Done;
            operation.ApprovedBy = user;
            await context.SaveChangesAsync();
        }

        public async Task RejectAsync(int id, string user)
        {
            var operation = await context.Operations.FirstAsync(o => o.Id == id);
            if (operation.Status != OperationStatus.Waiting)
            {
                throw new Exception("По этому переводу уже принято решение.");
            }

            operation.Status = OperationStatus.Rejected;
            operation.ApprovedBy = user;
            await context.SaveChangesAsync();
        }

        // ---------- Отчёт ----------

        public async Task<IEnumerable<ReportRow>> GetReportAsync(DateTime start, DateTime end, int departmentId)
        {
            var accounts = await context.BankAccounts.AsNoTracking()
                .Include(a => a.Department)
                .Where(a => departmentId == 0 || a.DepartmentId == departmentId)
                .OrderBy(a => a.DepartmentId).ThenBy(a => a.Name)
                .ToListAsync();
            var operations = await context.Operations.AsNoTracking()
                .Where(o => o.Status == OperationStatus.Done)
                .ToListAsync();

            var rows = new List<ReportRow>();
            foreach (var account in accounts)
            {
                var row = new ReportRow { Name = account.Label, Start = account.StartBalance };

                foreach (var o in operations)
                {
                    if (o.Date.Date < start.Date)
                    {
                        // Операция была до начала периода, она входит в начальный остаток
                        row.Start += ChangeOf(account, o);
                    }
                    else if (o.Date.Date <= end.Date)
                    {
                        if (o.Type == OperationType.Income && o.AccountId == account.Id) row.Income += o.Amount;
                        if (o.Type == OperationType.Expense && o.AccountId == account.Id) row.Expense += o.Amount;
                        if (o.Type == OperationType.Transfer && o.ToAccountId == account.Id) row.Received += o.Amount;
                        if (o.Type == OperationType.Transfer && o.AccountId == account.Id) row.Sent += o.Amount;
                    }
                }
                rows.Add(row);
            }
            return rows;
        }

        // ---------- Вспомогательные методы ----------

        // Насколько операция изменила остаток счёта
        private static decimal ChangeOf(BankAccount account, Operation o)
        {
            decimal change = 0;
            if (o.Type == OperationType.Income && o.AccountId == account.Id) change = o.Amount;
            if (o.Type == OperationType.Expense && o.AccountId == account.Id) change = -o.Amount;
            if (o.Type == OperationType.Transfer && o.AccountId == account.Id) change = -o.Amount;
            if (o.Type == OperationType.Transfer && o.ToAccountId == account.Id) change = o.Amount;
            return change;
        }

        // Остаток = начальный остаток + все проведённые операции
        private static decimal CountBalance(BankAccount account, List<Operation> operations)
        {
            decimal balance = account.StartBalance;
            foreach (var o in operations)
            {
                balance += ChangeOf(account, o);
            }
            return balance;
        }

        // Остаток счёта без одной операции (нужно, когда операцию редактируют)
        private async Task<decimal> GetBalanceAsync(BankAccount account, int skipOperationId)
        {
            var operations = await context.Operations.AsNoTracking()
                .Where(o => o.Status == OperationStatus.Done && o.Id != skipOperationId)
                .ToListAsync();
            return CountBalance(account, operations);
        }
    }
}
