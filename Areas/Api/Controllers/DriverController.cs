using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System;
using System.Linq;
using YallaBaity.Areas.Api.Dto;
using YallaBaity.Areas.Api.Repository;
using YallaBaity.Areas.Api.Services;
using YallaBaity.Models;
using YallaBaity.Resources;
using System.Collections.Generic;
using YallaBaity.Areas.Api.ViewModel;
using Microsoft.EntityFrameworkCore;

namespace YallaBaity.Areas.Api.Controllers
{
    [Route("api/Driver")]
    [ApiController]
    public class DriverController : ControllerBase
    {
        ILinqServices _linqServices;
        IFilesServices _filesServices;
        IUnitOfWork _unitOfWork;
        IBaseRepository<Driver> _driverrepository;
        public DriverController(IBaseRepository<Driver> driverrepository, IUnitOfWork unitOfWork, IFilesServices filesServices, ILinqServices linqServices)
        {
            _unitOfWork = unitOfWork;
            _filesServices = filesServices;
            _linqServices = linqServices;
            _driverrepository = driverrepository;
        }
        [HttpGet("{id}")]
        public IActionResult GET(int id)
        {
            CryptServices services = new CryptServices();
            VmDriver vmdriver = new VmDriver();
            var driver = _unitOfWork.Driverss.Find(x => x.DriverId == id);

            vmdriver.Password = services.Decrypt(driver.Password);
            vmdriver.DriverId = driver.DriverId;
            vmdriver.DriverName = driver.DriverName;
            vmdriver.Image = driver.Image;
            vmdriver.Age = driver.Age;
            vmdriver.Gender = driver.Gender;
            vmdriver.NationalIdcard1 = driver.NationalIdcard1;
            vmdriver.NationalIdcard2 = driver.NationalIdcard2;
            vmdriver.Phone = driver.Phone;
            vmdriver.CreationDate = driver.CreationDate;
            vmdriver.IsActive = driver.IsActive;
            vmdriver.IsDelete = driver.IsDelete;
            vmdriver.IsPending = driver.IsPending;
            vmdriver.Otpcode = driver.Otpcode;
            vmdriver.OtpdateOfLastSent = driver.OtpdateOfLastSent;
            vmdriver.OtpnumberOfTimesSent = driver.OtpnumberOfTimesSent;
            return Ok(new DtoResponseModel()
            {
                State = true,
                Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                Data = vmdriver,
            });
        }
        [HttpGet]
        public IActionResult GETAvailable()
        {
            List<Driver> driver = _unitOfWork.Driverss.GetAll(x => x.IsPending == true).Include(s => s.Vehchiles).ToList();


            return Ok(new DtoResponseModel()
            {
                State = true,
                Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                Data = driver,
            });
        }
        [HttpPost]
        public IActionResult POST([FromForm] DriverDto model)
        {
            CryptServices services = new CryptServices();
            Driver driver = new Driver();

            try
            {
                if (_unitOfWork.Driverss.Any(x => x.Phone == model.Phone))
                    return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbThisPhoneHasAlreadyBeenRegistered, Data = new { } });

                driver.DriverId = _unitOfWork.Driverss.NewId(x => x.DriverId);
                driver.DriverName = model.DriverName;
                driver.Phone = model.Phone;
                driver.Age = model.Age;
                driver.Gender = model.Gender;
                driver.Password = services.Encrypt(model.Password);
                driver.IsActive = true;
                driver.CreationDate = DateTime.Now;

                string folderPath = "\\Uploads\\Drivers\\" + driver.DriverId;

                if (model.Image != null)
                {
                    driver.Image = System.IO.Path.Combine(folderPath, _filesServices.GetRandomFileName() + ".webp");
                }

                if (model.NationalIdcard?.Count() == 2)
                {

                    driver.IsPending = false;
                    driver.IsActive = true;
                    driver.NationalIdcard1 = System.IO.Path.Combine(folderPath, _filesServices.GetRandomFileName() + ".webp");
                    driver.NationalIdcard2 = System.IO.Path.Combine(folderPath, _filesServices.GetRandomFileName() + ".webp");
                }


                _unitOfWork.Driverss.Add(driver);
                _unitOfWork.Save();

                _filesServices.CreateDirectory(folderPath);

                if (model.Image != null)
                {
                    _filesServices.SaveImage(driver.Image, model.Image.OpenReadStream());
                }

