namespace Infrastucture.Interfaces
{
    /// <summary>
    /// UoW = transaction wrapper: [Uow] filter mở transaction đầu request,
    /// service/repository vẫn SaveChanges bình thường (chạy trong transaction),
    /// action thành công → commit, lỗi/4xx → rollback toàn bộ.
    /// </summary>
    public interface IUnitOfWork
    {
        Task BeginTransactionAsync();
        Task CommitAsync();
        Task RollbackAsync();
    }
}
