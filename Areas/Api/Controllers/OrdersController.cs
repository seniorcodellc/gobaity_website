using AutoMapper;
using AutoMapper.Configuration.Conventions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.SignalR;
using Microsoft.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Security.Policy;
using System.Threading.Tasks;
using YallaBaity.Areas.Api.Dto;
using YallaBaity.Areas.Api.Repository;
using YallaBaity.Areas.Api.Services;
using YallaBaity.Areas.Api.ViewModel;
using YallaBaity.Models;
using YallaBaity.Resources;
using YallaBaity.SignalrHubs;

namespace YallaBaity.Areas.Api.Controllers
{
    [Route("api")]
    [ApiController]
    public class OrdersController : Controller
    {
        IUnitOfWork _unitOfWork;
        IMapper _mapper;
        private readonly IHubContext<ProviderHubs> _hub;
        public OrdersController(IUnitOfWork unitOfWork, IMapper mapper, IHubContext<ProviderHubs> hub)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _hub = hub;
        }

        [HttpPost("{userId}/[controller]")]
        public IActionResult POST(int userId, DtoFoodOrder model)
        {
            try
            {
                if (_unitOfWork.Baskets.Count(x => x.UserId == userId) > 0)
                {
                    var total = _unitOfWork.VwBaskets.GetAll(x => x.UserId == userId).Sum(x => x.Quantity * x.Price);
                    var foodOrder = new FoodOrder()
                    {
                        OrderDate = DateTime.Now,
                        UserId = userId,
                        UsersAddressId = model.UsersAddressId,
                        PaymentMethodsId = model.PaymentMethodsId,
                        DeliveryTime = DateTime.ParseExact(model.DeliveryTime, "dd-MM-yyyy HH:mm", CultureInfo.InvariantCulture),
                        ProviderId = model.Provider_Id,
                        IsSchedule = true,
                        Total = Math.Round(total, 2),
                        NetTotal = Math.Round(total, 2),
                        DeliveryCost = 0,
                        OrderStatusId = 1,
                        IsConfirmed=false,
                        OrderCode = string.Format("{0:00000}",
                        _unitOfWork.FoodOrders.NewId(x => x.OrderId)),
                    };
                    _unitOfWork.FoodOrders.Add(foodOrder);
                    _unitOfWork.Save();
                    #region Fire Hub
                    var providerNewOrdersCount = _unitOfWork.FoodOrders.GetAll(c => c.ProviderId == foodOrder.ProviderId && c.OrderStatusId != 5).Count();
                    var PendingOrdersCount = _unitOfWork.FoodOrders.GetAll(c => c.ProviderId == foodOrder.ProviderId && c.OrderStatusId == 1).Count();
                    var PreparingOrdersCount = _unitOfWork.FoodOrders.GetAll(c => c.ProviderId == foodOrder.ProviderId && c.OrderStatusId == 2).Count();
                    var PreparedOrdersCount = _unitOfWork.FoodOrders.GetAll(c => c.ProviderId == foodOrder.ProviderId && c.OrderStatusId == 3).Count();
                    var DeliveringOrdersCount = _unitOfWork.FoodOrders.GetAll(c => c.ProviderId == foodOrder.ProviderId && c.OrderStatusId == 4).Count();
                    var DeliveredOrdersCount = _unitOfWork.FoodOrders.GetAll(c => c.ProviderId == foodOrder.ProviderId && c.OrderStatusId == 5).Count();
                    var addedOrder = _unitOfWork.FoodOrders.GetAll(c => c.OrderId == foodOrder.OrderId)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.Food).ThenInclude(s => s.UserRatings)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.Food).ThenInclude(s => s.FoodsImages)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.OrderSizes).ThenInclude(s => s.FoodsSizes).ThenInclude(s => s.Size)
                    .Include(s => s.OrderStatus)
                    .Include(s => s.UsersAddress)
                    .Include(s => s.User).FirstOrDefault();
                    List<VmFoodOrderWithDetails> myFoodOrder = new List<VmFoodOrderWithDetails>();
                    string dateStr = Extension.get_reminder_date(addedOrder.OrderDate);

