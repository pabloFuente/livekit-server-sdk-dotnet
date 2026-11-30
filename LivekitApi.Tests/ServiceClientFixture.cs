using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;
using LiveKit.TestSupport;
using Newtonsoft.Json.Linq;

namespace Livekit.Server.Sdk.Dotnet.Test;

public static class TestConstants
{
    public const string ROOM_NAME = "test-room";
    public const string ROOM_METADATA = "room-metadata";
    public const string PARTICIPANT_IDENTITY = "test-participant";
}

public class ServiceClientFixture : IDisposable
{
    public const string TEST_HTTP_URL = "http://localhost:7880";
    public const string TEST_API_KEY = "devkey";
    public const string TEST_API_SECRET = "secretsecretsecretsecretsecretsecretsecret";

    // A branch, not a version, on purpose: these tests follow features that livekit/protocol
    // releases before a server release ships them. The other images are pinned in
    // test-images/Dockerfile, which Dependabot bumps
    private const string LIVEKIT_SERVER_IMAGE = "livekit/livekit-server:master";
    private static string LIVEKIT_EGRESS_IMAGE => TestImages.Get("egress");
    private static string LIVEKIT_INGRESS_IMAGE => TestImages.Get("ingress");
    private static string LIVEKIT_SIP_IMAGE => TestImages.Get("sip");
    private static string LIVEKIT_CLI_IMAGE => TestImages.Get("livekit-cli");
    private static string REDIS_IMAGE => TestImages.Get("redis");

    private string egressYaml =
        @"api_key: "
        + TEST_API_KEY
        + @"
api_secret: "
        + TEST_API_SECRET
        + @"
ws_url: {WS_URL}
insecure: true
health_port: 9091
redis:
    address: {REDIS_ADDRESS}";

    private string ingressYaml =
        @"api_key: "
        + TEST_API_KEY
        + @"
api_secret: "
        + TEST_API_SECRET
        + @"
ws_url: {WS_URL}
redis:
    address: {REDIS_ADDRESS}
rtmp_port: 1935
whip_port: 8085
http_relay_port: 9090
health_port: 9091";

    private string sipYaml =
        @"api_key: "
        + TEST_API_KEY
        + @"
api_secret: "
        + TEST_API_SECRET
        + @"
ws_url: {WS_URL}
redis:
    address: {REDIS_ADDRESS}
sip_port: 5060
rtp_port: 10000-20000";

    private IContainer redisContainer;
    private IContainer livekitServerContainer;
    private IContainer egressContainer;
    private IContainer ingressContainer;
    private IContainer sipContainer;

