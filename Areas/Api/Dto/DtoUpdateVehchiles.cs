using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using YallaBaity.Resources;

namespace YallaBaity.Areas.Api.Dto
{
    public class DtoUpdateVehchiles
    {
        public string VehicleModel { get; set; }
        public string VehicleColor { get; set; }
        public string VehicleNumber { get; set; }
        public List<IFormFile> VehicleLicenses { get; set; } = default;
        public List<IFormFile> DriverLicenses { get; set; } = default;
    }
}
