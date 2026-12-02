using Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace Domain.Entity
{
    public class ApplicationUser : IdentityUser, IEntity<string>
    {
        public ApplicationUser()
        {
            Active = true;
        }
        public Guid? CompanyId { get; set; }
        public Company Company { get; set; }
        public Guid? PartnerId { get; set; }
        public Partner Partner { get; set; }
        public bool IsUserRoot { get; set; } // Chủ cửa hàng (Owner) - có toàn quyền trong cửa hàng của mình
        public bool Active { get; set; }
		public bool IsSuperAdmin { get; set; } = false;

        /// <summary>
        /// Cập nhật thông tin hồ sơ nhân viên
        /// </summary>
        public void UpdateProfile(string email, string phoneNumber, bool active)
        {
            Email = email;
            PhoneNumber = phoneNumber;
            Active = active;
        }
    }
}
