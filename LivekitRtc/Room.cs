// author: https://github.com/pabloFuente

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using LiveKit.Proto;
using LiveKit.Rtc.Internal;

namespace LiveKit.Rtc
{
    /// <summary>
    /// Room options for connecting to a LiveKit room.
    /// </summary>
    public class RoomOptions
    {
        /// <summary>
        /// Whether to subscribe automatically to every track the remote participants publish. Defaults to
        /// true.
        /// </summary>
        public bool AutoSubscribe { get; set; } = true;

        /// <summary>
        /// Whether to enable dynacast, which pauses the video layers no subscriber receives and makes
        /// <see cref="LocalDataTrack.TryPush"/> drop the frames of a data track that no participant
        /// subscribes to. Defaults to false.
        /// </summary>
        public bool Dynacast { get; set; } = false;

        /// <summary>
        /// Whether to enable adaptive stream, which adapts the quality of subscribed video to how it is
        /// consumed. Defaults to false.
        /// </summary>
        public bool AdaptiveStream { get; set; } = false;

        /// <summary>
        /// Number of times the connection is retried before <see cref="Room.ConnectAsync"/> fails. Defaults
        /// to 3.
        /// </summary>
        public uint JoinRetries { get; set; } = 3;

        /// <summary>
        /// End-to-end encryption options. Null, the default, disables encryption.
        /// </summary>
        public E2EEOptions? E2EE { get; set; }

        /// <summary>
        /// WebRTC configuration of the connection: which ICE candidates to use (for example only TURN
        /// relays), how to gather them and which ICE servers to use. Null, the default, keeps the
        /// defaults: every candidate type and the ICE servers the LiveKit server provides.
        /// </summary>
        public RtcConfiguration? RtcConfig { get; set; }

        /// <summary>
        /// Timeout of each signal connection attempt; <see cref="JoinRetries"/> sets how many attempts
        /// are made. Null, the default, waits 5 seconds.
        /// </summary>
        public TimeSpan? ConnectTimeout { get; set; }

        /// <summary>
        /// Whether to publish and subscribe over a single peer connection, when the server supports
        /// it, instead of one peer connection for each. Null, the default, keeps the default of the
        /// native SDK, a single peer connection.
        /// </summary>
        public bool? SinglePeerConnection { get; set; }

        /// <summary>
        /// Options of the incoming data streams. Null, the default, keeps the defaults.
        /// </summary>
        public DataStreamOptions? DataStream { get; set; }

        /// <summary>
        /// Whether to negotiate FlexFEC (forward error correction) for video with the server. When
        /// enabled, video tracks published without simulcast send the protection of
        /// <see cref="TrackPublishOptions.Fec"/> (adaptive when unset) and subscribed video tracks
        /// request adaptive repair packets from the server (with <see cref="AdaptiveStream"/>, they
        /// request none, so the video layer the server picks is unchanged). When false, FlexFEC
        /// is negotiated in neither direction and <see cref="TrackPublishOptions.Fec"/> has no
        /// effect. Null, the default, keeps the default of the native SDK: enabled.
        /// </summary>
        public bool? FlexFec { get; set; }

        internal Proto.RoomOptions ToProto()
        {
            var proto = new Proto.RoomOptions
            {
                AutoSubscribe = AutoSubscribe,
                Dynacast = Dynacast,
                AdaptiveStream = AdaptiveStream,
                JoinRetries = JoinRetries,
            };

            // Without this the FFI ConnectRequest carries no E2EE configuration, the Rust SDK
            // never attaches frame cryptors, and media is silently sent/received in plaintext.
            if (E2EE != null)
            {
                proto.Encryption = E2EE.ToProto();
            }

            if (RtcConfig != null)
            {
                proto.RtcConfig = RtcConfig.ToProto();
            }

            if (ConnectTimeout.HasValue)
            {
                var milliseconds = Math.Ceiling(ConnectTimeout.Value.TotalMilliseconds);
                if (milliseconds <= 0)
                    throw new ArgumentOutOfRangeException(
                        nameof(ConnectTimeout),
                        ConnectTimeout,
                        "The connect timeout must be positive."
                    );
                proto.ConnectTimeoutMs = (ulong)milliseconds;
            }

            if (SinglePeerConnection.HasValue)
            {
                proto.SinglePeerConnection = SinglePeerConnection.Value;
            }

            if (DataStream != null)
            {
                proto.DataStream = DataStream.ToProto();
            }

            if (FlexFec.HasValue)
            {
                proto.FlexFec = FlexFec.Value;
            }

            return proto;
        }
    }

    /// <summary>
    /// WebRTC configuration of a room connection, set in <see cref="RoomOptions.RtcConfig"/>. Every
    /// property left unset keeps its default.
    /// </summary>
    /// <example>
    /// Use only TURN relays, for example behind a firewall that only lets TURN traffic through:
    /// <code language="csharp">
    /// var options = new RoomOptions
    /// {
    ///     RtcConfig = new RtcConfiguration { IceTransportType = IceTransportType.TransportRelay },
    /// };
    /// await room.ConnectAsync(url, token, options);
    /// </code>
    /// </example>
    public class RtcConfiguration
    {
        /// <summary>
        /// Which ICE candidates the connection may use: <see cref="Proto.IceTransportType.TransportRelay"/>
        /// only TURN relays, <see cref="Proto.IceTransportType.TransportNohost"/> every candidate but the
        /// host ones, <see cref="Proto.IceTransportType.TransportAll"/> all of them. Null, the default,
        /// uses all of them. Relays need a TURN server: the LiveKit server provides its own when TURN is
        /// enabled in its configuration, or set <see cref="IceServers"/>.
        /// </summary>
        public Proto.IceTransportType? IceTransportType { get; set; }

        /// <summary>
        /// Whether ICE candidates are gathered once or continually, as the network changes. Null, the
        /// default, gathers them continually.
        /// </summary>
        public Proto.ContinualGatheringPolicy? ContinualGatheringPolicy { get; set; }

        /// <summary>
        /// STUN and TURN servers to use instead of the ones the LiveKit server provides, which are
        /// replaced, not extended. Empty, the default, uses the ones of the LiveKit server.
        /// </summary>
        public IList<Proto.IceServer> IceServers { get; set; } = new List<Proto.IceServer>();

        internal Proto.RtcConfig ToProto()
        {
            var proto = new Proto.RtcConfig();

            if (IceTransportType.HasValue)
            {
                // The native SDK aborts the process on a value it does not know
                if (!Enum.IsDefined(typeof(Proto.IceTransportType), IceTransportType.Value))
                    throw new ArgumentOutOfRangeException(
                        nameof(IceTransportType),
                        IceTransportType.Value,
                        "Unknown ICE transport type."
                    );
                proto.IceTransportType = IceTransportType.Value;
            }

            if (ContinualGatheringPolicy.HasValue)
            {
                if (
                    !Enum.IsDefined(
                        typeof(Proto.ContinualGatheringPolicy),
                        ContinualGatheringPolicy.Value
                    )
                )
                    throw new ArgumentOutOfRangeException(
                        nameof(ContinualGatheringPolicy),
                        ContinualGatheringPolicy.Value,
                        "Unknown continual gathering policy."
                    );
                proto.ContinualGatheringPolicy = ContinualGatheringPolicy.Value;
            }

            if (IceServers != null)
            {
                foreach (var server in IceServers)
                {
                    if (server == null || server.Urls.Count == 0)
                        throw new ArgumentException(
                            "Every ICE server needs at least one URL.",
                            nameof(IceServers)
                        );
                    proto.IceServers.Add(server.Clone());
                }
            }

            return proto;
        }
    }

    /// <summary>
    /// Options of the incoming data streams of a room, set in <see cref="RoomOptions.DataStream"/>.
    /// </summary>
    public class DataStreamOptions
    {
        /// <summary>
        /// Maximum size in bytes, once decompressed, of one incoming text or byte stream. A longer
        /// stream ends with a <see cref="StreamException"/> on the reader. Null, the default, keeps the
        /// limit of the native SDK.
        /// </summary>
        public long? MaxPayloadByteLength { get; set; }

        internal Proto.RoomDataStreamOptions ToProto()
        {
            var proto = new Proto.RoomDataStreamOptions();
            if (MaxPayloadByteLength.HasValue)
            {
                if (MaxPayloadByteLength.Value <= 0)
                    throw new ArgumentOutOfRangeException(
                        nameof(MaxPayloadByteLength),
                        MaxPayloadByteLength.Value,
                        "The maximum payload length must be positive."
                    );
                proto.MaxPayloadByteLength = (ulong)MaxPayloadByteLength.Value;
            }
            return proto;
        }
    }

    /// <summary>
    /// A connection to a LiveKit room: joins it with <see cref="ConnectAsync"/>, exposes the local and remote
    /// participants and their tracks, and raises an event for every change.
    /// </summary>
    /// <example>
    /// <code language="csharp">
    /// using var room = new Room();
    /// room.ParticipantConnected += (sender, participant) =>
    ///     Console.WriteLine($"{participant.Identity} joined");
    /// room.TrackSubscribed += (sender, e) =>
    ///     Console.WriteLine($"Subscribed to {e.Track.Name} of {e.Participant.Identity}");
    ///
    /// await room.ConnectAsync("wss://my.livekit.instance", token);
    ///
    /// // Publish an audio track and feed it 10 ms frames of 16-bit PCM
    /// var source = new AudioSource(48000, 1);
    /// var track = LocalAudioTrack.Create("microphone", source);
    /// await room.LocalParticipant!.PublishTrackAsync(track);
    /// await source.CaptureFrameAsync(new AudioFrame(new short[480], 48000, 1, 480));
    ///
    /// await room.DisconnectAsync();
    /// </code>
    /// </example>
    public class Room : IDisposable
    {
        private FfiHandle? _roomHandle;
        private readonly Dictionary<string, RemoteParticipant> _remoteParticipants;
        private readonly object _lock = new object();
        private readonly SemaphoreSlim _ffiEventLock = new SemaphoreSlim(1, 1);
        private bool _disposed;

        // CleanupOnDisconnect runs at most once per connection: DisconnectAsync and the FFI's
        // Disconnected room event both reach it
        private int _cleanedUp;

        // Each ConnectAsync starts a new generation. The cleanup a disconnection defers to the event
        // chain only applies to its own generation: DisconnectAsync returns before the chain runs
        // it, so a ConnectAsync right after would otherwise have its listener and participants
        // removed by the previous connection's cleanup. Guarded by _connectionLock, as is the
        // listener subscription.
        private readonly object _connectionLock = new object();
        private int _connectionGeneration;

        // 1 while a ConnectAsync call is in progress: a second one would open another native
        // connection that the room could not track
        private int _connecting;

        // The disconnection in progress, shared by concurrent DisconnectAsync, Disconnect and
        // Dispose calls. Guarded by _connectionLock.
        private Task? _disconnecting;

        // Native handles of connections that ended but whose event stream has not: the FFI keeps
        // emitting events for a closing room until its end-of-stream event, and some carry native
        // handles (a participant, a publication, a track, a data buffer) that leak unless someone
        // releases them. The room keeps listening until then. Guarded by _connectionLock.
        private readonly HashSet<ulong> _endedRoomHandles = new HashSet<ulong>();

        // Connections whose end-of-stream event came before their cleanup, which then has nothing
        // to drain. Guarded by _connectionLock.
        private readonly HashSet<ulong> _endedStreams = new HashSet<ulong>();

