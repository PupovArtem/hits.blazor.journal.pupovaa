namespace JournalServer.Data.Interfaces
{
    public interface IDataService
    {
        // Отделы
        Task<IEnumerable<Department>> GetDepartmentsAsync();
        Task<Department> GetDepartmentAsync(int id);
        Task SaveDepartmentAsync(Department department);
        Task DeleteDepartmentAsync(int id);

        // Счета
        Task<IEnumerable<BankAccount>> GetAccountsAsync();
        Task<BankAccount> GetAccountAsync(int id);
        Task SaveAccountAsync(BankAccount account);
        Task DeleteAccountAsync(int id);

        // Операции
        Task<IEnumerable<Operation>> GetOperationsAsync();
        Task<Operation> GetOperationAsync(int id);
        Task SaveOperationAsync(Operation operation, string user);
        Task DeleteOperationAsync(int id);

        // Согласование переводов
        Task ApproveAsync(int id, string user);
        Task RejectAsync(int id, string user);

        // Отчёт
        Task<IEnumerable<ReportRow>> GetReportAsync(DateTime start, DateTime end, int departmentId);
    }
}
