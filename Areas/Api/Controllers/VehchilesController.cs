using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Globalization;
using System.Linq;
using YallaBaity.Areas.Api.Dto;
using YallaBaity.Areas.Api.Repository;
using YallaBaity.Areas.Api.Services;
using YallaBaity.Models;
using YallaBaity.Resources;

namespace YallaBaity.Areas.Api.Controllers
{
    [Route("api/Vehchiles")]
    [ApiController]
    public class VehchilesController : ControllerBase
    {
        ILinqServices _linqServices;
        IFilesServices _filesServices;
        IUnitOfWork _unitOfWork;
        IBaseRepository<Vehchile> _vehchilerepository;
        public VehchilesController(IBaseRepository<Vehchile> vehchilerepository, IUnitOfWork unitOfWork, IFilesServices filesServices, ILinqServices linqServices)
        {
            _unitOfWork = unitOfWork;
            _filesServices = filesServices;
            _linqServices = linqServices;
            _vehchilerepository = vehchilerepository;
        }
        [HttpGet("{id}")]
        public IActionResult GET(int id)
        {
            Vehchile vehchile = _unitOfWork.Vehchiles.Find(x => x.DriverId == id);
            return Ok(new DtoResponseModel()
            {
                State = true,
                Message = AppResource.lbTheOperationWasCompletedSuccessfully,
                Data = vehchile,
            });
        }
        [HttpPost]
        public IActionResult POST([FromForm] VehchileDto model)
        {
            Vehchile driver = new Vehchile();
            try
            {
                if (_unitOfWork.Vehchiles.Any(x => x.DriverId == model.DriverId))
                    return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbThisDriverHasAlreadyVehchile, Data = new { } });

                driver.VehicleId = _unitOfWork.Vehchiles.NewId(x => x.VehicleId);
                driver.DriverId = model.DriverId;
                driver.VehicleColor = model.VehicleColor;
                driver.VehicleModel = model.VehicleModel;
                driver.VehicleNumber = model.VehicleNumber;
                string folderPath = "\\Uploads\\Vehchiles\\" + driver.VehicleId;
                if (model.VehicleLicenses?.Count() > 0)
                {
                    driver.VehicleLicenses1 = System.IO.Path.Combine(folderPath, _filesServices.GetRandomFileName() + ".webp");
                    driver.VehicleLicenses2 = System.IO.Path.Combine(folderPath, _filesServices.GetRandomFileName() + ".webp");
                    if (model.DriverLicenses?.Count > 2)
                    {
                        driver.VehicleLicenses3 = System.IO.Path.Combine(folderPath, _filesServices.GetRandomFileName() + ".webp");
                        driver.VehicleLicenses4 = System.IO.Path.Combine(folderPath, _filesServices.GetRandomFileName() + ".webp");
                    }
                }
                if (model.DriverLicenses?.Count() > 0)
                {

                    driver.DriverLicenses1 = System.IO.Path.Combine(folderPath, _filesServices.GetRandomFileName() + ".webp");
                    driver.DriverLicenses2 = System.IO.Path.Combine(folderPath, _filesServices.GetRandomFileName() + ".webp");
                    if (model.DriverLicenses?.Count > 2)
                    {
                        driver.DriverLicenses3 = System.IO.Path.Combine(folderPath, _filesServices.GetRandomFileName() + ".webp");
                        driver.DriverLicenses4 = System.IO.Path.Combine(folderPath, _filesServices.GetRandomFileName() + ".webp");
                    }
                }
                _unitOfWork.Vehchiles.Add(driver);
                _unitOfWork.Save();
                _filesServices.CreateDirectory(folderPath);
                if (model.VehicleLicenses?.Count() > 0)
                {
                    _filesServices.SaveImage(driver.VehicleLicenses1, model.VehicleLicenses[0].OpenReadStream());
                    _filesServices.SaveImage(driver.VehicleLicenses2, model.VehicleLicenses[1].OpenReadStream());
                    if (model.DriverLicenses?.Count > 2)
                    {
                        _filesServices.SaveImage(driver.VehicleLicenses3, model.VehicleLicenses[2].OpenReadStream());
                        _filesServices.SaveImage(driver.VehicleLicenses4, model.VehicleLicenses[3].OpenReadStream());
                    }
                }
                if (model.DriverLicenses?.Count() > 0)
                {
                    _filesServices.SaveImage(driver.DriverLicenses1, model.DriverLicenses[0].OpenReadStream());
                    _filesServices.SaveImage(driver.DriverLicenses2, model.DriverLicenses[1].OpenReadStream());
                    if (model.DriverLicenses?.Count > 2)
                    {
                        _filesServices.SaveImage(driver.DriverLicenses3, model.DriverLicenses[2].OpenReadStream());
                        _filesServices.SaveImage(driver.DriverLicenses4, model.DriverLicenses[3].OpenReadStream());
                    }
                }

                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = driver });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
        [HttpPut("{vehicleID}")]
        public IActionResult PUT(int vehicleID, [FromForm] DtoUpdateVehchiles model)
        {
            CryptServices services = new CryptServices();
            Vehchile driver = _unitOfWork.Vehchiles.GetById(vehicleID);
            string OldImage = string.Empty, OldNationalIdcard1 = string.Empty, OldNationalIdcard2 = string.Empty;

            try
            {
                driver.VehicleColor = model.VehicleColor;
                driver.VehicleNumber = model.VehicleNumber;
                driver.VehicleModel = model.VehicleModel;

                string folderPath = "\\Uploads\\Vehchiles\\" + vehicleID;

                 
                _unitOfWork.Vehchiles.Update(driver);
                _unitOfWork.Save();
               
                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = driver });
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
                Vehchile user = _unitOfWork.Vehchiles.GetById(id);
                // user.IsDelete = true;
                if (user.DriverLicenses1 != null)
                    _filesServices.DeleteFile(user.DriverLicenses1);
                if (user.DriverLicenses2 != null)
                    _filesServices.DeleteFile(user.DriverLicenses2);
                if (user.DriverLicenses3 != null)
                    _filesServices.DeleteFile(user.DriverLicenses3);
                if (user.DriverLicenses4 != null)
                    _filesServices.DeleteFile(user.DriverLicenses4);

                if (user.VehicleLicenses1 != null)
                    _filesServices.DeleteFile(user.VehicleLicenses1);
                if (user.VehicleLicenses2 != null)
                    _filesServices.DeleteFile(user.VehicleLicenses2);
                if (user.VehicleLicenses3 != null)
                    _filesServices.DeleteFile(user.VehicleLicenses3);
                if (user.VehicleLicenses4 != null)
                    _filesServices.DeleteFile(user.VehicleLicenses4);
                _unitOfWork.Vehchiles.Remove(user);
                _unitOfWork.Save();

                return Ok(new DtoResponseModel() { State = true, Message = AppResource.lbTheOperationWasCompletedSuccessfully, Data = new { } });
            }
            catch (Exception)
            {
                return Ok(new DtoResponseModel() { State = false, Message = AppResource.lbError, Data = new { } });
            }
        }
    }
}