                if (model.NationalIdcard?.Count() == 2)
                {
                    _filesServices.SaveImage(driver.NationalIdcard1, model.NationalIdcard[0].OpenReadStream());
                    _filesServices.SaveImage(driver.NationalIdcard2, model.NationalIdcard[1].OpenReadStream());
                }

                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = driver });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        [HttpPut("{DriverId}")]
        public IActionResult PUT(int DriverId, [FromForm] DtoUpdateDrivers model)
        {
            CryptServices services = new CryptServices();
            Driver user = _unitOfWork.Driverss.GetById(DriverId);
            string OldImage = string.Empty, OldNationalIdcard1 = string.Empty, OldNationalIdcard2 = string.Empty;

            try
            {
                user.Gender = model.Gender;
                user.DriverName = model.DriverName;

                string folderPath = "\\Uploads\\Drivers\\" + DriverId;

                if (model.Image != null)
                {
                    OldImage = user.Image;
                    user.Image = System.IO.Path.Combine(folderPath, _filesServices.GetRandomFileName() + ".webp");
                }

                //if (user.IsProvider)
                //{

                //    user.Latitude = double.Parse(model.Latitude, CultureInfo.InvariantCulture);
                //    user.Longitude = double.Parse(model.Longitude, CultureInfo.InvariantCulture);
                //    user.Address = model.Address;
                //    user.GovernorateId = model.GovernorateId;

                if (model.NationalIdcard?.Count() == 2)
                {
                    OldNationalIdcard1 = user.NationalIdcard1;
                    OldNationalIdcard2 = user.NationalIdcard2;

                    user.NationalIdcard1 = System.IO.Path.Combine(folderPath, _filesServices.GetRandomFileName() + ".webp");
                    user.NationalIdcard2 = System.IO.Path.Combine(folderPath, _filesServices.GetRandomFileName() + ".webp");
                    //user.IsApproved = false;
                }
                //}

                _unitOfWork.Driverss.Update(user);
                _unitOfWork.Save();

                _filesServices.CreateDirectory(folderPath);


                if (model.Image != null)
                {
                    _filesServices.DeleteFile(OldImage);
                    _filesServices.SaveImage(user.Image, model.Image.OpenReadStream());
                }

                if (model.NationalIdcard?.Count() == 2)
                {
                    _filesServices.DeleteFile(OldNationalIdcard1);
                    _filesServices.DeleteFile(OldNationalIdcard2);

                    _filesServices.SaveImage(user.NationalIdcard1, model.NationalIdcard[0].OpenReadStream());
                    _filesServices.SaveImage(user.NationalIdcard2, model.NationalIdcard[1].OpenReadStream());
                }

                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = user });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel()
                {
                    State = false,
                    Message = AppResource.lbError,
                    Data = new { }
                });
            }
        }

        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            try
            {
                Driver user = _unitOfWork.Driverss.GetById(id);
                user.IsDelete = true;

                _unitOfWork.Driverss.Update(user);
                _unitOfWork.Save();

                _filesServices.DeleteFile(user.NationalIdcard1);
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = new { } });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }

        [HttpPut("[action]/{userId}")]
        public IActionResult ChangePasswordDriver(int userId, DtoChangePassword dtoChangePassword)
        {
            try
            {
                CryptServices crypt = new CryptServices();
                Driver user = _unitOfWork.Driverss.GetById(userId);

                if (!crypt.Verify(dtoChangePassword.OldPassword, user.Password))
                {
                    return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbThePasswordIsIncorrect, Data = new { } });
                }

                user.Password = crypt.Encrypt(dtoChangePassword.NewPassword);

                _unitOfWork.Driverss.Update(user);
                _unitOfWork.Save();
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = new { } });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel()
                {
                    State = false,
                    Message = AppResource.lbError,
                    Data = new { }
                });
            }
        }

        [HttpGet("[action]/{DriverId}")]
        public IActionResult SetPasswordDriver(int DriverId, DtoChangePassword dtoChangePassword)
        {
            try
            {
                CryptServices crypt = new CryptServices();

                Driver user = _unitOfWork.Driverss.GetById(DriverId);
                user.Password = crypt.Encrypt(dtoChangePassword.Password);

                _unitOfWork.Driverss.Update(user);
                _unitOfWork.Save();
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = new { } });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel()
                {
                    State = false,
                    Message = AppResource.lbError,
                    Data = new { }
                });
            }
        }
        [HttpPost("[action]")]
        public IActionResult LoginDriver(DtoLogin login)
        {
            try
            {
                IEnumerable<Driver> users = _unitOfWork.Driverss.GetAll(x => x.Phone == login.Phone);

                if (users.Count() > 0)
                {
                    CryptServices crypt = new CryptServices();

                    Driver user = users.FirstOrDefault();
                    if (!user.IsActive || user.IsDelete)
                    {
                        return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbThisAccountIsInactive, Data = new { } });
                    }
                    else if (!crypt.Verify(login.Password, user.Password))
                    {
                        return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbThePasswordIsIncorrect, Data = new { } });
                    }
                    //else if (user.Otpactive == false)
                    //{
                    //    return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbPleaseConfirmTheOTPCode, Data = new { } });
                    //}
                    else
                    {
                        Security.SecurityManager securityManager = new Security.SecurityManager();
                        securityManager.SideSigninDriver(this.HttpContext, user);
                        Response.Cookies.Append("userId", user.DriverId.ToString());

                        user.Password = login.Password;
                        return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbWelcome + " " + user.DriverName, Data = user });
                    }
                }
                else
                {
                    return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbPleaseSignIn, Data = new { } });
                }
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel()
                {
                    State = false,
                    Message = AppResource.lbError,
                    Data = new { }
                });
            }
        }
        [HttpPut("[Action]/{id}")]
        public IActionResult IsAvailableDriver(int id)
        {
            try
            {
                var driver = _unitOfWork.Driverss.GetById(id);
                if (driver.IsPending)
                {
                    driver.IsPending = false;
                }
                else
                {
                    driver.IsPending = true;
                }
                _unitOfWork.Driverss.Update(driver);
                _unitOfWork.Save();
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = driver.IsPending });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        [HttpPut("[Action]/{id}")]
        public IActionResult ActiveDriver(int id)
        {
            try
            {
                var user = _unitOfWork.Driverss.GetById(id);
                user.IsActive = !user.IsActive;

                _unitOfWork.Driverss.Update(user);
                _unitOfWork.Save();
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = user.IsActive });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        [HttpGet("[action]/{UserPhone}")]
        public IActionResult ForgetPasswordDriver(string UserPhone)
        {
            try
            {
                int otpCode = new Random().Next(1000, 9999);
                var user = _unitOfWork.Driverss.Find(x => x.Phone == UserPhone);
                if (user == null)
                {
                    return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
                }
                ForgetPasswordModelDriver returnModel = new ForgetPasswordModelDriver();
                returnModel.Code = otpCode;
                returnModel.DriverId = user.DriverId;
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = returnModel });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        [HttpPut("[Action]/{id}")]
        public IActionResult ChangeDriverStatus(int id, double latitude, double longitude)
        {
            try
            {
                var driver = _unitOfWork.Driverss.GetById(id);
                if (latitude != 0.0 && longitude != 0.0)
                {
                    driver.IsActive = true;
                }
                else
                {
                    driver.IsActive = false;

                }
                //if (driver.IsPending)
                //{
                //    driver.IsPending = false;
                //}
                ////else
                ////{
                ////    driver.IsPending = true;
                ////}
                _unitOfWork.Driverss.Update(driver);
                _unitOfWork.Save();
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = driver.IsActive });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        [HttpGet("[Action]")]
        public IActionResult GetNearByOrders(double latitude, double longitude, double? km = -1, int page = 0, int size = 30)
        {
            try
            {
                List<VmFoodOrderWithDistance> ordersDistances = new List<VmFoodOrderWithDistance>();
                var orders = (from c in _unitOfWork.FoodOrders.GetAll(c => c.OrderStatusId == 2)
                             .Include(s => s.OrderDetails).ThenInclude(s => s.Food)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.Food).ThenInclude(s => s.FoodsImages)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.OrderSizes).ThenInclude(s => s.FoodsSizes).ThenInclude(s => s.Food)
                    .Include(s => s.OrderDetails).ThenInclude(s => s.OrderSizes).ThenInclude(s => s.FoodsSizes).ThenInclude(s => s.Size)
                    .Include(s => s.OrderStatus)
                    .Include(s => s.UsersAddress)
                    .Include(s => s.User)
                            .ToList()
                              where (km != -1 ? Extension.calc_distance(latitude, longitude, c.UsersAddress.Latitude, c.UsersAddress.Longitude, 'K') <= km : 1 == 1)
                              orderby Extension.calc_distance(latitude, longitude, c.UsersAddress.Latitude, c.UsersAddress.Longitude, 'K')
                              select c).Skip(page * size).Take(size).ToList();
                //VmFoodOrder myFoodOrder = new VmFoodOrder();
                foreach (var item in orders)
                {
                    var chef = _unitOfWork.Users.GetElement(item.ProviderId);
                    VmFoodOrder order = new VmFoodOrder()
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
                        ProviderId = item.ProviderId,
                        ProviderName = chef != null ? chef.UserName : "",
                        OrderDetails = new List<VmOrderDetails>(),
                        UserAddress=new VmUserAddress()
                        {
                            UsersAddressId=item.UsersAddress.UsersAddressId,
                            Latitude=item.UsersAddress.Latitude,
                            Longitude=item.UsersAddress.Longitude,
                            ApartmentNo=item.UsersAddress.ApartmentNo,
                            BuildingNo=item.UsersAddress.BuildingNo,
                            Floor=item.UsersAddress.Floor,
                            Street=item.UsersAddress.Street,
                            Address = item.UsersAddress.Address
                        }
                    };
                    if (item.OrderDetails != null)
                    {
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
                            if (item1.OrderSizes != null)
                            {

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
                            }
                            order.OrderDetails.Add(orderDetail);
                        }
                    }


                    var dis = Extension.calc_distance(latitude, longitude, item.UsersAddress.Latitude, item.UsersAddress.Longitude, 'K');
                    ordersDistances.Add(new VmFoodOrderWithDistance()
                    {
                        Distance = Math.Round(dis, 4),
                        VmFoodOrder = order
                    });
                }
                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = ordersDistances
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        [HttpPut("[action]")]
        public IActionResult ResetPasswordDriver([FromBody] ResetPasswordModelDriver model)
        {
            try
            {

                var user = _unitOfWork.Driverss.Find(x => x.DriverId == model.DriverID);
                CryptServices services = new CryptServices();
                if (user == null)
                {
                    return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
                }
                if (!user.IsActive || user.IsDelete)
                {
                    return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbThisAccountIsInactive, Data = new { } });
                }
                user.Password = services.Encrypt(model.Password);
                _unitOfWork.Driverss.Update(user);
                _unitOfWork.Save();
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = model.DriverID });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        [HttpPost("[action]/{userId}")]
        public IActionResult SendOTP(int DriverId, string userPhone = "")
        {
            try
            {
                Driver user;
                if (string.IsNullOrEmpty(userPhone))
                {//userId
                    user = _unitOfWork.Driverss.GetById(DriverId);
                }
                else
                {//userPhone 
                    if (_unitOfWork.Driverss.Any(x => x.Phone == userPhone))
                    {
                        user = _unitOfWork.Driverss.Find(x => x.Phone == userPhone);
                    }
                    else
                    {
                        return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbThisPhoneIsNotRegistered, Data = new { } });
                    }
                }

                //new Random().Next(1000, 9999);
                int otpCode = 1234;

                TimeSpan LastSent = DateTime.Now - (user.OtpdateOfLastSent ?? DateTime.Now);

                if (LastSent.Days > 0)
                {
                    user.OtpnumberOfTimesSent = 0;
                }

                if (LastSent.Days == 0 && user.OtpnumberOfTimesSent > 2)
                {
                    return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbYouHaveExceededTheMaximumNumberOfDailySubmissions, Data = new { } });
                }
                else
                {
                    //here Send Api On Succss compleate
                    user.OtpdateOfLastSent = DateTime.Now;
                    user.Otpcode = otpCode;
                    user.OtpnumberOfTimesSent = (user.OtpnumberOfTimesSent ?? 0) + 1;

                    _unitOfWork.Driverss.Update(user);
                    _unitOfWork.Save();
                }

                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = user });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }

        [HttpPost("[action]")]
        public IActionResult SendOTP(string DriverPhone)
        {
            try
            {
                int otpCode = new Random().Next(1000, 9999);

                return Ok(new DtoResponseModel()
                {
                    State = true,
                    Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                    Data = otpCode
                });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }

        [HttpPost("[action]/{DriverId}")]
        public IActionResult CheckOTP(int DriverId, int code, bool login = false)
        {
            try
            {
                var Drivers = _unitOfWork.Driverss.GetAll(x => x.DriverId == DriverId).ToList();
                if (Drivers.Count() > 0)
                {
                    if (Drivers[0].Otpcode == code)
                    {
                        Drivers[0].Otpcode = 0;
                        _unitOfWork.Driverss.Update(Drivers[0]);
                        _unitOfWork.Save();
                        if (login)
                        {
                            Security.SecurityManager securityManager = new Security.SecurityManager();
                            securityManager.SideSigninDriver(this.HttpContext, Drivers[0]);
                            Response.Cookies.Append("userId", Drivers[0].DriverId.ToString());
                        }
                        return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbWelcome, Data = Drivers[0] });
                    }
                }
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbTheOTPNumberIsIncorrect, Data = new { } });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
    }
}
