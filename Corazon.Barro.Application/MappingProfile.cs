using AutoMapper;
using Corazon.Barro.Application.DTOs;
using Corazon.Barro.Domain.Entities;

namespace Corazon.Barro.Application
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<OrderCreateRequestDto, OrderHeader>();

            CreateMap<CartDetailsDto, OrderDetail>()
                .ForMember(dest => dest.OrderDetailId, opt => opt.Ignore())
                .ForMember(dest => dest.OrderHeaderId, opt => opt.Ignore())
                .ForMember(dest => dest.ProductId, opt => opt.MapFrom(src => src.ProductDto.ProductId))
                .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.ProductDto.Name))
                .ForMember(dest => dest.Price, opt => opt.MapFrom(src => src.ProductDto.Price))
                .ForMember(dest => dest.ProductImageUrl, opt => opt.MapFrom(src => src.ProductDto.ImageUrl))
                .ForMember(dest => dest.VendorId, opt => opt.MapFrom(src => src.ProductDto.CreatedByUserId));

            CreateMap<OrderDetail, OrderDetailResponseDto>();

            CreateMap<OrderHeader, OrderHeaderResponseDto>();
        }
    }
}
