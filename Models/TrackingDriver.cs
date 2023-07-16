using System;
using System.Collections.Generic;

#nullable disable

namespace YallaBaity.Models
{
    public partial class TrackingDriver
    {
        public int Id { get; set; }
        public int? DriverId { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public int? UserId { get; set; }
        public int? OrderId { get; set; }

        public virtual Driver Driver { get; set; }
        public virtual FoodOrder Order { get; set; }
    }
}