    public ServiceClientFixture()
    {
        // Redis
        redisContainer = new ContainerBuilder(REDIS_IMAGE)
            .WithName("redis")
            .WithPortBinding(6379, 6379)
            .WithAutoRemove(true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilExternalTcpPortIsAvailable(6379))
            .Build();
        redisContainer.StartAsync().Wait();
        // Livekit server
        livekitServerContainer = new ContainerBuilder(LIVEKIT_SERVER_IMAGE)
            .WithName("livekit-server")
            .WithAutoRemove(true)
            .WithEnvironment("LIVEKIT_KEYS", TEST_API_KEY + ": " + TEST_API_SECRET)
            .WithEnvironment("LIVEKIT_REDIS_ADDRESS", redisContainer.IpAddress + ":6379")
            .WithPortBinding(7880, 7880)
            .DependsOn(redisContainer)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilExternalTcpPortIsAvailable(7880))
            .WithWaitStrategy(
                Wait.ForUnixContainer()
                    .UntilHttpRequestIsSucceeded(r =>
                        r.ForPort(7880).ForPath("/").ForStatusCode(HttpStatusCode.OK)
                    )
            )
            .Build();
        livekitServerContainer.StartAsync().Wait();
        // Egress
        var egressConfigPath = GetTempFilePathWithExtension(".yaml");
        File.WriteAllText(
            egressConfigPath,
            egressYaml
                .Replace("{WS_URL}", "ws://" + livekitServerContainer.IpAddress + ":7880")
                .Replace("{REDIS_ADDRESS}", redisContainer.IpAddress + ":6379")
        );
        egressContainer = new ContainerBuilder(LIVEKIT_EGRESS_IMAGE)
            .WithName("egress")
            .WithAutoRemove(true)
            .WithBindMount(egressConfigPath, "/config.yaml")
            .WithEnvironment("EGRESS_CONFIG_FILE", "/config.yaml")
            .WithPortBinding(9091, true)
            .DependsOn(redisContainer)
            .DependsOn(livekitServerContainer)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilExternalTcpPortIsAvailable(9091))
            .WithWaitStrategy(
                Wait.ForUnixContainer()
                    .UntilHttpRequestIsSucceeded(request =>
                        request.ForPort(9091).ForPath("/").ForStatusCode(HttpStatusCode.OK)
                    )
            )
            .Build();
        // Ingress
        var ingressConfigPath = GetTempFilePathWithExtension(".yaml");
        File.WriteAllText(
            ingressConfigPath,
            ingressYaml
                .Replace("{WS_URL}", "ws://" + livekitServerContainer.IpAddress + ":7880")
                .Replace("{REDIS_ADDRESS}", redisContainer.IpAddress + ":6379")
        );
        ingressContainer = new ContainerBuilder(LIVEKIT_INGRESS_IMAGE)
            .WithName("ingress")
            .WithAutoRemove(true)
            .WithBindMount(ingressConfigPath, "/config.yaml")
            .WithEnvironment("INGRESS_CONFIG_FILE", "/config.yaml")
            .WithPortBinding(9091, true)
            .DependsOn(redisContainer)
            .DependsOn(livekitServerContainer)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilExternalTcpPortIsAvailable(9091))
            .WithWaitStrategy(
                Wait.ForUnixContainer()
                    .UntilHttpRequestIsSucceeded(request =>
                        request.ForPort(9091).ForPath("/").ForStatusCode(HttpStatusCode.OK)
                    )
            )
            .Build();
        // Sip
        sipYaml = sipYaml
            .Replace("{WS_URL}", "ws://" + livekitServerContainer.IpAddress + ":7880")
            .Replace("{REDIS_ADDRESS}", redisContainer.IpAddress + ":6379");
        sipContainer = new ContainerBuilder(LIVEKIT_SIP_IMAGE)
            .WithName("sip")
            .WithAutoRemove(true)
            .WithEnvironment("SIP_CONFIG_BODY", sipYaml)
            .WithPortBinding(5060, true)
            .DependsOn(redisContainer)
            .DependsOn(livekitServerContainer)
            .WithWaitStrategy(
                Wait.ForUnixContainer().UntilMessageIsLogged(".*sip signaling listening on.*")
            )
            .Build();

        Task.WaitAll(
            egressContainer.StartAsync(),
            ingressContainer.StartAsync(),
            sipContainer.StartAsync()
        );
    }

    public void Dispose()
    {
        var tasks = new List<Task>();
        if (redisContainer != null)
        {
            tasks.Add(redisContainer.DisposeAsync().AsTask());
        }
        if (livekitServerContainer != null)
        {
            tasks.Add(livekitServerContainer.DisposeAsync().AsTask());
        }
        if (egressContainer != null)
        {
            tasks.Add(egressContainer.DisposeAsync().AsTask());
        }
        if (ingressContainer != null)
        {
            tasks.Add(ingressContainer.DisposeAsync().AsTask());
        }
        if (sipContainer != null)
        {
            tasks.Add(sipContainer.DisposeAsync().AsTask());
        }
        Task.WhenAll(tasks).Wait();
    }

    public async Task JoinParticipant(string roomName, string participantIdentity)
    {
        await RunLivekitCliCommand(
            ["room", "join", "--identity", participantIdentity, roomName],
            Wait.ForUnixContainer().UntilMessageIsLogged(".*connected to room.*" + roomName + ".*")
        );
    }

    public async Task PublishVideoTrackInRoom(
        RoomServiceClient client,
        string roomName,
        string participantIdentity
    )
    {
        await RunLivekitCliCommand(
            ["room", "join", "--identity", participantIdentity, "--publish-demo", roomName],
            Wait.ForUnixContainer().UntilMessageIsLogged(".*published simulcast track.*")
        );
        // Wait for participant to have tracks up to 10 seconds
        ParticipantInfo? participant = null;
        var timeout = DateTime.Now.AddSeconds(10);
        while ((participant == null || participant.Tracks.Count == 0) && DateTime.Now < timeout)
        {
            participant = await client.GetParticipant(
                new RoomParticipantIdentity { Room = roomName, Identity = participantIdentity }
            );
            if (participant.Tracks.Count == 0)
            {
                await Task.Delay(500);
            }
        }
        Assert.NotNull(participant);
        if (participant.Tracks.Count == 0)
        {
            Assert.Fail("Participant has no tracks");
        }
    }

    private async Task RunLivekitCliCommand(
        string[] args,
        IWaitForContainerOS? waitForContainerOS = null
    )
    {
        var uri = new UriBuilder(
            "http",
            livekitServerContainer.IpAddress,
            livekitServerContainer.GetMappedPublicPort(7880)
        ).Uri;
        var url = uri.ToString().TrimEnd('/');
        string[] commands =
        {
            "--url",
            url,
            "--api-key",
            TEST_API_KEY,
            "--api-secret",
            TEST_API_SECRET,
        };
        commands = commands.Concat(args).ToArray();
        var lkContainerBuilder = new ContainerBuilder(LIVEKIT_CLI_IMAGE)
            .WithAutoRemove(true)
            .DependsOn(livekitServerContainer)
            .WithCommand(commands);
        if (waitForContainerOS != null)
        {
            lkContainerBuilder = lkContainerBuilder.WithWaitStrategy(waitForContainerOS);
        }
        var livekitClientContainer = lkContainerBuilder.Build();
        await livekitClientContainer.StartAsync();
        return;
    }

    private string GetTempFilePathWithExtension(string extension)
    {
        var path = Path.GetTempPath();
        var fileName = Path.ChangeExtension(Guid.NewGuid().ToString(), extension);
        return Path.Combine(path, fileName);
    }
}

