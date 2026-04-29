namespace B3FixSimPoc.Core;

public sealed record SimOrderRequest(
    string ClOrdId,
    string Symbol,
    decimal Quantity,
    decimal Price,
    char Side = '1',
    char OrdType = '2',
    char TimeInForce = '0');

public sealed record SimOrderAck(
    string ClOrdId,
    string OrderId,
    string Status,
    string Details);
