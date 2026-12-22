# Changelog (Release Notes)

## 1.0.0

This is version 1.0.0 because the library is now considered stable and battle-tested. The new major
version brings no breaking changes to the public API of 0.1.9, only the additions and behavior
changes listed below.

- Update rust-sdks to [livekit-ffi/v0.20.0](https://github.com/livekit/rust-sdks/releases/tag/livekit-ffi%2Fv0.20.0) [PR #251](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/251)
- New `RoomOptions.FlexFec` option to turn off FlexFEC negotiation for a room. With `false`,
  FlexFEC is negotiated in neither direction: published video sends no repair packets whatever
  `TrackPublishOptions.Fec` says, and subscribed video requests none. Unset keeps it negotiated.
  See [Connection Options](https://github.com/pabloFuente/livekit-server-sdk-dotnet/blob/main/LivekitRtc/README.md#connection-options). [PR #251](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/251)
- Changed with livekit-ffi v0.20.0:
  - Video tracks published with `Simulcast = false` and no `TrackPublishOptions.Fec` now send
    adaptive FlexFEC protection, which adds repair packets as the observed packet loss grows.
    Before, unset meant disabled. To keep the previous behavior, set `Fec = new
    FecProtectionOptions { Mode = Proto.FecProtectionMode.FecModeDisabled }` on the track, or
    `RoomOptions.FlexFec = false` on the room. [PR #251](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/251)
  - Every subscribed video track now asks the server for adaptive FlexFEC repair packets (none
    with `RoomOptions.AdaptiveStream` enabled). The server only sends them when its downstream
    FlexFEC is enabled. `RoomOptions.FlexFec = false` turns this off. [PR #251](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/251)
  - Frames pushed with `LocalDataTrack.TryPush` on different data tracks at the same moment no
    longer evict each other from the participant's shared send queue, which silently dropped
    most of them (up to about half the frames of each track). [PR #251](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/251)
- Update rust-sdks to [livekit-ffi/v0.19.0](https://github.com/livekit/rust-sdks/releases/tag/livekit-ffi%2Fv0.19.0) [PR #240](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/240)
- Changed with livekit-ffi v0.19.0 (no public API change):
  - Data track dynacast: with `RoomOptions.Dynacast` enabled, once the server reports that no
    participant subscribes to a local data track, `LocalDataTrack.TryPush` accepts the frame and
    drops it instead of sending it, without throwing. With `Dynacast` disabled (the default),
    frames are sent as before. [PR #240](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/240)
  - When the server moves a participant to another server (`Room.Moved`), the room now resumes
    the connection instead of usually falling back to a full reconnection, which gave the
    participant a new SID, showed a leave and rejoin to the rest of the room and republished every
    local track (`Room.LocalTrackRepublished`). [PR #240](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/240)
  - `E2EEManager.SetEnabled(false)` now also stops encrypting outgoing data packets (data
    messages, chat, transcriptions, RPC), so participants without end-to-end encryption can read
    them after a downgrade. Before, only media stopped being encrypted. Incoming encrypted
    packets are still decrypted. [PR #240](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/240)
  - `KeyProviderOptions.KeyRingSize` can be 256 again (the native SDK clamped it to 255), so key
    index 255 can be set and read, as in the JavaScript SDK. [PR #240](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/240)
- Update rust-sdks to [livekit-ffi/v0.18.0](https://github.com/livekit/rust-sdks/releases/tag/livekit-ffi%2Fv0.18.0) [PR #224](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/224)
- New `TrackPublishOptions.Fec` option (`FecProtectionOptions`, with a `Mode` of type
  `Proto.FecProtectionMode` and a `Level` of type `Proto.FecProtectionLevel`) to protect a
  published video track against packet loss with FlexFEC repair packets: fixed, minimum or
  adaptive protection, at a low, medium or high level (about 15%, 25% or 35% overhead), as the
  `fec` field of the Python SDK's `TrackPublishOptions`. Unset uses adaptive protection since
  livekit-ffi v0.20.0 (see above). Simulcast tracks do not negotiate FlexFEC, so a protected
  track needs `TrackPublishOptions.Simulcast = false`. See [Publishing Video](https://github.com/pabloFuente/livekit-server-sdk-dotnet/blob/main/LivekitRtc/README.md#publishing-video). [PR #224](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/224)
- Changed with livekit-ffi v0.18.0 (no public API change):
  - Every video track published with `Simulcast = false` now negotiates FlexFEC (`flexfec-03`)
    with the server, and every subscription accepts FlexFEC repair streams. Which repair packets
    are sent depends on `TrackPublishOptions.Fec` (adaptive by default since livekit-ffi v0.20.0).
    A simulcast track published with a `Fec` mode other than disabled logs the native warning
    `FEC protection ... has no effect on a simulcast track; publish with simulcast disabled to
    send FlexFEC`. [PR #224](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/224)

## 0.1.9

- Update rust-sdks to [livekit-ffi/v0.17.0](https://github.com/livekit/rust-sdks/releases/tag/livekit-ffi%2Fv0.17.0) [PR #219](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/219)
- Changed with livekit-ffi v0.17.0 (no public API change):
  - A track unpublished with `LocalParticipant.UnpublishTrackAsync` while the room is in a full
    reconnection (between `Room.Reconnecting` and `Room.Reconnected`) now stays unpublished:
    `Room.LocalTrackUnpublished` is raised with its publication and the reconnection does not
    publish it again. Before, the event was never raised and the reconnection published the
    track again under a new SID, raising `Room.LocalTrackRepublished` for it. The call can still
    throw `RoomException` (`Failed to unpublish track: engine: internal webrtc failure`) when the
    native SDK could not detach the track from the connection being replaced, although the track
    is unpublished, as in the Node and Python SDKs. [PR #219](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/219)
  - `UnpublishTrackAsync` called again for a track whose unpublication is still in progress now
    throws `RoomException` with `an unpublish request is already pending for track TR_...`, and
    an unpublication whose `Room.LocalTrackUnpublished` the native SDK cannot deliver within
    5 seconds throws `RoomException` with `timed out waiting for LocalTrackUnpublished for track
    TR_...` instead of a `TimeoutException` after 10 seconds. [PR #219](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/219)
  - LiveKit Cloud connections: a full reconnection still starts with the region the session ran
    in, and can now fail over to the other regions of the project, also with the region list the
    server sends when it asks the participant to leave. `Room.ConnectAsync` fetches the region
    list during its first attempt, so a failover no longer waits for it, and a connection
    rejected with HTTP 401 (an invalid or expired token) fails at once instead of being retried
    on every other region. [PR #219](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/219)
- Update rust-sdks to [livekit-ffi/v0.16.0](https://github.com/livekit/rust-sdks/releases/tag/livekit-ffi%2Fv0.16.0) [PR #205](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/205)
- Changed with livekit-ffi v0.16.0 (no FFI protocol or public API change):
  - Opus audio tracks now negotiate NACK, so lost audio packets are retransmitted when RED
    (redundant encoding) is off: on tracks published with `TrackPublishOptions.Red = false`, and
    in rooms connected with `RoomOptions.E2EE`, where the native SDK always turns RED off. Without
    RED, a lost audio packet used to be left to the receiver's loss concealment. [PR #205](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/205)
- Update rust-sdks to [livekit-ffi/v0.15.0](https://github.com/livekit/rust-sdks/releases/tag/livekit-ffi%2Fv0.15.0) [PR #188](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/188)
- Changed with livekit-ffi v0.15.0 (no FFI protocol or public API change):
  - A local track muted with `LocalTrack.Mute()` before or while `PublishTrackAsync` publishes it
    no longer starts sending media once published. The native SDK used to enable the underlying
    media track again, although its publication stayed muted for every participant. [PR #188](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/188)
  - `PublishTrackAsync` throws `RoomException` as soon as the server refuses the track (for a
    participant without `CanPublish`, for example), with the message `Failed to publish track:
    room error engine: internal error: track <name> rejected by the server: NOT_ALLOWED: ...`,
    instead of after the native 10-second publish timeout with `... track publication timed out,
    no response received from the server`. [PR #188](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/188)
  - A `LocalDataTrack` that the server refuses to republish after a reconnection is now
    unpublished: `IsPublished()` returns `false` and `TryPush` throws `PushFrameException`,
    instead of the track still reporting itself as published. [PR #188](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/188)
  - Fixed: closing a room left pending publisher negotiations running in native memory, holding
    their peer connection factory, media threads and encoder resources. [PR #188](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/188)
  - Fixed: an intermittent process abort on Windows when a native WebRTC call reported an error.
    [PR #188](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/188)
  - `VideoStream` no longer makes the native SDK allocate and free a frame-sized buffer for every
    received frame (4.5 MB for a 1628x1920 I420 frame): the native side reuses up to three
    conversion buffers per stream. [PR #188](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/188)

## 0.1.8

- Update rust-sdks to [livekit-ffi/v0.14.0](https://github.com/livekit/rust-sdks/releases/tag/livekit-ffi%2Fv0.14.0) [PR #185](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/185)
- Changed with livekit-ffi v0.14.0:
  - `KeyProvider.SetSharedKey` and `KeyProvider.SetKey` throw `InvalidOperationException` (the native
    log reads `failed to handle request: InvalidRequest("key index out of bounds")`) for a
    `keyIndex` outside 0 to `KeyProviderOptions.KeyRingSize` - 1, which they used to accept
    silently, and `SetSharedKey` also throws in a room connected without
    `KeyProviderOptions.SharedKey`, where it did nothing. For such an index, `ExportSharedKey`,
    `RatchetSharedKey`, `ExportKey` and `RatchetKey` return an empty array (`-1` used to address
    the current key). The native SDK clamps `KeyRingSize` to the range 1 to 255. [PR #185](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/185)
  - A `PerformRpcAsync` call still waiting when its own room disconnects fails with
    `RpcError.Code` 1506 and the message `Connection closed`, instead of 1503
    (`RpcErrorCode.RecipientDisconnected`), which now only means that the destination left.
    `RpcErrorCode` has no member for 1506 (nor do the Node and Python SDKs): compare `Code` with
    1506. [PR #185](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/185)
  - The native SDK logs libwebrtc's warnings and errors at their own level instead of as debug,
    so stderr now shows libwebrtc errors by default, often many per connection and mostly
    harmless (`[ERROR libwebrtc] (basic_packet_socket_factory.cc:54): UDP bind failed with error
    99` for each address it cannot use, for example), and `RUST_LOG=warn` adds its warnings.
    `RUST_LOG=error,libwebrtc=off` hides them again. [PR #185](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/185)
  - LiveKit servers see participants of this SDK as the .NET SDK (`ClientInfo.SDK.DOTNET` in the
    join request) instead of an unknown SDK when they connect over a single peer connection, the
    default of `RoomOptions.SinglePeerConnection`. [PR #185](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/185)
  - The native HTTP client no longer follows a redirect from `https` to plain `http`, so its
    `Authorization` header never reaches a plaintext URL; such a redirect now fails the request. [PR #185](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/185)
  - Fixed: a disconnected `Room` left its remote participants and their tracks, encrypted ones
    included, in native memory. [PR #185](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/185)
- New, as in the Node and Python SDKs:
  - `RoomOptions.RtcConfig`: ICE settings, such as TURN relays only (`IceTransportType.TransportRelay`). [README](README.md#connection-options) [PR #181](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/181)
  - `RoomOptions.ConnectTimeout`, `RoomOptions.SinglePeerConnection` and `RoomOptions.DataStream` (size limit of incoming streams). [PR #181](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/181)
  - `Track.GetStatsAsync`: WebRTC statistics of one track. [README](README.md#statistics) [PR #181](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/181)
  - `AudioProcessingModule`: echo cancellation, noise suppression and gain control. [README](README.md#audio-processing) [PR #181](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/181)
  - Optional parameters: `maxRoundTripLatency` in `PerformRpcAsync`, `isScreencast` in `VideoSource`, and `metadata` in `VideoSource.CaptureFrame` (received in `VideoFrameEvent.Metadata`). [PR #181](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/181)
- Fixed:
  - Text and byte streams from the Node, Python and Rust SDKs (an agent's chat or transcriptions, for example) never arriving, or arriving garbled. [PR #181](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/181)
  - `Room.Dispose`, `Room.Disconnect` and `AudioSource.CaptureFrame` deadlocking on a UI thread (WPF, WinForms, MAUI). [PR #162](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/162)
  - Room events: `LocalTrackPublished` missing when a track was unpublished right away [PR #179](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/179); `TrackSubscribed` with no `TrackUnsubscribed` to follow when the track or its participant went away during the subscription [PR #163](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/163) [PR #177](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/177); a throwing handler hiding the event from the other handlers, and every event held for 10 s after a cancelled `PublishTrackAsync` [PR #162](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/162).
  - Native memory leaks: incoming data streams, events of a closing room and tracks whose subscription failed [PR #159](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/159) [PR #162](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/162); a disconnected `Room` kept in memory for 15 s [PR #168](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/168).
  - Disconnection: a room reconnected right after `DisconnectAsync` received no events, and concurrent `DisconnectAsync`, `Disconnect` and `Dispose` calls could throw. [PR #162](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/162)
  - Disposal races: `AudioSource.Dispose` hanging or crashing with audio still queued [PR #179](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/179); `AudioResampler.Dispose` during `Push` or `Flush` returning garbage or crashing [PR #162](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/162).
  - Audio streams: a slow `FrameProcessor` delaying the events of every room [PR #167](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/167); audio dropped during long pauses of the process, such as a garbage collection [PR #181](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/181).
- Changed:
  - `Room.ConnectAsync` throws `InvalidOperationException` while the room is already connecting. [PR #162](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/162)
  - An already cancelled `CancellationToken` makes `ConnectAsync`, `SimulateScenarioAsync`, `PublishTrackAsync`, `UnpublishTrackAsync`, `PublishDataTrackAsync` and `AudioSource.CaptureFrameAsync` throw `OperationCanceledException` before doing anything. [PR #162](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/162)
  - Deprecated `VideoSource(int, int)`, `VideoSource.CaptureFrame(VideoFrame, long, VideoRotation)` and `PerformRpcAsync(string, string, string, double?)`, replaced by the overloads with the new optional parameters. With C# 12 or older, a call with exactly the old arguments warns CS0618: add the new parameter, for example `new VideoSource(640, 480, isScreencast: false)`. [PR #181](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/181)

## 0.1.7

- Update rust-sdks to [livekit-ffi/v0.13.4](https://github.com/livekit/rust-sdks/releases/tag/livekit-ffi%2Fv0.13.4) [PR #148](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/148)
- Fix the process aborting when a remote participant publishes a transcription whose track SID
  is not a valid track SID (an empty string, for example): the native client panicked while
  handling it. The transcription is now dropped with a native warning, and
  `Room.TranscriptionReceived` is not raised for it. [PR #148](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/148)
- A failed native request no longer prints the whole request to stderr in its
  `failed to handle request` error line, so the key passed to a failing
  `KeyProvider.SetSharedKey` or `KeyProvider.SetKey` call stays out of the console and the
  logs. [PR #148](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/148)
- Publishing a video track with a `TrackPublishOptions.VideoCodec` that no encoder on the host
  can produce (H.265 without an H.265 encoder, for example) now publishes VP8 and logs the
  native warning `no video encoder on this host can produce H265; publishing VP8 instead`,
  instead of announcing a codec the host cannot encode. Pre-encoded publishing
  (`EncodedVideoSource` with `VideoEncoder = EncoderBackendPreEncoded`) no longer needs a local
  encoder for its codec, so pre-encoded H.265 works on any host. [PR #148](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/148)
- Fix `EncodedVideoFrame.Metadata` (sent when `TrackPublishOptions.FrameMetadataFeatures` is
  set) reaching subscribers on the wrong frame when frames share a timestamp or are captured
  within the same millisecond: the sender looked the metadata up by capture time truncated to
  the millisecond, so such frames carried another frame's metadata. [PR #148](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/148)
- Reconnection now spaces its ten attempts like the JavaScript client (waits of 0.3 s, 1.2 s,
  2.7 s, 4.8 s, then 7 s, plus up to 1 s of jitter), so a `Room` rides out a network outage of
  about 45 s before it gives up and raises `Disconnected`; the previous random waits could spend
  every attempt within a few seconds. No new attempt starts once reconnection has run for 60 s,
  so a room no longer stays in `Reconnecting` for minutes, and a join or reconnect whose
  response times out now closes its WebSocket instead of leaving it open. [PR #148](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/148)
- XML documentation comments for every public member, with parameter and return value
  descriptions on every method, for IntelliSense and for the new
  [API reference](https://pablofuente.github.io/livekit-server-sdk-dotnet/) generated with DocFX.
  [commit f5660c2](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f5660c2f0225936951568c0c3ab403175521063a)
- Fix wrong XML documentation: `LocalParticipant.PerformRpcAsync` waits 15 seconds for the response
  by default, not 10; `Room.E2EEStateChanged` fires on every encryption state change, not only on
  errors; this version never calls `FrameProcessor.OnStreamInfoUpdated` and `OnCredentialsUpdated`,
  and never throws `FfiException` or `TrackException` (a failed native request raises
  `InvalidOperationException`, a server error `RoomException`). The defaults of `RoomOptions`,
  `TrackPublishOptions.Simulcast`, `DataPublishOptions.Reliable`, `E2EEOptions` and
  `KeyProviderOptions` are now documented, as is what each `Dispose` releases, and `Room` gains a
  usage example. The API reference lists only the `LiveKit.Proto` types the public API uses.

## 0.1.6

- Fix the process terminating (`FFI Panic` followed by exit code 1) in two situations: calling
  `LocalParticipant.UnpublishTrackAsync` with something that is not a track SID (a track name,
  an empty string, a remote track's SID, which was always empty), which now throws
  `ArgumentException`; and cancelling or timing out `Room.ConnectAsync` once the FFI had
  connected, which left a handshake unanswered that the FFI waits 15 s for before panicking.
  The SDK now completes that handshake and leaves the room in the background. In the same
  spirit, a `PublishTrackAsync` cancelled after the track was published now unpublishes it
  instead of leaving a track on the server the SDK does not know about, and an FFI callback
  that races with a cancelled wait is kept for the reconciliation instead of being dropped. [commit f2765fc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f2765fc14a0a5325be47fae3501a8fc866d53970)
- Fix `Room.Disconnected` and `ConnectionStateChanged` (with `ConnDisconnected`) being raised
  twice on every `DisconnectAsync` (once from the FFI's own disconnected event, once from the
  method), always with `UnknownReason`. They are raised once, with the real reason
  (`ClientInitiated`, `RoomDeleted`, `DuplicateIdentity`, `ParticipantRemoved`...), and
  `Room.LocalParticipant` and `Room.RemoteParticipants` stay readable inside the `Disconnected`
  handlers (they were cleared before the handlers ran). `ConnectAsync` no longer reports a
  spurious `ConnDisconnected` first, and `ConnectionStateChanged` carries the state at the time
  of the change: a slow handler used to make `ConnReconnecting` vanish from the sequence. [commit f2765fc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f2765fc14a0a5325be47fae3501a8fc866d53970)
- Fix `Room.TrackUnsubscribed`, `TrackMuted` and `TrackUnmuted` being dropped (logged as
  `[WARN] RoomEvent.TrackUnsubscribed: Participant ... not found`) when the remote participant
  leaves the room: the lookup ran on the event chain after `ParticipantDisconnected` had already
  removed the participant. Remote track events are now resolved on arrival. `LocalTrackPublished`
  and `LocalTrackSubscribed` no longer poll for the publication inside the event chain (up to
  500 ms of stall per miss, and a dropped event under thread-pool starvation): they wait for
  `PublishTrackAsync` to register it. [commit f2765fc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f2765fc14a0a5325be47fae3501a8fc866d53970)
- Fix `RemoteTrack.Sid`, `Name` and `IsMuted` never being set (the `TrackSubscribed` track
  always reported an empty SID), and local tracks reporting `TR_unknown` after
  `PublishTrackAsync` instead of their publication's SID. [commit f2765fc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f2765fc14a0a5325be47fae3501a8fc866d53970)
- Fix text data streams corrupting multi-byte characters (`€`, accented letters, CJK, emoji)
  that fell on a chunk boundary: chunks were cut every 15000 bytes regardless of UTF-8
  boundaries and decoded one by one, so a replacement character appeared at every boundary.
  Chunks are now split on character boundaries, and the reader joins a character split by
  another sender. [commit f2765fc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f2765fc14a0a5325be47fae3501a8fc866d53970)
- Fix `TextStreamReader` and `ByteStreamReader` reads (`ReadAllAsync`, `await foreach`) waiting
  forever when the sender or the room disconnected before the stream was closed: they now throw
  `StreamException` once the buffered chunks are consumed. Text and byte stream handlers run on
  the thread pool instead of the FFI callback thread: a handler that blocked on `ReadAllAsync`
  deadlocked, and stalled every FFI event of the process. `TextStreamWriter.Dispose()` and
  `ByteStreamWriter.Dispose()` now send the trailer (`using var writer = ...` used to leave the
  remote reader open forever; only `DisposeAsync` closed it); new
  `CloseAsync(reason, attributes, CancellationToken)` overloads; `StreamInfo.Size` is reported
  for an announced size of 0. [commit f2765fc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f2765fc14a0a5325be47fae3501a8fc866d53970)
- Fix `FrameCryptor.SetEnabled` and `SetKeyIndex` failing with
  `InvalidOperationException: FFI request failed: invalid handle`: the requests did not carry
  the track SID the FFI addresses the cryptor by. `FrameCryptor` now exposes `TrackSid` (set by
  `E2EEManager.GetFrameCryptors`) and has a constructor overload taking it. New
  `KeyProviderOptions.KeyDerivationFunction` (defaults to PBKDF2, as before); a null
  `RatchetSalt` now falls back to the default salt instead of throwing. [commit f2765fc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f2765fc14a0a5325be47fae3501a8fc866d53970)
- Fix `AudioSource.CaptureFrameAsync` throwing `TimeoutException` for frames longer than about
  10 s (a TTS clip, a file): the FFI only acknowledges a frame once it fits its queue, so the
  wait is now proportional to the frame. Fix `WaitForPlayoutAsync` never completing when another
  frame was captured meanwhile, and hanging after `Dispose`; cancelling one wait no longer
  cancels the others. [commit f2765fc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f2765fc14a0a5325be47fae3501a8fc866d53970)
- Fix `AudioResampler.Flush()` returning a frame with zero samples before any audio was pushed,
  and ignoring resampling errors. `Push(AudioFrame)` now rejects frames with another channel
  count or sample rate (the output used to be garbage of half the duration), and push and flush
  are safe to call from several threads. [commit f2765fc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f2765fc14a0a5325be47fae3501a8fc866d53970)
- Fix `DataTrackStream.ReadAsync` throwing `ChannelClosedException` when the stream is disposed
  while a read is pending: it returns null, like at the end of the stream. [commit f2765fc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f2765fc14a0a5325be47fae3501a8fc866d53970)
- Fix RPC: `RpcError.RpcData` was `""` instead of null when the remote error carried no data;
  the message and the full stack trace of an exception thrown by an RPC handler were sent to
  the remote caller, now only the built-in `Application error in method handler` crosses the
  wire and the exception is logged locally with `[ERROR]`, as the Node and Python SDKs do; and
  `PerformRpcAsync` surfaces the FFI's `RpcError` with `ResponseTimeout` instead of a generic
  `TimeoutException` when `responseTimeout` elapses. [commit f2765fc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f2765fc14a0a5325be47fae3501a8fc866d53970)
- Media delivery: `AudioStream` bounded buffers (`capacity > 0`) drop the oldest frame instead
  of the newest when the consumer falls behind, like `VideoStream` and the Python SDK; a frame
  processor that throws is logged with `[WARN]` (`Debug.WriteLine` was silent in Release
  builds); audio and video frames and data packets are block-copied out of native memory (a
  byte loop on the FFI callback thread delayed every other event, 3 MB per 1080p frame); the
  frames the native side still emits right after a stream is disposed are released instead of
  leaked; and `AudioMixer` reads its sources concurrently (N stalled sources cost one timeout,
  not N) and keeps a source that stalls for one round instead of removing it for good. [commit f2765fc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f2765fc14a0a5325be47fae3501a8fc866d53970)
- Participants: new `Participant.Attributes` (kept current by `ParticipantAttributesChanged`,
  which left it stale), `Participant.State` and `Participant.DisconnectReason` (set before
  `ParticipantDisconnected` is raised). `Participant.TrackPublications` returns a snapshot:
  enumerating it while a track event was handled could throw `Collection was modified`.
  `LocalTrackPublication.WaitForSubscriptionAsync` continuations no longer run inline on the
  room's event chain (delaying the following events), and the wait is cancelled when the room
  disconnects instead of hanging forever. [commit f2765fc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f2765fc14a0a5325be47fae3501a8fc866d53970)
- Rooms and the FFI client: a connected `Room` that is never disposed no longer stays
  referenced by the process-wide FFI client (it listens from `ConnectAsync` to the disconnect);
  `Room.Dispose()` now delivers the teardown events like `DisconnectAsync` does; the FFI event
  queue no longer fills up with media frames, which made every request wait scan a thousand
  stale events and could evict a pending callback (spurious `TimeoutException` under media
  load); one throwing event subscriber no longer hides the event from the other rooms and
  streams; and handler exceptions are logged with their type and stack trace, not only the
  message. `FfiClient.CopyBuffer` threw `EntryPointNotFoundException` (the native library has
  no such export) and is now implemented in managed code; `FfiClient.RetrievePtr` has the same
  problem and cannot be fixed (a pointer to a managed array is only valid while pinned), so it
  is marked `[Obsolete]`. [commit f2765fc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/f2765fc14a0a5325be47fae3501a8fc866d53970)

## 0.1.5

- Update rust-sdks to [livekit-ffi/v0.13.3](https://github.com/livekit/rust-sdks/releases/tag/livekit-ffi%2Fv0.13.3) ([commit 1001476](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/10014763a5212503352f2a39477ae86acf8add87))
- Fix process crash (native panic `index out of bounds: the len is 0 but the index is 0`) when
  converting or capturing video frames in the `I420A`, `I422`, `I444` and `I010` formats.
  `VideoFrame` only described the planes of `I420` and `NV12` buffers to the FFI, so the native
  side found no planes for the other planar formats. All planar formats are now described from a
  single plane table that is shared with `VideoFrame.GetPlane`, which also makes `GetPlane` work for
  `I010`. [commit 026961e](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/026961e5fa1367fdac9d1954db456cd2f374b4e3)
- Fix a possible native access violation (process crash) when capturing audio or video frames.
  The frame's managed sample/pixel array was only pinned while the pointer handed to the FFI was
  built, not while the capture request was serialized and sent, so a compacting garbage
  collection in between could move the array and leave the native side reading a stale pointer.
  `AudioSource.CaptureFrameAsync`, `VideoSource.CaptureFrame` and `VideoFrame.Convert` now keep
  the buffer (and, for planar video formats, every plane pointer) pinned through request
  serialization and the native call. [PR #143](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/143) (audio) and
  [PR #144](https://github.com/pabloFuente/livekit-server-sdk-dotnet/pull/144) (video).
- Fix `Room.LocalTrackUnpublished` being dropped (logged as
  `[WARN] RoomEvent.LocalTrackUnpublished: Publication ... not found`) when the FFI
  `UnpublishTrack` callback was processed before the matching `LocalTrackUnpublished` room
  event. `LocalParticipant.UnpublishTrackAsync` now hands the removed publication over to the
  room event instead of dropping it, and the event handler no longer retries the lookup, which
  used to stall the room's FIFO event chain for up to 500ms per miss and delay every following
  event. Most visible when unpublishing many tracks at once. [commit 18d3966](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/18d3966a9c742e0f99a659b0d40ec0b538dd43f2)
- The SDK version that the FFI sends to the LiveKit server as the client SDK version now
  follows the package version in `LivekitRtc.csproj`. It was hard-coded to `0.1.0`.
  [commit 8ce5332](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/8ce53323aedfa79d35091d3824e5ea982c7c3a7c)
- The NuGet package now embeds this changelog as its release notes, as `Livekit.Server.Sdk.Dotnet`
  already did. [commit 880a38e](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/880a38e82783fa5a797e80f82af94f0286f0cf66)
- Data tracks, reaching parity with the Python RTC SDK: `LocalParticipant.PublishDataTrackAsync`
  returns a `LocalDataTrack` to push `DataTrackFrame`s on. Remote tracks arrive through the new
  `Room.DataTrackPublished` and `Room.DataTrackUnpublished` events (and are listed in
  `Room.RemoteDataTracks`); `RemoteDataTrack.Subscribe()` returns a `DataTrackStream` that can
  be read with `await foreach` and ends when the track is unpublished. [commit a3147e8](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/a3147e8923ed76611550bd38050ed18588f6164b)
- New `EncodedVideoSource` to publish pre-encoded video (H.264, VP8, ...) without re-encoding it:
  `LocalVideoTrack.Create(name, encodedSource)`, `CaptureFrame(EncodedVideoFrame)` and
  `TakeFeedback()` for the key-frame and bitrate requests to forward to the encoder. [commit a3147e8](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/a3147e8923ed76611550bd38050ed18588f6164b)
- New subscriber-side controls on `RemoteTrackPublication`: `SetVideoQuality` (simulcast layer),
  `SetEnabled` (pause receiving without unsubscribing) and `SetVideoDimensions`. [commit a3147e8](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/a3147e8923ed76611550bd38050ed18588f6164b)
- New room events `ParticipantPermissionsChanged` (with the new `Participant.Permissions`
  property), `ParticipantActive`, `LocalTrackRepublished` (local publications are now updated in
  place and re-keyed after a full reconnect instead of going stale) and
  `DataChannelBufferedAmountLowThresholdChanged`, raised after the new
  `LocalParticipant.SetDataChannelBufferedAmountLowThreshold`. Bulk participant updates sent by
  the server are now applied to the participant objects. [commit a3147e8](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/a3147e8923ed76611550bd38050ed18588f6164b)
- New `Room.SimulateScenarioAsync(Proto.SimulateScenarioKind)` to force the reconnection paths
  from tests without touching the network: a full reconnect (the SDK rebuilds its session and
  republishes its local tracks, raising `LocalTrackRepublished`), a resume, a server-initiated
  leave... It mirrors `Room.simulate_scenario` in the Python SDK and `Room.simulateScenario` in
  the Node SDK. See
  [Simulating Reconnections](https://github.com/pabloFuente/livekit-server-sdk-dotnet/blob/main/LivekitRtc/README.md#simulating-reconnections). [commit a3147e8](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/a3147e8923ed76611550bd38050ed18588f6164b)

## 0.1.4

- Update rust-sdks to [livekit-ffi/v0.12.76](https://github.com/livekit/rust-sdks/releases/tag/livekit-ffi%2Fv0.12.76) ([commit 36077cc](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/36077cc273bd2a8c0952aafc818ca65c77e2af53))
- Add all the missing `TrackPublishOptions` fields, reaching parity with the Node/Python/Rust
  RTC SDKs: `VideoCodec` (select the codec of published video tracks: VP8, H264, AV1, VP9...),
  `Dtx`, `Red`, `Stream`, `PreconnectBuffer`, `FrameMetadataFeatures`, `ScalabilityMode`
  (SVC publishing for VP9/AV1), `VideoEncoder` (preferred encoder backend) and
  `DegradationPreference`. All new options are nullable and unset keeps the previous
  behavior (the SDK defaults). The `TrackPublishOptions` → `Proto.TrackPublishOptions`
  mapping is now covered by unit tests, including a parity guard that fails when a future
  FFI proto regeneration introduces fields not exposed by the SDK. [commit 3e3cfb4](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/3e3cfb459794d2b031d69bc58933bc833c2cb8d5)

## 0.1.3

- Update rust-sdks to [livekit-ffi/v0.12.60](https://github.com/livekit/rust-sdks/releases/tag/livekit-ffi%2Fv0.12.60) ([commit 65e5fc4](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/65e5fc4accdd8060cc8994c8e672161a9c4d9bd2))

## 0.1.2

- Update rust-sdks to [livekit-ffi/v0.12.50](https://github.com/livekit/rust-sdks/releases/tag/livekit-ffi%2Fv0.12.50) ([commit 5225cc6](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/5225cc60c9acaf98fbced1f11193b50f9cc2a228))

## 0.1.1

- Update livekit/protocol to [v1.45.1](https://github.com/livekit/protocol/releases/tag/%40livekit%2Fprotocol%401.45.1) ([commit b6f0054](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/b6f00545ef4f9c87f4b6e1915f140d7e0f6e512d))

## 0.1.0

- Initial release of Livekit.Rtc.Dotnet SDK. [commit d110d6c](https://github.com/pabloFuente/livekit-server-sdk-dotnet/commit/d110d6c21d40b58f4af7f7f68f12e4d80d5dde93)
