# Brutal.RakNet API

**Namespace:** `Brutal.RakNetApi`, `Brutal.RakNetApi.Utility`
**Library:** `Brutal.RakNet`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.RakNet@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.RakNet@2026.10.3`: the package metadata contains six compiler-generated fixed-buffer nested types, `RakNetStatistics.<ValueOverLastSecond>e__FixedBuffer`, `RakNetStatistics.<RunningTotal>e__FixedBuffer`, `RakNetStatistics.<MessageInSendBuffer>e__FixedBuffer`, `RakNetStatistics.<BytesInSendBuffer>e__FixedBuffer`, `SockaddrIn.<SinZero>e__FixedBuffer`, and `SocketDescriptor.<HostAddress>e__FixedBuffer`, produced from the `fixed` fields. No source-declared type is missing from the checkout and no checkout type is missing from the package.

The checkout has no project file. The 30 public types fall into three groups: generated RakNet bindings under `Brutal.RakNet/Generated/`, hand-written partials for the address and socket structs, and two utility types under `Brutal.RakNetApi.Utility`. **Verified** (`Brutal.RakNet/Generated/`, `Brutal.RakNet/Manual/`, repository root listing with no `.csproj`, `.sln`, or `Directory.*` file).

Behavior described from a run below was observed with `samples/Docs/DocsRakNet.cs` against `Ahwoo.Brutal.RakNet@2026.10.3`, not against this checkout. **Verified** (`samples/Docs/DocsRakNet.cs` run output, `DocsRakNet: all assertions passed.`).

## Hand-written types

### Namespace `Brutal.RakNetApi`

#### `SystemAddress`
```csharp
[StructLayout(LayoutKind.Sequential)]
public partial struct SystemAddress
{
    public AddressSystemAddress Address;
    public ushort DebugPort;
    public ushort SystemIndex;

    public SystemAddress();
    public string ToString(bool includePort = false, char portDelimiter = ':');
    public static readonly SystemAddress UNASSIGNED_SYSTEM_ADDRESS;
}
```
- **Parameters:** `includePort` appends the port. `portDelimiter` is the character before the port.
- **Returns:** `ToString` returns the dotted IPv4 text, optionally followed by the delimiter and port.
- **Behavior:** the constructor sets `Address.Addr4.SinFamily` to `AddressFamily.InterNetwork`, leaves the rest of the union zeroed, and sets `SystemIndex` to `unchecked((ushort)(-1))`. `ToString` builds an `IPAddress` from the four bytes at `Address.Addr4.SinAddr.SUn.SUnB.SB1` and reads the port from `SinPort` with `BinaryPrimitives.ReverseEndianness`. Because `SinPort` is stored in network byte order, a caller that fills the struct by hand must write the port byte-swapped. `UNASSIGNED_SYSTEM_ADDRESS` is a static `new()` instance. **Verified** (`Brutal.RakNet/Manual/APIPartials/SystemAddress.cs`, `SystemAddress`, `ToString`, `UNASSIGNED_SYSTEM_ADDRESS`, `samples/Docs/DocsRakNet.cs` printed `new SystemAddress(): text='0.0.0.0' withPort='0.0.0.0:0' port=0 index=65535` and `crafted address: text='127.0.0.1' withPort='127.0.0.1:27015' custom='127.0.0.1/27015' family=2 layout=NonBsd`).
- **Threading or ordering:** The struct is plain data. The static field is read-only. **Verified** (`Brutal.RakNet/Manual/APIPartials/SystemAddress.cs`, `UNASSIGNED_SYSTEM_ADDRESS`).
- **Exceptions:** None. **Verified** (`Brutal.RakNet/Manual/APIPartials/SystemAddress.cs`, `ToString`).

`SystemAddress` does not override `object.ToString()`. An interpolated string therefore prints the type name, while an explicit `ToString()` call selects the two-parameter method with its defaults. **Verified** (`Brutal.RakNet/Manual/APIPartials/SystemAddress.cs`, the `ToString(bool, char)` declaration with no `override`, `samples/Docs/DocsRakNet.cs` printed `interpolated SystemAddress = 'Brutal.RakNetApi.SystemAddress' explicit = '127.0.0.1'`).

#### `SockaddrIn`
```csharp
[StructLayout(LayoutKind.Explicit)]
public unsafe partial struct SockaddrIn
{
    [FieldOffset(0)] private ushort SinFamilyNonBsd;
    [FieldOffset(1)] private byte SinFamilyBsd;
    [FieldOffset(2)] public ushort SinPort;
    [FieldOffset(4)] public InAddr SinAddr;
    [FieldOffset(8)] public fixed byte SinZero[8];

