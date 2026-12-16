using Monopoly.Application.DTO.Games;
using Monopoly.Application.DTO.Requests;
using Monopoly.Application.Common;

namespace Monopoly.Application.Interfaces.Services
{
    public interface ITradingService
    {
        Task<ServiceResponse<TradeOfferDto>> GetCurrentTradeOfferAsync(Guid gameId);
        Task<ServiceResponse<TradeOfferDto>> CreateTradeOfferAsync(Guid gameId, Guid accountId, CreateTradeOfferRequest createTradeOfferRequest);
        Task<ServiceResponse<AcceptTradeDto>> AcceptTradeOfferAsync(Guid gameId, Guid accountId);
        Task<ServiceResponse<CancelTradeDto>> CancelTradeOfferAsync(Guid gameId, Guid accountId);
    }
}
