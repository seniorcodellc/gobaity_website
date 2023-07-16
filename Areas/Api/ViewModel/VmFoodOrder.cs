using System;
using System.Collections.Generic;

namespace YallaBaity.Areas.Api.ViewModel
{
    public class VmFoodOrder
    {
        public int ID { get; set; }
        public int ClientId { get; set; }
        public string ClientName { get; set; }
        public string ClientAddress { get; set; }
        public string ClientAddressLink { get; set; }
        public decimal NetTotal { get; set; }
        public decimal DeliveryCost { get; set; }
        public decimal Total { get; set; }
        public int? StatusId { get; set; }
        public string StatusName { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime? DeliveryTime { get; set; }
        public string RejectReason { get; set; }
        public bool? IsConfirmed { get; set; }
        public int ProviderId { get; set; }
        public string ProviderName { get; set; }
        public VmUserAddress UserAddress { get; set; }
        public List<VmOrderDetails> OrderDetails { get; set; }

    }

    public class VmFoodOrderWithDetails
    {
        public int OrderId { get; set; }
        public string OrderDateTime { get; set; }
        public int FoodsSizesId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; }
        public int FoodId { get; set; }
        public string FoodName { get; set; }
        public string CookName { get; set; }
        public int CookId { get; set; }
        public int? PreparationTime { get; set; }
        public decimal Rate { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public string ImagePath { get; set; }
        public string SizeName { get; set; }
        public string Date { get; set; }
        public bool IsAdvertisment { get; set; }
        public string RejectReason { get; set; }
        public bool? IsConfirmed { get; set; }
    }
    public  class VmUserAddress
    {
        public int UsersAddressId { get; set; }
        public string Address { get; set; }
        public int ApartmentNo { get; set; }
        public int BuildingNo { get; set; }
        public string Street { get; set; }
        public int Floor { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
    }
    public class VmGroupedFoodOrderWithDetails
    {
        public string ShortDate { get; set; }
        public List<VmFoodOrderWithDetails> Items { get; set; }
    }

    public class VmDriverOrder
    {
        public int DriverId { get; set; }
        public string DriverName { get; set; }
        public string DriverPhone { get; set; }
        public int VehicleId { get; set; }
        public string VehicleModel { get; set; }
        public string VehicleColor { get; set; }
        public string VehicleNumber { get; set; }
        public int OrderID { get; set; }
        public decimal OrderTotal { get; set; }
        public decimal OrderNetTotal { get; set; }
        public decimal OrderDeliveryCost { get; set; }
        public int? OrderStatusId { get; set; }
        public string OrderStatusName { get; set; }
        public string OrderDate { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; }
        public string UserPhone { get; set; }
        public string UserAddress { get; set; }
        public string UserAddressLink { get; set; }
        public double UserAddressLat { get; set; }
        public double UserAddressLong { get; set; }
        public int ProviderId { get; set; }
        public string ProviderName { get; set; }
        public string ProviderPhone { get; set; }

    }
}
