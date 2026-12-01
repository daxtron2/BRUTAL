# RakNet networking

**Subsystem:** `networking`
**Libraries:** `Brutal.RakNet` (`Brutal.RakNetApi`, `Brutal.RakNetApi.Utility`)
**Sample:** [`samples/Docs/DocsRakNet.cs`](../../samples/Docs/DocsRakNet.cs) pinned to `Ahwoo.Brutal.RakNet@2026.10.3`

**Verification scope:** both (source and `Ahwoo.Brutal.RakNet@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.RakNet@2026.10.3`: the package metadata contains six compiler-generated fixed-buffer nested types for the `fixed` fields in `RakNetStatistics`, `SockaddrIn`, and `SocketDescriptor`. No source-declared type is missing from the checkout and no checkout type is missing from the package.

## Purpose

`Brutal.RakNet` exposes the RakNet networking engine to C#. On loopback the engine delivered 32 `PacketReliability.ReliableOrdered` packets in send order on one ordering channel, answered a connected `Ping` so that `GetAveragePing`, `GetLastPing`, and `GetLowestPing` turned non-negative, answered an unconnected `Ping` with `ID_UNCONNECTED_PONG` (id 28), and refused a new connection from a banned address with `ID_CONNECTION_BANNED` (id 23) until `RemoveFromBanList` cleared the entry. **Verified** (`samples/Docs/DocsRakNet.cs` printed `ReliableOrdered: sent=32 received=32 first=0 last=31 inOrder=True`, `ping after connected Ping: average=15 last=15 lowest=15`, `ping: client received id=28 (UnconnectedPong)`, and `banned client received id=23`).

Retransmission and reordering recovery on a lossy link, priority-mode effects within one send queue, bandwidth limits (`SetPerConnectionOutgoingBandwidthLimit`, `ApplyNetworkSimulator`), and the rest of the README's engine description remain unverified. **Unverified** (`Ahwoo.Brutal.RakNet@2026.10.3/README.md`, the description of the wrapped engine; no lossy link, competing priority queue, or bandwidth measurement on this host).

The managed surface has two halves. `RakPeerInterface` is a generated static class of extension methods that forwards each call to a `RakNetDLL` entry point. The hand-written partials give the address and socket structs usable constructors, text formatting, and UTF-8 host storage. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `RakPeerInterface`, `Brutal.RakNet/Manual/APIPartials/SystemAddress.cs`, `SocketDescriptor.cs`, `AddressOrGuid.cs`, `RakNetGuid.cs`).

Every peer is a native object referenced by a `RakPeerInstance` handle. A process creates one handle per peer, starts it with a list of socket descriptors, and then drives it by draining `Receive` in a loop. **Verified** (`Brutal.RakNet/Generated/Classes/RakNetLibrary.gen.cs`, `CreateInstance`, `Brutal.RakNet/Generated/Handles/RakPeerInstance.gen.cs`, `RakPeerInstance`, `Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Startup`, `Receive`).

