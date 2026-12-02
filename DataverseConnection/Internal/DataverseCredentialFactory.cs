using System;
using Azure.Core;
using Azure.Identity;

namespace DataverseConnection.Internal
{
    /// <summary>
    /// Creates the exact Azure Identity credential requested by <see cref="DataverseOptions"/>.
    /// </summary>
    internal static class DataverseCredentialFactory
    {
        public static TokenCredential Create(DataverseOptions options, string? dataverseUrl = null)
        {
            ArgumentNullException.ThrowIfNull(options);

            if (options.TokenCredential is not null)
                return options.TokenCredential;

            var tenantId = string.IsNullOrWhiteSpace(options.TenantId) ? null : options.TenantId.Trim();

            return options.CredentialType switch
            {
                DataverseCredentialType.AzureCliCredential =>
                    new AzureCliCredential(ApplyTenant(
                        options.AzureCliCredentialOptions ?? new AzureCliCredentialOptions(), tenantId)),

                DataverseCredentialType.Broker => new BrokerTokenCredential(
                    dataverseUrl ?? options.DataverseUrl,
                    options.TokenBrokerSocket ?? throw new InvalidOperationException(
                        "DataverseTokenBrokerSocket is required for broker authentication."),
                    options.BrokerTokenCredentialOptions),

                // Interactive credentials use persistent token caching by default so the user logs in
                // as rarely as possible. Caller-supplied options are respected except for an explicit TenantId.
                DataverseCredentialType.DeviceCodeCredential =>
                    options.DeviceCodeCredentialOptions is null
                        ? PersistentCredentialCache.CreateDeviceCode(RequireDataverseUrl(dataverseUrl), tenantId)
                        : new DeviceCodeCredential(ApplyTenant(options.DeviceCodeCredentialOptions, tenantId)),

                DataverseCredentialType.InteractiveBrowserCredential =>
                    options.InteractiveBrowserCredentialOptions is null
                        ? PersistentCredentialCache.CreateInteractiveBrowser(RequireDataverseUrl(dataverseUrl), tenantId)
                        : new InteractiveBrowserCredential(ApplyTenant(options.InteractiveBrowserCredentialOptions, tenantId)),

                _ => throw new ArgumentOutOfRangeException(
                    nameof(options.CredentialType),
                    options.CredentialType,
                    "Unsupported Dataverse credential type.")
            };
        }

        private static AzureCliCredentialOptions ApplyTenant(AzureCliCredentialOptions options, string? tenantId)
        {
            if (tenantId is not null)
                options.TenantId = tenantId;
            return options;
        }

        private static DeviceCodeCredentialOptions ApplyTenant(DeviceCodeCredentialOptions options, string? tenantId)
        {
            if (tenantId is not null)
                options.TenantId = tenantId;
            return options;
        }

        private static InteractiveBrowserCredentialOptions ApplyTenant(InteractiveBrowserCredentialOptions options, string? tenantId)
        {
            if (tenantId is not null)
                options.TenantId = tenantId;
            return options;
        }

        private static string RequireDataverseUrl(string? dataverseUrl) =>
            !string.IsNullOrWhiteSpace(dataverseUrl)
                ? dataverseUrl
                : throw new InvalidOperationException(
                    "DataverseUrl is required to create a persistent interactive credential.");
    }
}