        // How long an ended connection is drained if its end-of-stream event never comes
        private static readonly TimeSpan EndedConnectionDrainTimeout = TimeSpan.FromSeconds(15);

        // Remote participants that left, by identity, with a departure number: the FFI can still
        // deliver one of their track events after ParticipantDisconnected (the Rust SDK dispatches
        // subscriptions from another thread). Such an event is released without a warning. An
        // identity that joins again is removed, and only the last departures are kept. Protected by
        // _lock.
        private const int DepartedParticipantsKept = 128;
        private readonly Dictionary<string, long> _departedParticipants =
            new Dictionary<string, long>();
        private readonly Queue<KeyValuePair<string, long>> _departureOrder =
            new Queue<KeyValuePair<string, long>>();
        private long _departures;
        private E2EEManager? _e2eeManager;

        // Serial Task Queue for event dispatching to ensure ordering and prevent deadlocks
        private Task _eventTaskChain = Task.CompletedTask;
        private readonly object _eventLock = new object();

        // Stream handling
        private readonly Dictionary<string, TextStreamReader> _textStreamReaders =
            new Dictionary<string, TextStreamReader>();
        private readonly Dictionary<string, ByteStreamReader> _byteStreamReaders =
            new Dictionary<string, ByteStreamReader>();
        private readonly StreamHandlerRegistry _streamHandlers = new StreamHandlerRegistry();

        // Remote data tracks by SID, delivered by DataTrackPublished. Protected by _lock.
        private readonly Dictionary<string, RemoteDataTrack> _remoteDataTracks =
            new Dictionary<string, RemoteDataTrack>();

        /// <summary>
        /// Room session ID (assigned by the server).
        /// </summary>
        public string? Sid { get; private set; }

        /// <summary>
        /// Internal FFI event lock for synchronization.
        /// </summary>
        internal SemaphoreSlim FfiEventLock => _ffiEventLock;

        /// <summary>
        /// Room name.
        /// </summary>
        public string? Name { get; private set; }

        /// <summary>
        /// Room metadata.
        /// </summary>
        public string? Metadata { get; private set; }

        /// <summary>
        /// Number of participants in the room.
        /// </summary>
        public uint NumParticipants { get; private set; }

        /// <summary>
        /// Number of publishers in the room.
        /// </summary>
        public uint NumPublishers { get; private set; }

        /// <summary>
        /// Whether the room has an active recording.
        /// </summary>
        public bool ActiveRecording { get; private set; }

        /// <summary>
        /// The time when the room was created.
        /// </summary>
        public DateTime CreationTime { get; private set; }

        /// <summary>
        /// The time in seconds after which a room will be closed after the last participant has disconnected.
        /// </summary>
        public double DepartureTimeout { get; private set; }

        /// <summary>
        /// The time in seconds after which an empty room will be automatically closed.
        /// </summary>
        public double EmptyTimeout { get; private set; }

        /// <summary>
        /// The E2EE manager for this room. Null if E2EE is not enabled.
        /// </summary>
        public E2EEManager? E2EEManager => _e2eeManager;

        /// <summary>
        /// The local participant in this room.
        /// </summary>
        public LocalParticipant? LocalParticipant { get; private set; }

        /// <summary>
        /// Current connection state.
        /// </summary>
        public Proto.ConnectionState ConnectionState { get; private set; } =
            Proto.ConnectionState.ConnDisconnected;

        /// <summary>
        /// Whether the room is currently connected.
        /// </summary>
        public bool IsConnected =>
            _roomHandle != null && ConnectionState != Proto.ConnectionState.ConnDisconnected;

        /// <summary>
        /// Remote participants in the room (keyed by identity).
        /// </summary>
        public IReadOnlyDictionary<string, RemoteParticipant> RemoteParticipants
        {
            get
            {
                lock (_lock)
                {
                    return new Dictionary<string, RemoteParticipant>(_remoteParticipants);
                }
            }
        }

        #region Events

        /// <summary>
        /// Event raised when a participant connects to the room.
        /// </summary>
        public event EventHandler<Participant>? ParticipantConnected;

        /// <summary>
        /// Event raised when a participant disconnects from the room.
        /// </summary>
        public event EventHandler<Participant>? ParticipantDisconnected;

        /// <summary>
        /// Event raised when a local track is published.
        /// </summary>
        public event EventHandler<LocalTrackPublishedEventArgs>? LocalTrackPublished;

        /// <summary>
        /// Event raised when a local track is unpublished.
        /// </summary>
        public event EventHandler<LocalTrackPublishedEventArgs>? LocalTrackUnpublished;

        /// <summary>
        /// Event raised when a remote track is published.
        /// </summary>
        public event EventHandler<TrackPublishedEventArgs>? TrackPublished;

        /// <summary>
        /// Event raised when a remote track is unpublished.
        /// </summary>
        public event EventHandler<TrackPublishedEventArgs>? TrackUnpublished;

        /// <summary>
        /// Event raised when a remote track is subscribed.
        /// </summary>
        public event EventHandler<TrackSubscribedEventArgs>? TrackSubscribed;

        /// <summary>
        /// Event raised when a remote track is unsubscribed.
        /// </summary>
        public event EventHandler<TrackSubscribedEventArgs>? TrackUnsubscribed;

        /// <summary>
        /// Event raised when a track is muted.
        /// </summary>
        public event EventHandler<TrackMutedEventArgs>? TrackMuted;

        /// <summary>
        /// Event raised when a track is unmuted.
        /// </summary>
        public event EventHandler<TrackMutedEventArgs>? TrackUnmuted;

        /// <summary>
        /// Event raised when active speakers change.
        /// </summary>
        public event EventHandler<ActiveSpeakersChangedEventArgs>? ActiveSpeakersChanged;

        /// <summary>
        /// Event raised when connection quality changes for a participant.
        /// </summary>
        public event EventHandler<ConnectionQualityChangedEventArgs>? ConnectionQualityChanged;

        /// <summary>
        /// Event raised when data is received.
        /// </summary>
        public event EventHandler<DataReceivedEventArgs>? DataReceived;

        /// <summary>
        /// Event raised when connection state changes.
        /// </summary>
        public event EventHandler<Proto.ConnectionState>? ConnectionStateChanged;

        /// <summary>
        /// Event raised when room is connected.
        /// </summary>
        public event EventHandler? Connected;

        /// <summary>
        /// Event raised when room is disconnected.
        /// </summary>
        public event EventHandler<Proto.DisconnectReason>? Disconnected;

        /// <summary>
        /// Event raised when room is reconnecting.
        /// </summary>
        public event EventHandler? Reconnecting;

        /// <summary>
        /// Event raised when room has reconnected.
        /// </summary>
        public event EventHandler? Reconnected;

        /// <summary>
        /// Event raised when room metadata changes.
        /// </summary>
        public event EventHandler<string>? RoomMetadataChanged;

        /// <summary>
        /// Event raised when a participant's metadata changes.
        /// </summary>
        public event EventHandler<Participant>? ParticipantMetadataChanged;

        /// <summary>
        /// Event raised when a participant's name changes.
        /// </summary>
        public event EventHandler<Participant>? ParticipantNameChanged;

        /// <summary>
        /// Event raised when a participant's attributes change.
        /// </summary>
        public event EventHandler<ParticipantAttributesChangedEventArgs>? ParticipantAttributesChanged;

        /// <summary>
        /// Event raised when a participant's encryption status changes.
        /// </summary>
        public event EventHandler<ParticipantEncryptionStatusChangedEventArgs>? ParticipantEncryptionStatusChanged;

        /// <summary>
        /// Event raised when a local track is subscribed by a remote participant.
        /// </summary>
        public event EventHandler<LocalTrackSubscribedEventArgs>? LocalTrackSubscribed;

        /// <summary>
        /// Event raised when track subscription fails.
        /// </summary>
        public event EventHandler<TrackSubscriptionFailedEventArgs>? TrackSubscriptionFailed;

        /// <summary>
        /// Event raised when room information is updated.
        /// </summary>
        public event EventHandler<RoomInfo>? RoomUpdated;

        /// <summary>
        /// Event raised when the room SID changes.
        /// </summary>
        public event EventHandler<string>? RoomSidChanged;

        /// <summary>
        /// Event raised when the local participant is moved to a new room.
        /// </summary>
        public event EventHandler<RoomInfo>? Moved;

        /// <summary>
        /// Event raised when a chat message is received.
        /// </summary>
        public event EventHandler<ChatMessageReceivedEventArgs>? ChatMessageReceived;

        /// <summary>
        /// Event raised when a SIP DTMF tone is received.
        /// </summary>
        public event EventHandler<SipDtmfReceivedEventArgs>? SipDtmfReceived;

        /// <summary>
        /// Raised when the encryption state of a participant changes: <c>Ok</c> once its frames encrypt or
        /// decrypt, or a failure such as <c>MissingKey</c> or <c>DecryptionFailed</c>.
        /// </summary>
        public event EventHandler<E2EEStateChangedEventArgs>? E2EEStateChanged;

        /// <summary>
        /// Event raised when a transcription is received.
        /// </summary>
        public event EventHandler<TranscriptionReceivedEventArgs>? TranscriptionReceived;

        /// <summary>
        /// Event raised when the access token is refreshed.
        /// </summary>
        public event EventHandler<string>? TokenRefreshed;

        /// <summary>
        /// Raised when the permissions of a participant (local or remote) change.
        /// <see cref="Participant.Permissions"/> is already updated when the event fires.
        /// </summary>
        public event EventHandler<ParticipantPermissionsChangedEventArgs>? ParticipantPermissionsChanged;

        /// <summary>
        /// Raised when a remote participant becomes active and is ready to receive data messages.
        /// </summary>
        public event EventHandler<RemoteParticipant>? ParticipantActive;

        /// <summary>
        /// Raised when the SDK re-published a local track during a full reconnect. The publication
        /// object is updated in place with the new server-assigned SIDs; the previous SID is passed
        /// so state keyed by it can be reconciled.
        /// </summary>
        public event EventHandler<LocalTrackRepublishedEventArgs>? LocalTrackRepublished;

        /// <summary>
        /// Raised when a remote participant publishes a data track. Subscribe to it with
        /// <see cref="RemoteDataTrack.Subscribe"/>.
        /// </summary>
        public event EventHandler<RemoteDataTrack>? DataTrackPublished;

        /// <summary>
        /// Raised when a remote data track is unpublished.
        /// </summary>
        public event EventHandler<DataTrackUnpublishedEventArgs>? DataTrackUnpublished;

        /// <summary>
        /// Raised after <see cref="LocalParticipant.SetDataChannelBufferedAmountLowThreshold"/>
        /// changed the threshold of a data channel.
        /// </summary>
        public event EventHandler<DataChannelBufferedAmountLowThresholdChangedEventArgs>? DataChannelBufferedAmountLowThresholdChanged;

        /// <summary>
        /// Data tracks currently published by remote participants, by SID.
        /// </summary>
        public IReadOnlyDictionary<string, RemoteDataTrack> RemoteDataTracks
        {
            get
            {
                lock (_lock)
                {
                    return new Dictionary<string, RemoteDataTrack>(_remoteDataTracks);
                }
            }
        }

        #endregion

        /// <summary>
        /// Registers a handler for incoming text data streams on a specific topic.
        /// </summary>
        /// <param name="topic">The topic to listen for text streams on.</param>
        /// <param name="handler">Handler to process incoming text streams.</param>
        /// <exception cref="StreamException">Thrown when a handler for this topic is already registered.</exception>
        public void RegisterTextStreamHandler(string topic, TextStreamHandler handler)
        {
            _streamHandlers.RegisterTextStreamHandler(topic, handler);
        }

