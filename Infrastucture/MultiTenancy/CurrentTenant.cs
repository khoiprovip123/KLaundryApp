namespace Infrastucture.MultiTenancy
{
    /// <summary>
    /// Scoped implementation của ICurrentTenant.
    /// TenantMiddleware sẽ gọi Set() để khởi tạo thông tin tenant cho request hiện tại.
    /// </summary>
    public class CurrentTenant : ICurrentTenant
    {
        public string? Id { get; private set; }
        public string? Name { get; private set; }
        public string? ConnectionString { get; private set; }
        public bool IsResolved => Id is not null;

        /// <summary>
        /// Chỉ được gọi bởi TenantMiddleware trong cùng assembly Infrastructure.
        /// </summary>
        internal void Set(TenantEntity tenant)
        {
            Id = tenant.Id;
            Name = tenant.Name;
            ConnectionString = tenant.ConnectionString;
        }
    }
}
