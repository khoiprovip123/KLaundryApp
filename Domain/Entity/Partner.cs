using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Domain.Entity
{
    public class Partner : BaseEntity, ICompanyOwnedEntity
    {

       private readonly static Regex rx = new Regex(@"^(?:.*?)(\d{0,9})(?:\D*?)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex phoneDigitsRx = new Regex(@"\d+", RegexOptions.Compiled);

        public Partner()
        {
            Active = true;
        }

        public string Name 
        { 
            get => _name;
            set
            {
                _name = value;
                UpdateDisplayName();
            }
        }
        private string _name;
        
        public string Ref
        {
            get
            {
                return _ref;
            }
            set
            {
                _ref = value;
                UpdateDisplayName();
                ComputeSplitSequence();
            }
        }
        public string _NameGet
        {
            get
            {
                // Format: [mã]tên-3 số cuối
                var result = string.Empty;
                
                // Thêm mã (Ref) trong ngoặc vuông nếu có
                if (!string.IsNullOrEmpty(Ref))
                {
                    result = "[" + Ref + "]";
                }
                
                // Thêm tên (không có khoảng trắng sau ngoặc vuông)
                if (!string.IsNullOrEmpty(Name))
                {
                    result += Name;
                }
                
                // Thêm 3 số cuối số điện thoại nếu có
                var phoneLastThree = GetPhoneLastThreeDigits();
                if (!string.IsNullOrEmpty(phoneLastThree))
                {
                    result += "-" + phoneLastThree;
                }
                
                return result;
            }
        }
        
        private string GetPhoneLastThreeDigits()
        {
            // Nếu đã có PhoneLastThreeDigits thì dùng nó
            if (!string.IsNullOrEmpty(PhoneLastThreeDigits))
                return PhoneLastThreeDigits;

            // Nếu không có PhoneLastThreeDigits nhưng có Phone thì lấy 3 số cuối từ Phone
            return ExtractPhoneLastThreeDigits(Phone) ?? string.Empty;
        }

        /// <summary>
        /// Tách 3 số cuối từ chuỗi số điện thoại (dùng lại logic Regex hiện có).
        /// Trả về null nếu không có chữ số nào.
        /// </summary>
        public static string? ExtractPhoneLastThreeDigits(string? phone)
        {
            if (string.IsNullOrEmpty(phone))
                return null;

            var digitsOnly = phoneDigitsRx.Matches(phone);
            if (digitsOnly.Count == 0)
                return null;

            var lastMatch = digitsOnly[digitsOnly.Count - 1].Value;
            return lastMatch.Length >= 3
                ? lastMatch.Substring(lastMatch.Length - 3)
                : lastMatch;
        }
        public string DisplayName { get; set; }
        private string _ref;
        public string SequencePrefix { get; set; }
        public int? SequenceNumber { get; set; }
        
        private void UpdateDisplayName()
        {
            DisplayName = _NameGet;
        }

        public string NameNoSign { get; set; }
        public bool IsCustomer { get; set; }
        public bool IsCompany { get; set; }
        public string Phone 
        { 
            get => _phone;
            set
            {
                _phone = value;
                UpdateDisplayName();
            }
        }
        private string _phone;
        
        public string? PhoneLastThreeDigits 
        { 
            get => _phoneLastThreeDigits;
            set
            {
                _phoneLastThreeDigits = value;
                UpdateDisplayName();
            }
        }
        private string? _phoneLastThreeDigits;
        public string? Notes { get; set; }

        /// <summary>Ngày sinh (tùy chọn) — dùng cho khuyến mãi sinh nhật.</summary>
        public DateTime? DateOfBirth { get; set; }
        public string? Address { get; set; }
        public string? CityCode { get; set; }
        public string? CityName { get; set; }
        public string? DistrictCode { get; set; }
        public string? DistrictName { get; set; }
        public string? WardCode { get; set; }
        public string? WardName { get; set; }
        public bool Active { get; set; }
        public ICollection<Order> Orders { get; set; } = new List<Order>();
        public Guid? CompanyId { get; set; }
        public Company? Company { get; set; }
        public string? UserId { get; set; }
        public ApplicationUser? User { get; set; }

        /// <summary>
        /// Cập nhật thông tin liên hệ. Name/Phone gán qua custom setter để giữ normalize/DisplayName.
        /// PhoneLastThreeDigits ưu tiên giá trị truyền vào, nếu trống thì tự tách từ Phone.
        /// </summary>
        public void UpdateContactInfo(
            string? name,
            string? phone,
            string? phoneLastThreeDigits,
            string? notes,
            string? address,
            string? cityCode,
            string? cityName,
            string? districtCode,
            string? districtName,
            string? wardCode,
            string? wardName,
            DateTime? dateOfBirth = null)
        {
            Name = name ?? string.Empty;
            Phone = phone ?? string.Empty;

            PhoneLastThreeDigits = !string.IsNullOrEmpty(phoneLastThreeDigits)
                ? phoneLastThreeDigits
                : ExtractPhoneLastThreeDigits(phone) ?? phoneLastThreeDigits;

            Notes = notes;
            Address = address;
            CityCode = cityCode;
            CityName = cityName;
            DistrictCode = districtCode;
            DistrictName = districtName;
            WardCode = wardCode;
            WardName = wardName;
            if (dateOfBirth.HasValue)
                DateOfBirth = dateOfBirth;
        }

        public void SetActive(bool active) => Active = active;

        public void Deactivate() => Active = false;


        public void ComputeSplitSequence()
        {
            if (string.IsNullOrEmpty(Ref) || Ref == "/")
                return;

            var match = rx.Match(Ref);
            if (match.Success)
            {
                try
                {
                    SequencePrefix = Ref.Substring(0, match.Groups[1].Index);
                    SequenceNumber = Convert.ToInt32(match.Groups[1].Value);
                }
                catch
                {
                }
            }
        }
    }
}
