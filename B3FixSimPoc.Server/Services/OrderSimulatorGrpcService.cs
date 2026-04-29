using B3FixSimPoc.Server.Fix;
using B3FixSimPoc.Server.Protos;
using Grpc.Core;

namespace B3FixSimPoc.Server.Services;

public sealed class OrderSimulatorGrpcService(B3FixApplication fixApp) : OrderSimulator.OrderSimulatorBase
{
    public override Task<OrderReply> SendOrder(OrderRequest request, ServerCallContext context)
    {
        var side = string.Equals(request.Side, "SELL", StringComparison.OrdinalIgnoreCase) ? '2' : '1';
        var ordType = string.Equals(request.OrdType, "MARKET", StringComparison.OrdinalIgnoreCase) ? '1' : '2';
        var clOrdId = string.IsNullOrWhiteSpace(request.ClOrdId) ? $"GRPC-{Guid.NewGuid():N}" : request.ClOrdId;

        var result = fixApp.SimulateInboundOrder(
            clOrdId,
            request.Symbol,
            (decimal)request.Quantity,
            (decimal)request.Price,
            side,
            ordType,
            request.AutoFill);

        return Task.FromResult(new OrderReply
        {
            Accepted = result.Accepted,
            ClOrdId = clOrdId,
            OrderId = result.OrderId,
            Status = result.Status,
            Detail = result.Detail
        });
    }
}
