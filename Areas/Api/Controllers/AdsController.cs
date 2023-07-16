using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using YallaBaity.Areas.Api.Dto;
using YallaBaity.Areas.Api.Repository;
using YallaBaity.Areas.Api.Services;
using YallaBaity.Areas.Api.ViewModel;
using YallaBaity.Models;
using YallaBaity.Resources;

namespace YallaBaity.Areas.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AdsController : ControllerBase
    {
        IBaseRepository<Ad> _ad;
        IUnitOfWork _unitOfWork;
        public AdsController(IBaseRepository<Ad> ad, IUnitOfWork unitOfWork)
        {
            _ad = ad;
            _unitOfWork = unitOfWork;
        }

        //[HttpGet]
        //public IActionResult GET()
        //{ 
        //    var ads = _ad.GetAll();
        //    return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = ads });
        //}

        [HttpGet]
        public IActionResult GET()
        {
            try
            {
                var items = _unitOfWork.Foods.GetAll(c => c.IsAdvertisment == true)
                     .Include(c => c.FoodsImages)
                     .Include(c => c.UserRatings)
                     .Include(c => c.OrderDetails).ThenInclude(c => c.Order).ThenInclude(c => c.OrderStatus)
                     .Include(c => c.UsersViews)
                     .Include(c => c.UsersFavorites)
                     .Include(c => c.FoodCategories).OrderByDescending(c => c.CreationDate).ToList();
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
                //var groups = foods.Select(c => c.Date).ToList();
                //var groupedItems = new List<VmGroupedFoods>();
                //foreach (var item in groups)
                //{
                //    if (groupedItems.Where(c => c.ShortDate == item).Count() == 0)
                //    {
                //        groupedItems.Add(new VmGroupedFoods
                //        {
                //            ShortDate = item,
                //            Items = foods.Where(c => c.Date == item).ToList()
                //        });
                //    }
                //}
                return Ok(new DtoResponseModel() { State = true, Message = "", Data = foods });
            }
            catch (Exception ex)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = ex.Message });
            }
        }

    }
}