    public ushort SinFamily { get; set; }
}
```
- **Parameters:** `SinFamily` accepts the platform socket family value.
- **Returns:** `SinFamily` returns the value stored in the layout selected by `SockAddrUtility.Layout`.
- **Behavior:** the generated declaration places the family at offset 0 and the hand-written partial adds a byte at offset 1, so both the BSD `sa_len`/`sa_family` pair and the Windows 16-bit family share one struct. The getter and setter read or write one of the two private fields based on `SockAddrUtility.Layout`. `SinPort` and `SinZero` are untouched by the property. **Verified** (`Brutal.RakNet/Generated/Classes/SockaddrIn.gen.cs`, `SockaddrIn`, `Brutal.RakNet/Manual/APIPartials/SockaddrIn.cs`, `SinFamily`).
- **Threading or ordering:** The struct is plain data. The layout selection is decided once in the static constructor of `SockAddrUtility`. **Verified** (`Brutal.RakNet/Manual/APIPartials/SockaddrIn.cs`, `SockAddrUtility` static constructor).
- **Exceptions:** None. **Verified** (`Brutal.RakNet/Manual/APIPartials/SockaddrIn.cs`, `SinFamily`).

#### `SockAddrUtility`
```csharp
public static partial class SockAddrUtility
{
    public enum SockAddrLayout : byte
    {
        Bsd = 0,
        NonBsd = 1,
    }

    [LibraryImport("RakNetDLL", EntryPoint = "IsNonBsdSockAddrLayout")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool IsNonBsdSockAddrLayout();

    public static SockAddrLayout Layout { get; }
}
```
- **Parameters:** None.
- **Returns:** `IsNonBsdSockAddrLayout` returns the native answer. `Layout` returns the cached `SockAddrLayout`.
- **Behavior:** the static constructor calls the native `IsNonBsdSockAddrLayout` once and stores `NonBsd` or `Bsd` in the read-only `Layout` property. On the sample machine the native call reported the non-BSD layout. **Verified** (`Brutal.RakNet/Manual/APIPartials/SockaddrIn.cs`, `SockAddrUtility`, `samples/Docs/DocsRakNet.cs` printed `layout=NonBsd`).
- **Threading or ordering:** The static constructor runs once per process. Reads of `Layout` are safe from any thread. **Verified** (`Brutal.RakNet/Manual/APIPartials/SockaddrIn.cs`, `Layout`).
- **Exceptions:** A missing native `RakNetDLL` surfaces as `DllNotFoundException` from the static constructor. **Verified** (`Brutal.RakNet/Manual/APIPartials/SockaddrIn.cs`, `IsNonBsdSockAddrLayout` declaration, standard `[LibraryImport]` behavior).

After the static constructor has run, `SockAddrUtility.Layout` returns the cached value and does not call the native function again. **Verified** (`Brutal.RakNet/Manual/APIPartials/SockaddrIn.cs`, `static SockAddrUtility()`, `Layout`, `samples/Docs/DocsRakNet.cs` read `layout=NonBsd` after the native struct had been constructed).

#### `AddressOrGUID`
```csharp
public partial struct AddressOrGUID
{
    public RakNetGUID RakNetGuid;
    public SystemAddress SystemAddress;

    public static AddressOrGUID UnassignedGuid { get; }
    public static AddressOrGUID From(RakNetGUID guid);
    public static AddressOrGUID From(SystemAddress address);
    public AddressOrGUID(RakNetGUID guid);
    public AddressOrGUID(SystemAddress systemAddress);
    public string ToString(bool appendPort = false, char delimiter = ':');
}
```
- **Parameters:** The constructors and `From` overloads fill one field and set the other to its unassigned value.
- **Returns:** `ToString` returns the GUID text when `RakNetGuid` is not `UNASSIGNED_RAKNET_GUID`, and the `SystemAddress` text otherwise.
- **Behavior:** `AddressOrGUID(RakNetGUID)` sets `SystemAddress` to `UNASSIGNED_SYSTEM_ADDRESS`. `AddressOrGUID(SystemAddress)` sets `RakNetGuid` to `UNASSIGNED_RAKNET_GUID`. `UnassignedGuid` is built from `RakNetGUID.UNASSIGNED_RAKNET_GUID`, so it selects the address branch when formatted. **Verified** (`Brutal.RakNet/Manual/APIPartials/AddressOrGuid.cs`, `AddressOrGUID`, `UnassignedGuid`, `From`, `samples/Docs/DocsRakNet.cs` printed `AddressOrGUID: fromGuid='42' fromAddress='127.0.0.1:27015' unassigned='0.0.0.0:0'`).
- **Threading or ordering:** The struct is plain data. `UnassignedGuid` is a computed property that allocates a new struct per call. **Verified** (`Brutal.RakNet/Manual/APIPartials/AddressOrGuid.cs`, `UnassignedGuid`).
- **Exceptions:** None. **Verified** (`Brutal.RakNet/Manual/APIPartials/AddressOrGuid.cs`, `ToString`).

`AddressOrGUID` declares `ToString(bool, char)` and does not override `object.ToString()`. Call the method explicitly when formatting. **Verified** (`Brutal.RakNet/Manual/APIPartials/AddressOrGuid.cs`, `ToString`, `RakNetGUID.ToString` override in `Brutal.RakNet/Manual/APIPartials/RakNetGuid.cs`).

#### `RakNetGUID`
```csharp
[StructLayout(LayoutKind.Sequential)]
public partial struct RakNetGUID : IEquatable<RakNetGUID>
{
    public ulong G;
    public ushort SystemIndex;

