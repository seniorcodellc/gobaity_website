using Microsoft.AspNetCore.SignalR;
using Microsoft.VisualStudio.Web.CodeGeneration.Contracts.Messaging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using YallaBaity.Areas.Api.ViewModel;
using YallaBaity.Models;

namespace YallaBaity.SignalrHubs
{
    public class ProviderHubs : Hub
    {
        public override Task OnConnectedAsync()
        {
            return base.OnConnectedAsync();
        }

        public override Task OnDisconnectedAsync(Exception exception)
        {
            return base.OnDisconnectedAsync(exception);
        }
        public async void orderCount(int count, int providerId)
        {
            await Clients.All.SendAsync("orderCountValue", count, providerId);
        }
        public async void orderDriverinfo(Driver driver, int providerId)
        {
            await Clients.All.SendAsync("orderDriverinfo", driver, providerId);
        }
        public async void TrackingDriverinfo(TrackingDriver tracking, int UserID)
        {
            await Clients.All.SendAsync("TrackingDriverinfo", tracking, UserID);
        }
        public async void orderCountNew(OrderCounter orderCounter)
        {
            await Clients.All.SendAsync("orderCountValueNew", orderCounter);
        }

        public async void AlertProvider(OrderCreation OrderCreation)
        {
            await Clients.All.SendAsync("AlertProvider", OrderCreation);
        }

        public async void AlertUser(OrderUpdate OrderUpdate)
        {
            await Clients.All.SendAsync("AlertUser", OrderUpdate);
        }
        public async void AlertChangeStutes(ChangeStutesModel changeStutesModel)
        {
            await Clients.All.SendAsync("AlertChangeStutes", changeStutesModel,changeStutesModel.UserID);
        }
    }

    public class OrderCounter
    {
        public int ProviderId { get; set; }
        public int Count { get; set; }
    }

    public class OrderCreation
    {
        public int ProviderId { get; set; }
        public int OrdersCount { get; set; }
        public int PendingCount { get; set; }
        public int PreparingCount { get; set; }
        public int PreparedCount { get; set; }
        public int DeliveringCount { get; set; }
        public int DeliveredCount { get; set; }
        public int OrderId { get; set; }
        public string RejectReason { get; set; }
        public bool? IsConfirmed { get; set; }
        public List<VmFoodOrderWithDetails> OrderDetails { get; set; }
    }

    public class OrderUpdate
    {
        public int UserId { get; set; }
        public int OrderId { get; set; }
        public int StatusId { get; set; }
        public string RejectReason { get; set; }
        public bool? IsConfirmed { get; set; }
        public List<VmFoodOrderWithDetails> OrderDetails { get; set; }
    }
    public class ChangeStutesModel
    {
        public int UserID { get; set; }
        public int? Stutasid { get; set; }
        public string Massage { get; set; }
    }
}
