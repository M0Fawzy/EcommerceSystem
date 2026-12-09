using Acme.MyProject.Entities;
using Riok.Mapperly.Abstractions;
using Volo.Abp.AuditLogging;
using Volo.Abp.Identity;
using Volo.Abp.Mapperly;

namespace Acme.MyProject;

// ===================== PRODUCT =====================

[Mapper]
public partial class ProductToProductDtoMapper : MapperBase<Product, ProductDto>
{
    [MapProperty(nameof(Product.CategoryProducts), nameof(ProductDto.CategoryNames))]
    [MapProperty(nameof(Product.CategoryProducts), nameof(ProductDto.CategoryIds))]
    [MapProperty(nameof(Product.OfferProducts), nameof(ProductDto.OfferNames))]
    [MapProperty(nameof(Product.OfferProducts), nameof(ProductDto.OfferIds))]
    [MapperIgnoreTarget(nameof(ProductDto.AverageRating))]
    [MapperIgnoreTarget(nameof(ProductDto.RatingCount))]


    [MapProperty(new[] { nameof(Product.Inventory), nameof(Inventory.CurrentStock) }, new[] { nameof(ProductDto.CurrentStock) })]
    [MapperIgnoreTarget(nameof(ProductDto.ImageIds))]
    public override partial ProductDto Map(Product source);
    public override partial void Map(Product source, ProductDto destination);

    private string MapCategoryProductToName(CategoryProduct cp) => cp.Category.Name;
    private string MapOfferProductToName(OfferProduct cp) => cp.Offer.Name;

    private int MapCategoryProductToId(CategoryProduct cp) => cp.CategoryId;
    private int MapOfferProductToId(OfferProduct op) => op.OfferId;
}

[Mapper]
public partial class CreateEditProductDtoToProductMapper : MapperBase<CreateEditProductDto, Product>
{
    public override partial Product Map(CreateEditProductDto source);
    public override partial void Map(CreateEditProductDto source, Product destination);
}

// ===================== CATEGORY =====================

[Mapper]
public partial class CategoryToCategoryDtoMapper : MapperBase<Category, CategoryDto>
{
    [MapProperty(new[] { nameof(Category.Parent), nameof(Category.Parent.Name) }, new[] { nameof(CategoryDto.ParentName) })]
    public override partial CategoryDto Map(Category source);
    public override partial void Map(Category source, CategoryDto destination);
}

[Mapper]
public partial class CreateEditCategoryDtoToCategoryMapper : MapperBase<CreateEditCategoryDto, Category>
{
    public override partial Category Map(CreateEditCategoryDto source);
    public override partial void Map(CreateEditCategoryDto source, Category destination);
}

// ===================== ANSWER =====================

[Mapper]
public partial class AnswerToAnswerDtoMapper : MapperBase<Answer, AnswerDto>
{
    [MapProperty(new[] { nameof(Answer.QuestionOption), nameof(QuestionOption.OptionText) }, new[] { nameof(AnswerDto.QuestionOptionText) })]
    [MapProperty(new[] { nameof(Answer.User), nameof(IdentityUser.UserName) }, new[] { nameof(AnswerDto.UserName) })]
    public override partial AnswerDto Map(Answer source);
    public override partial void Map(Answer source, AnswerDto destination);
}

[Mapper]
public partial class CreateEditAnswerDtoToAnswerMapper : MapperBase<CreateEditAnswerDto, Answer>
{

    public override partial Answer Map(CreateEditAnswerDto source);
    public override partial void Map(CreateEditAnswerDto source, Answer destination);
}

// ===================== QUESTION =====================

[Mapper]
public partial class QuestionToQuestionDtoMapper : MapperBase<Question, QuestionDto>
{
    private readonly AnswerToAnswerDtoMapper _answerMapper;

    public QuestionToQuestionDtoMapper(AnswerToAnswerDtoMapper answerMapper)
    {
        _answerMapper = answerMapper;
    }

    [MapProperty(new[] { nameof(Question.Product), nameof(Question.Product.Name) }, new[] { nameof(QuestionDto.ProductName) })]
    [MapProperty(nameof(Question.Options), nameof(QuestionDto.Options))]
    [MapProperty(nameof(Question.Answers), nameof(QuestionDto.Answers))]
    public override partial QuestionDto Map(Question source);
    public override partial void Map(Question source, QuestionDto destination);

    private QuestionOptionDto MapOptionToDto(QuestionOption qo) => new QuestionOptionDto { Id = qo.Id, OptionText = qo.OptionText };
    private AnswerDto MapAnswerToDto(Answer a) => _answerMapper.Map(a);
}

[Mapper]
public partial class CreateEditQuestionDtoToQuestionMapper : MapperBase<CreateEditQuestionDto, Question>
{
    [MapperIgnoreTarget(nameof(Question.Options))]
    public override partial Question Map(CreateEditQuestionDto source);
    public override partial void Map(CreateEditQuestionDto source, Question destination);
}

// ===================== ORDERPRODUCT (output-only, nested) =====================

[Mapper(PropertyNameMappingStrategy = PropertyNameMappingStrategy.CaseInsensitive)]
public partial class OrderProductToOrderProductDtoMapper : MapperBase<OrderProduct, OrderProductDto>
{
    [MapProperty(new[] { nameof(OrderProduct.Product), nameof(Product.Name) }, new[] { nameof(OrderProductDto.ProductName) })]
    [MapProperty(new[] { nameof(OrderProduct.Offer), nameof(Offer.Name) }, new[] { nameof(OrderProductDto.OfferName) })]

    public override partial OrderProductDto Map(OrderProduct source);
    public override partial void Map(OrderProduct source, OrderProductDto destination);
}

