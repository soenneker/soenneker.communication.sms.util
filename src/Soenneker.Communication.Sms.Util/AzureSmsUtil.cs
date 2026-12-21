using Soenneker.Communication.Sms.Util.Abstract;
using System.Threading.Tasks;
using Azure;
using Azure.Communication.Sms;
using Soenneker.Communication.Sms.Client.Abstract;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;

namespace Soenneker.Communication.Sms.Util;

/// <inheritdoc cref="IAzureSmsUtil"/>
public sealed class AzureSmsUtil : IAzureSmsUtil
{
    private static readonly Action<ILogger, string, Exception?> _logMessageId =
        LoggerMessage.Define<string>(LogLevel.Debug, default, "Sms id: {messageId}", new LogDefineOptions { SkipEnabledCheck = true });
    private static readonly Action<ILogger, bool, Exception?> _logResult =
        LoggerMessage.Define<bool>(LogLevel.Debug, default, "Send Result Successful: {successful}", new LogDefineOptions { SkipEnabledCheck = true });

    private readonly ISmsClientUtil _smsClientUtil;
    private readonly ILogger<AzureSmsUtil> _logger;

    public AzureSmsUtil(ISmsClientUtil smsClientUtil, ILogger<AzureSmsUtil> logger)
    {
        _smsClientUtil = smsClientUtil;
        _logger = logger;
    }

    public async ValueTask Send(string from, string to, string message)
    {
        SmsSendResult result = await SendWithResult(from, to, message);

        if (!result.Successful)
            throw new InvalidOperationException($"Azure Communication Services rejected the SMS with status {result.HttpStatusCode}.");
    }

    public async ValueTask<SmsSendResult> SendWithResult(string from, string to, string message, CancellationToken cancellationToken = default)
    {
        SmsClient client = await _smsClientUtil.Get(cancellationToken);

        Response<SmsSendResult> response = await client.SendAsync(from, to, message,
            options: new SmsSendOptions(enableDeliveryReport: true), cancellationToken: cancellationToken);

        SmsSendResult result = response.Value;

        if (_logger.IsEnabled(LogLevel.Debug))
            _logMessageId(_logger, result.MessageId, null);
        if (_logger.IsEnabled(LogLevel.Debug))
            _logResult(_logger, result.Successful, null);

        return result;
    }
}