                    foreach (var item1 in addedOrder.OrderDetails.OrderByDescending(c => c.OrderDetailsId))
                    {
                        foreach (var item2 in item1.OrderSizes.OrderByDescending(c => c.OrderSizesId))
                        {
                            var chef = _unitOfWork.Users.GetElement(item1.Food.UserId);
                            myFoodOrder.Add(new VmFoodOrderWithDetails()
                            {
                                OrderId = addedOrder.OrderId,
                                OrderDateTime = addedOrder.OrderDate.ToString("dd-MM-yyyy HH:mm"),
                                FoodsSizesId = item2.FoodsSizesId,
                                UserId = addedOrder.UserId,
                                UserName = addedOrder.User.UserName,
                                FoodId = item1.FoodId,
                                FoodName = item1.Food.FoodName,
                                CookName = chef != null ? chef.UserName : "",
                                CookId = item1.Food.UserId,
                                PreparationTime = item1.Food.PreparationTime,
                                Rate = item1.Food.UserRatings.Count() > 0 ? Math.Round((decimal)item1.Food.UserRatings.Sum(c => c.Rating) / (decimal)item1.Food.UserRatings.Count(), 2) : 0,
                                Quantity = item2.Quantity,
                                Price = item2.FoodsSizes.Price,
                                ImagePath = item1.Food.FoodsImages.Count() > 0 ? item1.Food.FoodsImages.FirstOrDefault().ImagePath : "",
                                SizeName = item2.FoodsSizes.Size.SizeEname,
                                IsAdvertisment = item1.Food.IsAdvertisment,
                                Date = dateStr
                            });
                        }
                    }
                    _hub.Clients.All.SendAsync("orderCountNew", new OrderCounter { ProviderId = (int)foodOrder.ProviderId, Count = providerNewOrdersCount });
                    _hub.Clients.All.SendAsync("AlertProvider", new OrderCreation
                    {
                        ProviderId = (int)foodOrder.ProviderId,
                        OrdersCount = providerNewOrdersCount,
                        PendingCount = PendingOrdersCount,
                        PreparingCount = PreparingOrdersCount,
                        PreparedCount = PreparedOrdersCount,
                        DeliveringCount = DeliveringOrdersCount,
                        DeliveredCount = DeliveredOrdersCount,
                        OrderId = foodOrder.OrderId,
                        OrderDetails = myFoodOrder,
                        IsConfirmed = addedOrder.IsConfirmed,
                        RejectReason = addedOrder.RejectReason
                    });
                    #endregion
                    return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = model });
                }
                else
                {
                    return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbThereAreNoFoodsInTheBasket, Data = new { } });
                }
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }

        [HttpPut("[controller]/[action]/{orderId}")]
        public IActionResult Update(DtoFoodOrder model, int orderId)
        {
            try
            {
                FoodOrder foodOrder = _unitOfWork.FoodOrders.Find(x => x.OrderId == orderId);
                foodOrder.PaymentMethodsId = model.PaymentMethodsId;
                foodOrder.DeliveryTime = DateTime.ParseExact(model.DeliveryTime, "dd-MM-yyyy HH:mm", CultureInfo.InvariantCulture);
                foodOrder.UsersAddressId = model.UsersAddressId;
                foodOrder.IsSchedule = true;
                foodOrder.ProviderId = model.Provider_Id;

                _unitOfWork.FoodOrders.Update(foodOrder);
                _unitOfWork.Save();

                #region Fire Hub
                var providerNewOrdersCount = _unitOfWork.FoodOrders.GetAll(c => c.ProviderId == foodOrder.ProviderId && c.OrderStatusId != 5).Count();
                var addedOrder = _unitOfWork.FoodOrders.GetAll(c => c.OrderId == foodOrder.OrderId)
                .Include(s => s.OrderDetails).ThenInclude(s => s.Food).ThenInclude(s => s.UserRatings)
                .Include(s => s.OrderDetails).ThenInclude(s => s.Food).ThenInclude(s => s.FoodsImages)
                .Include(s => s.OrderDetails).ThenInclude(s => s.OrderSizes).ThenInclude(s => s.FoodsSizes).ThenInclude(s => s.Size)
                .Include(s => s.OrderStatus)
                .Include(s => s.UsersAddress)
                .Include(s => s.User).FirstOrDefault();
                List<VmFoodOrderWithDetails> myFoodOrder = new List<VmFoodOrderWithDetails>();
                string dateStr = Extension.get_reminder_date(addedOrder.OrderDate);

                foreach (var item1 in addedOrder.OrderDetails.OrderByDescending(c => c.OrderDetailsId))
                {
                    foreach (var item2 in item1.OrderSizes.OrderByDescending(c => c.OrderSizesId))
                    {
                        var chef = _unitOfWork.Users.GetElement(item1.Food.UserId);
                        myFoodOrder.Add(new VmFoodOrderWithDetails()
                        {
                            OrderId = addedOrder.OrderId,
                            OrderDateTime = addedOrder.OrderDate.ToString("dd-MM-yyyy HH:mm"),
                            FoodsSizesId = item2.FoodsSizesId,
                            UserId = addedOrder.UserId,
                            UserName = addedOrder.User.UserName,
                            FoodId = item1.FoodId,
                            FoodName = item1.Food.FoodName,
                            CookName = chef != null ? chef.UserName : "",
                            CookId = item1.Food.UserId,
                            PreparationTime = item1.Food.PreparationTime,
                            Rate = item1.Food.UserRatings.Count() > 0 ? Math.Round((decimal)item1.Food.UserRatings.Sum(c => c.Rating) / (decimal)item1.Food.UserRatings.Count(), 2) : 0,
                            Quantity = item2.Quantity,
                            Price = item2.FoodsSizes.Price,
                            ImagePath = item1.Food.FoodsImages.Count() > 0 ? item1.Food.FoodsImages.FirstOrDefault().ImagePath : "",
                            SizeName = item2.FoodsSizes.Size.SizeEname,
                            IsAdvertisment = item1.Food.IsAdvertisment,
                            Date = dateStr
                        });
                    }
                }
                _hub.Clients.All.SendAsync("AlertProvider", new OrderCreation { ProviderId = (int)foodOrder.ProviderId, OrdersCount = providerNewOrdersCount, OrderId = foodOrder.OrderId, OrderDetails = myFoodOrder });
                #endregion

                var result = new FoodOrder()
                {
                    OrderId = foodOrder.OrderId,
                    OrderCode = foodOrder.OrderCode,
                    OrderDate = foodOrder.OrderDate,
                    DriverId = foodOrder.DriverId,
                    UserId = foodOrder.UserId,
                    IsSchedule = foodOrder.IsSchedule,
                    DeliveryTime = foodOrder.DeliveryTime,
                    DeliveryCost = foodOrder.DeliveryCost,
                    Total = foodOrder.Total,
                    NetTotal = foodOrder.NetTotal,
                    OrderStatusId = foodOrder.OrderStatusId,
                    UsersAddressId = foodOrder.UsersAddressId,
                    PaymentMethodsId = foodOrder.PaymentMethodsId,
                    IsDeleted = foodOrder.IsDeleted,
                    ProviderId = foodOrder.ProviderId,
                    IsPending = foodOrder.IsPending,
                    Driver = null,
                    OrderStatus = null,
                    PaymentMethods = null,
                    Provider = null,
                    User = null,
                    UsersAddress = null,
                    DriverWalletHistories = new List<DriverWalletHistory>(),
                    OrderDetails = new List<OrderDetail>(),
                    WalletHistories = new List<WalletHistory>()
                };
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = result });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }

        [HttpDelete("[controller]/{id}")]
        public IActionResult Delete(int id)
        {
            try
            {
                var getlistdetails = _unitOfWork.OrderDetails.GetAll(x => x.OrderId == id);
                //if (grtlistdetails == null)
                //{

                //}
                foreach (var i in getlistdetails)
                {
                    var getlistsize = _unitOfWork.ordersize.GetAll(x => x.OrderDetailsId == i.OrderDetailsId);
                    _unitOfWork.ordersize.RemoveRange(getlistsize);
                }
                _unitOfWork.Save();
                // _unitOfWork.ordersize.RemoveRange(grtlistdetails);
                _unitOfWork.OrderDetails.RemoveRange(_unitOfWork.OrderDetails.GetAll(x => x.OrderId == id));
                _unitOfWork.OrderDetails.Save();

                _unitOfWork.FoodOrders.Remove(id);
                _unitOfWork.Save();
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = new { } });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }

        [HttpGet("{userId}/[controller]/{id}")]
        public IActionResult GET(int id)
        {
            try
            {
                var orderDetails = _unitOfWork.VwOrderDetails.GetAll(x => x.OrderId == id).OrderByDescending(c => c.OrderDetailsId).ToList();
                var order = _unitOfWork.VwFoodOrders.Find(x => x.OrderId == id);
                string lang = CultureInfo.CurrentCulture.Name;

                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = new
                    {
                        Order = _mapper.Map<DtoVwFoodOrder>(order, opt => { opt.Items["culture"] = lang; }),
                        OrderDetails = _mapper.Map<List<DtoOrderDetail>>(orderDetails, opt => { opt.Items["culture"] = lang; }),
                    }
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }

        [HttpGet("{userId}/[controller]")]
        public IActionResult GetByUser(int userId, [FromQuery] DtoSearch dtoSearch)
        {
            try
            {
                var orders = _unitOfWork.VwOrderDetails.GetAll(x => x.UserId == userId).Skip(dtoSearch.page * dtoSearch.size).Take(dtoSearch.size).OrderByDescending(c => c.OrderDetailsId).ToList();
                string lang = CultureInfo.CurrentCulture.Name;

                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = _mapper.Map<List<DtoOrderDetail>>(orders, opt => { opt.Items["culture"] = lang; })
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        [HttpGet]
        [Route("[controller]/[Action]")]
        public IActionResult FilterOrders(int? userId = 0, int? providerId = 0, int? statusId = 0, int? page = 0, int? size = 30, bool? IsConfirmed = null)
        {
            try
            {
                List<FoodOrder> foodOrders;
                if (IsConfirmed == null)
                {

                    foodOrders = _unitOfWork.FoodOrders.GetAll(c => (userId != 0 ? c.UserId == userId : 1 == 1)
               && (providerId != 0 ? c.ProviderId == providerId : 1 == 1)
               && (statusId != 0 ? c.OrderStatusId == statusId : 1 == 1))
                   .Include(s => s.OrderDetails).ThenInclude(s => s.Food)
                   .Include(s => s.OrderDetails).ThenInclude(s => s.Food).ThenInclude(s => s.FoodsImages)
                   .Include(s => s.OrderDetails).ThenInclude(s => s.OrderSizes).ThenInclude(s => s.FoodsSizes).ThenInclude(s => s.Food)
                   .Include(s => s.OrderDetails).ThenInclude(s => s.OrderSizes).ThenInclude(s => s.FoodsSizes).ThenInclude(s => s.Size)
                   .Include(s => s.OrderStatus)
                   .Include(s => s.UsersAddress)
                   .Include(s => s.User)
                   .OrderByDescending(c => c.OrderDate).Skip(((int)page) * (int)size).Take((int)size).ToList();
                }
                else
                {
                    foodOrders = _unitOfWork.FoodOrders.GetAll(c => (userId != 0 ? c.UserId == userId : 1 == 1)
               && (providerId != 0 ? c.ProviderId == providerId : 1 == 1)
               && (statusId != 0 ? c.OrderStatusId == statusId : 1 == 1) && (c.IsConfirmed == IsConfirmed))
                   .Include(s => s.OrderDetails).ThenInclude(s => s.Food)
                   .Include(s => s.OrderDetails).ThenInclude(s => s.Food).ThenInclude(s => s.FoodsImages)
                   .Include(s => s.OrderDetails).ThenInclude(s => s.OrderSizes).ThenInclude(s => s.FoodsSizes).ThenInclude(s => s.Food)
                   .Include(s => s.OrderDetails).ThenInclude(s => s.OrderSizes).ThenInclude(s => s.FoodsSizes).ThenInclude(s => s.Size)
                   .Include(s => s.OrderStatus)
                   .Include(s => s.UsersAddress)
                   .Include(s => s.User)
                   .OrderByDescending(c => c.OrderDate).Skip(((int)page) * (int)size).Take((int)size).ToList();

                }
                List<VmFoodOrder> myFoodOrders = new List<VmFoodOrder>();
                VmFoodOrder myFoodOrder = new VmFoodOrder();
                foreach (var item in foodOrders)
                {
                    var chef = _unitOfWork.Users.GetElement(item.ProviderId);

                    myFoodOrder = new VmFoodOrder()
                    {
                        ID = item.OrderId,
                        ClientId = item.UserId,
                        ClientName = item.User.UserName,
                        ClientAddress = item.UsersAddress.Address,
                        ClientAddressLink = "http://www.google.com/maps/place/" + item.UsersAddress.Latitude + "," + item.UsersAddress.Longitude,
                        DeliveryCost = item.DeliveryCost,
                        NetTotal = item.NetTotal,
                        Total = item.Total,
                        StatusId = item.OrderStatusId,
                        StatusName = item.OrderStatus.OrderStatusEname,
                        OrderDate = item.OrderDate,
                        DeliveryTime = item.DeliveryTime,
                        IsConfirmed = item.IsConfirmed,
                        RejectReason = item.RejectReason,
                        ProviderId = item.ProviderId,
                        ProviderName = chef != null ? chef.UserName : "",
                        OrderDetails = new List<VmOrderDetails>(),
                        UserAddress = new VmUserAddress()
                        {
                            UsersAddressId = item.UsersAddress.UsersAddressId,
                            Latitude = item.UsersAddress.Latitude,
                            Longitude = item.UsersAddress.Longitude,
                            ApartmentNo = item.UsersAddress.ApartmentNo,
                            BuildingNo = item.UsersAddress.BuildingNo,
                            Floor = item.UsersAddress.Floor,
                            Street = item.UsersAddress.Street,
                            Address = item.UsersAddress.Address
                        }
                    };


                    foreach (var item1 in item.OrderDetails.OrderByDescending(c => c.OrderDetailsId))
                    {
                        var foodImage = item1.Food.FoodsImages.FirstOrDefault();
                        //var chef = _unitOfWork.Users.GetElement(item1.Food.UserId);
                        var orderDetail = new VmOrderDetails()
                        {
                            ID = item1.OrderDetailsId,
                            FoodId = item1.FoodId,
                            FoodName = item1.Food.FoodName,
                            Quantity = item1.OrderSizes.Sum(c => c.Quantity),
                            ProviderId = item1.Food.UserId,
                            // ProviderName = chef != null ? chef.UserName : "",//_unitOfWork.Users.GetElement(item1.Food.UserId).UserName,
                            ImagePath = foodImage != null ? foodImage.ImagePath : "",
                            IsAdvertisment = item1.Food.IsAdvertisment,
                            OrderDetailSizes = new List<VmOrderDetailSizes>()
                        };
                        foreach (var item2 in item1.OrderSizes.OrderByDescending(c => c.OrderSizesId))
                        {
                            orderDetail.OrderDetailSizes.Add(new VmOrderDetailSizes()
                            {
                                ID = item2.OrderSizesId,
                                Quantity = item2.Quantity,
                                SizeName = item2.FoodsSizes.Size.SizeEname,
                                SizeId = item2.FoodsSizes.SizeId,
                                Price = item2.FoodsSizes.Price
                            });
                        }
                        myFoodOrder.OrderDetails.Add(orderDetail);
                    }

                    myFoodOrders.Add(myFoodOrder);
                }
                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = myFoodOrders
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }


        [HttpGet]
        [Route("[controller]/[Action]")]
        public IActionResult FilterOrdersNew(int? userId = 0, int? providerId = 0, int? statusId = 0, int? page = 0, int? size = 30)
        {
            try
            {
                var foodOrders = _unitOfWork.FoodOrders.GetAll(c => (userId != 0 ? c.UserId == userId : 1 == 1)
                && (providerId != 0 ? c.ProviderId == providerId : 1 == 1)
                && (statusId != 0 ? c.OrderStatusId == statusId : 1 == 1))
                    .Include(s => s.OrderDetails).ThenInclude(s => s.Food).ThenInclude(s => s.UserRatings)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.Food).ThenInclude(s => s.FoodsImages)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.OrderSizes).ThenInclude(s => s.FoodsSizes).ThenInclude(s => s.Size)
                    .Include(s => s.OrderStatus)
                    .Include(s => s.UsersAddress)
                    .Include(s => s.User)
                    .OrderByDescending(c => c.OrderDate).Skip(((int)page) * (int)size).Take((int)size).ToList();
                List<VmFoodOrderWithDetails> myFoodOrders = new List<VmFoodOrderWithDetails>();
                decimal delivery = 0;
                foreach (var item in foodOrders)
                {
                    delivery += item.DeliveryCost;
                    string dateStr = Extension.get_reminder_date(item.OrderDate);

                    foreach (var item1 in item.OrderDetails.OrderByDescending(c => c.OrderDetailsId))
                    {
                        foreach (var item2 in item1.OrderSizes.OrderByDescending(c => c.OrderSizesId))
                        {
                            var chef = _unitOfWork.Users.GetElement(item1.Food.UserId);
                            myFoodOrders.Add(new VmFoodOrderWithDetails()
                            {
                                OrderId = item.OrderId,
                                OrderDateTime = item.OrderDate.ToString("dd-MM-yyyy HH:mm"),
                                FoodsSizesId = item2.FoodsSizesId,
                                UserId = item.UserId,
                                UserName = item.User.UserName,
                                FoodId = item1.FoodId,
                                FoodName = item1.Food.FoodName,
                                CookName = chef != null ? chef.UserName : "",
                                CookId = item1.Food.UserId,
                                PreparationTime = item1.Food.PreparationTime,
                                Rate = item1.Food.UserRatings.Count() > 0 ? Math.Round((decimal)item1.Food.UserRatings.Sum(c => c.Rating) / (decimal)item1.Food.UserRatings.Count(), 2) : 0,
                                Quantity = item2.Quantity,
                                Price = item2.FoodsSizes.Price,
                                ImagePath = item1.Food.FoodsImages.Count() > 0 ? item1.Food.FoodsImages.FirstOrDefault().ImagePath : "",
                                SizeName = item2.FoodsSizes.Size.SizeEname,
                                IsAdvertisment = item1.Food.IsAdvertisment,
                                Date = dateStr,
                                RejectReason = item.RejectReason,
                                IsConfirmed = item.IsConfirmed,
                            });
                        }
                    }
                }
                //.DistinctBy(c => c)
                var groups = myFoodOrders.Select(c => c.Date).ToList();
                var groupedItems = new List<VmGroupedFoodOrderWithDetails>();
                foreach (var item in groups)
                {
                    if (groupedItems.Where(c => c.ShortDate == item).Count() == 0)
                    {
                        groupedItems.Add(new VmGroupedFoodOrderWithDetails
                        {
                            ShortDate = item,
                            Items = myFoodOrders.Where(c => c.Date == item).ToList()
                        });
                    }
                }
                var total = myFoodOrders.Sum(c => c.Price * c.Quantity);

                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    //Data =new 
                    //{
                    //    Total = Math.Round(total, 2),
                    //    Delivery = delivery,
                    //    Net = Math.Round(total, 2),
                    //    Items = groupedItems
                    //} 
                    Data = groupedItems
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }

        [HttpGet]
        [Route("[controller]/[Action]")]
        public IActionResult CountOrders(int? userId = 0, int? providerId = 0)
        {
            try
            {
                var foodOrders = _unitOfWork.FoodOrders.GetAll(c => (userId != 0 ? c.UserId == userId : 1 == 1)
                && (providerId != 0 ? c.ProviderId == providerId : 1 == 1));
                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = new VmOrderStatusTotal
                    {
                        Pending = foodOrders.Where(c => c.OrderStatusId == 1).Count(),
                        Preparing = foodOrders.Where(c => c.OrderStatusId == 2).Count(),
                        Prepared = foodOrders.Where(c => c.OrderStatusId == 3).Count(),
                        Delivering = foodOrders.Where(c => c.OrderStatusId == 4).Count(),
                        Delivered = foodOrders.Where(c => c.OrderStatusId == 5).Count()
                    }
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }

        [HttpGet("[controller]/{ProviderID}")]
        public IActionResult GetOrdersByProvider(int ProviderID, [FromQuery] DtoSearch dtoSearch)
        {
            try
            {
                var orders = _unitOfWork.VwOrderDetails.GetAll(x => x.ProviderId == ProviderID).Skip(dtoSearch.page * dtoSearch.size).OrderByDescending(c => c.OrderDetailsId).Take(dtoSearch.size);
                string lang = CultureInfo.CurrentCulture.Name;
                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = _mapper.Map<List<DtoOrderDetail>>(orders, opt => { opt.Items["culture"] = lang; })
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        [HttpGet("GetOrdersByProviderNext/{ProviderID}")]
        public IActionResult GetOrdersByProviderNext(int ProviderID, [FromQuery] DtoSearch dtoSearch)
        {
            try
            {
                var orders = _unitOfWork.VwOrderDetails.GetAll(x => x.ProviderId == ProviderID).OrderByDescending(c => c.OrderDetailsId).Skip(dtoSearch.page * dtoSearch.size).Take(dtoSearch.size);
                orders = orders.Where(s => s.DeliveryTime > DateTime.Now);
                string lang = CultureInfo.CurrentCulture.Name;
                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = _mapper.Map<List<DtoOrderDetail>>(orders, opt => { opt.Items["culture"] = lang; })
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        [HttpPut("[controller]/{OrderID}")]
        public IActionResult CheckStartOrder(int OrderID)
        {
            try
            {
                var orders = _unitOfWork.FoodOrders.Find(s => s.OrderId == OrderID);
                if (orders == null)
                {
                    return Ok(new DtoResponseModel()
                    {
                        State = false,
                        Message = "NoFound",
                        Data = null
                    });

                }
                if (orders.IsPending == true)
                {
                    orders.IsPending = false;
                }
                else
                {
                    orders.IsPending = true;
                }

                _unitOfWork.FoodOrders.Update(orders);
                _unitOfWork.Save();
                string lang = CultureInfo.CurrentCulture.Name;
                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = orders
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }

        [HttpGet("{userId}/[controller]/Count/{statusId}")]
        public IActionResult Count(int userId, int statusId)
        {
            try
            {
                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = _unitOfWork.FoodOrders.Count(x => x.UserId == userId && x.OrderStatusId == statusId),
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        //[HttpGet("[Action]")]
        //public IActionResult GetNearByOrders(double latitude, double longitude, double? km = -1, int page = 0, int size = 30)
        //{
        //    try
        //    {
        //        List<VmFoodOrderWithDistance> ordersDistances = new List<VmFoodOrderWithDistance>();
        //        var orders = (from c in _unitOfWork.FoodOrders.GetAll(c => c.OrderStatusId == 2)
        //                    .Include(c => c.UsersAddress)
        //                    .Include(c => c.User)
        //                    .Include(c => c.OrderStatus).ToList()
        //                      where (km != -1 ? Extension.calc_distance(latitude, longitude, c.UsersAddress.Latitude, c.UsersAddress.Longitude, 'K') <= km : 1 == 1)
        //                      orderby Extension.calc_distance(latitude, longitude, c.UsersAddress.Latitude, c.UsersAddress.Longitude, 'K')
        //                      select c).Skip(page * size).Take(size).ToList();
        //        foreach (var item in orders)
        //        {
        //            VmFoodOrder order = new VmFoodOrder()
        //            {
        //                ID = item.OrderId,
        //                ClientId = item.UserId,
        //                ClientName = item.User.UserName,
        //                ClientAddress = item.UsersAddress.Address,
        //                ClientAddressLink = "http://www.google.com/maps/place/" + item.UsersAddress.Latitude + "," + item.UsersAddress.Longitude,
        //                DeliveryCost = item.DeliveryCost,
        //                NetTotal = item.NetTotal,
        //                Total = item.Total,
        //                StatusId = item.OrderStatusId,
        //                StatusName = item.OrderStatus.OrderStatusEname,
        //                OrderDate = item.OrderDate,
        //            };
        //            var dis = Extension.calc_distance(latitude, longitude, item.UsersAddress.Latitude, item.UsersAddress.Longitude, 'K');
        //            ordersDistances.Add(new VmFoodOrderWithDistance()
        //            {
        //                Distance = Math.Round(dis, 4),
        //                VmFoodOrder = order
        //            });
        //        }
        //        return Ok(new DtoResponseModel()
        //        {
        //            State = true,
        //            Message = AppResource.lbTheOperationWasCompletedSuccessfully,
        //            Data = ordersDistances
        //        });
        //    }
        //    catch (Exception)
        //    {
        //        return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
        //    }
        //}

        [HttpGet("[Action]")]
        public ActionResult GetOrderDetails(int orderId)
        {
            try
            {
                var item = _unitOfWork.FoodOrders.GetAll(c => c.OrderId == orderId)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.Food)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.Food).ThenInclude(s => s.FoodsImages)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.OrderSizes).ThenInclude(s => s.FoodsSizes).ThenInclude(s => s.Food)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.OrderSizes).ThenInclude(s => s.FoodsSizes).ThenInclude(s => s.Size)
                    .Include(s => s.OrderStatus)
                    .Include(s => s.UsersAddress)
                    .Include(s => s.User)
                    .FirstOrDefault();
                var myFoodOrder = new VmFoodOrder()
                {
                    ID = item.OrderId,
                    ClientId = item.UserId,
                    ClientName = item.User.UserName,
                    ClientAddress = item.UsersAddress.Address,
                    ClientAddressLink = "http://www.google.com/maps/place/" + item.UsersAddress.Latitude + "," + item.UsersAddress.Longitude,
                    DeliveryCost = item.DeliveryCost,
                    NetTotal = item.NetTotal,
                    Total = item.Total,
                    StatusId = item.OrderStatusId,
                    StatusName = item.OrderStatus.OrderStatusEname,
                    OrderDate = item.OrderDate,
                    OrderDetails = new List<VmOrderDetails>()
                };
                foreach (var item1 in item.OrderDetails.OrderByDescending(c => c.OrderDetailsId))
                {
                    var foodImage = item1.Food.FoodsImages.FirstOrDefault();
                    var chef = _unitOfWork.Users.GetElement(item1.Food.UserId);
                    var orderDetail = new VmOrderDetails()
                    {
                        ID = item1.OrderDetailsId,
                        FoodId = item1.FoodId,
                        FoodName = item1.Food.FoodName,
                        Quantity = item1.OrderSizes.Sum(c => c.Quantity),
                        ProviderId = item1.Food.UserId,
                        ProviderName = chef != null ? chef.UserName : "",
                        IsAdvertisment = item1.Food.IsAdvertisment,
                        ImagePath = foodImage != null ? foodImage.ImagePath : "",
                        OrderDetailSizes = new List<VmOrderDetailSizes>()
                    };
                    foreach (var item2 in item1.OrderSizes)
                    {
                        orderDetail.OrderDetailSizes.Add(new VmOrderDetailSizes()
                        {
                            ID = item2.OrderSizesId,
                            Quantity = item2.Quantity,
                            SizeName = item2.FoodsSizes.Size.SizeEname,
                            SizeId = item2.FoodsSizes.SizeId,
                            Price = item2.FoodsSizes.Price
                        });
                    }
                    myFoodOrder.OrderDetails.Add(orderDetail);
                }
                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = myFoodOrder
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }

        }

        [HttpPut("[controller]/[Action]")]
        public IActionResult UpdateOrderStatus(int orderId, int statusId)
        {
            try
            {
                FoodOrder foodOrder = _unitOfWork.FoodOrders.Find(x => x.OrderId == orderId);
                foodOrder.OrderStatusId = statusId;

                _unitOfWork.FoodOrders.Update(foodOrder);
                _unitOfWork.Save();

                #region Fire Hub
                var addedOrder = _unitOfWork.FoodOrders.GetAll(c => c.OrderId == orderId)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.Food).ThenInclude(s => s.UserRatings)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.Food).ThenInclude(s => s.FoodsImages)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.OrderSizes).ThenInclude(s => s.FoodsSizes).ThenInclude(s => s.Size)
                    .Include(s => s.OrderStatus)
                    .Include(s => s.UsersAddress)
                    .Include(s => s.User).FirstOrDefault();
                List<VmFoodOrderWithDetails> myFoodOrder = new List<VmFoodOrderWithDetails>();
                string dateStr = Extension.get_reminder_date(addedOrder.OrderDate);

                foreach (var item1 in addedOrder.OrderDetails.OrderByDescending(c => c.OrderDetailsId))
                {
                    foreach (var item2 in item1.OrderSizes.OrderByDescending(c => c.OrderSizesId))
                    {
                        var chef = _unitOfWork.Users.GetElement(item1.Food.UserId);
                        myFoodOrder.Add(new VmFoodOrderWithDetails()
                        {
                            OrderId = addedOrder.OrderId,
                            OrderDateTime = addedOrder.OrderDate.ToString("dd-MM-yyyy HH:mm"),
                            FoodsSizesId = item2.FoodsSizesId,
                            UserId = addedOrder.UserId,
                            UserName = addedOrder.User.UserName,
                            FoodId = item1.FoodId,
                            FoodName = item1.Food.FoodName,
                            CookName = chef != null ? chef.UserName : "",
                            CookId = item1.Food.UserId,
                            PreparationTime = item1.Food.PreparationTime,
                            Rate = item1.Food.UserRatings.Count() > 0 ? Math.Round((decimal)item1.Food.UserRatings.Sum(c => c.Rating) / (decimal)item1.Food.UserRatings.Count(), 2) : 0,
                            Quantity = item2.Quantity,
                            Price = item2.FoodsSizes.Price,
                            ImagePath = item1.Food.FoodsImages.Count() > 0 ? item1.Food.FoodsImages.FirstOrDefault().ImagePath : "",
                            SizeName = item2.FoodsSizes.Size.SizeEname,
                            IsAdvertisment = item1.Food.IsAdvertisment,
                            Date = dateStr
                        });
                    }
                }
                _hub.Clients.All.SendAsync("AlertUser", new OrderUpdate { UserId = (int)addedOrder.UserId, OrderId = addedOrder.OrderId, StatusId = (int)addedOrder.OrderStatusId, OrderDetails = myFoodOrder, IsConfirmed = addedOrder.IsConfirmed, RejectReason = addedOrder.RejectReason });
                #endregion
                var result = new FoodOrder()
                {
                    OrderId = foodOrder.OrderId,
                    OrderCode = foodOrder.OrderCode,
                    OrderDate = foodOrder.OrderDate,
                    DriverId = foodOrder.DriverId,
                    UserId = foodOrder.UserId,
                    IsSchedule = foodOrder.IsSchedule,
                    DeliveryTime = foodOrder.DeliveryTime,
                    DeliveryCost = foodOrder.DeliveryCost,
                    Total = foodOrder.Total,
                    NetTotal = foodOrder.NetTotal,
                    OrderStatusId = foodOrder.OrderStatusId,
                    UsersAddressId = foodOrder.UsersAddressId,
                    PaymentMethodsId = foodOrder.PaymentMethodsId,
                    IsDeleted = foodOrder.IsDeleted,
                    ProviderId = foodOrder.ProviderId,
                    IsPending = foodOrder.IsPending,
                    Driver = null,
                    OrderStatus = null,
                    PaymentMethods = null,
                    Provider = null,
                    User = null,
                    UsersAddress = null,
                    DriverWalletHistories = new List<DriverWalletHistory>(),
                    OrderDetails = new List<OrderDetail>(),
                    WalletHistories = new List<WalletHistory>()
                };
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = result });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }

        [HttpGet("[controller]/[Action]")]
        public IActionResult ProviderFoods([FromQuery] DtoFoodSearchNew search, int? providerId = 0)
        {
            try
            {
                var items = (from c in _unitOfWork.Foods.GetAll(c => (providerId != 0 ? c.UserId == providerId : 1 == 1)
                && (search.foodName != "" ? c.FoodName.Contains(search.foodName) : 1 == 1)
                && (search.priceFrom != -1 ? c.Price >= (decimal)search.priceFrom : 1 == 1)
                && (search.priceTo != -1 ? c.Price <= (decimal)search.priceTo : 1 == 1)
                && (search.categoryId.Count() > 0 ? c.FoodCategories.Where(x => search.categoryId.Contains(x.CategoryId)).Count() > 0 : 1 == 1)
                && (search.IsApproved != null ? c.IsApproved == search.IsApproved : 1 == 1))
                    .Include(c => c.FoodsImages)
                    .Include(c => c.UserRatings)
                    .Include(c => c.OrderDetails).ThenInclude(c => c.Order).ThenInclude(c => c.OrderStatus)
                    .Include(c => c.UsersViews)
                    .Include(c => c.UsersFavorites)
                    .Include(c => c.FoodCategories).ToList()
                             where (search.latitude != "" && search.longitude != "" ? Extension.calc_distance(Convert.ToDouble(search.latitude), Convert.ToDouble(search.longitude), (double)_unitOfWork.Users.GetElement(c.UserId).Latitude, (double)_unitOfWork.Users.GetElement(c.UserId).Longitude, 'K') < 10 : 1 == 1)
                             select c).OrderByDescending(c => c.CreationDate).Skip(search.page * search.size).Take(search.size).ToList();
                var foods = new List<VmFood>();
                int i = 1;

                foreach (var item in items)
                {
                    string dateStr = Extension.get_reminder_date(item.CreationDate);
                    var chef = _unitOfWork.Users.GetElement(item.UserId);
                    foreach (var item1 in _unitOfWork.FoodsSizes.GetAll(c => c.FoodId == item.FoodId).Include(c => c.Size))
                    {
                        foods.Add(new VmFood()
                        {
                            Serial = i,
                            FoodId = item.FoodId,
                            FoodName = item.FoodName,
                            Price = item1.Price,
                            Description = item.Description,
                            PreparationTime = item.PreparationTime,
                            UserId = item.UserId,
                            NumOfPendingFoodOrders = item.OrderDetails.Where(c => c.Order.OrderStatusId == 1).Count(),
                            NumOfDeliveredFoodOrders = item.OrderDetails.Where(c => c.Order.OrderStatusId == 5).Count(),
                            FoodSizeId = item1.FoodsSizesId,
                            SizeName = item1.Size.SizeEname,
                            IsDelete = item.IsDelete,
                            IsActive = item.IsActive,
                            CreationDate = item.CreationDate,
                            CookName = chef != null ? chef.UserName : "",
                            CookId = item.UserId,
                            Latitude = chef != null ? chef.Latitude : 0,
                            Longitude = chef != null ? chef.Longitude : 0,
                            ImagePath = item.FoodsImages.Count() > 0 ? item.FoodsImages.FirstOrDefault().ImagePath : "",
                            Rate = item.UserRatings.Count() > 0 ? Math.Round((decimal)item.UserRatings.Sum(c => c.Rating) / (decimal)item.UserRatings.Count(), 2) : 0,
                            RateCount = item.UserRatings.Count(),
                            MostPopular = item.OrderDetails.Count(),
                            MostWatched = item.UsersViews.Count(),
                            IsFavorited = item.UsersFavorites.Count() > 0 ? true : false,
                            IsApproved = item.IsApproved,
                            IsAdvertisment = item.IsAdvertisment,
                            Date = dateStr
                        });
                        i++;
                    }
                }

                //.DistinctBy(c => c)
                var groups = foods.Select(c => c.Date).ToList();
                var groupedItems = new List<VmGroupedFoods>();
                foreach (var item in groups)
                {
                    if (groupedItems.Where(c => c.ShortDate == item).Count() == 0)
                    {
                        groupedItems.Add(new VmGroupedFoods
                        {
                            ShortDate = item,
                            Items = foods.Where(c => c.Date == item).ToList()
                        });
                    }
                }
                return Ok(new DtoResponseModel() { State = true, Message = "", Data = groupedItems });
            }
            catch (Exception ex)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = ex.Message });
            }
        }

        [HttpGet("[controller]/[Action]")]
        public IActionResult TotalOfNonDeliveredOrders(int? userId = 0, int? providerId = 0)
        {
            try
            {
                var count = _unitOfWork.FoodOrders.Count(c => (userId != 0 ? c.UserId == userId : 1 == 1)
                && (providerId != 0 ? c.ProviderId == providerId : 1 == 1) && c.OrderStatusId != 5);
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = count });
            }
            catch (Exception ex)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = ex.Message });
            }
        }

        [HttpGet("[controller]/[Action]")]
        public IActionResult DriverOrders(int driverId)
        {
            try
            {
                var driver = _unitOfWork.Driverss.Find(c => c.DriverId == driverId);
                var driverVehicle = _unitOfWork.Vehchiles.Find(c => c.DriverId == driverId);
                var orders = _unitOfWork.FoodOrders.GetAll(c => c.DriverId == driverId)
                    .Include(c => c.User)
                    .Include(c => c.OrderStatus)
                    .Include(c => c.UsersAddress).OrderByDescending(c => c.OrderDate);

                List<VmDriverOrder> driverOrders = new List<VmDriverOrder>();
                foreach (var item in orders)
                {
                    User chef = null;
                    if (item.ProviderId != null)
                    {
                        chef = _unitOfWork.Users.GetElement((int)item.ProviderId);
                    }
                    driverOrders.Add(new VmDriverOrder()
                    {
                        DriverId = driver.DriverId,
                        DriverName = driver.DriverName,
                        DriverPhone = driver.Phone,
                        VehicleId = driverVehicle.DriverId,
                        VehicleColor = driverVehicle.VehicleColor,
                        VehicleModel = driverVehicle.VehicleModel,
                        VehicleNumber = driverVehicle.VehicleNumber,
                        OrderID = item.OrderId,
                        OrderDate = item.OrderDate.ToString("dd-MM-yyyy HH:mm"),
                        OrderTotal = item.Total,
                        OrderNetTotal = item.NetTotal,
                        OrderDeliveryCost = item.DeliveryCost,
                        OrderStatusId = item.OrderStatusId,
                        OrderStatusName = item.OrderStatus.OrderStatusEname,
                        ProviderId = item.ProviderId != null ? (int)item.ProviderId : 0,
                        ProviderName = chef != null ? chef.UserName : "",
                        ProviderPhone = chef != null ? chef.Phone : "",
                        UserId = item.User.UserId,
                        UserName = item.User.UserName,
                        UserPhone = item.User.Phone,
                        UserAddress = item.UsersAddress.Address,
                        UserAddressLink = "http://www.google.com/maps/place/" + item.UsersAddress.Latitude + "," + item.UsersAddress.Longitude,
                        UserAddressLat = item.UsersAddress.Latitude,
                        UserAddressLong = item.UsersAddress.Longitude
                    });
                }
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = driverOrders });
            }
            catch (Exception ex)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = ex.Message });
            }
        }

        [HttpPut("[Controller]/[Action]")]
        public IActionResult AssignOrderToDriver(int orderId, int driverId)
        {
            try
            {
                var order = _unitOfWork.FoodOrders.Find(c => c.OrderId == orderId);
                order.OrderStatusId = 4;
                order.DriverId = driverId;
                _unitOfWork.FoodOrders.Update(order);
                _unitOfWork.Save();

                #region Fire Hub
                var addedOrder = _unitOfWork.FoodOrders.GetAll(c => c.OrderId == orderId)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.Food).ThenInclude(s => s.UserRatings)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.Food).ThenInclude(s => s.FoodsImages)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.OrderSizes).ThenInclude(s => s.FoodsSizes).ThenInclude(s => s.Size)
                    .Include(s => s.OrderStatus)
                    .Include(s => s.UsersAddress)
                    .Include(s => s.User).FirstOrDefault();
                List<VmFoodOrderWithDetails> myFoodOrder = new List<VmFoodOrderWithDetails>();
                string dateStr = Extension.get_reminder_date(addedOrder.OrderDate);

                foreach (var item1 in addedOrder.OrderDetails.OrderByDescending(c => c.OrderDetailsId))
                {
                    foreach (var item2 in item1.OrderSizes.OrderByDescending(c => c.OrderSizesId))
                    {
                        var chef = _unitOfWork.Users.GetElement(item1.Food.UserId);
                        myFoodOrder.Add(new VmFoodOrderWithDetails()
                        {
                            OrderId = addedOrder.OrderId,
                            OrderDateTime = addedOrder.OrderDate.ToString("dd-MM-yyyy HH:mm"),
                            FoodsSizesId = item2.FoodsSizesId,
                            UserId = addedOrder.UserId,
                            UserName = addedOrder.User.UserName,
                            FoodId = item1.FoodId,
                            FoodName = item1.Food.FoodName,
                            CookName = chef != null ? chef.UserName : "",
                            CookId = item1.Food.UserId,
                            PreparationTime = item1.Food.PreparationTime,
                            Rate = item1.Food.UserRatings.Count() > 0 ? Math.Round((decimal)item1.Food.UserRatings.Sum(c => c.Rating) / (decimal)item1.Food.UserRatings.Count(), 2) : 0,
                            Quantity = item2.Quantity,
                            Price = item2.FoodsSizes.Price,
                            ImagePath = item1.Food.FoodsImages.Count() > 0 ? item1.Food.FoodsImages.FirstOrDefault().ImagePath : "",
                            SizeName = item2.FoodsSizes.Size.SizeEname,
                            IsAdvertisment = item1.Food.IsAdvertisment,
                            Date = dateStr
                        });
                    }
                }
                _hub.Clients.All.SendAsync("AlertUser", new OrderUpdate { UserId = (int)addedOrder.UserId, OrderId = addedOrder.OrderId, StatusId = (int)addedOrder.OrderStatusId, OrderDetails = myFoodOrder });
                #endregion

                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully });
            }
            catch (Exception ex)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = ex.Message });
            }
        }
        [HttpPut("[Action]/{OrderID}")]
        public IActionResult RejectOrder(int OrderID, [FromQuery] string RejectReason)
        {
            try
            {
                var orders = _unitOfWork.FoodOrders.Find(s => s.OrderId == OrderID);
                if (orders == null)
                {
                    return Ok(new DtoResponseModel()
                    {
                        State = false,
                        Message = "NoFound",
                        Data = null
                    });

                }
                if (orders.IsConfirmed == true || orders.IsConfirmed == null)
                {
                    orders.IsConfirmed = false;
                    orders.RejectReason = RejectReason;
                }
                _unitOfWork.FoodOrders.Update(orders);
                _unitOfWork.Save();
                string lang = CultureInfo.CurrentCulture.Name;

                _hub.Clients.All.SendAsync("AlertUser", new OrderUpdate
                {
                    UserId = (int)orders.UserId,
                    OrderId = orders.OrderId,
                    StatusId = (int)orders.OrderStatusId,
                    OrderDetails = null,
                    IsConfirmed = orders.IsConfirmed,
                    RejectReason = orders.RejectReason
                });
                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = orders
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        [HttpPut("[Action]/{OrderID}")]
        public IActionResult ConfirmOrder(int OrderID)
        {
            try
            {
                var orders = _unitOfWork.FoodOrders.Find(s => s.OrderId == OrderID);
                if (orders == null)
                {
                    return Ok(new DtoResponseModel()
                    {
                        State = false,
                        Message = "NoFound",
                        Data = null
                    });

                }
                if (orders.IsConfirmed == false || orders.IsConfirmed == null)
                {
                    orders.IsConfirmed = true;
                }
                _unitOfWork.FoodOrders.Update(orders);
                _unitOfWork.Save();
                string lang = CultureInfo.CurrentCulture.Name;
                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = orders
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        [HttpPut("[Action]/{OrderID}")]
        public IActionResult CanacleOrder(int OrderID)
        {
            try
            {
                var order = _unitOfWork.FoodOrders.Find(s => s.OrderId == OrderID);
                if (order == null)
                {
                    return Ok(new DtoResponseModel()
                    {
                        State = false,
                        Message = "NoFound",
                        Data = null
                    });

                }
                if (order.OrderStatusId == 1)
                {
                    order.IsCancel = true;
                    _unitOfWork.FoodOrders.Update(order);
                    _unitOfWork.Save();
                    string lang = CultureInfo.CurrentCulture.Name;
                    return Ok(new DtoResponseModel()
                    {
                        State = true,
                        Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                        Data = order
                    });
                }
                else
                {

                    string lang = CultureInfo.CurrentCulture.Name;
                    return Ok(new DtoResponseModel()
                    {
                        State = false,
                        Message = "This order is in the preparation phase and cannot be cancelled",
                        Data = order
                    });
                }

            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }

        [HttpPut("[Action]/{OrderID}/{Driverid}")]
        public IActionResult AcceptDriverOrder(int OrderID, int Driverid)
        {
            try
            {
                var order = _unitOfWork.FoodOrders.Find(s => s.OrderId == OrderID);
                if (order == null)
                {
                    return Ok(new DtoResponseModel()
                    {
                        State = false,
                        Message = "order is NoFound ",
                        Data = null
                    });
                }
                var Driver = _unitOfWork.Driverss.Find(s => s.DriverId == Driverid);
                if (Driver == null)
                {
                    return Ok(new DtoResponseModel()
                    {
                        State = false,
                        Message = "Driver is NoFound ",
                        Data = null
                    });
                }
                order.DriverId = Driverid;
                _unitOfWork.FoodOrders.Update(order);
                _unitOfWork.Save();
                _hub.Clients.All.SendAsync("orderDriverinfo", Driver, order.ProviderId);
                _hub.Clients.All.SendAsync("orderDriverinfo", Driver, order.UserId);
                string lang = CultureInfo.CurrentCulture.Name;
                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = order
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }


        [HttpPut("[Action]/{OrderID}")]
        public IActionResult ChangeStatusOrder(int OrderID)
        {
            try
            {
                var order = _unitOfWork.FoodOrders.Find(s => s.OrderId == OrderID);
                if (order == null)
                {
                    return Ok(new DtoResponseModel()
                    {
                        State = false,
                        Message = AppResource.lborderNoFound,
                        Data = null
                    });
                }
                if (order.OrderStatusId < 9)
                {

                    order.OrderStatusId++;
                    _unitOfWork.FoodOrders.Update(order);
                    _unitOfWork.Save();
                    if (order.OrderStatusId == 2)
                    {
                      
                        ChangeStutesModel changeStutes = new ChangeStutesModel();
                        changeStutes.UserID = order.UserId;
                        changeStutes.Stutasid = order.OrderStatusId;
                        changeStutes.Massage = AppResource.lbchangestutesfromPendingtoPreparing;
                      _hub.Clients.All.SendAsync("AlertChangeStutes", changeStutes, order.UserId);

                    }
                   else if (order.OrderStatusId == 3)
                    {
                        //order.OrderStatusId++;
                        ChangeStutesModel changeStutes = new ChangeStutesModel();
                        changeStutes.UserID = order.UserId;
                        changeStutes.Stutasid = order.OrderStatusId;
                        changeStutes.Massage = AppResource.lbchangestutesfromPreparingtoPrepared;
                        _hub.Clients.All.SendAsync("AlertChangeStutes", changeStutes, order.UserId);
                    }
                    else if (order.OrderStatusId == 4)
                    {
                      //  order.OrderStatusId++;
                        ChangeStutesModel changeStutes = new ChangeStutesModel();
                        changeStutes.UserID = order.UserId;
                        changeStutes.Stutasid = order.OrderStatusId;
                        changeStutes.Massage = AppResource.lbchangestutesfromPreparedtoDriverAccept;
                        _hub.Clients.All.SendAsync("AlertChangeStutes", changeStutes, order.UserId);
                    }
                    else if (order.OrderStatusId == 5)
                    {
                        ChangeStutesModel changeStutes = new ChangeStutesModel();
                        changeStutes.UserID = order.UserId;
                        changeStutes.Stutasid = order.OrderStatusId;
                        changeStutes.Massage = AppResource.lbchangestutesfromDriverAccepttotheDriveronWaytotheCook;
                        _hub.Clients.All.SendAsync("AlertChangeStutes", changeStutes, order.UserId);
                    }
                    else if (order.OrderStatusId == 6)
                    {
                        //order.OrderStatusId++;
                        ChangeStutesModel changeStutes = new ChangeStutesModel();
                        changeStutes.UserID = order.UserId;
                        changeStutes.Stutasid = order.OrderStatusId;
                        changeStutes.Massage = AppResource.lbchangestutesfromtheDriveronWaytotheDriverReceivedorderfromCook;
                        _hub.Clients.All.SendAsync("AlertChangeStutes", changeStutes, order.UserId);
                    }
                    else if (order.OrderStatusId == 7)
                    {
                      //  order.OrderStatusId++;
                        ChangeStutesModel changeStutes = new ChangeStutesModel();
                        changeStutes.UserID = order.UserId;
                        changeStutes.Stutasid = order.OrderStatusId;
                        changeStutes.Massage = AppResource.lbchangestutesfromtheDriverReceivedorderfromCooktoRequestingDriver;
                        _hub.Clients.All.SendAsync("AlertChangeStutes", changeStutes, order.UserId);
                    }
                    else if (order.OrderStatusId == 8)
                    {
                       // order.OrderStatusId++;
                        ChangeStutesModel changeStutes = new ChangeStutesModel();
                        changeStutes.UserID = order.UserId;
                        changeStutes.Stutasid = order.OrderStatusId;
                        changeStutes.Massage = AppResource.lbchangestutesfromRequestingDrivertoDelivering;
                        _hub.Clients.All.SendAsync("AlertChangeStutes", changeStutes, order.UserId);
                    }
                    else if(order.OrderStatusId == 9)
                    {
                        //order.OrderStatusId++;
                        ChangeStutesModel changeStutes = new ChangeStutesModel();
                        changeStutes.UserID = order.UserId;
                        changeStutes.Stutasid = order.OrderStatusId;
                        changeStutes.Massage = AppResource.lbchangestutesfromRequestingDrivertoDelivering;
                        _hub.Clients.All.SendAsync("AlertChangeStutes", changeStutes, order.UserId);
                    }
                }
                else
                {
                    return Ok(new DtoResponseModel()
                    {
                        State = true,
                        Message = AppResource.lborderdelivery,
                        Data = order
                    });

                }
            
                //_unitOfWork.FoodOrders.Update(order);
                //_unitOfWork.Save();
               // _hub.Clients.All.SendAsync("orderDriverinfo", order.ProviderId);
             //   _hub.Clients.All.SendAsync("orderDriverinfo", order.UserId);
                string lang = CultureInfo.CurrentCulture.Name;
                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = order
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
    }

}
