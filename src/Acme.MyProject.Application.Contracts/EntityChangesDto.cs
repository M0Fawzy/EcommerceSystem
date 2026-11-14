using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Application.Dtos;

namespace Acme.MyProject
{
    public class EntityChangesDto : EntityDto<Guid>
    {
        public DateTime ChangeTime { get; set; }
        public String? EntityTypeFullName { get; set; }

    }
}
