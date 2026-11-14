using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Application.Dtos;
using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject
{
    public class GetStockMovementListDto: PagedAndSortedResultRequestDto
    {
        public StockMovementType? Type { get; set; }
        public int? ProductId { get; set; }
        public int? WarehouseId { get; set; }
    }
}