    public static readonly RakNetGUID UNASSIGNED_RAKNET_GUID;
    public override string ToString();
    public static bool operator ==(RakNetGUID left, RakNetGUID right);
    public static bool operator !=(RakNetGUID left, RakNetGUID right);
    public bool Equals(RakNetGUID other);
    public override bool Equals(object? obj);
    public override int GetHashCode();
}
```
- **Parameters:** None for the members listed beyond the comparison operand.
- **Returns:** `ToString` returns `"UNASSIGNED_RAKNET_GUID"` for the sentinel and `G.ToString()` otherwise.
- **Behavior:** all equality members compare `G` only, so `SystemIndex` does not affect equality. `UNASSIGNED_RAKNET_GUID` is `{ G = ulong.MaxValue, SystemIndex = ushort.MaxValue }`. `GetHashCode` forwards to `G.GetHashCode()`. **Verified** (`Brutal.RakNet/Manual/APIPartials/RakNetGuid.cs`, `UNASSIGNED_RAKNET_GUID`, `operator ==`, `Equals`, `GetHashCode`, `samples/Docs/DocsRakNet.cs` printed `RakNetGUID: text='42' unassigned='UNASSIGNED_RAKNET_GUID' equalAcrossIndex=True unassignedEqual=False`).
- **Threading or ordering:** The struct is plain data, and the sentinel is a read-only static field. **Verified** (`Brutal.RakNet/Manual/APIPartials/RakNetGuid.cs`, `UNASSIGNED_RAKNET_GUID`).
- **Exceptions:** None. **Verified** (`Brutal.RakNet/Manual/APIPartials/RakNetGuid.cs`, all members).

#### `SocketDescriptor`
```csharp
[StructLayout(LayoutKind.Sequential)]
public unsafe partial struct SocketDescriptor
{
    public ushort Port;
    public fixed byte HostAddress[32];
    public short SocketFamily;
    public ushort RemotePortRakNetWasStartedOnPS3PSP2;
    public int ChromeInstance;
    public Bool8 BlockingSocket;
    public uint ExtraSocketOptions;

    public SocketDescriptor();
    public SocketDescriptor(int port, AddressFamily family = AddressFamily.InterNetwork);
    public SocketDescriptor(AddressFamily addressFamily);
    public SocketDescriptor(string host, int port, AddressFamily family = AddressFamily.InterNetwork);

    public void SetHostAddress(string host);
    public void SetHostAddress(ReadOnlySpan<byte> host);
    public override string ToString();