        /// <summary>
        /// Unregisters a text stream handler for a specific topic.
        /// </summary>
        /// <param name="topic">The topic to unregister.</param>
        public void UnregisterTextStreamHandler(string topic)
        {
            _streamHandlers.UnregisterTextStreamHandler(topic);
        }

        /// <summary>
        /// Registers a handler for incoming byte data streams on a specific topic.
        /// </summary>
        /// <param name="topic">The topic to listen for byte streams on.</param>
        /// <param name="handler">Handler to process incoming byte streams.</param>
        /// <exception cref="StreamException">Thrown when a handler for this topic is already registered.</exception>
        public void RegisterByteStreamHandler(string topic, ByteStreamHandler handler)
        {
            _streamHandlers.RegisterByteStreamHandler(topic, handler);
        }

        /// <summary>
        /// Unregisters a byte stream handler for a specific topic.
        /// </summary>
        /// <param name="topic">The topic to unregister.</param>
        public void UnregisterByteStreamHandler(string topic)
        {
            _streamHandlers.UnregisterByteStreamHandler(topic);
        }

        // Invokes each handler on its own: one that throws is logged and must not hide the event
        // from the handlers subscribed after it
        private void Raise<TArgs>(EventHandler<TArgs>? handlers, TArgs args, string eventName)
        {
            if (handlers == null)
                return;
            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((EventHandler<TArgs>)handler)(this, args);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"[ERROR] Room.{eventName} handler threw: {ex}");
                }
            }
        }

        private void Raise(EventHandler? handlers, string eventName)
        {
            if (handlers == null)
                return;
            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((EventHandler)handler)(this, EventArgs.Empty);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"[ERROR] Room.{eventName} handler threw: {ex}");
                }
            }
        }

        /// <summary>
        /// Dispatches events asynchronously while maintaining strict FIFO order.
        /// This prevents deadlocks and protects the FFI thread from user-code exceptions.
        /// </summary>
        private void DispatchEvent(Action action)
        {
            lock (_eventLock)
            {
                _eventTaskChain = _eventTaskChain.ContinueWith(
                    _ =>
                    {
                        try
                        {
                            action();
                        }
                        catch (Exception ex)
                        {
                            Console.Error.WriteLine($"[ERROR] Room event handler exception: {ex}");
                        }
                    },
                    TaskScheduler.Default
                );
            }
        }

        // Overload to handle async delegates directly
        private void DispatchEvent(Func<Task> action)
        {
            lock (_eventLock)
            {
                _eventTaskChain = _eventTaskChain
                    .ContinueWith(
                        async _ =>
                        {
                            try
                            {
                                await action();
                            }
                            catch (Exception ex)
                            {
                                Console.Error.WriteLine(
                                    $"[ERROR] Room event handler exception: {ex}"
                                );
                            }
                        },
                        TaskScheduler.Default
                    )
                    .Unwrap();
            }
        }

        /// <summary>
        /// Creates a new Room instance.
        /// </summary>
        public Room()
        {
            _remoteParticipants = new Dictionary<string, RemoteParticipant>();
        }

        // Reports a state once per change, with the value at the time of the change (the
        // handler may run later, when the state has already moved on)
        private void UpdateConnectionState(Proto.ConnectionState newState)
        {
            if (ConnectionState == newState)
                return;
            ConnectionState = newState;
            var state = newState;
            DispatchEvent(() =>
                Raise(ConnectionStateChanged, state, nameof(ConnectionStateChanged))
            );
        }

        /// <summary>
        /// Connects to a LiveKit room.
        /// </summary>
        /// <param name="url">The LiveKit server URL (e.g., wss://your-server.livekit.cloud).</param>
        /// <param name="token">The access token for authentication.</param>
        /// <param name="options">Optional room options.</param>
        /// <param name="cancellationToken">
        /// Cancels the connection attempt. A connection the native side completes after the cancellation is
        /// left in the background; a token that is already cancelled throws before anything is sent.
        /// </param>
        /// <returns>A task that completes when the connection is established.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the room is already connected, or another <see cref="ConnectAsync"/> call is connecting it.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown, before anything is sent, when an option is invalid (a non-positive timeout or payload
        /// length, an unknown enum value, an ICE server without URL).
        /// </exception>
        public async Task ConnectAsync(
            string url,
            string token,
            RoomOptions? options = null,
            CancellationToken cancellationToken = default
        )
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(Room));

            // Validates the options, before any side effect
            options ??= new RoomOptions();
            var protoOptions = options.ToProto();

            // Before any side effect: a connect request, once sent, opens a native connection that a
            // cancellation can only abandon in the background
            cancellationToken.ThrowIfCancellationRequested();

            if (Interlocked.CompareExchange(ref _connecting, 1, 0) != 0)
                throw new InvalidOperationException("Room is already connecting");
            try
            {
                if (IsConnected)
                    throw new InvalidOperationException("Room is already connected");

                await ConnectCoreAsync(url, token, options, protoOptions, cancellationToken)
                    .ConfigureAwait(false);
            }
            finally
            {
                Volatile.Write(ref _connecting, 0);
            }
        }

        private async Task ConnectCoreAsync(
            string url,
            string token,
            RoomOptions options,
            Proto.RoomOptions protoOptions,
            CancellationToken cancellationToken
        )
        {
            List<TextStreamReader> staleTextReaders;
            List<ByteStreamReader> staleByteReaders;
            lock (_connectionLock)
            {
                // A new generation: the deferred cleanup of the previous connection, if it has not
                // run yet, leaves this one alone. What it would have cleared is cleared here.
                _connectionGeneration++;
                ClearConnectionState(out staleTextReaders, out staleByteReaders);

                // Listen to FFI events for the lifetime of this connection (CleanupOnDisconnect
                // unsubscribes): a Room that is never disposed must not stay in the process-wide
                // FfiClient forever
                FfiClient.Instance.EventReceived -= OnFfiEvent;
                FfiClient.Instance.EventReceived += OnFfiEvent;
                Interlocked.Exchange(ref _cleanedUp, 0);
            }
            FailStreamReaders(staleTextReaders, staleByteReaders);

            // Send connect request
            var request = new FfiRequest
            {
                Connect = new ConnectRequest
                {
                    Url = url,
                    Token = token,
                    Options = protoOptions,
                },
            };

            var response = FfiClient.Instance.SendRequest(request);

            if (response.Connect == null)
                throw new InvalidOperationException("Invalid connect response");

            var asyncId = response.Connect.AsyncId;

            // Wait for connect callback
            FfiEvent connectEvent;
            try
            {
                connectEvent = await FfiClient.Instance.WaitForEventAsync(
                    e =>
                        e.MessageCase == FfiEvent.MessageOneofCase.Connect
                        && e.Connect?.AsyncId == asyncId,
                    TimeSpan.FromSeconds(30),
                    cancellationToken
                );
            }
            catch (Exception ex) when (ex is OperationCanceledException || ex is TimeoutException)
            {
                // The FFI may still complete the connection. It then waits for ReadyForRoomEvent
                // and, if it never comes, panics, which terminates the process. Finish the
                // handshake and leave the room in the background.
                StopListeningUnlessDraining();
                _ = AbandonConnectAsync(asyncId);
                throw;
            }

            var callback = connectEvent.Connect!;

            if (!string.IsNullOrEmpty(callback.Error))
            {
                StopListeningUnlessDraining();
                UpdateConnectionState(Proto.ConnectionState.ConnDisconnected);
                throw new RoomException($"Failed to connect: {callback.Error}");
            }

            // Get the result from the callback
            var result = callback.Result;
            if (result == null)
            {
                StopListeningUnlessDraining();
                throw new RoomException("Connect callback has no result");
            }

            if (_disposed)
            {
                // Disposed while connecting: nothing may keep the native room alive
                StopListeningUnlessDraining();
                _ = ReleaseAbandonedConnectionAsync(result);
                throw new ObjectDisposedException(nameof(Room));
            }

            // Store room handle and info
            if (result.Room?.Handle != null)
            {
                _roomHandle = FfiHandle.FromId(result.Room.Handle.Id);
                UpdateFromInfo(result.Room.Info);

                // Initialize E2EE manager if E2EE options were provided
                if (options.E2EE != null)
                {
                    _e2eeManager = new E2EEManager(_roomHandle.HandleId, options.E2EE);
                }
            }

            // Create local participant
            if (result.LocalParticipant?.Handle != null)
            {
                LocalParticipant = new LocalParticipant(
                    FfiHandle.FromId(result.LocalParticipant.Handle.Id),
                    result.LocalParticipant.Info,
                    this
                );
            }

            // Create remote participants
            foreach (var participantWithTracks in result.Participants)
            {
                if (participantWithTracks.Participant?.Info != null)
                {
                    var remoteParticipant = new RemoteParticipant(
                        FfiHandle.FromId(participantWithTracks.Participant.Handle!.Id),
                        participantWithTracks.Participant.Info,
                        this
                    );

                    // Add publications
                    foreach (var pub in participantWithTracks.Publications)
                    {
                        if (pub.Handle != null && pub.Info != null)
                        {
                            remoteParticipant.AddPublication(pub);
                        }
                    }

                    lock (_lock)
                    {
                        _remoteParticipants[remoteParticipant.Identity] = remoteParticipant;
                    }
                }
            }

            UpdateConnectionState(Proto.ConnectionState.ConnConnected);

            // Release the FFI room event gate after our listener and local state are ready.
            var readyRequest = new FfiRequest
            {
                ReadyForRoomEvent = new ReadyForRoomEventRequest
                {
                    RoomHandle = _roomHandle!.HandleId,
                },
            };
            FfiClient.Instance.SendRequest(readyRequest);

            DispatchEvent(() => Raise(Connected, nameof(Connected)));
        }

        // A connect that the caller gave up on (cancellation, timeout) but that the FFI may still
        // complete: wait for its callback, then release the room properly.
        private async Task AbandonConnectAsync(ulong asyncId)
        {
            try
            {
                var connectEvent = await FfiClient.Instance.WaitForEventAsync(
                    e =>
                        e.MessageCase == FfiEvent.MessageOneofCase.Connect
                        && e.Connect?.AsyncId == asyncId,
                    TimeSpan.FromSeconds(60)
                );
                var result = connectEvent.Connect?.Result;
                if (result != null && string.IsNullOrEmpty(connectEvent.Connect?.Error))
                {
                    await ReleaseAbandonedConnectionAsync(result);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(
                    $"[WARN] Could not release an abandoned room connection: {ex.Message}"
                );
            }
        }

        private static async Task ReleaseAbandonedConnectionAsync(
            ConnectCallback.Types.Result result
        )
        {
            var handles = new List<ulong>();
            if (result.Room?.Handle != null)
                handles.Add(result.Room.Handle.Id);
            if (result.LocalParticipant?.Handle != null)
                handles.Add(result.LocalParticipant.Handle.Id);
            foreach (var participant in result.Participants)
            {
                if (participant.Participant?.Handle != null)
                    handles.Add(participant.Participant.Handle.Id);
                foreach (var publication in participant.Publications)
                {
                    if (publication.Handle != null)
                        handles.Add(publication.Handle.Id);
                }
            }

            try
            {
                var roomHandleId = result.Room?.Handle?.Id ?? 0;
                if (roomHandleId != 0)
                {
                    // The FFI forwards nothing (and panics after 15 s) until it gets this
                    FfiClient.Instance.SendRequest(
                        new FfiRequest
                        {
                            ReadyForRoomEvent = new ReadyForRoomEventRequest
                            {
                                RoomHandle = roomHandleId,
                            },
                        }
                    );
                    var response = FfiClient.Instance.SendRequest(
                        new FfiRequest
                        {
                            Disconnect = new DisconnectRequest
                            {
                                RoomHandle = roomHandleId,
                                Reason = Proto.DisconnectReason.ClientInitiated,
                            },
                        }
                    );
                    var asyncId = response.Disconnect?.AsyncId ?? 0;
                    await FfiClient.Instance.WaitForEventAsync(
                        e =>
                            e.MessageCase == FfiEvent.MessageOneofCase.Disconnect
                            && e.Disconnect?.AsyncId == asyncId,
                        TimeSpan.FromSeconds(10)
                    );
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(
                    $"[WARN] Could not release an abandoned room connection: {ex.Message}"
                );
            }
            finally
            {
                foreach (var id in handles)
                {
                    FfiHandle.FromId(id).Dispose();
                }
            }
        }

        /// <summary>
        /// Disconnects from the room. Concurrent calls (and <see cref="Disconnect"/> or <see cref="Dispose"/>)
        /// share the same disconnection; a call on a room that is not connected does nothing.
        /// </summary>
        /// <returns>A task that completes once the room is disconnected and its resources are released.</returns>
        public Task DisconnectAsync()
        {
            lock (_connectionLock)
            {
                if (_disconnecting != null && !_disconnecting.IsCompleted)
                    return _disconnecting;

                // Read once: the cleanup of a disconnection that is finishing clears it
                var roomHandle = _roomHandle;
                if (roomHandle == null)
                    return Task.CompletedTask;

                _disconnecting = DisconnectCoreAsync(roomHandle);
                return _disconnecting;
            }
        }

        private async Task DisconnectCoreAsync(FfiHandle roomHandle)
        {
            var request = new FfiRequest
            {
                Disconnect = new DisconnectRequest
                {
                    RoomHandle = roomHandle.HandleId,
                    Reason = Proto.DisconnectReason.ClientInitiated,
                },
            };

            try
            {
                // The FFI may have closed the room on its own meanwhile (the server removed the
                // participant): the request then fails, and the cleanup below is all that is left
                var response = FfiClient.Instance.SendRequest(request);

                if (response.Disconnect == null)
                    throw new InvalidOperationException("Invalid disconnect response");

                var asyncId = response.Disconnect.AsyncId;

                // Wait for disconnect callback. Not resumed on the caller's context: Disconnect and
                // Dispose block on this method, which would deadlock a UI thread
                await FfiClient
                    .Instance.WaitForEventAsync(
                        e =>
                            e.MessageCase == FfiEvent.MessageOneofCase.Disconnect
                            && e.Disconnect?.AsyncId == asyncId,
                        TimeSpan.FromSeconds(10)
                    )
                    .ConfigureAwait(false);
            }
            finally
            {
                // Even if the callback never came: the room must not stay "connected"
                CleanupOnDisconnect(Proto.DisconnectReason.ClientInitiated);
            }
        }

        /// <summary>
        /// Forces a reconnection scenario, for tests. With
        /// <see cref="Proto.SimulateScenarioKind.SimulateFullReconnect"/> the SDK rebuilds its session
        /// and republishes the local tracks: <see cref="Reconnecting"/> fires, then one
        /// <see cref="LocalTrackRepublished"/> per published track, then <see cref="Reconnected"/>.
        /// With <see cref="Proto.SimulateScenarioKind.SimulateSignalReconnect"/> only the signaling
        /// connection is re-established (a resume) and the publications are kept. See
        /// <see cref="Proto.SimulateScenarioKind"/> for the other variants. The returned task completes
        /// once the SDK has started the scenario, not when the reconnection has finished: observe that
        /// through the room events.
        /// </summary>
        /// <param name="scenario">The scenario to simulate.</param>
        /// <param name="cancellationToken">
        /// Cancels the wait for the SDK to start the scenario, not the scenario. A token that is already
        /// cancelled throws before the scenario is requested.
        /// </param>
        /// <returns>A task that completes once the SDK has started the scenario, not when the reconnection has finished.</returns>
        /// <exception cref="InvalidOperationException">Thrown when not connected to a room.</exception>
        /// <exception cref="RoomException">Thrown when the SDK reports that the scenario failed.</exception>
        public async Task SimulateScenarioAsync(
            Proto.SimulateScenarioKind scenario,
            CancellationToken cancellationToken = default
        )
        {
            if (!IsConnected || _roomHandle == null)
                throw new InvalidOperationException("Not connected to a room");
            cancellationToken.ThrowIfCancellationRequested();

            var response = FfiClient.Instance.SendRequest(
                new FfiRequest
                {
                    SimulateScenario = new SimulateScenarioRequest
                    {
                        RoomHandle = _roomHandle.HandleId,
                        Scenario = scenario,
                    },
                }
            );

            if (response.SimulateScenario == null)
                throw new InvalidOperationException("Invalid simulate scenario response");

            var asyncId = response.SimulateScenario.AsyncId;

            var callbackEvent = await FfiClient.Instance.WaitForEventAsync(
                e =>
                    e.MessageCase == FfiEvent.MessageOneofCase.SimulateScenario
                    && e.SimulateScenario?.AsyncId == asyncId,
                TimeSpan.FromSeconds(30),
                cancellationToken
            );

            var callback = callbackEvent.SimulateScenario!;
            if (callback.HasError && !string.IsNullOrEmpty(callback.Error))
                throw new RoomException($"Simulate scenario failed: {callback.Error}");
        }

        /// <summary>
        /// Gets RTC statistics for the current session.
        /// </summary>
        /// <returns>RTC statistics containing publisher and subscriber stats.</returns>
        /// <exception cref="InvalidOperationException">Thrown when not connected to a room.</exception>
        public async Task<RtcStats> GetRtcStatsAsync()
        {
            if (!IsConnected || _roomHandle == null)
                throw new InvalidOperationException("Not connected to a room");

            var request = new FfiRequest
            {
                GetSessionStats = new GetSessionStatsRequest { RoomHandle = _roomHandle.HandleId },
            };

            var response = FfiClient.Instance.SendRequest(request);

            if (response.GetSessionStats == null)
                throw new InvalidOperationException("Invalid get session stats response");

            var asyncId = response.GetSessionStats.AsyncId;

            // Wait for stats callback
            var statsEvent = await FfiClient.Instance.WaitForEventAsync(
                e =>
                    e.MessageCase == FfiEvent.MessageOneofCase.GetSessionStats
                    && e.GetSessionStats?.AsyncId == asyncId,
                TimeSpan.FromSeconds(10)
            );

            var callback = statsEvent.GetSessionStats!;

            if (!string.IsNullOrEmpty(callback.Error))
            {
                throw new RoomException($"Failed to get RTC stats: {callback.Error}");
            }

            var result = callback.Result;
            if (result == null)
            {
                throw new RoomException("Get session stats callback has no result");
            }

            return new RtcStats
            {
                PublisherStats = new List<Proto.RtcStats>(result.PublisherStats),
                SubscriberStats = new List<Proto.RtcStats>(result.SubscriberStats),
            };
        }

        /// <summary>
        /// Disconnects from the room, blocking the calling thread until it is done. Prefer
        /// <see cref="DisconnectAsync"/> in asynchronous code.
        /// </summary>
        public void Disconnect()
        {
            DisconnectAsync().GetAwaiter().GetResult();
        }

        private void UpdateFromInfo(RoomInfo? info)
        {
            if (info == null)
                return;

            Sid = info.Sid;
            Name = info.Name;
            Metadata = info.Metadata;
            NumParticipants = info.NumParticipants;
            NumPublishers = info.NumPublishers;
            ActiveRecording = info.ActiveRecording;

            // Convert creation time from nanoseconds to DateTime
            // Note: Rust SDK may send seconds or ms, we handle both cases
            var creationTimeValue = info.CreationTime;
            if (creationTimeValue > 0)
            {
                // If value looks like seconds (less than year 3000 in ms), convert to ms
                if (creationTimeValue < 1_000_000_000_000L)
                {
                    creationTimeValue *= 1000;
                }
                CreationTime = DateTimeOffset.FromUnixTimeMilliseconds(creationTimeValue).DateTime;
            }
            else
            {
                CreationTime = DateTime.MinValue;
            }

            DepartureTimeout = info.DepartureTimeout;
            EmptyTimeout = info.EmptyTimeout;
        }

        private void OnFfiEvent(object? sender, FfiEvent e)
        {
            if (e.MessageCase == FfiEvent.MessageOneofCase.RoomEvent)
            {
                var roomEvent = e.RoomEvent;
                if (roomEvent == null)
                    return;

                var roomHandle = _roomHandle;
                if (roomHandle != null && roomEvent.RoomHandle == roomHandle.HandleId)
                    HandleRoomEvent(roomEvent);
                else
                    DrainEndedConnection(roomEvent);
            }
            else if (e.MessageCase == FfiEvent.MessageOneofCase.RpcMethodInvocation)
            {
                var invocation = e.RpcMethodInvocation;
                var localParticipant = LocalParticipant; // cleared by CleanupOnDisconnect meanwhile
                if (invocation == null || localParticipant == null)
                    return;

                // Check if this event is for our local participant
                if (invocation.LocalParticipantHandle != localParticipant.Handle.HandleId)
                    return;

                // Fire and forget immediately. Do NOT use DispatchEvent.
                // RPCs are independent request/response cycles and should not be blocked by the event queue.
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await localParticipant.HandleRpcMethodInvocationAsync(
                            invocation.InvocationId,
                            invocation.Method,
                            invocation.RequestId,
                            invocation.CallerIdentity,
                            invocation.Payload,
                            invocation.ResponseTimeoutMs
                        );
                    }
                    catch (Exception ex)
                    {
                        // Log error but don't crash
                        Console.Error.WriteLine($"[ERROR] Error handling RPC invocation: {ex}");
                    }
                });
            }
        }

        private void HandleRoomEvent(RoomEvent roomEvent)
        {
            switch (roomEvent.MessageCase)
            {
                case RoomEvent.MessageOneofCase.ParticipantConnected:
                    HandleParticipantConnected(roomEvent.ParticipantConnected);
                    break;

                case RoomEvent.MessageOneofCase.ParticipantDisconnected:
                    HandleParticipantDisconnected(roomEvent.ParticipantDisconnected);
                    break;

                case RoomEvent.MessageOneofCase.LocalTrackPublished:
                    HandleLocalTrackPublished(roomEvent.LocalTrackPublished);
                    break;

                case RoomEvent.MessageOneofCase.LocalTrackUnpublished:
                    HandleLocalTrackUnpublished(roomEvent.LocalTrackUnpublished);
                    break;

                case RoomEvent.MessageOneofCase.LocalTrackSubscribed:
                    HandleLocalTrackSubscribed(roomEvent.LocalTrackSubscribed);
                    break;

                case RoomEvent.MessageOneofCase.TrackPublished:
                    HandleTrackPublished(roomEvent.TrackPublished);
                    break;

                case RoomEvent.MessageOneofCase.TrackUnpublished:
                    HandleTrackUnpublished(roomEvent.TrackUnpublished);
                    break;

                case RoomEvent.MessageOneofCase.TrackSubscribed:
                    HandleTrackSubscribed(roomEvent.TrackSubscribed);
                    break;

                case RoomEvent.MessageOneofCase.TrackUnsubscribed:
                    HandleTrackUnsubscribed(roomEvent.TrackUnsubscribed);
                    break;

                case RoomEvent.MessageOneofCase.TrackMuted:
                    HandleTrackMuted(roomEvent.TrackMuted);
                    break;

                case RoomEvent.MessageOneofCase.TrackUnmuted:
                    HandleTrackUnmuted(roomEvent.TrackUnmuted);
                    break;

                case RoomEvent.MessageOneofCase.ActiveSpeakersChanged:
                    HandleActiveSpeakersChanged(roomEvent.ActiveSpeakersChanged);
                    break;

                case RoomEvent.MessageOneofCase.ConnectionQualityChanged:
                    HandleConnectionQualityChanged(roomEvent.ConnectionQualityChanged);
                    break;

                case RoomEvent.MessageOneofCase.DataPacketReceived:
                    HandleDataPacketReceived(roomEvent.DataPacketReceived);
                    break;

                case RoomEvent.MessageOneofCase.RoomMetadataChanged:
                    HandleRoomMetadataChanged(roomEvent.RoomMetadataChanged);
                    break;

                case RoomEvent.MessageOneofCase.ParticipantMetadataChanged:
                    HandleParticipantMetadataChanged(roomEvent.ParticipantMetadataChanged);
                    break;

                case RoomEvent.MessageOneofCase.ParticipantNameChanged:
                    HandleParticipantNameChanged(roomEvent.ParticipantNameChanged);
                    break;

                case RoomEvent.MessageOneofCase.ParticipantAttributesChanged:
                    HandleParticipantAttributesChanged(roomEvent.ParticipantAttributesChanged);
                    break;

                case RoomEvent.MessageOneofCase.ParticipantEncryptionStatusChanged:
                    HandleParticipantEncryptionStatusChanged(
                        roomEvent.ParticipantEncryptionStatusChanged
                    );
                    break;

                case RoomEvent.MessageOneofCase.TrackSubscriptionFailed:
                    HandleTrackSubscriptionFailed(roomEvent.TrackSubscriptionFailed);
                    break;

                case RoomEvent.MessageOneofCase.RoomUpdated:
                    HandleRoomUpdated(roomEvent.RoomUpdated);
                    break;

                case RoomEvent.MessageOneofCase.RoomSidChanged:
                    HandleRoomSidChanged(roomEvent.RoomSidChanged);
                    break;

                case RoomEvent.MessageOneofCase.Moved:
                    HandleMoved(roomEvent.Moved);
                    break;

                case RoomEvent.MessageOneofCase.ChatMessage:
                    HandleChatMessage(roomEvent.ChatMessage);
                    break;

                case RoomEvent.MessageOneofCase.E2EeStateChanged:
                    HandleE2EEStateChanged(roomEvent.E2EeStateChanged);
                    break;

                case RoomEvent.MessageOneofCase.TranscriptionReceived:
                    HandleTranscriptionReceived(roomEvent.TranscriptionReceived);
                    break;

                case RoomEvent.MessageOneofCase.TokenRefreshed:
                    HandleTokenRefreshed(roomEvent.TokenRefreshed);
                    break;

                case RoomEvent.MessageOneofCase.StreamHeaderReceived:
                case RoomEvent.MessageOneofCase.StreamChunkReceived:
                case RoomEvent.MessageOneofCase.StreamTrailerReceived:
                    // The raw packets of a data stream, kept by the FFI for backward compatibility:
                    // they carry the compressed content of a compressed stream and nothing of one
                    // inlined in its header. The SDK reads the streams through the native readers
                    // of TextStreamOpened and ByteStreamOpened, like the Node and Python SDKs.
                    break;

                case RoomEvent.MessageOneofCase.ParticipantPermissionChanged:
                    HandleParticipantPermissionChanged(roomEvent.ParticipantPermissionChanged);
                    break;

                case RoomEvent.MessageOneofCase.ParticipantActive:
                    HandleParticipantActive(roomEvent.ParticipantActive);
                    break;

                case RoomEvent.MessageOneofCase.ParticipantsUpdated:
                    HandleParticipantsUpdated(roomEvent.ParticipantsUpdated);
                    break;

                case RoomEvent.MessageOneofCase.LocalTrackRepublished:
                    HandleLocalTrackRepublished(roomEvent.LocalTrackRepublished);
                    break;

                case RoomEvent.MessageOneofCase.DataTrackPublished:
                    HandleDataTrackPublished(roomEvent.DataTrackPublished);
                    break;

                case RoomEvent.MessageOneofCase.DataTrackUnpublished:
                    HandleDataTrackUnpublished(roomEvent.DataTrackUnpublished);
                    break;

                case RoomEvent.MessageOneofCase.DataChannelLowThresholdChanged:
                    HandleDataChannelLowThresholdChanged(roomEvent.DataChannelLowThresholdChanged);
                    break;

                case RoomEvent.MessageOneofCase.TextStreamOpened:
                    HandleTextStreamOpened(roomEvent.TextStreamOpened);
                    break;

                case RoomEvent.MessageOneofCase.ByteStreamOpened:
                    HandleByteStreamOpened(roomEvent.ByteStreamOpened);
                    break;

                case RoomEvent.MessageOneofCase.Eos:
                    // End of this connection's event stream before or during its cleanup (the
                    // disconnect callback that DisconnectAsync waits for can come after it);
                    // DrainEndedConnection handles the one of a connection already cleaned up
                    EndOfStreamBeforeCleanup(roomEvent.RoomHandle);
                    break;

                case RoomEvent.MessageOneofCase.Disconnected:
                    CleanupOnDisconnect(
                        roomEvent.Disconnected?.Reason ?? Proto.DisconnectReason.UnknownReason
                    );
                    break;

                case RoomEvent.MessageOneofCase.Reconnecting:
                    UpdateConnectionState(Proto.ConnectionState.ConnReconnecting);
                    DispatchEvent(() => Raise(Reconnecting, nameof(Reconnecting)));
                    break;

                case RoomEvent.MessageOneofCase.Reconnected:
                    UpdateConnectionState(Proto.ConnectionState.ConnConnected);
                    DispatchEvent(() => Raise(Reconnected, nameof(Reconnected)));
                    break;
            }
        }

        private void HandleParticipantConnected(Proto.ParticipantConnected evt)
        {
            if (evt?.Info?.Info == null)
            {
                FfiHandle.FromId(evt?.Info?.Handle?.Id ?? 0).Dispose();
                return;
            }

            var participant = new RemoteParticipant(
                FfiHandle.FromId(evt.Info.Handle?.Id ?? 0),
                evt.Info.Info,
                this
            );

            lock (_lock)
            {
                _remoteParticipants[participant.Identity] = participant;
                _departedParticipants.Remove(participant.Identity);
            }

            DispatchEvent(() =>
                Raise(ParticipantConnected, participant, nameof(ParticipantConnected))
            );
        }

        private void HandleParticipantDisconnected(Proto.ParticipantDisconnected evt)
        {
            if (string.IsNullOrEmpty(evt?.ParticipantIdentity))
                return;

            // Its unfinished data streams are not failed here: the native readers end them with an
            // error, in order after the chunks they already received
            RemoteParticipant? participant;
            lock (_lock)
            {
                if (!_remoteParticipants.TryGetValue(evt.ParticipantIdentity, out participant))
                    return;

                _remoteParticipants.Remove(evt.ParticipantIdentity);
                RememberDeparture(evt.ParticipantIdentity);
            }

            participant._info.DisconnectReason = evt.DisconnectReason;

            DispatchEvent(() =>
                Raise(ParticipantDisconnected, participant, nameof(ParticipantDisconnected))
            );
        }

        // Caller holds _lock
        private void RememberDeparture(string identity)
        {
            var departure = ++_departures;
            _departedParticipants[identity] = departure;
            _departureOrder.Enqueue(new KeyValuePair<string, long>(identity, departure));
            while (_departureOrder.Count > DepartedParticipantsKept)
            {
                var oldest = _departureOrder.Dequeue();
                // Unless the identity left again since
                if (
                    _departedParticipants.TryGetValue(oldest.Key, out var last)
                    && last == oldest.Value
                )
                    _departedParticipants.Remove(oldest.Key);
            }
        }

        // The remote participant, or null with whether it is one that already left
        private RemoteParticipant? FindRemoteParticipant(string identity, out bool departed)
        {
            lock (_lock)
            {
                if (_remoteParticipants.TryGetValue(identity, out var participant))
                {
                    departed = false;
                    return participant;
                }
                departed = _departedParticipants.ContainsKey(identity);
                return null;
            }
        }

        private void HandleLocalTrackPublished(Proto.LocalTrackPublished evt)
        {
            if (LocalParticipant == null || string.IsNullOrEmpty(evt?.TrackSid))
                return;

            var localParticipant = LocalParticipant;
            DispatchEvent(async () =>
            {
                // PublishTrackAsync registers the publication from its own continuation; wait
                // for it instead of polling
                var publication = await localParticipant.WaitForPublicationAsync(
                    evt.TrackSid,
                    TimeSpan.FromSeconds(10)
                );
                if (publication == null)
                {
                    // A publication whose PublishTrackAsync was abandoned is not reported
                    if (!await localParticipant.IsAbandonedPublicationAsync(evt.TrackSid))
                        Console.Error.WriteLine(
                            $"[WARN] RoomEvent.LocalTrackPublished: Publication {evt.TrackSid} not found"
                        );
                    return;
                }
                Raise(
                    LocalTrackPublished,
                    new LocalTrackPublishedEventArgs(publication, localParticipant),
                    nameof(LocalTrackPublished)
                );
            });
        }

        private void HandleLocalTrackUnpublished(Proto.LocalTrackUnpublished evt)
        {
            if (LocalParticipant == null || string.IsNullOrEmpty(evt?.PublicationSid))
                return;

            DispatchEvent(async () =>
            {
                try
                {
                    var localParticipant = LocalParticipant;
                    if (localParticipant == null)
                        throw new InvalidOperationException("Local participant not available");

                    // Retrieve the publication directly from the local participant's unpublished tracks.
                    // Protected by Room.FfiEventLock.
                    LocalTrackPublication? publication;
                    await _ffiEventLock.WaitAsync();
                    try
                    {
                        publication = localParticipant.TakeUnpublishedTrackPublication(
                            evt.PublicationSid
                        );
                    }
                    finally
                    {
                        _ffiEventLock.Release();
                    }

                    if (publication == null)
                    {
                        // The unpublication of an abandoned publish is its last event
                        if (
                            await localParticipant.IsAbandonedPublicationAsync(
                                evt.PublicationSid,
                                forget: true
                            )
                        )
                            return;
                        throw new InvalidOperationException(
                            $"Publication {evt.PublicationSid} not found"
                        );
                    }

                    Raise(
                        LocalTrackUnpublished,
                        new LocalTrackPublishedEventArgs(publication, localParticipant),
                        nameof(LocalTrackUnpublished)
                    );
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(
                        $"[WARN] RoomEvent.LocalTrackUnpublished: {ex.Message}"
                    );
                }
            });
        }

        private void HandleLocalTrackSubscribed(Proto.LocalTrackSubscribed evt)
        {
            if (LocalParticipant == null || string.IsNullOrEmpty(evt?.TrackSid))
                return;

            var localParticipant = LocalParticipant;
            DispatchEvent(async () =>
            {
                var publication = await localParticipant.WaitForPublicationAsync(
                    evt.TrackSid,
                    TimeSpan.FromSeconds(10)
                );
                if (publication == null)
                {
                    if (!await localParticipant.IsAbandonedPublicationAsync(evt.TrackSid))
                        Console.Error.WriteLine(
                            $"[WARN] RoomEvent.LocalTrackSubscribed: Publication {evt.TrackSid} not found"
                        );
                    return;
                }
                publication.ResolveFirstSubscription();
                Raise(
                    LocalTrackSubscribed,
                    new LocalTrackSubscribedEventArgs(publication),
                    nameof(LocalTrackSubscribed)
                );
            });
        }

        private void HandleTrackPublished(Proto.TrackPublished evt)
        {
            if (string.IsNullOrEmpty(evt?.ParticipantIdentity) || evt.Publication == null)
                return;

            var participant = FindRemoteParticipant(evt.ParticipantIdentity, out var departed);
            if (participant == null)
            {
                // The event hands over the native publication: release it, as TrackSubscribed does,
                // and report it unless the participant already left
                if (!departed)
                    Console.Error.WriteLine(
                        $"[WARN] RoomEvent.TrackPublished: Participant {evt.ParticipantIdentity} not found"
                    );
                FfiHandle.FromId(evt.Publication.Handle?.Id ?? 0).Dispose();
                return;
            }

            // Add publication to participant (synchronously, so later events can rely on it)
            participant.AddPublication(evt.Publication);
            var publication =
                participant.GetTrackPublication(evt.Publication.Info?.Sid ?? "")
                as RemoteTrackPublication;
            if (publication == null)
            {
                Console.Error.WriteLine(
                    $"[WARN] RoomEvent.TrackPublished: Publication {evt.Publication.Info?.Sid} not found after AddPublication"
                );
                return;
            }

            DispatchEvent(() =>
                Raise(
                    TrackPublished,
                    new TrackPublishedEventArgs(publication, participant),
                    nameof(TrackPublished)
                )
            );
        }

        private void HandleTrackUnpublished(Proto.TrackUnpublished evt)
        {
            if (
                string.IsNullOrEmpty(evt?.ParticipantIdentity)
                || string.IsNullOrEmpty(evt.PublicationSid)
            )
                return;

            RemoteParticipant? participant;
            lock (_lock)
            {
                if (!_remoteParticipants.TryGetValue(evt.ParticipantIdentity, out participant))
                    return;
            }

            var publication =
                participant.GetTrackPublication(evt.PublicationSid) as RemoteTrackPublication;
            if (publication != null)
            {
                // A track subscribed while it was being unpublished: the Rust SDK's unpublication
                // found no track to unsubscribe, so the FFI sends no TrackUnsubscribed, and its
                // TrackSubscribed is delivered before or after this event (see RemoteParticipant).
                // The room ends that subscription here, as the unpublication of a subscribed track
                // does, or marks the late TrackSubscribed as stale.
                var track = publication.Track;
                if (track != null)
                {
                    publication.Track = null;
                    DispatchEvent(() =>
                        Raise(
                            TrackUnsubscribed,
                            new TrackSubscribedEventArgs(track, publication, participant),
                            nameof(TrackUnsubscribed)
                        )
                    );
                }
                else
                {
                    participant.MarkUnsubscribedBeforeSubscribed(evt.PublicationSid);
                }
                DispatchEvent(() =>
                    Raise(
                        TrackUnpublished,
                        new TrackPublishedEventArgs(publication, participant),
                        nameof(TrackUnpublished)
                    )
                );
                participant.RemovePublication(evt.PublicationSid);
            }
        }

        private void HandleTrackSubscribed(Proto.TrackSubscribed evt)
        {
            if (evt == null)
                return;

            // The event hands over the native track. Every path that does not keep it releases it
            // and says why: a silent return leaked the track, and hid the cause of the
            // "TrackUnsubscribed: ... is not subscribed" warning that follows the dropped event.
            void Release() => FfiHandle.FromId(evt.Track?.Handle?.Id ?? 0).Dispose();
            void Drop(string reason)
            {
                Console.Error.WriteLine($"[WARN] RoomEvent.TrackSubscribed: {reason}");
                Release();
            }

            if (string.IsNullOrEmpty(evt.ParticipantIdentity) || evt.Track == null)
            {
                Drop("Event without a participant identity or a track");
                return;
            }

            var participant = FindRemoteParticipant(evt.ParticipantIdentity, out var departed);
            if (participant == null)
            {
                // A subscription that completed after its participant left is over already
                if (departed)
                    Release();
                else
                    Drop($"Participant {evt.ParticipantIdentity} not found");
                return;
            }

            var trackInfo = evt.Track.Info;
            if (trackInfo == null)
            {
                Drop($"Track of participant {evt.ParticipantIdentity} has no info");
                return;
            }

            // Its unsubscription or its unpublication was delivered first (see RemoteParticipant):
            // the subscription is over already, so neither half is raised
            if (participant.TakeUnsubscribedBeforeSubscribed(trackInfo.Sid ?? ""))
            {
                Release();
                return;
            }

            // The participant and the publication are resolved here, on the callback thread:
            // a ParticipantDisconnected that follows would remove them before the chain runs
            var publication =
                participant.GetTrackPublication(trackInfo.Sid ?? "") as RemoteTrackPublication;
            if (publication == null)
            {
                Drop(
                    $"Publication {trackInfo.Sid} not found for participant {evt.ParticipantIdentity}"
                );
                return;
            }

            // The handle is wrapped only for a track that keeps it, so Drop never wraps it twice
            var handleId = evt.Track.Handle?.Id ?? 0;
            RemoteTrack? track = trackInfo.Kind switch
            {
                Proto.TrackKind.KindAudio => new RemoteAudioTrack(
                    FfiHandle.FromId(handleId),
                    evt.Track
                ),
                Proto.TrackKind.KindVideo => new RemoteVideoTrack(
                    FfiHandle.FromId(handleId),
                    evt.Track
                ),
                _ => null,
            };
            if (track == null)
            {
                Drop(
                    $"Track {trackInfo.Sid} of participant {evt.ParticipantIdentity} has the unsupported kind {trackInfo.Kind}"
                );
                return;
            }

            publication.Track = track;
            DispatchEvent(() =>
                Raise(
                    TrackSubscribed,
                    new TrackSubscribedEventArgs(track, publication, participant),
                    nameof(TrackSubscribed)
                )
            );
        }

        private void HandleTrackUnsubscribed(Proto.TrackUnsubscribed evt)
        {
            if (
                string.IsNullOrEmpty(evt?.ParticipantIdentity) || string.IsNullOrEmpty(evt.TrackSid)
            )
                return;

            var participant = FindRemoteParticipant(evt.ParticipantIdentity, out var departed);
            if (participant == null)
            {
                if (!departed)
                    Console.Error.WriteLine(
                        $"[WARN] RoomEvent.TrackUnsubscribed: Participant {evt.ParticipantIdentity} not found"
                    );
                return;
            }

            var publication =
                participant.GetTrackPublication(evt.TrackSid) as RemoteTrackPublication;
            var track = publication?.Track;
            if (publication == null || track == null)
            {
                // The unsubscription of a subscription not delivered yet, or a second one: the
                // TrackSubscribed that follows, if any, is stale
                participant.MarkUnsubscribedBeforeSubscribed(evt.TrackSid);
                return;
            }

            publication.Track = null;
            DispatchEvent(() =>
                Raise(
                    TrackUnsubscribed,
                    new TrackSubscribedEventArgs(track, publication, participant),
                    nameof(TrackUnsubscribed)
                )
            );
        }

        private void HandleTrackMuted(Proto.TrackMuted evt)
        {
            HandleTrackMuteChanged(evt?.ParticipantIdentity, evt?.TrackSid, muted: true);
        }

        private void HandleTrackUnmuted(Proto.TrackUnmuted evt)
        {
            HandleTrackMuteChanged(evt?.ParticipantIdentity, evt?.TrackSid, muted: false);
        }

        private void HandleTrackMuteChanged(
            string? participantIdentity,
            string? trackSid,
            bool muted
        )
        {
            var eventName = muted ? "TrackMuted" : "TrackUnmuted";
            if (string.IsNullOrEmpty(participantIdentity) || string.IsNullOrEmpty(trackSid))
                return;

            var participant = GetParticipantByIdentity(participantIdentity);
            if (participant == null)
            {
                FindRemoteParticipant(participantIdentity, out var departed);
                if (!departed)
                    Console.Error.WriteLine(
                        $"[WARN] RoomEvent.{eventName}: Participant {participantIdentity} not found"
                    );
                return;
            }

            DispatchEvent(async () =>
            {
                var publication = participant.GetTrackPublication(trackSid);
                if (publication == null && participant is LocalParticipant localParticipant)
                {
                    // PublishTrackAsync may not have registered the publication yet
                    publication = await localParticipant.WaitForPublicationAsync(
                        trackSid,
                        TimeSpan.FromSeconds(10)
                    );
                }
                if (publication == null)
                {
                    Console.Error.WriteLine(
                        $"[WARN] RoomEvent.{eventName}: Publication {trackSid} not found for participant {participantIdentity}"
                    );
                    return;
                }

                var updatedInfo = publication.Info;
                updatedInfo.Muted = muted;
                publication.UpdateInfo(updatedInfo);

                var args = new TrackMutedEventArgs(publication, participant);
                if (muted)
                    Raise(TrackMuted, args, nameof(TrackMuted));
                else
                    Raise(TrackUnmuted, args, nameof(TrackUnmuted));
            });
        }

        private void HandleActiveSpeakersChanged(Proto.ActiveSpeakersChanged evt)
        {
            if (evt?.ParticipantIdentities == null)
                return;

            var speakers = new List<Participant>();
            foreach (var identity in evt.ParticipantIdentities)
            {
                var participant = GetParticipantByIdentity(identity ?? "");
                if (participant != null)
                {
                    speakers.Add(participant);
                }
            }

            DispatchEvent(() =>
                Raise(
                    ActiveSpeakersChanged,
                    new ActiveSpeakersChangedEventArgs(speakers),
                    nameof(ActiveSpeakersChanged)
                )
            );
        }

        private void HandleConnectionQualityChanged(Proto.ConnectionQualityChanged evt)
        {
            if (string.IsNullOrEmpty(evt?.ParticipantIdentity))
                return;

            var participant = GetParticipantByIdentity(evt.ParticipantIdentity);
            if (participant == null)
                return;

            var quality = evt.Quality;
            DispatchEvent(() =>
                Raise(
                    ConnectionQualityChanged,
                    new ConnectionQualityChangedEventArgs(quality, participant),
                    nameof(ConnectionQualityChanged)
                )
            );
        }

        private void HandleDataPacketReceived(Proto.DataPacketReceived evt)
        {
            if (evt == null)
                return;

            var participant = GetParticipantByIdentity(evt.ParticipantIdentity ?? "");
            var kind = evt.Kind;
            byte[] data = Array.Empty<byte>();
            string topic = string.Empty;

            if (evt.ValueCase == Proto.DataPacketReceived.ValueOneofCase.User && evt.User != null)
            {
                topic = evt.User.Topic ?? string.Empty;

                // Copy data from native memory (block copy: this is the FFI callback thread)
                var bufferInfo = evt.User.Data?.Data;
                if (bufferInfo != null && bufferInfo.DataLen > 0)
                {
                    data = new byte[bufferInfo.DataLen];
                    Marshal.Copy((IntPtr)bufferInfo.DataPtr, data, 0, (int)bufferInfo.DataLen);
                }

                // Release the native buffer whether or not it had data
                if (evt.User.Data?.Handle != null)
                {
                    FfiHandle.FromId(evt.User.Data.Handle.Id).Dispose();
                }

                DispatchEvent(() =>
                    Raise(
                        DataReceived,
                        new DataReceivedEventArgs(data, participant, kind, topic),
                        nameof(DataReceived)
                    )
                );
            }
            else if (
                evt.ValueCase == Proto.DataPacketReceived.ValueOneofCase.SipDtmf
                && evt.SipDtmf != null
            )
            {
                // Handle SIP DTMF
                if (participant is RemoteParticipant remoteParticipant)
                {
                    DispatchEvent(() =>
                        Raise(
                            SipDtmfReceived,
                            new SipDtmfReceivedEventArgs(
                                evt.SipDtmf.Code,
                                evt.SipDtmf.Digit,
                                remoteParticipant
                            ),
                            nameof(SipDtmfReceived)
                        )
                    );
                }
            }
        }

        private void HandleRoomMetadataChanged(Proto.RoomMetadataChanged evt)
        {
            if (evt == null)
                return;

            Metadata = evt.Metadata ?? string.Empty;
            DispatchEvent(() => Raise(RoomMetadataChanged, Metadata, nameof(RoomMetadataChanged)));
        }

        private void HandleParticipantMetadataChanged(Proto.ParticipantMetadataChanged evt)
        {
            if (string.IsNullOrEmpty(evt?.ParticipantIdentity))
                return;

            var participant = GetParticipantByIdentity(evt.ParticipantIdentity);
            if (participant != null)
            {
                var updatedInfo = participant._info;
                updatedInfo.Metadata = evt.Metadata ?? string.Empty;
                participant.UpdateInfo(updatedInfo);

                DispatchEvent(() =>
                    Raise(
                        ParticipantMetadataChanged,
                        participant,
                        nameof(ParticipantMetadataChanged)
                    )
                );
            }
        }

        private void HandleParticipantNameChanged(Proto.ParticipantNameChanged evt)
        {
            if (string.IsNullOrEmpty(evt?.ParticipantIdentity))
                return;

            var participant = GetParticipantByIdentity(evt.ParticipantIdentity);
            if (participant != null)
            {
                var updatedInfo = participant._info;
                updatedInfo.Name = evt.Name ?? string.Empty;
                participant.UpdateInfo(updatedInfo);

                DispatchEvent(() =>
                    Raise(ParticipantNameChanged, participant, nameof(ParticipantNameChanged))
                );
            }
        }

        private void HandleParticipantAttributesChanged(Proto.ParticipantAttributesChanged evt)
        {
            if (string.IsNullOrEmpty(evt?.ParticipantIdentity))
                return;

            var participant = GetParticipantByIdentity(evt.ParticipantIdentity);
            if (participant != null)
            {
                var attributes = new Dictionary<string, string>();
                foreach (var attr in evt.Attributes)
                {
                    attributes[attr.Key] = attr.Value;
                }

                // Keep Participant.Attributes current, like the Node and Python SDKs
                participant._info.Attributes.Clear();
                participant._info.Attributes.Add(attributes);

                var changedAttributes = new Dictionary<string, string>();
                foreach (var attr in evt.ChangedAttributes)
                {
                    changedAttributes[attr.Key] = attr.Value;
                }

                DispatchEvent(() =>
                    Raise(
                        ParticipantAttributesChanged,
                        new ParticipantAttributesChangedEventArgs(
                            participant,
                            attributes,
                            changedAttributes
                        ),
                        nameof(ParticipantAttributesChanged)
                    )
                );
            }
        }

        private void HandleParticipantEncryptionStatusChanged(
            Proto.ParticipantEncryptionStatusChanged evt
        )
        {
            if (string.IsNullOrEmpty(evt?.ParticipantIdentity))
                return;

            var participant = GetParticipantByIdentity(evt.ParticipantIdentity);
            if (participant != null)
            {
                DispatchEvent(() =>
                    Raise(
                        ParticipantEncryptionStatusChanged,
                        new ParticipantEncryptionStatusChangedEventArgs(
                            participant,
                            evt.IsEncrypted
                        ),
                        nameof(ParticipantEncryptionStatusChanged)
                    )
                );
            }
        }

        private void HandleTrackSubscriptionFailed(Proto.TrackSubscriptionFailed evt)
        {
            if (
                string.IsNullOrEmpty(evt?.ParticipantIdentity) || string.IsNullOrEmpty(evt.TrackSid)
            )
                return;

            RemoteParticipant? participant;
            lock (_lock)
            {
                if (!_remoteParticipants.TryGetValue(evt.ParticipantIdentity, out participant))
                    return;
            }

            DispatchEvent(() =>
                Raise(
                    TrackSubscriptionFailed,
                    new TrackSubscriptionFailedEventArgs(evt.TrackSid, participant, evt.Error),
                    nameof(TrackSubscriptionFailed)
                )
            );
        }

        private void HandleRoomUpdated(Proto.RoomInfo evt)
        {
            if (evt == null)
                return;

            UpdateFromInfo(evt);
            DispatchEvent(() => Raise(RoomUpdated, evt, nameof(RoomUpdated)));
        }

        private void HandleRoomSidChanged(Proto.RoomSidChanged evt)
        {
            if (string.IsNullOrEmpty(evt?.Sid))
                return;

            Sid = evt.Sid;
            DispatchEvent(() => Raise(RoomSidChanged, evt.Sid, nameof(RoomSidChanged)));
        }

        private void HandleMoved(Proto.RoomInfo evt)
        {
            if (evt == null)
                return;

            UpdateFromInfo(evt);
            DispatchEvent(() => Raise(Moved, evt, nameof(Moved)));
        }

        private void HandleChatMessage(Proto.ChatMessageReceived evt)
        {
            if (evt?.Message == null)
                return;

            var participant = GetParticipantByIdentity(evt.ParticipantIdentity ?? "");

            DispatchEvent(() =>
                Raise(
                    ChatMessageReceived,
                    new ChatMessageReceivedEventArgs(evt.Message, participant),
                    nameof(ChatMessageReceived)
                )
            );
        }

        private void HandleE2EEStateChanged(Proto.E2eeStateChanged evt)
        {
            if (string.IsNullOrEmpty(evt?.ParticipantIdentity))
                return;

            var participant = GetParticipantByIdentity(evt.ParticipantIdentity);
            if (participant != null)
            {
                DispatchEvent(() =>
                    Raise(
                        E2EEStateChanged,
                        new E2EEStateChangedEventArgs(participant, evt.State),
                        nameof(E2EEStateChanged)
                    )
                );
            }
        }

        private void HandleTranscriptionReceived(Proto.TranscriptionReceived evt)
        {
            if (evt == null)
                return;

            var participant = GetParticipantByIdentity(evt.ParticipantIdentity ?? "");
            var segments = new List<Proto.TranscriptionSegment>(evt.Segments);

            DispatchEvent(() =>
                Raise(
                    TranscriptionReceived,
                    new TranscriptionReceivedEventArgs(participant, evt.TrackSid, segments),
                    nameof(TranscriptionReceived)
                )
            );
        }

        private void HandleTokenRefreshed(Proto.TokenRefreshed evt)
        {
            if (string.IsNullOrEmpty(evt?.Token))
                return;

            DispatchEvent(() => Raise(TokenRefreshed, evt.Token, nameof(TokenRefreshed)));
        }

        private Participant? GetParticipantByIdentity(string identity)
        {
            if (string.IsNullOrEmpty(identity))
                return null;

            // Check if it's the local participant
            if (LocalParticipant?.Identity == identity)
                return LocalParticipant;

            // Check remote participants
            lock (_lock)
            {
                return _remoteParticipants.TryGetValue(identity, out var participant)
                    ? participant
                    : null;
            }
        }

        // The native reader of a stream decompresses it, delivers the content inlined in the header
        // of a short one and enforces RoomOptions.DataStream; without a handler for its topic it is
        // dropped at once, like in the Node SDK
        private void HandleTextStreamOpened(Proto.TextStreamOpened evt)
        {
            var nativeReader = FfiHandle.FromId(evt.Reader.Handle.Id);
            var info = evt.Reader.Info;
            if (!_streamHandlers.TryGetTextStreamHandler(info.Topic, out var handler))
            {
                nativeReader.Dispose();
                return;
            }

            var reader = new TextStreamReader(info, evt.ParticipantIdentity, ended =>
            {
                lock (_lock)
                {
                    if (
                        _textStreamReaders.TryGetValue(ended.Info.StreamId, out var current)
                        && current == ended
                    )
                        _textStreamReaders.Remove(ended.Info.StreamId);
                }
            });
            lock (_lock)
            {
                _textStreamReaders[info.StreamId] = reader;
            }
            RunStreamHandler(() =>
            {
                try
                {
                    reader.Start(nativeReader);
                }
                catch (Exception ex)
                {
                    reader.Fail(
                        new StreamException($"Could not read the stream: {ex.Message}", ex)
                    );
                }
                handler(reader, evt.ParticipantIdentity);
            });
        }

        private void HandleByteStreamOpened(Proto.ByteStreamOpened evt)
        {
            var nativeReader = FfiHandle.FromId(evt.Reader.Handle.Id);
            var info = evt.Reader.Info;
            if (!_streamHandlers.TryGetByteStreamHandler(info.Topic, out var handler))
            {
                nativeReader.Dispose();
                return;
            }

            var reader = new ByteStreamReader(info, evt.ParticipantIdentity, ended =>
            {
                lock (_lock)
                {
                    if (
                        _byteStreamReaders.TryGetValue(ended.Info.StreamId, out var current)
                        && current == ended
                    )
                        _byteStreamReaders.Remove(ended.Info.StreamId);
                }
            });
            lock (_lock)
            {
                _byteStreamReaders[info.StreamId] = reader;
            }
            RunStreamHandler(() =>
            {
                try
                {
                    reader.Start(nativeReader);
                }
                catch (Exception ex)
                {
                    reader.Fail(
                        new StreamException($"Could not read the stream: {ex.Message}", ex)
                    );
                }
                handler(reader, evt.ParticipantIdentity);
            });
        }

        // The read starts and the handler runs on the thread pool (like RPC invocations), never on
        // the FFI callback thread that delivers the chunks: a handler that blocks on ReadAllAsync
        // would otherwise deadlock and stall every FFI event in the process
        private static void RunStreamHandler(Action dispatch)
        {
            _ = Task.Run(() =>
            {
                try
                {
                    dispatch();
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"[ERROR] Data stream handler exception: {ex}");
                }
            });
        }

        private void HandleParticipantPermissionChanged(Proto.ParticipantPermissionChanged evt)
        {
            if (string.IsNullOrEmpty(evt?.ParticipantIdentity))
                return;

            var participant = GetParticipantByIdentity(evt.ParticipantIdentity);
            if (participant == null)
                return;

            var permissions = evt.Permission;
            participant._info.Permission = permissions;
            DispatchEvent(() =>
                Raise(
                    ParticipantPermissionsChanged,
                    new ParticipantPermissionsChangedEventArgs(participant, permissions),
                    nameof(ParticipantPermissionsChanged)
                )
            );
        }

        private void HandleParticipantActive(Proto.ParticipantActive evt)
        {
            if (string.IsNullOrEmpty(evt?.ParticipantIdentity))
                return;

            RemoteParticipant? participant;
            lock (_lock)
            {
                if (!_remoteParticipants.TryGetValue(evt.ParticipantIdentity, out participant))
                    return;
            }

            participant._info.State = Proto.ParticipantState.Active;
            DispatchEvent(() => Raise(ParticipantActive, participant, nameof(ParticipantActive)));
        }

        private void HandleParticipantsUpdated(Proto.ParticipantsUpdated evt)
        {
            if (evt == null)
                return;

            // Bulk refresh of participant infos; no public event, like the Node and Python SDKs
            foreach (var info in evt.Participants)
            {
                if (info == null)
                    continue;
                GetParticipantByIdentity(info.Identity)?.UpdateInfo(info);
            }
        }

        private void HandleLocalTrackRepublished(Proto.LocalTrackRepublished evt)
        {
            if (
                LocalParticipant == null
                || string.IsNullOrEmpty(evt?.PreviousSid)
                || evt.Info == null
            )
                return;

            DispatchEvent(async () =>
            {
                var localParticipant = LocalParticipant;
                if (localParticipant == null)
                    return;

                // Protected by Room.FfiEventLock, like the unpublish bookkeeping.
                LocalTrackPublication? publication;
                await _ffiEventLock.WaitAsync();
                try
                {
                    publication = localParticipant.RepublishTrackPublication(
                        evt.PreviousSid,
                        evt.Info
                    );
                }
                finally
                {
                    _ffiEventLock.Release();
                }

                if (publication == null)
                {
                    Console.Error.WriteLine(
                        $"[WARN] RoomEvent.LocalTrackRepublished: previous publication not found: {evt.PreviousSid}"
                    );
                    return;
                }

                Raise(
                    LocalTrackRepublished,
                    new LocalTrackRepublishedEventArgs(
                        publication,
                        evt.PreviousSid,
                        localParticipant
                    ),
                    nameof(LocalTrackRepublished)
                );
            });
        }

        private void HandleDataTrackPublished(Proto.DataTrackPublished evt)
        {
            if (evt?.Track?.Handle == null || evt.Track.Info == null)
                return;

            var track = new RemoteDataTrack(evt.Track);
            lock (_lock)
            {
                _remoteDataTracks[track.Info.Sid] = track;
            }

            DispatchEvent(() => Raise(DataTrackPublished, track, nameof(DataTrackPublished)));
        }

        private void HandleDataTrackUnpublished(Proto.DataTrackUnpublished evt)
        {
            if (string.IsNullOrEmpty(evt?.Sid))
                return;

            RemoteDataTrack? track;
            lock (_lock)
            {
                _remoteDataTracks.Remove(evt.Sid, out track);
            }

            DispatchEvent(() =>
                Raise(
                    DataTrackUnpublished,
                    new DataTrackUnpublishedEventArgs(evt.Sid, track),
                    nameof(DataTrackUnpublished)
                )
            );
        }

        private void HandleDataChannelLowThresholdChanged(
            Proto.DataChannelBufferedAmountLowThresholdChanged evt
        )
        {
            if (evt == null)
                return;

            DispatchEvent(() =>
                Raise(
                    DataChannelBufferedAmountLowThresholdChanged,
                    new DataChannelBufferedAmountLowThresholdChangedEventArgs(
                        evt.Kind,
                        evt.Threshold
                    ),
                    nameof(DataChannelBufferedAmountLowThresholdChanged)
                )
            );
        }

        private void CleanupOnDisconnect(Proto.DisconnectReason reason)
        {
            if (Interlocked.Exchange(ref _cleanedUp, 1) == 1)
                return;

            int generation;
            var drain = false;
            var roomHandle = _roomHandle;
            lock (_connectionLock)
            {
                generation = _connectionGeneration;
                // Registered before the handle is cleared: from here on OnFfiEvent drains the
                // events of this connection instead of applying them, unless none can come
                if (roomHandle != null && !_endedStreams.Remove(roomHandle.HandleId))
                    drain = _endedRoomHandles.Add(roomHandle.HandleId);
            }

            // From here on IsConnected is false
            _roomHandle = null;
            if (drain)
                StopDrainingAfterTimeout(roomHandle!.HandleId);

            UpdateConnectionState(Proto.ConnectionState.ConnDisconnected);
            DispatchEvent(() => Raise(Disconnected, reason, nameof(Disconnected)));

            // Clear the participant state only after the handlers above ran, so a Disconnected
            // handler can still read LocalParticipant and RemoteParticipants
            DispatchEvent(() =>
            {
                List<TextStreamReader> textReaders;
                List<ByteStreamReader> byteReaders;
                lock (_connectionLock)
                {
                    // ConnectAsync was called again meanwhile: that connection already cleared this
                    // state, and the listener and participants are now its own
                    if (generation != _connectionGeneration)
                        return;

                    ClearConnectionState(out textReaders, out byteReaders);
                }
                FailStreamReaders(textReaders, byteReaders);
                StopListeningIfIdle();
            });

            roomHandle?.Dispose();
        }

        // Caller holds _connectionLock
        private void ClearConnectionState(
            out List<TextStreamReader> textReaders,
            out List<ByteStreamReader> byteReaders
        )
        {
            textReaders = new List<TextStreamReader>();
            byteReaders = new List<ByteStreamReader>();
            lock (_lock)
            {
                _remoteParticipants.Clear();
                _departedParticipants.Clear();
                _departureOrder.Clear();
                textReaders.AddRange(_textStreamReaders.Values);
                byteReaders.AddRange(_byteStreamReaders.Values);
                _textStreamReaders.Clear();
                _byteStreamReaders.Clear();
                _remoteDataTracks.Clear();
            }

            LocalParticipant?.CancelPendingSubscriptionWaits();
            LocalParticipant = null;
        }

        // Readers waiting for more chunks would otherwise wait forever
        private static void FailStreamReaders(
            List<TextStreamReader> textReaders,
            List<ByteStreamReader> byteReaders
        )
        {
            if (textReaders.Count == 0 && byteReaders.Count == 0)
                return;
            var error = new StreamException("The room disconnected before the stream was closed");
            foreach (var reader in textReaders)
                reader.Fail(error);
            foreach (var reader in byteReaders)
                reader.Fail(error);
        }

        // An event of a connection that ended, or of another room: the former is released, and its
        // end-of-stream event ends the draining
        private void DrainEndedConnection(RoomEvent roomEvent)
        {
            lock (_connectionLock)
            {
                if (!_endedRoomHandles.Contains(roomEvent.RoomHandle))
                    return; // another room's event
            }

            ReleaseOwnedHandles(roomEvent);
            if (roomEvent.MessageCase == RoomEvent.MessageOneofCase.Eos)
                StopDraining(roomEvent.RoomHandle);
        }

        // The native handles a room event hands over, for an event the room does not apply (or, for
        // the stream readers, applies without them). The message of the event's case is set; the
        // owned object inside it is checked, as for an applied event.
        internal static void ReleaseOwnedHandles(RoomEvent roomEvent)
        {
            var handle = roomEvent.MessageCase switch
            {
                RoomEvent.MessageOneofCase.ParticipantConnected => roomEvent
                    .ParticipantConnected
                    .Info
                    ?.Handle,
                RoomEvent.MessageOneofCase.TrackPublished => roomEvent
                    .TrackPublished
                    .Publication
                    ?.Handle,
                RoomEvent.MessageOneofCase.TrackSubscribed => roomEvent
                    .TrackSubscribed
                    .Track
                    ?.Handle,
                RoomEvent.MessageOneofCase.DataPacketReceived => roomEvent
                    .DataPacketReceived
                    .User
                    ?.Data
                    ?.Handle,
                RoomEvent.MessageOneofCase.DataTrackPublished => roomEvent
                    .DataTrackPublished
                    .Track
                    ?.Handle,
                RoomEvent.MessageOneofCase.TextStreamOpened => roomEvent
                    .TextStreamOpened
                    .Reader
                    ?.Handle,
                RoomEvent.MessageOneofCase.ByteStreamOpened => roomEvent
                    .ByteStreamOpened
                    .Reader
                    ?.Handle,
                _ => null,
            };
            if (handle != null && handle.Id != FfiHandle.InvalidHandle)
                FfiHandle.FromId(handle.Id).Dispose();
        }

        private void EndOfStreamBeforeCleanup(ulong roomHandleId)
        {
            bool draining;
            lock (_connectionLock)
            {
                draining = _endedRoomHandles.Contains(roomHandleId);
                if (!draining)
                    _endedStreams.Add(roomHandleId);
            }
            if (draining)
                StopDraining(roomHandleId);
        }

        private void StopDraining(ulong roomHandleId)
        {
            lock (_connectionLock)
            {
                if (!_endedRoomHandles.Remove(roomHandleId))
                    return;
            }
            StopListeningIfIdle();
        }

        // Weak, or the timer would keep an ended room alive for the whole timeout although its
        // end-of-stream event already stopped the draining. A room still draining is reachable
        // anyway: it listens to the process-wide FfiClient.
        private void StopDrainingAfterTimeout(ulong roomHandleId)
        {
            var room = new WeakReference<Room>(this);
            _ = Task.Delay(EndedConnectionDrainTimeout)
                .ContinueWith(
                    _ =>
                    {
                        if (room.TryGetTarget(out var target))
                            target.StopDraining(roomHandleId);
                    },
                    TaskScheduler.Default
                );
        }

        // Stops listening to the FFI events once no connection is live, starting or draining: a
        // Room that is never disposed must not stay in the process-wide FfiClient forever
        private void StopListeningIfIdle()
        {
            lock (_connectionLock)
            {
                if (
                    _roomHandle == null
                    && Volatile.Read(ref _connecting) == 0
                    && _endedRoomHandles.Count == 0
                )
                    FfiClient.Instance.EventReceived -= OnFfiEvent;
            }
        }

        // For a ConnectAsync that failed: no connection of its own to wait for
        private void StopListeningUnlessDraining()
        {
            lock (_connectionLock)
            {
                if (_endedRoomHandles.Count == 0)
                    FfiClient.Instance.EventReceived -= OnFfiEvent;
            }
        }

        /// <summary>
        /// Disconnects from the room if it is still connected, raising the usual teardown events, and
        /// releases the native resources.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;

            // Disconnect while still listening, so the teardown events (LocalTrackUnpublished,
            // TrackUnsubscribed, ParticipantDisconnected...) are delivered like DisconnectAsync does
            if (IsConnected)
            {
                try
                {
                    Disconnect();
                }
                catch
                {
                    // Ignore errors during disposal
                }
            }

            StopListeningIfIdle();
            _roomHandle?.Dispose();
        }
    }

    /// <summary>
    /// Statistics of the two WebRTC peer connections of the session, returned by
    /// <see cref="Room.GetRtcStatsAsync"/>.
    /// </summary>
    public class RtcStats
    {
        /// <summary>
        /// Statistics of the publishing peer connection, one <see cref="Proto.RtcStats"/> per WebRTC stats report.
        /// </summary>
        public List<Proto.RtcStats> PublisherStats { get; set; } = new List<Proto.RtcStats>();

        /// <summary>
        /// Statistics of the subscribing peer connection, one <see cref="Proto.RtcStats"/> per WebRTC stats report.
        /// </summary>
        public List<Proto.RtcStats> SubscriberStats { get; set; } = new List<Proto.RtcStats>();
    }
}
