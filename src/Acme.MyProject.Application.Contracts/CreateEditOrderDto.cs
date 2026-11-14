using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Acme.MyProject
{
    public class CreateEditOrderDto
    {
        [Required]
        public string? Name { get; set; }
        public string? Address { get; set; }
        public string? PhoneNumber { get; set; }
        [Required]
        public string? Payment { get; set; }
        public string? MapLink { get; set; }

    }
}
