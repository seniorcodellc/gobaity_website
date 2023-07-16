using System;

namespace YallaBaity.Areas.Api.ViewModel
{
    public class VmDriver
    {
        public int DriverId { get; set; }
        public string DriverName { get; set; }
        public string Password { get; set; }
        public string Phone { get; set; }
        public decimal? Age { get; set; }
        public bool? Gender { get; set; }
        public string NationalIdcard1 { get; set; }
        public string NationalIdcard2 { get; set; }
        public bool IsActive { get; set; }
        public bool IsDelete { get; set; }
        public DateTime? CreationDate { get; set; }
        public bool IsPending { get; set; }
        public int? Otpcode { get; set; }
        public int? OtpnumberOfTimesSent { get; set; }
        public DateTime? OtpdateOfLastSent { get; set; }
        public string Image { get; set; }
    }
}
