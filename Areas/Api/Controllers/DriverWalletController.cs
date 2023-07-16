using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using YallaBaity.Areas.Api.Dto;
using YallaBaity.Areas.Api.Repository;
using YallaBaity.Models;

namespace YallaBaity.Areas.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DriverWalletController : ControllerBase
    {
        IUnitOfWork _unitOfWork;
        public DriverWalletController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet("{userId}")]
        public IActionResult GET(int userId)
        {
            decimal walletValue = 0;
            if (_unitOfWork.DriverWallet.Any(x => x.UserId == userId))
            {
                walletValue = _unitOfWork.DriverWallet.GetAll(x => x.UserId == userId).FirstOrDefault().Balance;
            }

            return Ok(new DtoResponseModel() { State = true, Message = "", Data = walletValue });
        }
        [HttpGet]
        public IActionResult GET(int userId, int page = 0, int size = 30)
        {
            decimal walletValue = 0;
            if (_unitOfWork.DriverWallet.Any(x => x.UserId == userId))
            {
                walletValue = _unitOfWork.DriverWallet.GetAll(x => x.UserId == userId).FirstOrDefault().Balance;
            }
            return Ok(new DtoResponseModel()
            {
                State = true,
                Message = "",
                Data = new
                {
                    Balance = walletValue,
                    History = _unitOfWork.VwdriverWalletHistories.GetAll(x => x.UserId == userId).Skip(page * size).Take(size)
                }
            });
        }
        [HttpPut("{userId}")]
        public IActionResult Put(int userId, decimal amount, int effect)
        {
            DriverWallet wallet;
            bool isExist = _unitOfWork.DriverWallet.Any(x => x.UserId == userId);
            DriverWalletHistory walletHistory = new DriverWalletHistory();
            walletHistory.Effect = effect;
            walletHistory.UserId = userId;
            walletHistory.Amount = amount;
            walletHistory.Date = System.DateTime.Now;

            if (isExist)
            {
                wallet = _unitOfWork.DriverWallet.GetAll(x => x.UserId == userId).FirstOrDefault();
            }
            else
            {
                wallet = new DriverWallet() { UserId = userId, Balance = 0 };
            }

            if (effect == -1)
                wallet.Balance = wallet.Balance - amount;
            else
                wallet.Balance = wallet.Balance + amount;

            walletHistory.Balance = wallet.Balance;

            if (!isExist)
                _unitOfWork.DriverWallet.Add(wallet);
            else
                _unitOfWork.DriverWallet.Update(wallet);

            _unitOfWork.DriverWalletHistories.Add(walletHistory);
            _unitOfWork.Save();

            return Ok(new DtoResponseModel() { State = true, Message = "", Data = wallet.Balance });
        }
    }
}