using System;
using System.Collections.Generic;

#nullable disable

namespace YallaBaity.Models
{
    public partial class Vehchile
    {
        public int VehicleId { get; set; }
        public int DriverId { get; set; }
        public string VehicleModel { get; set; }
        public string VehicleColor { get; set; }
        public string VehicleNumber { get; set; }
        public string VehicleLicenses1 { get; set; }
        public string VehicleLicenses2 { get; set; }
        public string VehicleLicenses3 { get; set; }
        public string VehicleLicenses4 { get; set; }
        public string DriverLicenses1 { get; set; }
        public string DriverLicenses2 { get; set; }
        public string DriverLicenses3 { get; set; }
        public string DriverLicenses4 { get; set; }

        public virtual Driver Driver { get; set; }
    }
}
