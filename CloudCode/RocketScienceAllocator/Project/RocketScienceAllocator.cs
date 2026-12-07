using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Apis.Matchmaker;
using Unity.Services.CloudCode.Apis.Extensions;
using Unity.Services.CloudCode.Core;

namespace Aaravali.RocketScienceAllocator;

public sealed class ModuleConfig : ICloudCodeSetup
{
    public void Setup(ICloudCodeConfig config)
    {
        config.AddGameApiClient();
        config.Dependencies.AddSingleton<IRocketScienceHttpClientFactory, RocketScienceHttpClientFactory>();
    }
}

public sealed class RocketScienceAllocator(
    IGameApiClient gameApiClient,
    IRocketScienceHttpClientFactory httpClientFactory,
    ILogger<RocketScienceAllocator> logger) : IMatchmakerAllocator
{
    // Configure these four values as Unity Cloud Code secrets in the target environment.
    private const string ApiKeySecretName = "ROCKET_SCIENCE_MULTIPLAY_API_KEY";
    private const string FleetIdSecretName = "ROCKET_SCIENCE_MULTIPLAY_FLEET_ID";
    private const string BuildConfigSecretName = "ROCKET_SCIENCE_MULTIPLAY_BUILD_CONFIG_ID";
    private const string RegionSecretName = "ROCKET_SCIENCE_MULTIPLAY_REGION_ID";

    private const string BaseUrl = "https://api.multiplay.dev";

    [CloudCodeFunction("Matchmaker_AllocateServer")]
    public async Task<AllocateResponse> Allocate(IExecutionContext context, AllocateRequest request)
    {
        string projectId = context.ProjectId;
        string environmentId = context.EnvironmentId;

        try
        {
            if (request == null || string.IsNullOrWhiteSpace(request.MatchId))
                throw new InvalidOperationException("Matchmaker request did not contain a valid MatchId.");
            if (request.MatchmakingResults == null)
                throw new InvalidOperationException("Matchmaker request did not contain authoritative matchmaking results.");

            string fleetId = await RequireSecretAsync(context, FleetIdSecretName);
            string buildConfigValue = await RequireSecretAsync(context, BuildConfigSecretName);
            string defaultRegion = await RequireSecretAsync(context, RegionSecretName);
            if (!int.TryParse(buildConfigValue, NumberStyles.None, CultureInfo.InvariantCulture, out int buildConfigId) ||
                buildConfigId <= 0)
                throw new InvalidOperationException($"{BuildConfigSecretName} must be a positive integer.");

            string? requestedRegion = request.MatchmakingResults?.MatchProperties?
                .GetValueOrDefault("Region")?.ToString();
            string region = string.IsNullOrWhiteSpace(requestedRegion) ? defaultRegion : requestedRegion;
            string url = $"{BaseUrl}/v4/projects/{projectId}/environments/{environmentId}/fleets/{fleetId}/allocations";

            string apiKey = await RequireSecretAsync(context, ApiKeySecretName);
            using var client = httpClientFactory.Create(apiKey);
            var body = new ProcessAllocationRequest
            {
                AllocationId = request.MatchId,
                BuildConfigurationId = buildConfigId,
                RegionId = region,
                Payload = JsonConvert.SerializeObject(request.MatchmakingResults)
            };
            using var content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(url, content);
            string responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                logger.LogError("Rocket Science allocation failed with HTTP status {StatusCode}.", (int)response.StatusCode);
                return new AllocateResponse(AllocateStatus.Error) { Message = "Dedicated server allocation provider returned an error." };
            }

            ProcessAllocationResponse? result = JsonConvert.DeserializeObject<ProcessAllocationResponse>(responseContent);
            if (result == null || string.IsNullOrWhiteSpace(result.AllocationId))
                throw new InvalidOperationException("Rocket Science returned success without an allocationId.");

            return new AllocateResponse(AllocateStatus.Created)
            {
                AllocationData = new Dictionary<string, object>
                {
                    { "allocationId", result?.AllocationId ?? string.Empty },
                    { "region", region }
                }
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Rocket Science allocation request failed.");
            return new AllocateResponse(AllocateStatus.Error) { Message = "Dedicated server allocation could not be started. Check server configuration." };
        }
    }

    [CloudCodeFunction("Matchmaker_PollAllocation")]
    public async Task<PollResponse> Poll(IExecutionContext context, PollRequest request)
    {
        string projectId = context.ProjectId;
        string environmentId = context.EnvironmentId;

        try
        {
            if (request?.AllocationData == null ||
                !request.AllocationData.TryGetValue("allocationId", out object? allocationValue))
                throw new InvalidOperationException("Matchmaker allocation data did not contain allocationId.");

            string allocationId = allocationValue?.ToString() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(allocationId))
                throw new InvalidOperationException("Matchmaker allocation data did not contain allocationId.");

            string fleetId = await RequireSecretAsync(context, FleetIdSecretName);
            string apiKey = await RequireSecretAsync(context, ApiKeySecretName);
            string url = $"{BaseUrl}/v4/projects/{projectId}/environments/{environmentId}/fleets/{fleetId}/allocations/{allocationId}";
            using var client = httpClientFactory.Create(apiKey);
            using var response = await client.GetAsync(url);
            string responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                logger.LogError("Rocket Science allocation polling failed with HTTP status {StatusCode}.", (int)response.StatusCode);
                return new PollResponse(PollStatus.Error) { Message = "Dedicated server allocation status is temporarily unavailable." };
            }

            AllocationStatus? status = JsonConvert.DeserializeObject<AllocationStatus>(responseContent);
            if (status == null) return new PollResponse(PollStatus.Pending);
            bool waitingForReady = status.Readiness && string.IsNullOrEmpty(status.Ready);
            if (string.IsNullOrEmpty(status.Fulfilled) || waitingForReady)
                return new PollResponse(PollStatus.Pending);

            if (!string.IsNullOrEmpty(status.Ipv4) && status.GamePort > 0)
            {
                return new PollResponse(PollStatus.Allocated)
                {
                    AssignmentData = AssignmentData.IpPort(status.Ipv4, status.GamePort)
                };
            }

            return new PollResponse(PollStatus.Pending);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Rocket Science allocation poll failed.");
            return new PollResponse(PollStatus.Error) { Message = "Dedicated server allocation status could not be verified." };
        }
    }

    private async Task<string> RequireSecretAsync(IExecutionContext context, string secretName)
    {
        var secret = await gameApiClient.SecretManager.GetSecret(context, secretName);
        if (secret == null || string.IsNullOrWhiteSpace(secret.Value))
            throw new InvalidOperationException($"Required Cloud Code secret is missing: {secretName}");
        return secret.Value.Trim();
    }
}

