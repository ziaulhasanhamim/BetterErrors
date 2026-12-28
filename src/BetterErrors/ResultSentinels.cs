namespace BetterErrors;

internal sealed record SuccessSentinelFault() : Fault(string.Empty, ErrorCode.Empty);

internal static class ResultSentinels
{
    internal static readonly Fault Success = new SuccessSentinelFault();
}
