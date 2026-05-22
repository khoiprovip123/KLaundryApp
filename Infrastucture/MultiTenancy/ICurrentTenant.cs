namespace Infrastucture.MultiTenancy
{
    /// <summary>
    /// Cung cấp thông tin tenant hiện tại trong scope của request.
    /// </summary>
    public interface ICurrentTenant
    {
        /// <summary>Định danh tenant (VD: "nhakhoa"). Null nếu chưa resolve.</summary>
        string? Id { get; }

        /// <summary>Tên hiển thị của tenant.</summary>
        string? Name { get; }

        /// <summary>Connection string đến database riêng của tenant.</summary>
        string? ConnectionString { get; }

        /// <summary>True nếu tenant đã được resolve thành công từ request.</summary>
        bool IsResolved { get; }
    }
}
