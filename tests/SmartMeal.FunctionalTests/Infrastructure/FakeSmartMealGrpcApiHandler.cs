using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Sms.Test;

namespace SmartMeal.FunctionalTests.Infrastructure;

internal sealed class FakeSmartMealGrpcApiHandler : SmsTestService.SmsTestServiceClient
{
  private readonly Func<BoolValue, GetMenuResponse> _getMenu;
  private readonly Func<Order, SendOrderResponse> _sendOrder;

  public FakeSmartMealGrpcApiHandler(
    Func<BoolValue, GetMenuResponse> getMenu,
    Func<Order, SendOrderResponse> sendOrder)
  {
    _getMenu = getMenu ?? throw new ArgumentNullException(nameof(getMenu));
    _sendOrder = sendOrder ?? throw new ArgumentNullException(nameof(sendOrder));
  }

  public Order? LastOrder { get; private set; }

  public override AsyncUnaryCall<GetMenuResponse> GetMenuAsync(
    BoolValue request,
    Metadata? headers = null,
    DateTime? deadline = null,
    CancellationToken cancellationToken = default)
  {
    var responseTask = Task.FromResult(_getMenu(request));

    return new(
      responseTask,
      Task.FromResult(new Metadata()),
      () => Status.DefaultSuccess,
      () => new(),
      () => { });
  }

  public override AsyncUnaryCall<SendOrderResponse> SendOrderAsync(
    Order request,
    Metadata? headers = null,
    DateTime? deadline = null,
    CancellationToken cancellationToken = default)
  {
    LastOrder = request;
    var responseTask = Task.FromResult(_sendOrder(request));

    return new(
      responseTask,
      Task.FromResult(new Metadata()),
      () => Status.DefaultSuccess,
      () => new(),
      () => { });
  }
}