    public const int HostAddressLength = 32;
}
```
- **Parameters:** `port` is the local port, and 0 asks the OS to assign one. `family` is an `AddressFamily` cast to `short` into `SocketFamily`. `host` is the IPv4 text stored in `HostAddress`.
- **Returns:** `ToString` returns `"host:port"` when a host is present and `"port"` when it is empty.
- **Behavior:** the constructors set `Port`, `SocketFamily`, `BlockingSocket = true`, and zero `RemotePortRakNetWasStartedOnPS3PSP2` and `ExtraSocketOptions`. `ChromeInstance` is left at its default. `SetHostAddress(string)` encodes at most `HostAddressLength - 1` UTF-8 bytes, copies them into the fixed buffer, and clears the rest, so the buffer stays null-terminated. The `ReadOnlySpan<byte>` overload trims trailing zero bytes first. Both throw `ArgumentException` and leave the existing address unchanged when the content does not fit. **Verified** (`Brutal.RakNet/Manual/APIPartials/SocketDescriptor.cs`, `SocketDescriptor`, `SetHostAddress`, `Brutal.RakNet/Generated/Classes/SocketDescriptor.gen.cs`, `HostAddressLength`, `samples/Docs/DocsRakNet.cs` printed `SocketDescriptor(27015): '27015' port=27015 family=2 blocking=True hostLength=32`, `SocketDescriptor("192.168.1.10", 27016): '192.168.1.10:27016' port=27016`, and `SetHostAddress(32 bytes) threw ArgumentException: Host address must encode to at most 31 UTF-8 bytes to leave room for the null terminator. (Parameter 'host')`).
- **Threading or ordering:** The struct is plain data. Each constructor writes only its own instance. **Verified** (`Brutal.RakNet/Manual/APIPartials/SocketDescriptor.cs`, `SocketDescriptor(string, int, AddressFamily)`).
- **Exceptions:** `SetHostAddress` throws `ArgumentException` when the host does not fit. **Verified** (`Brutal.RakNet/Manual/APIPartials/SocketDescriptor.cs`, both overloads, sample run above).

The default constructor creates an IPv4, blocking descriptor with port 0 and an empty host. The sample started its client with `new SocketDescriptor()` and the native side assigned an ephemeral port. **Verified** (`Brutal.RakNet/Manual/APIPartials/SocketDescriptor.cs`, `SocketDescriptor()`, `samples/Docs/DocsRakNet.cs` printed `client Startup(port=0) -> RaknetStarted` and `server received id=19 from '127.0.0.1:62023'`).

### Namespace `Brutal.RakNetApi.Utility`

#### `Stream`
```csharp
public ref struct Stream
{
    public Stream(Span<byte> buffer);

    public unsafe void Write<T>(in T data) where T : unmanaged;
    public void Write(ReadOnlySpan<byte> data);
    public void WriteTimestampMessageId(long hostOrderTimestamp, byte messageId);

    public unsafe void Read<T>(ref T destination) where T : unmanaged;
    public T Read<T>() where T : unmanaged;
    public long ReadTimestamp();
    public byte ReadMessageId();
    public bool TryReadTimestampedMessageId(out byte messageId, out long hostOrderTimestamp);

    public Span<byte> Remaining();
    public ReadOnlySpan<byte> Written();
}
```
- **Parameters:** `buffer` is the caller-owned memory the stream reads and writes. `data` is the value written, or the bytes copied. `destination` receives the read value. `hostOrderTimestamp` is a millisecond timestamp in host byte order. `messageId` is the byte that follows a timestamp.
- **Returns:** `Read<T>` returns the value. `ReadTimestamp` returns the timestamp in host byte order. `ReadMessageId` returns one byte. `TryReadTimestampedMessageId` returns `true` when the first byte was `DefaultMessageIDTypes.Timestamp`. `Remaining` returns the untouched tail, and `Written` returns the consumed prefix.
- **Behavior:** the stream keeps a single position that both reads and writes advance, and it starts at zero. `Write<T>` checks the remaining length, writes through a `Span<T>` cast of the remaining bytes, and advances by `sizeof(T)`. The span overload copies and advances without the stream's own check. `WriteTimestampMessageId` writes the `Timestamp` id byte, then the byte-swapped timestamp, then the caller's message id. `ReadTimestamp` reverses the byte swap. `TryReadTimestampedMessageId` consumes one byte and, only when it is the timestamp id, consumes eight more bytes and returns the following message id. `Remaining()` and `Written()` report the current position. **Verified** (`Brutal.RakNet/Manual/Utility/Stream.cs`, `Stream`, `Write`, `Read`, `WriteTimestampMessageId`, `TryReadTimestampedMessageId`, `Remaining`, `Written`, `samples/Docs/DocsRakNet.cs` printed `Stream: one byte id=134 (UserPacketEnum=134) token=0x1234 number=-7 written=19 remaining=45`, `Stream: tail bytes=68656C6C6F2072616B6E6574 equal=True stamped=False timestamp=0`, and `Stream timestamp: firstByte=27 stamped=True id=99 timestamp=123456789 bytes=10`).
- **Threading or ordering:** A `ref struct` cannot cross an `await` or be stored on the heap. Copying the struct copies the position, so pass it by `ref` or return it when a helper method writes. **Verified** (`Brutal.RakNet/Manual/Utility/Stream.cs`, the type warning comment and the `_pos` field).
- **Exceptions:** `Write<T>`, `Read<T>`, and the timestamp readers call `EnsureRemaining` and throw `ArgumentException` with the remaining and required byte counts. The `ReadOnlySpan<byte>` write overload skips that check, so an oversized write throws the `Span<T>.CopyTo` `ArgumentException` instead. **Verified** (`Brutal.RakNet/Manual/Utility/Stream.cs`, `EnsureRemaining`, `Write(ReadOnlySpan<byte>)`, `samples/Docs/DocsRakNet.cs` printed `Stream overflow threw ArgumentException: Buffer has 2 byte(s) remaining but 4 are required.` and `Stream span overflow threw ArgumentException: Destination is too short. (Parameter 'destination')`).

`Write<T>` and `Read<T>` require `where T : unmanaged`, so reference types and structs with references do not compile. **Verified** (`Brutal.RakNet/Manual/Utility/Stream.cs`, both generic methods).

#### `Time`
```csharp
public static class Time
{
    public static long RakNetTimeMs();
    public static double SecondsFromRakNetTimestamp(long rakNetTimestamp);
    public static double TimestampNowSeconds();
}
```
- **Parameters:** `rakNetTimestamp` is a millisecond value in RakNet units.
- **Returns:** `RakNetTimeMs` returns the current time in milliseconds scaled from `Stopwatch.GetTimestamp()`. `SecondsFromRakNetTimestamp` divides by 1000. `TimestampNowSeconds` returns `Stopwatch.GetTimestamp() / Stopwatch.Frequency`.
- **Behavior:** `RakNetTimeMs` computes `(long)(Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency)`, so it shares the `Stopwatch` origin rather than the Unix epoch. `TimestampNowSeconds` uses the same counter without scaling to integer milliseconds. **Verified** (`Brutal.RakNet/Manual/Utility/Time.cs`, all three members, `samples/Docs/DocsRakNet.cs` printed `Time: before=772774492 after=772774517 delta=25ms SecondsFromRakNetTimestamp(1500)=1.5 TimestampNowSeconds=772774.517`).
- **Threading or ordering:** All members are static and stateless, and they read the process performance counter. **Verified** (`Brutal.RakNet/Manual/Utility/Time.cs`, `RakNetTimeMs`, `TimestampNowSeconds`).
- **Exceptions:** None. **Verified** (`Brutal.RakNet/Manual/Utility/Time.cs`).

`SecondsFromRakNetTimestamp` does not rebase the value. A timestamp from `RakNetTimeMs` converts to seconds measured from the same `Stopwatch` origin, not from process start. **Verified** (`Brutal.RakNet/Manual/Utility/Time.cs`, `RakNetTimeMs`, `SecondsFromRakNetTimestamp`, sample output above).

## Generated bindings

Generator: unknown. The generated files carry no header naming a generator, and no generation configuration is in the checkout. **Verified** (`Brutal.RakNet/Generated/`, every file starts with `using System;` and no generator comment).

Native source: the `RakNetDLL` native library. Every `[LibraryImport]` names that library, and the package depends on `Ahwoo.BRUTAL.RakNet.Native`, which ships `RakNetDLL.dll`, `libRakNetDLL.so`, and `libRakNetDLL.dylib`. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `[LibraryImport("RakNetDLL", ...)]`, package directory `ahwoo.brutal.raknet.native/2026.10.3/runtimes/`, `ahwoo.brutal.raknet/2026.10.3/ahwoo.brutal.raknet.nuspec`).

The generated surface is a direct naming of the native RakNet entry points. Wrapper methods exist only where a caller-supplied length must be derived from a span or where a raw pointer parameter is replaced. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Startup`, `Connect`, `Send`, `SetIncomingPassword`, `SetOfflinePingResponse`, `AdvertiseSystem`).