// ===================== ORDER =====================

[Mapper]
public partial class OrderToOrderDtoMapper : MapperBase<Order, OrderDto>
{
    private readonly OrderProductToOrderProductDtoMapper _orderProductMapper;

    public OrderToOrderDtoMapper(OrderProductToOrderProductDtoMapper orderProductMapper)
    {
        _orderProductMapper = orderProductMapper;
    }

    [MapProperty(nameof(Order.OrderProducts), nameof(OrderDto.ProductInfo))]
    [MapProperty(new[] { nameof(Order.Carrier), nameof(Carrier.Name) }, new[] { nameof(OrderDto.CarrierName) })]
    [MapProperty(new[] { nameof(Order.Carrier), nameof(Carrier.Phone) }, new[] { nameof(OrderDto.CarrierPhone) })]
    [MapProperty(new[] { nameof(Order.DeliveryAgent), nameof(DeliveryAgent.User), nameof(IdentityUser.UserName) }, new[] { nameof(OrderDto.DeliveryAgentName) })]
    [MapProperty(new[] { nameof(Order.DeliveryAgent), nameof(DeliveryAgent.User), nameof(IdentityUser.PhoneNumber) }, new[] { nameof(OrderDto.DeliveryAgentPhone) })]
    public override partial OrderDto Map(Order source);
    public override partial void Map(Order source, OrderDto destination);

    private OrderProductDto MapOrderProductToDto(OrderProduct op) => _orderProductMapper.Map(op);
}

[Mapper]
public partial class CreateEditOrderDtoToOrderMapper : MapperBase<CreateEditOrderDto, Order>
{
    public override partial Order Map(CreateEditOrderDto source);
    public override partial void Map(CreateEditOrderDto source, Order destination);
}

// ===================== CART =====================

[Mapper]
public partial class CartToCartDtoMapper : MapperBase<Cart, CartDto>
{
    [MapProperty(new[] { nameof(Cart.Product), nameof(Product.Name) }, new[] { nameof(CartDto.ProductName) })]
    [MapProperty(new[] { nameof(Cart.Offer), nameof(Offer.Name) }, new[] { nameof(CartDto.OfferName) })]
    [MapProperty(new[] { nameof(Cart.Offer), nameof(Offer.Price) }, new[] { nameof(CartDto.OfferPrice) })]


    [MapProperty(new[] { nameof(Cart.Product), nameof(Product.Price) }, new[] { nameof(CartDto.ProductPrice) })]
    public override partial CartDto Map(Cart source);
    public override partial void Map(Cart source, CartDto destination);
}

[Mapper]
public partial class CreateEditCartDtoToCartMapper : MapperBase<CreateEditCartDto, Cart>
{
    public override partial Cart Map(CreateEditCartDto source);
    public override partial void Map(CreateEditCartDto source, Cart destination);
}


[Mapper]
public partial class AuditLogToLogsDtoMapper : MapperBase<AuditLog, LogsDto>
{
    [MapProperty(nameof(AuditLog.UserName), nameof(LogsDto.Username))]
    public override partial LogsDto Map(AuditLog source);
    public override partial void Map(AuditLog source, LogsDto destination);
}
// ===================== ENTITY CHANGE =====================

[Mapper]
public partial class EntityChangeToEntityChangesDtoMapper : MapperBase<EntityChange, EntityChangesDto>
{
    public override partial EntityChangesDto Map(EntityChange source);
    public override partial void Map(EntityChange source, EntityChangesDto destination);
}
[Mapper]
public partial class AuditLogActionToLogsActionDtoMapper : MapperBase<AuditLogAction, LogsActionDto>
{
    public override partial LogsActionDto Map(AuditLogAction source);
    public override partial void Map(AuditLogAction source, LogsActionDto destination);
}

[Mapper]
public partial class AuditLogToLogsDetailsDtoMapper : MapperBase<AuditLog, LogsDetailsDto>
{
    private readonly AuditLogActionToLogsActionDtoMapper _actionMapper;

    public AuditLogToLogsDetailsDtoMapper(AuditLogActionToLogsActionDtoMapper actionMapper)
    {
        _actionMapper = actionMapper;
    }

    [MapProperty(nameof(AuditLog.UserName), nameof(LogsDetailsDto.Username))]
    public override partial LogsDetailsDto Map(AuditLog source);
    public override partial void Map(AuditLog source, LogsDetailsDto destination);

    private LogsActionDto MapActionToDto(AuditLogAction a) => _actionMapper.Map(a);
}
// ===================== Inventory =====================
[Mapper]

public partial class InventoryDtoMapper : MapperBase<Inventory, InventoryDto>
{
    [MapperIgnoreTarget(nameof(InventoryDto.Warehouses))]
    [MapProperty(new[] {nameof(Inventory.Product),nameof(Product.Name)},new[] { nameof(InventoryDto.ProductName)})]
    public override partial InventoryDto Map(Inventory source);
    public override partial void Map(Inventory source, InventoryDto destination);
}

// ===================== Offer =====================
[Mapper]
public partial class OfferDtoMapper : MapperBase<Offer, OfferDto>
{
    [MapProperty(nameof(Offer.OfferProducts), nameof(OfferDto.ProductNames))]
    public override partial OfferDto Map(Offer source);
    public override partial void Map(Offer source, OfferDto destination);
    private string MapOfferProductToName(OfferProduct op) => op.Product?.Name ?? "";
}
[Mapper]
public partial class createeditOfferDtoMapper : MapperBase<CreateEditOfferDto, Offer>
{
    public override partial Offer Map(CreateEditOfferDto source);
    public override partial void Map(CreateEditOfferDto source, Offer destination);
}