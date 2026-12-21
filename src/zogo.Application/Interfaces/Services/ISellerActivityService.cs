using zogo.Application.DTOs.Seller;

namespace zogo.Application.Interfaces.Services;

public interface ISellerActivityService
{
    Task<SellerActivityResponse> GetAsync(Guid sellerUserId, CancellationToken cancellationToken = default);
}