### Namespace `Brutal.RakNetApi` (generated)

#### `RakPeerInstance`
```csharp
public unsafe partial struct RakPeerInstance(nint impl) : INullable, IDisposable
{
    public bool IsNull();
    internal nint Impl { get; }
    public void Dispose();
}
```
- **Parameters:** The primary constructor takes the native instance pointer.
- **Returns:** `IsNull` returns `true` when the pointer is 0.
- **Behavior:** `Dispose` calls `RakPeerInterface.DestroyInstance(this)` when the pointer is non-zero, then zeroes the copy it runs on. Instances come from `RakNetLibrary.CreateInstance()` and are passed as the `this` argument of the `RakPeerInterface` extension methods. **Verified** (`Brutal.RakNet/Generated/Handles/RakPeerInstance.gen.cs`, `RakPeerInstance`, `IsNull`, `Dispose`, `Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Startup`, `samples/Docs/DocsRakNet.cs` printed `after Dispose: serverNull=True clientNull=True`).
- **Threading or ordering:** The struct copies the native pointer. `Dispose` is idempotent per copy, and two copies of one instance both own the pointer. **Verified** (`Brutal.RakNet/Generated/Handles/RakPeerInstance.gen.cs`, `impl`, `Dispose`).
- **Exceptions:** None from the managed members. **Verified** (`Brutal.RakNet/Generated/Handles/RakPeerInstance.gen.cs`).

`Impl` is `internal`, so consumer code in another assembly cannot read the pointer. **Verified** (`Brutal.RakNet/Generated/Handles/RakPeerInstance.gen.cs`, `Impl`).

#### `RakNetLibrary`
```csharp
[StructLayout(LayoutKind.Sequential)]
public partial class RakNetLibrary
{
    [LibraryImport("RakNetDLL", EntryPoint = "CreateInstance")]
    public static unsafe partial RakPeerInstance CreateInstance();
}
```
- **Parameters:** None.
- **Returns:** A `RakPeerInstance`. A zero pointer is represented by `IsNull()`.
- **Behavior:** one native call, `CreateInstance`, per peer. The native thread is created by `Startup`, not by this call. **Verified** (`Brutal.RakNet/Generated/Classes/RakNetLibrary.gen.cs`, `CreateInstance`, `Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Startup`, `samples/Docs/DocsRakNet.cs` created both peers and printed `server Startup(port=60481) -> RaknetStarted`).
- **Threading or ordering:** The method is static and allocates a new native instance per call. **Verified** (`Brutal.RakNet/Generated/Classes/RakNetLibrary.gen.cs`).
- **Exceptions:** A missing native library surfaces as `DllNotFoundException` on first call. **Verified** (standard `[LibraryImport]` behavior for the declared entry point).