public interface IRocketScienceHttpClientFactory
{
    HttpClient Create(string apiKey);
}

public sealed class RocketScienceHttpClientFactory : IRocketScienceHttpClientFactory
{
    private static readonly SocketsHttpHandler SharedHandler = new()
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
        MaxConnectionsPerServer = 300
    };

    public HttpClient Create(string apiKey)
    {
        var client = new HttpClient(SharedHandler, disposeHandler: false)
        {
            Timeout = TimeSpan.FromSeconds(10)
        };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        return client;
    }
}

internal sealed class ProcessAllocationRequest
{
    [JsonProperty("allocationId")] public string AllocationId { get; set; } = string.Empty;
    [JsonProperty("buildConfigurationId")] public int BuildConfigurationId { get; set; }
    [JsonProperty("regionId")] public string RegionId { get; set; } = string.Empty;
    [JsonProperty("payload")] public string Payload { get; set; } = string.Empty;
}

internal sealed class ProcessAllocationResponse
{
    [JsonProperty("allocationId")] public string? AllocationId { get; set; }
}

internal sealed class AllocationStatus
{
    [JsonProperty("allocationId")] public string? AllocationId { get; set; }
    [JsonProperty("fulfilled")] public string? Fulfilled { get; set; }
    [JsonProperty("readiness")] public bool Readiness { get; set; }
    [JsonProperty("ready")] public string? Ready { get; set; }
    [JsonProperty("ipv4")] public string? Ipv4 { get; set; }
    [JsonProperty("gamePort")] public int GamePort { get; set; }
}