public class TestHttpMessageHandler : HttpMessageHandler
{
    public HttpRequestMessage? LastRequest { get; private set; }
    public HttpResponseMessage? LastResponse { get; private set; }

    // Read while the request is in flight, as the client disposes the content afterwards
    public byte[]? LastRequestBody { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        LastRequest = request;
        LastRequestBody =
            request.Content != null ? await request.Content.ReadAsByteArrayAsync() : null;

        // Return an empty but valid protobuf message for any service client.
        var emptyContent = new ByteArrayContent(new byte[0]);
        emptyContent.Headers.ContentType = new MediaTypeHeaderValue("application/protobuf");

        var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = emptyContent,
        };

        if (request.Headers.Contains("X-Test-Random-Out"))
            response.Headers.Add(
                "X-Test-Random-In",
                request.Headers.GetValues("X-Test-Random-Out")
            );

        response.Headers.Add("X-Test-Handler", "CustomHttpClientUsed");
        LastResponse = response;

        return response;
    }

    // Video grant of the bearer token sent in the last request
    public JObject LastVideoGrant()
    {
        Assert.NotNull(LastRequest?.Headers.Authorization);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(
            LastRequest.Headers.Authorization.Parameter!
        );
        var videoPayload = jwt.Payload["video"]?.ToString();
        Assert.NotNull(videoPayload);
        return JObject.Parse(videoPayload);
    }

    // SIP grant of the bearer token sent in the last request
    public JObject LastSipGrant()
    {
        Assert.NotNull(LastRequest?.Headers.Authorization);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(
            LastRequest.Headers.Authorization.Parameter!
        );
        var sipPayload = jwt.Payload["sip"]?.ToString();
        Assert.NotNull(sipPayload);
        return JObject.Parse(sipPayload);
    }
}

[CollectionDefinition("Integration tests")]
public class IntegrationTestsCollection : ICollectionFixture<ServiceClientFixture>
{
    // This class has no code, and is never created.
    // Its purpose is to be the place to apply [CollectionDefinition]
    // and all the ICollectionFixture<> interfaces.
}