#### `RakPeerInterface`
```csharp
public static partial class RakPeerInterface
{
    public static StartupResult Startup(this RakPeerInstance instance, uint maxConnections, Span<SocketDescriptor> socketDescriptors, int threadPriority = (int)-99999);
    public static void Shutdown(this RakPeerInstance instance, uint blockDuration, byte orderingChannel = (byte)0, PacketPriority disconnectionNotificationPriority = (PacketPriority)3);
    public static unsafe ConnectionAttemptResult Connect(this RakPeerInstance instance, ReadOnlySpan<byte> host, ushort remotePort, ReadOnlySpan<byte> passwordData, PublicKey* publicKey, uint connectionSocketIndex = 0, uint sendConnectionAttemptCount = 12, uint timeBetweenSendConnectionAttemptsMS = 500, uint timeoutTime = 0);
    public static uint Send(this RakPeerInstance instance, ReadOnlySpan<byte> data, PacketPriority priority, PacketReliability reliability, byte orderingChannel, AddressOrGUID systemIdentifier, Bool8 broadcast, uint forceReceiptNumber = 0);
    public static unsafe Packet* Receive(this RakPeerInstance instance);
    public static unsafe void DeallocatePacket(this RakPeerInstance instance, Packet* packet);
    public static void CloseConnection(this RakPeerInstance instance, AddressOrGUID target, Bool8 sendDisconnectionNotification, byte orderingChannel = 0, PacketPriority disconnectionNotificationPriority = (PacketPriority)3);
    public static ConnectionState GetConnectionState(this RakPeerInstance instance, AddressOrGUID systemIdentifier);
    public static Bool8 IsActive(this RakPeerInstance instance);
}
```
- **Parameters:** `maxConnections` is the maximum total connections the peer accepts. `socketDescriptors` defines the bound sockets, and its length is passed as the descriptor count. `threadPriority` defaults to the sentinel `-99999`, which the binding forwards unchanged. `blockDuration` is the shutdown flush time in milliseconds. `connectionSocketIndex` selects which startup socket sends. `sendConnectionAttemptCount` defaults to 12 and `timeBetweenSendConnectionAttemptsMS` to 500.
- **Returns:** `Startup` returns a `StartupResult`. `Connect` returns a `ConnectionAttemptResult`. `Send` returns a receipt number, or 0 for bad input. `Receive` returns a `Packet*` or null. `GetConnectionState` returns a `ConnectionState`. `IsActive` returns a `Bool8`.
- **Behavior:** `Startup` derives the descriptor count from the span length and calls the native `Startup`. `Connect` derives the password length and forwards the host span as a pointer with no length, and the sample supplied a zero-terminated buffer. `Send` derives the data length and forwards the buffer unchanged, without validating the message id. `CloseConnection` sends `ID_DISCONNECTION_NOTIFICATION` on request. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, the listed members and their shims, `samples/Docs/DocsRakNet.cs` printed `client Connect("127.0.0.1", port=60481, hostBytes=9) -> ConnectionAttemptStarted`, `client Send: receipt=1 bytes=15`, and `server received id=21 from '127.0.0.1:62023'`).
- **Shutdown behavior:** `Shutdown` with `blockDuration` above zero delivers `ID_DISCONNECTION_NOTIFICATION` (id 21) to the connected peer; the client read it after `Shutdown` returned. With `blockDuration` 0 no notification arrives, and the remote peer keeps reporting `IsConnected` after the local peer is gone. A `disconnectionNotificationPriority` of `(PacketPriority)0` does not suppress the notification, even though the comment says it should. The `orderingChannel` argument cannot be observed from the received `Packet`. **Verified** (`samples/Docs/DocsRakNet.cs` printed `client received id=21 after server Shutdown(500, 5)`, `rebound server Shutdown(blockDuration=0, HighPriority) -> active=False silentNotice=False silentState=IsConnected`, and `priority server Shutdown(blockDuration=500, orderingChannel=5, priority=0) -> active=False notice=True`).
- **Threading or ordering:** `Startup` creates the network thread. `Receive`, `Send`, and the state queries are called from the game thread, and the generated comments require draining `Receive` in a loop. `GetConnectionState` takes a mutex. **Unverified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, the native doc comments for `Receive`, `GetConnectionState`, and `Startup`).
- **Exceptions:** No managed validation. Invalid native input is reported through the returned enum. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Startup`, `Connect`, `Send`).

A second `Startup` on an active instance returns `RaknetAlreadyStarted` and leaves the running configuration in place. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Startup`, `samples/Docs/DocsRakNet.cs` printed `server second Startup while active -> RaknetAlreadyStarted`).

`Shutdown` stops the network thread and releases the bound socket. After it returns, `IsActive()` is false, `NumberOfConnections()` is 0, `Receive()` returns null, and a new peer can start on the same port. **Verified** (`samples/Docs/DocsRakNet.cs` printed `server Shutdown(blockDuration=500, orderingChannel=5, HighPriority) -> active=False connections=0` and `rebind port 60481 after Shutdown -> RaknetStarted`).

`Send` with `PacketReliability.ReliableOrdered` preserves send order on one ordering channel: 32 packets written in sequence arrived with sequences 0 to 31 at indices 0 to 31. The sample sends over a loopback socket, so this does not exercise retransmission or recovery from loss or wire reordering, and priority ordering between competing sends is not checked. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Send`, `samples/Docs/DocsRakNet.cs` printed `ReliableOrdered: sent=32 received=32 first=0 last=31 inOrder=True`).

`Ping` on a connected system is answered by the remote peer: after `Ping(serverAddress)`, `GetAveragePing` and `GetLastPing` returned non-negative values with `GetLowestPing` not above `GetLastPing`. For an address with no connection the three queries return -1. `GetClockDifferential` returned 0 in one run and 1 in another for the connected system; 0 is also the value its comment gives for an unknown system, so the sample prints the result but does not assert it. The unconnected `Ping(host, port, false)` overload returned `true` and the pinging peer received `ID_UNCONNECTED_PONG` (id 28) in a 5-byte packet. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Ping`, `GetAveragePing`, `GetLastPing`, `GetLowestPing`, `GetClockDifferential`, `samples/Docs/DocsRakNet.cs` printed `ping unknown target: average=-1 last=-1 lowest=-1`, `ping after connected Ping: average=15 last=15 lowest=15 clockDifferential=0`, `unconnected Ping(127.0.0.1:60481, onlyReplyOnAcceptingConnections=false) -> True`, and `ping: client received id=28 (UnconnectedPong) from '127.0.0.1:60481' length=5`).

