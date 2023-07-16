using System;
using System.Collections.Generic;

#nullable disable

namespace YallaBaity.Models
{
    public partial class DriverWallet
    {
        public int UserId { get; set; }
        public decimal Balance { get; set; }

        public virtual User User { get; set; }
    }
}