The checkout has no project files. Results quoted from the sample run are verified against `Ahwoo.Brutal.RakNet@2026.10.3`, not against this checkout. **Verified** (repository root listing with no `.csproj`, `.sln`, or `Directory.*` file).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `RakNetLibrary` | `Brutal.RakNetApi` | Static factory that calls the native `CreateInstance`. | **Verified** (`Brutal.RakNet/Generated/Classes/RakNetLibrary.gen.cs`, `CreateInstance`) |
| `RakPeerInstance` | `Brutal.RakNetApi` | Disposable handle to one native peer. `RakPeerInterface` extension methods take it as `this`. | **Verified** (`Brutal.RakNet/Generated/Handles/RakPeerInstance.gen.cs`, `RakPeerInstance`, `Dispose`, `IsNull`) |
| `RakPeerInterface` | `Brutal.RakNetApi` | 68 public members for the native peer: startup, connections, send, receive, pings, bans, statistics. All but `Get64BitUniqueRandomNumber` and `DestroyInstance` are `this RakPeerInstance` extensions. | **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, all public members) |
| `SocketDescriptor` | `Brutal.RakNetApi` | Port, 32-byte host buffer, address family, and blocking flag for one socket. | **Verified** (`Brutal.RakNet/Manual/APIPartials/SocketDescriptor.cs`, `SocketDescriptor`, `SetHostAddress`) |
| `SystemAddress` | `Brutal.RakNetApi` | IPv4 address plus port and system index, with text formatting. | **Verified** (`Brutal.RakNet/Manual/APIPartials/SystemAddress.cs`, `SystemAddress`, `ToString`) |
| `SockaddrIn`, `SockAddrUtility` | `Brutal.RakNetApi` | Explicit-layout socket address with a platform-selected family field. | **Verified** (`Brutal.RakNet/Manual/APIPartials/SockaddrIn.cs`, `SockaddrIn`, `SockAddrUtility`) |
| `AddressOrGUID` | `Brutal.RakNetApi` | One parameter type that accepts either a `RakNetGUID` or a `SystemAddress`. | **Verified** (`Brutal.RakNet/Manual/APIPartials/AddressOrGuid.cs`, `AddressOrGUID`, `From`) |
| `RakNetGUID` | `Brutal.RakNetApi` | 64-bit connection identity with an unassigned sentinel and value equality on `G`. | **Verified** (`Brutal.RakNet/Manual/APIPartials/RakNetGuid.cs`, `RakNetGUID`, `UNASSIGNED_RAKNET_GUID`) |
| `Packet` | `Brutal.RakNetApi` | Received message header: sender address, GUID, byte and bit length, and a native data pointer. | **Verified** (`Brutal.RakNet/Generated/Classes/Packet.gen.cs`, `Packet`) |
| `Stream` | `Brutal.RakNetApi.Utility` | `ref struct` reader and writer over one byte span, with timestamp message helpers. | **Verified** (`Brutal.RakNet/Manual/Utility/Stream.cs`, `Stream`, `WriteTimestampMessageId`, `TryReadTimestampedMessageId`) |
| `Time` | `Brutal.RakNetApi.Utility` | `Stopwatch`-based millisecond timestamps in RakNet units. | **Verified** (`Brutal.RakNet/Manual/Utility/Time.cs`, `RakNetTimeMs`, `SecondsFromRakNetTimestamp`) |
| `StartupResult`, `ConnectionAttemptResult`, `ConnectionState` | `Brutal.RakNetApi` | Outcomes for `Startup`, `Connect`, and `GetConnectionState`. | **Verified** (`Brutal.RakNet/Generated/Enums/`, the three files) |
| `DefaultMessageIDTypes` | `Brutal.RakNetApi` | 135 wire message ids, with user ids starting at `UserPacketEnum` = 134. | **Verified** (`Brutal.RakNet/Generated/Enums/DefaultMessageIDTypes.gen.cs`, `UserPacketEnum`, `docs/api/raknet.enums.md`) |
| `PacketPriority`, `PacketReliability` | `Brutal.RakNetApi` | Priority and reliability arguments of `Send`. | **Verified** (`Brutal.RakNet/Generated/Enums/PacketPriority.gen.cs`, `Brutal.RakNet/Generated/Enums/PacketReliability.gen.cs`) |
| `PublicKey`, `PublicKeyMode` | `Brutal.RakNetApi` | Optional security parameters for `Connect`. | **Verified** (`Brutal.RakNet/Generated/Classes/PublicKey.gen.cs`, `Brutal.RakNet/Generated/Enums/PublicKeyMode.gen.cs`) |
| `RakNetStatistics`, `RakNetSocket2` | `Brutal.RakNetApi` | Per-connection counters and the native socket view. | **Verified** (`Brutal.RakNet/Generated/Classes/RakNetStatistics.gen.cs`, `Brutal.RakNet/Generated/Classes/RakNetSocket2.gen.cs`) |

## Lifecycle