`AddToBanList` refuses new connections from the listed address. A started peer's `Connect` still returned `ConnectionAttemptStarted`, then received `ID_CONNECTION_BANNED` (id 23) and never reached `IsConnected`, while the server kept its one established connection. Entries match the full address unless they contain a wildcard (the `AddToBanList` comment documents a `128.0.0.*` form): `127.0.0.1` did not ban `127.0.0.2`, and `127.0.0.*` banned both. `IsBanned` reports the entry; `ClearBanList` removed it, and after `RemoveFromBanList` the same peer connected and the server reported two connections. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `AddToBanList`, `RemoveFromBanList`, `ClearBanList`, `IsBanned`, `samples/Docs/DocsRakNet.cs` printed `after AddToBanList(127.0.0.1): banned127001=True banned127002=False connections=1`, `after AddToBanList(127.0.0.*): banned127001=True banned127002=True`, `banned client received id=23`, and `unbanned client connected: state=IsConnected serverConnections=2`).

The full member list of `RakPeerInterface`, grouped by the native header sections the generator copied. All but two are `this RakPeerInstance` extensions. `Get64BitUniqueRandomNumber` takes no instance, and `DestroyInstance` takes a plain `RakPeerInstance` parameter. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, 68 public members).

| Area | Members |
| --- | --- |
| Startup and shutdown | `Startup`, `Shutdown`, `IsActive`, `SetMaximumIncomingConnections`, `GetMaximumIncomingConnections`, `NumberOfConnections`, `GetMaximumNumberOfPeers`, `SetIncomingPassword`, `GetIncomingPassword`, `GetReceiveBufferSize`, `DestroyInstance` |
| Connection management | `Connect`, `ConnectWithSocket`, `CloseConnection`, `CancelConnectionAttempt`, `GetConnectionList`, `GetConnectionState`, `GetIndexFromSystemAddress`, `GetSystemAddressFromIndex`, `GetGUIDFromIndex`, `GetGuidFromSystemAddress`, `GetSystemAddressFromGuid`, `ChangeSystemAddress`, `GetSocket` |
| Sending | `Send`, `SendLoopback`, `GetNextSendReceipt`, `IncrementNextSendReceipt`, `PushBackPacket`, `SendTTL`, `AdvertiseSystem`, `SetOfflinePingResponse`, `GetOfflinePingResponse`, `SetSplitMessageProgressInterval`, `GetSplitMessageProgressInterval`, `SetUnreliableTimeout` |
| Receiving | `Receive`, `DeallocatePacket` |
| Identity and network | `GetInternalID`, `SetInternalID`, `GetExternalID`, `GetMyGUID`, `GetMyBoundAddress`, `Get64BitUniqueRandomNumber`, `GetNumberOfAddresses`, `GetLocalIP`, `IsLocalIP`, `AllowConnectionResponseIPMigration` |
| Timeouts and MTU | `SetTimeoutTime`, `GetTimeoutTime`, `GetMTUSize` |
| Ping and clock | `Ping` (connected target), `Ping` (unconnected host), `GetAveragePing`, `GetLastPing`, `GetLowestPing`, `SetOccasionalPing`, `GetClockDifferential` |
| Bans | `AddToBanList`, `RemoveFromBanList`, `ClearBanList`, `IsBanned`, `SetLimitIPConnectionFrequency` |
| Simulation and bandwidth | `ApplyNetworkSimulator`, `IsNetworkSimulatorActive`, `SetPerConnectionOutgoingBandwidthLimit` |
| Statistics | `GetStatistics` (native `GetStatistics`), `GetStatistics` (native `GetStatistics1`) |

