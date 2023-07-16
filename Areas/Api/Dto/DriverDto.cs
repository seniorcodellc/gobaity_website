using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using YallaBaity.Resources;

namespace YallaBaity.Areas.Api.Dto
{
    public class DriverDto
    {
        [Required(ErrorMessageResourceType = typeof(AppResource), ErrorMessageResourceName = "lbRequirdMsg")]
        public string DriverName { get; set; }
        [Required(ErrorMessageResourceType = typeof(AppResource), ErrorMessageResourceName = "lbRequirdMsg")]
        public string Password { get; set; }
        [Required(ErrorMessageResourceType = typeof(AppResource), ErrorMessageResourceName = "lbRequirdMsg")]
        [RegularExpression("^01\\d{9}$", ErrorMessageResourceType = typeof(AppResource), ErrorMessageResourceName = "lbEnterThePhoneCorrectly")]
        public string Phone { get; set; }
        public bool Gender { get; set; }
        public decimal? Age { get; set; }
        public bool IsPending { get; set; }
        public IFormFile Image { get; set; }
        public List<IFormFile> NationalIdcard { get; set; } = default;
    }
}
