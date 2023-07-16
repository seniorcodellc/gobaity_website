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
using YallaBaity.SignalrHubs;
using Microsoft.AspNetCore.SignalR;

namespace YallaBaity.Areas.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TrackDriverController : ControllerBase
    {
        IBaseRepository<TrackingDriver> _track;
        IUnitOfWork _unitOfWork;
        private readonly IHubContext<ProviderHubs> _hub;
        public TrackDriverController(IBaseRepository<TrackingDriver> track, IUnitOfWork unitOfWork, IHubContext<ProviderHubs> hub)
        {
            _track = track;
            _unitOfWork = unitOfWork;
            _hub = hub;
        }

        //[HttpGet]
        //public IActionResult GET()
        //{
        //    var track = _unitOfWork.TrackDriver.GetAll();
        //    return Ok(new DtoResponseModel()
        //    {
        //        State = true,
        //        Message = AppResource.lbTheOperationWasCompletedSuccessfully,
        //        Data = track
        //    });
        //}
        [HttpPost("[controller]")]
        public IActionResult POST(TrackDriverDto model)
        {
            try
            {
                var checkorder = _unitOfWork.TrackDriver.Find(s => s.OrderId == model.OrderID);
                if (checkorder == null)
                {
                TrackingDriver trackDriver = new TrackingDriver();
                var order = _unitOfWork.FoodOrders.Find(s => s.OrderId == model.OrderID);
                if (order == null)
                {
                    return Ok(new DtoResponseModel()
                    {
                        State = false,
                        Message = "NoFound",
                        Data = null
                    });
                }
                trackDriver.Latitude = model.Latitude;
                trackDriver.Longitude = model.Longitude;
                trackDriver.DriverId = order.DriverId;
                trackDriver.UserId = order.UserId;
                trackDriver.OrderId = order.OrderId;
                _track.Add(trackDriver);
                _track.Save();
                    return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = trackDriver });

                }
                else
                {
                   // var order = _unitOfWork.FoodOrders.Find(s => s.OrderId == model.OrderID);
                    checkorder.Latitude = model.Longitude;
                    checkorder.Longitude = model.Longitude;
                    _unitOfWork.TrackDriver.Update(checkorder);
                    _unitOfWork.Save();
                    return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = checkorder });

                }
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        [HttpGet("[controller]/{orderid}/{Userid}")]
        public IActionResult GetTracking(int orderid,int Userid)
        {
            try
            {
                var location = _unitOfWork.TrackDriver.Find(s => s.OrderId == orderid);
                if (location == null)
                {
                    return Ok(new DtoResponseModel()
                    {
                        State = false,
                        Message = "NoFound",
                        Data = null
                    });
                }
                _hub.Clients.All.SendAsync("TrackingDriverinfo", location, Userid);
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = location });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
    }
}