The two `GetStatistics` overloads differ only in native entry point and parameters. The first takes a `SystemAddress` and a `RakNetStatistics*`, the second takes a `uint` index and a `ref RakNetStatistics`. **Verified** (`Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, both declarations).

#### Generated data structs

| Type | Layout | Members | Evidence |
| --- | --- | --- | --- |
| `Packet` | Sequential | `SystemAddress`, `Guid`, `Length`, `BitSize`, `Data` (`byte*`), `DeleteData`, `WasGeneratedLocally` | **Verified** (`Brutal.RakNet/Generated/Classes/Packet.gen.cs`, `Packet`) |
| `PublicKey` | Sequential | `PublicKeyMode`, `RemoteServerPublicKey`, `MyPublicKey`, `MyPrivateKey` (`byte*`) | **Verified** (`Brutal.RakNet/Generated/Classes/PublicKey.gen.cs`, `PublicKey`) |
| `RakNetStatistics` | Sequential | Four `fixed` arrays, `ConnectionStartTime`, two congestion flags and their byte-per-second limits, `MessagesInResendBuffer`, `BytesInResendBuffer`, `PacketlossLastSecond`, `PacketlossTotal` | **Verified** (`Brutal.RakNet/Generated/Classes/RakNetStatistics.gen.cs`, `RakNetStatistics`) |
| `RakNetSocket2` | Explicit | `EventHandler` at 8, `SocketType` at 16, `BoundAddress` at 20, `UserConnectionSocketIndex` at 40 | **Verified** (`Brutal.RakNet/Generated/Classes/RakNetSocket2.gen.cs`, `RakNetSocket2`) |
| `RNS2EventHandler` | Explicit | No members | **Verified** (`Brutal.RakNet/Generated/Classes/RNS2EventHandler.gen.cs`, `RNS2EventHandler`) |
| `AddressSystemAddress` | Explicit | `Addr4` at offset 0, the only member | **Verified** (`Brutal.RakNet/Generated/Classes/AddressSystemAddress.gen.cs`, `AddressSystemAddress`) |
| `InAddr` | Sequential | `SUn` | **Verified** (`Brutal.RakNet/Generated/Classes/InAddr.gen.cs`, `InAddr`) |
| `SUnInAddr` | Explicit | `SUnB`, `SUnW`, `SAddr`, all at offset 0 | **Verified** (`Brutal.RakNet/Generated/Classes/SUnInAddr.gen.cs`, `SUnInAddr`) |
| `SUnBSUnInAddr` | Explicit | `SB1` to `SB4` at offsets 0 to 3 | **Verified** (`Brutal.RakNet/Generated/Classes/SUnBSUnInAddr.gen.cs`, `SUnBSUnInAddr`) |
| `SUnWSUnInAddr` | Explicit | `SW1` at 0, `SW2` at 2 | **Verified** (`Brutal.RakNet/Generated/Classes/SUnWSUnInAddr.gen.cs`, `SUnWSUnInAddr`) |

`RakNetStatistics` gives each congestion flag a `Bool8` field and each limit a `ulong`. The struct has no constructor, so a caller fills the pointer supplied to `GetStatistics`. **Verified** (`Brutal.RakNet/Generated/Classes/RakNetStatistics.gen.cs`, `IsLimitedByCongestionControl`, `BPSLimitByCongestionControl`, `GetStatistics`).

`Packet.Data` points into native storage. The managed side must hand the pointer back with `DeallocatePacket` and must not free it. **Verified** (`Brutal.RakNet/Generated/Classes/Packet.gen.cs`, `Data`, `DeleteData`, `Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, `Receive`, `DeallocatePacket`).

#### Generated enums

All eight generated enums use implicit consecutive values starting at 0, with no explicit initializers. **Verified** (`Brutal.RakNet/Generated/Enums/`, all eight files, `docs/api/raknet.enums.md`).

| Enum | Members | Role | Declaration |
| --- | --- | --- | --- |
| `StartupResult` | 12 | Result of `Startup` | `public enum StartupResult` |
| `ConnectionAttemptResult` | 6 | Result of `Connect` and `ConnectWithSocket` | `public enum ConnectionAttemptResult` |
| `ConnectionState` | 7 | Per-system state query | `public enum ConnectionState` |
| `DefaultMessageIDTypes` | 135 | Wire message ids, with user ids starting at `UserPacketEnum` | `public enum DefaultMessageIDTypes` |
| `PacketPriority` | 5 | Send priority | `public enum PacketPriority` |
| `PacketReliability` | 9 | Send reliability | `public enum PacketReliability` |
| `PublicKeyMode` | 4 | Interpretation of `PublicKey` | `public enum PublicKeyMode` |
| `RNS2Type` | 9 | Native socket implementation | `public enum RNS2Type` |

Every member value is listed in [`raknet.enums.md`](raknet.enums.md). The nine enums in that appendix include the hand-written `SockAddrUtility.SockAddrLayout`, which has two members. **Verified** (`Brutal.RakNet/Manual/APIPartials/SockaddrIn.cs`, `SockAddrLayout`, `docs/api/raknet.enums.md` lists 189 members across the nine enums).

Message ids used by the sample were `ConnectedPing` = 0, `ConnectionRequestAccepted` = 16, `NewIncomingConnection` = 19, `NoFreeIncomingConnections` = 20, `DisconnectionNotification` = 21, `ConnectionBanned` = 23, `Timestamp` = 27, `UnconnectedPong` = 28, `Reserved9` = 133, and `UserPacketEnum` = 134. The `Send` comment says the first byte should be a message id at or above `UserPacketEnum`, but `Send` does not check it: one-byte buffers whose first byte was 0 or 133 both returned nonzero receipts. On the receiving side, id 133 was delivered to `Receive` as a packet while id 0 never reached it, and a buffer starting with 134 arrived intact. The comment's rule is therefore a convention that keeps user data off the engine's ids, not an enforced boundary. **Verified** (`docs/api/raknet.enums.md`, the listed rows, `Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs`, the `Send` comment, `samples/Docs/DocsRakNet.cs` printed `client Send(firstByte=0 ConnectedPing, 1 byte) -> receipt=2`, `client Send(firstByte=133 Reserved9, below UserPacketEnum=134) -> receipt=3`, `server received a packet whose first byte is 133 (Reserved9), below UserPacketEnum`, and `server received marker token=0xF00D bytes=12 equal=True`).

## Skipped public types

| Type | Reason |
| --- | --- |
| None | All 30 public types are described above. The six `<...>e__FixedBuffer` types that the package exposes are compiler-generated for `fixed` fields and are listed under package differences. |

## Full type index

[`raknet.index.md`](raknet.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.RakNet --output docs/api/raknet.index.md --enums-output docs/api/raknet.enums.md`.

Full enum member list with values: [`raknet.enums.md`](raknet.enums.md).

## Inferences

None.
