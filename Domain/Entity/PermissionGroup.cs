using System;
using System.Collections.Generic;
using System.Linq;

namespace Domain.Entity
{
    public class PermissionGroup : BaseEntity, ICompanyOwnedEntity
    {
        /// <summary>
        /// Tên nhóm quyền
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Mô tả nhóm quyền
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// ID cửa hàng (null nếu là nhóm quyền hệ thống)
        /// </summary>
        public Guid? CompanyId { get; set; }

        /// <summary>
        /// Cửa hàng sở hữu nhóm quyền
        /// </summary>
        public Company Company { get; set; }

        /// <summary>
        /// Danh sách mã quyền (permission codes)
        /// </summary>
        public PermissionList Permissions { get; set; } = new PermissionList(); // JSON array of permission codes

        /// <summary>
        /// Danh sách nhân viên trong nhóm quyền
        /// </summary>
        public ICollection<EmployeePermissionGroup> EmployeePermissionGroups { get; set; } = new List<EmployeePermissionGroup>();

        /// <summary>
        /// Trạng thái hoạt động
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// Cập nhật thông tin nhóm quyền
        /// </summary>
        public void UpdateDetails(string name, string description, IEnumerable<string> permissions, bool active)
        {
            Name = name;
            Description = description;
            Permissions ??= new PermissionList();
            Permissions.Items = permissions?.ToList() ?? new List<string>();
            Active = active;
        }
    }
}

