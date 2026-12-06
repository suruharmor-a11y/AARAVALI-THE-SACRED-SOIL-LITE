using System;
using System.Collections.Generic;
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
    // Set these values from the Rocket Science dashboard before deploying the module.
    private const string FleetId = "SET_FLEET_ID";
    private const int BuildConfigId = 0;
    private const string DefaultRegionId = "SET_DEFAULT_REGION_ID";

    // Leave empty to use the Unity Cloud Code execution context project/environment.
    private const string RocketScienceProjectId = "";
    private const string RocketScienceEnvironmentId = "";

    private const string BaseUrl = "https://api.multiplay.dev";
    private const string ApiKeySecretName = "ROCKET_SCIENCE_MULTIPLAY_API_KEY";

    [CloudCodeFunction("Matchmaker_AllocateServer")]
    public async Task<AllocateResponse> Allocate(IExecutionContext context, AllocateRequest request)
    {
        string projectId = string.IsNullOrEmpty(RocketScienceProjectId) ? context.ProjectId : RocketScienceProjectId;
        string environmentId = string.IsNullOrEmpty(RocketScienceEnvironmentId) ? context.EnvironmentId : RocketScienceEnvironmentId;
        string requestedRegion = request.MatchmakingResults.MatchProperties.GetValueOrDefault("Region")?.ToString();
        string region = string.IsNullOrEmpty(requestedRegion) ? DefaultRegionId : requestedRegion;
        string url = $"{BaseUrl}/v4/projects/{projectId}/environments/{environmentId}/fleets/{FleetId}/allocations";

        try
        {
            var secret = await gameApiClient.SecretManager.GetSecret(context, ApiKeySecretName);
            using var client = httpClientFactory.Create(secret.Value);
            var body = new ProcessAllocationRequest
            {
                AllocationId = request.MatchId,
                BuildConfigurationId = BuildConfigId,
                RegionId = region,
                Payload = JsonConvert.SerializeObject(request.MatchmakingResults)
            };
            using var content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(url, content);
            string responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                logger.LogError("Rocket Science allocation failed: {Response}", responseContent);
                return new AllocateResponse(AllocateStatus.Error) { Message = responseContent };
            }

            ProcessAllocationResponse result = JsonConvert.DeserializeObject<ProcessAllocationResponse>(responseContent);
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
            return new AllocateResponse(AllocateStatus.Error) { Message = ex.Message };
        }
    }

    [CloudCodeFunction("Matchmaker_PollAllocation")]
    public async Task<PollResponse> Poll(IExecutionContext context, PollRequest request)
    {
        string allocationId = request.AllocationData["allocationId"]?.ToString() ?? string.Empty;
        string projectId = string.IsNullOrEmpty(RocketScienceProjectId) ? context.ProjectId : RocketScienceProjectId;
        string environmentId = string.IsNullOrEmpty(RocketScienceEnvironmentId) ? context.EnvironmentId : RocketScienceEnvironmentId;
        string url = $"{BaseUrl}/v4/projects/{projectId}/environments/{environmentId}/fleets/{FleetId}/allocations/{allocationId}";

        try
        {
            var secret = await gameApiClient.SecretManager.GetSecret(context, ApiKeySecretName);
            using var client = httpClientFactory.Create(secret.Value);
            using var response = await client.GetAsync(url);
            string responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                logger.LogError("Rocket Science allocation polling failed: {Response}", responseContent);
                return new PollResponse(PollStatus.Error) { Message = responseContent };
            }

            AllocationStatus status = JsonConvert.DeserializeObject<AllocationStatus>(responseContent);
            bool waitingForReady = status?.Readiness == true && string.IsNullOrEmpty(status.Ready);
            if (string.IsNullOrEmpty(status?.Fulfilled) || waitingForReady)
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
            return new PollResponse(PollStatus.Error) { Message = ex.Message };
        }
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
    [JsonProperty("allocationId")] public string AllocationId { get; set; }
    [JsonProperty("buildConfigurationId")] public int BuildConfigurationId { get; set; }
    [JsonProperty("regionId")] public string RegionId { get; set; }
    [JsonProperty("payload")] public string Payload { get; set; }
}

internal sealed class ProcessAllocationResponse
{
    [JsonProperty("allocationId")] public string AllocationId { get; set; }
}

internal sealed class AllocationStatus
{
    [JsonProperty("allocationId")] public string AllocationId { get; set; }
    [JsonProperty("fulfilled")] public string Fulfilled { get; set; }
    [JsonProperty("readiness")] public bool Readiness { get; set; }
    [JsonProperty("ready")] public string Ready { get; set; }
    [JsonProperty("ipv4")] public string Ipv4 { get; set; }
    [JsonProperty("gamePort")] public int GamePort { get; set; }
}