1. Call `RakNetLibrary.CreateInstance()` once per peer. Test `IsNull()` before using the handle. **Verified** (`Brutal.RakNet/Generated/Classes/RakNetLibrary.gen.cs`, `CreateInstance`, `Brutal.RakNet/Generated/Handles/RakPeerInstance.gen.cs`, `IsNull`, `samples/Docs/DocsRakNet.cs` created a server and a client).
2. Build one `SocketDescriptor` per socket. The server passes a fixed port, and a client can pass port 0 to let the OS assign one. **Verified** (`Brutal.RakNet/Manual/APIPartials/SocketDescriptor.cs`, `SocketDescriptor(int, AddressFamily)`, `SocketDescriptor()`, `samples/Docs/DocsRakNet.cs` printed `client Startup(port=0) -> RaknetStarted` and the server later saw the client on port `62023`).
3. Call `Startup(maxConnections, descriptors)`. A pure client passes 1. A server passes its connection budget and then calls `SetMaximumIncomingConnections`. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Startup`, `SetMaximumIncomingConnections`, sample run printed `server Startup(port=60481) -> RaknetStarted`, `maxIncoming=4`, and `maxPeers=8`). A peer that never calls `SetMaximumIncomingConnections` reports `GetMaximumIncomingConnections()` = 0 and refuses an incoming connection: the client received `NoFreeIncomingConnections` (id 20), ended at `IsNotConnected`, and the server kept 0 connections. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `GetMaximumIncomingConnections`, `samples/Docs/DocsRakNet.cs` printed `gated server: maxIncoming=0 maxPeers=4 connections=0`, `gated client received id=20 (NoFreeIncomingConnections)`, and `gated server: refused=True refusalId=20 state=IsNotConnected connections=0`).
4. Call `Connect(host, port, password, publicKey)`. The result `ConnectionAttemptStarted` only means the attempt began. Poll `GetConnectionState` and `Receive` until the client gets `ConnectionRequestAccepted` and the server gets `NewIncomingConnection`. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Connect`, `GetConnectionState`, `samples/Docs/DocsRakNet.cs` printed `-> ConnectionAttemptStarted`, `client state right after Connect: IsPending`, `client received id=16`, `client: state=IsConnected`, and `server received id=19`).
5. Build a send buffer whose first byte is a message id at or above `UserPacketEnum`, then call `Send` with a priority, a reliability, an ordering channel, and the target as `AddressOrGUID`. The call returns a receipt number. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Send`, `samples/Docs/DocsRakNet.cs` printed `client Send: receipt=1 bytes=15`). The boundary is a convention, not a check: `Send` returned nonzero receipts for first bytes 0 (`ConnectedPing`) and 133 (`Reserved9`), `Receive` surfaced 133 as a packet, and 0 never reached it. **Verified** (`samples/Docs/DocsRakNet.cs` printed `client Send(firstByte=0 ConnectedPing, 1 byte) -> receipt=2`, `client Send(firstByte=133 Reserved9, below UserPacketEnum=134) -> receipt=3`, and `server received a packet whose first byte is 133 (Reserved9), below UserPacketEnum`).
6. Drain `Receive` on each peer and hand every returned `Packet*` back with `DeallocatePacket`. Read the id and payload with `Stream` over `packet->Data`. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Receive`, `DeallocatePacket`, `Brutal.RakNet/Manual/Utility/Stream.cs`, `samples/Docs/DocsRakNet.cs` read `token=0xBEEF payload='hello raknet'` and the echo).
7. End the connection with `CloseConnection(target, sendDisconnectionNotification: true)`. The other peer receives `DisconnectionNotification`, and the caller's `GetConnectionState` moves to `IsDisconnected`. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `CloseConnection`, `samples/Docs/DocsRakNet.cs` printed `server received id=21` and `client final state=IsDisconnected connections=0`).
8. Call `Shutdown(blockDuration)` on every peer, check `IsActive()`, then `Dispose()` the handle. `Dispose` calls the native `DestroyInstance` and clears the handle. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Shutdown`, `IsActive`, `Brutal.RakNet/Generated/Handles/RakPeerInstance.gen.cs`, `Dispose`, `samples/Docs/DocsRakNet.cs` printed `after Shutdown: serverActive=False clientActive=False` and `after Dispose: serverNull=True clientNull=True`). `Shutdown` stops the network thread and closes the socket: `IsActive()` became false, `NumberOfConnections()` dropped to 0, `Receive()` returned null, and a new peer started on the same port. With `blockDuration` above zero it also delivered `ID_DISCONNECTION_NOTIFICATION` (id 21) to the connected peer; with 0 no notification arrived and the peer stayed at `IsConnected`; a `disconnectionNotificationPriority` of `(PacketPriority)0` did not suppress the notification. The `orderingChannel` argument is not observable from the received packet. **Verified** (`samples/Docs/DocsRakNet.cs` printed `server Shutdown(blockDuration=500, orderingChannel=5, HighPriority) -> active=False connections=0`, `client received id=21 after server Shutdown(500, 5)`, `rebind port 60481 after Shutdown -> RaknetStarted`, `rebound server Shutdown(blockDuration=0, HighPriority) -> active=False silentNotice=False silentState=IsConnected`, and `priority server Shutdown(blockDuration=500, orderingChannel=5, priority=0) -> active=False notice=True`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses `Brutal.Strings` | `SocketDescriptor.SetHostAddress(string)` encodes the host with `Utf8.TryGetBytes`. The sample also encodes its host and payload with that method. | **Verified** (`Brutal.RakNet/Manual/APIPartials/SocketDescriptor.cs`, `SetHostAddress(string)`, `samples/Docs/DocsRakNet.cs`, `Utf8.TryGetBytes`) |
| Uses `Brutal.Core` | BOOL parameters and returns use `Bool8`, which converts implicitly to `bool`. `RakPeerInstance` implements `INullable`. | **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `IsActive`, `Send`, `Brutal.RakNet/Generated/Handles/RakPeerInstance.gen.cs`, `INullable`, `Brutal.Core/Types/Bool8.cs`, `Bool8`) |
| Uses `Brutal.Interop` | `GetLocalIP` declares `StringMarshallingCustomType = typeof(Brutal.Interop.InteropStringMarshaller)`. | **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `GetLocalIP`) |
| Uses `CommunityToolkit.HighPerformance` | `Stream.RemainingAs<T>` casts the remaining bytes with `SpanExtensions.Cast<byte, T>`. | **Verified** (`Brutal.RakNet/Manual/Utility/Stream.cs`, `RemainingAs`, the `using CommunityToolkit.HighPerformance;` directive) |
| Uses the native `RakNetDLL` | Every binding names that library, and the package depends on `Ahwoo.BRUTAL.RakNet.Native`, which ships win-x64, linux-x64, and osx-arm64 binaries. | **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `[LibraryImport("RakNetDLL", ...)]`, `ahwoo.brutal.raknet/2026.10.3/ahwoo.brutal.raknet.nuspec`, `ahwoo.brutal.raknet.native/2026.10.3/runtimes/`) |

The `strings`, `core`, and `interop` pages are written. The `CommunityToolkit.HighPerformance` page is not written.

## Related pages

- [strings](strings.md)
- [core](core.md)
- [interop](interop.md)
- [RakNet API](../api/raknet.md)
- [RakNet type index](../api/raknet.index.md)
- [RakNet enum members](../api/raknet.enums.md)

## Constraints and gotchas

- `Receive` returns a native packet each call and null when the queue is empty. Call it in a loop every tick, and call `DeallocatePacket` for every packet, including the ones the game ignores. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, the `Receive` comment, `DeallocatePacket`, `samples/Docs/DocsRakNet.cs` drains both peers and deallocates every packet).
- `Connect` forwards the host span as a pointer with no length. The sample passed a 16-byte zeroed buffer holding `127.0.0.1`, so the text ends in a zero byte. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Connect`, `ConnectShim`, `samples/Docs/DocsRakNet.cs` printed `hostBytes=9`).
- `AddToBanList`, `RemoveFromBanList`, `IsBanned`, and the unconnected `Ping(host, port, ...)` overload pass their address span the same way, as a pointer with no length. The sample supplies zeroed buffer text, such as `Utf8Z("127.0.0.1")` or `Utf8Z("127.0.0.*")`, so each address ends in a zero byte. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `AddToBanList`, `RemoveFromBanList`, `IsBanned`, `Ping`, `samples/Docs/DocsRakNet.cs` printed `after AddToBanList(127.0.0.1): banned127001=True` and `unconnected Ping(127.0.0.1:60481, ...) -> True`).
- A banned address still gets `ConnectionAttemptStarted` from `Connect`. The refusal arrives later as `ID_CONNECTION_BANNED` (id 23), and the peer stays out of `IsConnected`. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `AddToBanList`, `samples/Docs/DocsRakNet.cs` printed `banned client Connect(port=60481) -> ConnectionAttemptStarted` and `banned client received id=23`).
- Ban entries match the full address unless they contain a wildcard (the `AddToBanList` comment documents a `128.0.0.*` form): `127.0.0.1` did not ban `127.0.0.2`, while `127.0.0.*` banned both. Adding an entry does not disturb established connections. **Verified** (`samples/Docs/DocsRakNet.cs` printed `after AddToBanList(127.0.0.1): banned127001=True banned127002=False connections=1` and `after AddToBanList(127.0.0.*): banned127001=True banned127002=True`).
- `GetAveragePing`, `GetLastPing`, and `GetLowestPing` return -1 for an address with no connection. After `Ping` on a connected system all three turn non-negative, and `GetLowestPing` does not exceed `GetLastPing`. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, the three members, `samples/Docs/DocsRakNet.cs` printed `ping unknown target: average=-1 last=-1 lowest=-1` and `ping after connected Ping: average=15 last=15 lowest=15`).
- `ReliableOrdered` was checked only over a loopback socket, which does not drop or reorder datagrams. The sample asserts arrival order for 32 packets on one channel, not recovery from loss. **Verified** (`samples/Docs/DocsRakNet.cs` printed `ReliableOrdered: sent=32 received=32 first=0 last=31 inOrder=True`).
- `Startup` returns `RaknetAlreadyStarted` for a second call on an active peer and keeps the original configuration. Call `Shutdown` before starting again with new settings. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Startup`, `samples/Docs/DocsRakNet.cs` printed `server second Startup while active -> RaknetAlreadyStarted`).
- `Startup` passes `threadPriority` straight through, and its default is the sentinel `-99999`. Pass a real native thread priority only when you know the platform value. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Startup`, `StartupShim`).
- `SystemAddress` and `AddressOrGUID` declare `ToString(bool, ...)` without overriding `object.ToString()`. String interpolation prints the type name, so call `ToString()` or `ToString(true)` explicitly. **Verified** (`Brutal.RakNet/Manual/APIPartials/SystemAddress.cs`, `ToString`, `Brutal.RakNet/Manual/APIPartials/AddressOrGuid.cs`, `ToString`, `samples/Docs/DocsRakNet.cs` printed `interpolated SystemAddress = 'Brutal.RakNetApi.SystemAddress'`).
- `SystemAddress.ToString` byte-swaps `Address.Addr4.SinPort`. Writing a port by hand requires `BinaryPrimitives.ReverseEndianness`, or the port prints byte-swapped. **Verified** (`Brutal.RakNet/Manual/APIPartials/SystemAddress.cs`, `ToString`, `samples/Docs/DocsRakNet.cs`, `MakeAddress` plus `withPort='127.0.0.1:27015'`).
- `SocketDescriptor.HostAddress` is a 32-byte buffer and the encoder reserves one byte for the terminator. A host that encodes to 31 or more UTF-8 bytes throws `ArgumentException` and leaves the stored address unchanged. **Verified** (`Brutal.RakNet/Manual/APIPartials/SocketDescriptor.cs`, `SetHostAddress`, `samples/Docs/DocsRakNet.cs` printed the exception message).
- `Stream` is a `ref struct`. Passing it to a method copies the position, so writes stay invisible to the caller. Pass by `ref` or return the stream. **Verified** (`Brutal.RakNet/Manual/Utility/Stream.cs`, the type warning and the `_pos` field).
- `Stream.Write(ReadOnlySpan<byte>)` copies and advances without calling `EnsureRemaining`. An oversized span write fails with the `Span<T>.CopyTo` exception text rather than the stream's byte-count message. **Verified** (`Brutal.RakNet/Manual/Utility/Stream.cs`, `Write(ReadOnlySpan<byte>)`, `EnsureRemaining`, `samples/Docs/DocsRakNet.cs` printed `Destination is too short.`).
- `Stream` does not reset its position. A reader starts at byte 0 of the span it is given, so construct it from `Written()` or from the packet length. **Verified** (`Brutal.RakNet/Manual/Utility/Stream.cs`, `_pos` initial value, `Written`, `samples/Docs/DocsRakNet.cs`, `new RakNetStream(buffer[..writtenLength])`).
- `Time.RakNetTimeMs` and `Time.TimestampNowSeconds` share the `Stopwatch` origin. `SecondsFromRakNetTimestamp` does not rebase the value, so its result is seconds on that counter, not seconds since process start. **Verified** (`Brutal.RakNet/Manual/Utility/Time.cs`, all three members, sample output `SecondsFromRakNetTimestamp(1500)=1.5`).
- A `Packet*` must not be retained after `DeallocatePacket`, and its `Data` pointer must not be freed by managed code. **Verified** (`Brutal.RakNet/Generated/Classes/Packet.gen.cs`, `Data`, `DeleteData`, `Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `DeallocatePacket`).
- `RakPeerInstance.Dispose` zeroes only its own copy of the handle. Keep one owning variable, and call `Dispose` once. **Verified** (`Brutal.RakNet/Generated/Handles/RakPeerInstance.gen.cs`, `Dispose`).
- The `GetStatistics` comment states that the overload without a supplied struct uses a static result and is not thread-safe. The sample does not call it. **Unverified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, the `GetStatistics` comment).

## Minimal example

```csharp
var server = RakNetLibrary.CreateInstance();
var started = server.Startup(8, new[] { new SocketDescriptor(60481, AddressFamily.InterNetwork) });
if (started != StartupResult.RaknetStarted)
    throw new InvalidOperationException($"Startup failed: {started}");
server.SetMaximumIncomingConnections(4);

var client = RakNetLibrary.CreateInstance();
client.Startup(1, new[] { new SocketDescriptor() });

Span<byte> host = stackalloc byte[16];
host.Clear();
Utf8.TryGetBytes("127.0.0.1", host, out _);
client.Connect(host, 60481, ReadOnlySpan<byte>.Empty, null);

// Drain Receive on both peers until the client gets ConnectionRequestAccepted
// and the server gets NewIncomingConnection, then Send a buffer whose first
// byte is (byte)DefaultMessageIDTypes.UserPacketEnum.
```

The full sample builds and runs a server and a client on loopback, sends a `UserPacketEnum` packet containing a token and the text `hello raknet`, echoes it back, asserts both payloads, closes the connection, then reconnects and shuts the server down. It also checks the default incoming connection limit, the `Send` id boundary, the arrival order of 32 `ReliableOrdered` packets, connected and unconnected pings, ban-list matching and removal, the shutdown notification, and that a shut-down peer releases its port: [`samples/Docs/DocsRakNet.cs`](../../samples/Docs/DocsRakNet.cs). It built with `dotnet build samples/Docs/DocsRakNet.cs` and ran with `dotnet run samples/Docs/DocsRakNet.cs`, exit code 0, against `Ahwoo.Brutal.RakNet@2026.10.3`. **Verified** (two runs printed `DocsRakNet: all assertions passed.` and exited 0).

## Inferences

None.
