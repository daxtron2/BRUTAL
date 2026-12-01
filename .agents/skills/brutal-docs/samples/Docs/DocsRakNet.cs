/*
 * DocsRakNet
 *
 * Builds address and socket helpers by hand, round-trips a payload through the
 * Utility.Stream ref struct, then starts a RakNet server and client on 127.0.0.1,
 * waits for the connection, sends a user packet, echoes it back, and asserts the
 * received bytes before closing the connection. It also checks that a peer which
 * never calls SetMaximumIncomingConnections refuses connections, that Send does
 * not enforce the UserPacketEnum boundary, that 32 ReliableOrdered sends arrive
 * in send order on one channel, that a connected Ping makes GetAveragePing,
 * GetLastPing, and GetLowestPing non-negative, that an unconnected Ping gets an
 * UNCONNECTED_PONG, that AddToBanList refuses a new connection with
 * ID_CONNECTION_BANNED until RemoveFromBanList or ClearBanList runs, that
 * Shutdown delivers ID_DISCONNECTION_NOTIFICATION when blockDuration is above
 * zero (and not when it is zero, and even when the priority is zero), and that
 * Shutdown releases the port so a new peer can bind it.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.RakNet@2026.10.3
#:package Ahwoo.Brutal.Strings@2026.10.2

using System;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Brutal.RakNetApi;
using Brutal.RakNetApi.Utility;
using Brutal.Strings;
using RakNetStream = Brutal.RakNetApi.Utility.Stream;

// ---- Address helpers -------------------------------------------------------

var unassigned = new SystemAddress();
Console.WriteLine($"new SystemAddress(): text='{unassigned.ToString()}' withPort='{unassigned.ToString(true)}' port={unassigned.DebugPort} index={unassigned.SystemIndex}");

if (unassigned.ToString() != "0.0.0.0")
    throw new InvalidOperationException($"Expected 0.0.0.0, got '{unassigned.ToString()}'.");
if (unassigned.SystemIndex != ushort.MaxValue)
    throw new InvalidOperationException($"Expected SystemIndex {ushort.MaxValue}, got {unassigned.SystemIndex}.");

var loopback = MakeAddress(27015);
Console.WriteLine($"crafted address: text='{loopback.ToString()}' withPort='{loopback.ToString(true)}' custom='{loopback.ToString(true, '/')}' family={loopback.Address.Addr4.SinFamily} layout={SockAddrUtility.Layout}");

if (loopback.ToString() != "127.0.0.1")
    throw new InvalidOperationException($"Expected 127.0.0.1, got '{loopback.ToString()}'.");
if (loopback.ToString(true) != "127.0.0.1:27015")
    throw new InvalidOperationException($"Expected 127.0.0.1:27015, got '{loopback.ToString(true)}'.");
if (loopback.ToString(true, '/') != "127.0.0.1/27015")
    throw new InvalidOperationException("The port delimiter argument was ignored.");

var interpolatedAddress = $"{loopback}";
Console.WriteLine($"interpolated SystemAddress = '{interpolatedAddress}' explicit = '{loopback.ToString()}'");

if (interpolatedAddress != "Brutal.RakNetApi.SystemAddress")
    throw new InvalidOperationException($"String interpolation produced '{interpolatedAddress}' instead of the type name.");

var guid = new RakNetGUID { G = 42, SystemIndex = 7 };
var guidWithOtherIndex = new RakNetGUID { G = 42, SystemIndex = 9 };
Console.WriteLine($"RakNetGUID: text='{guid}' unassigned='{RakNetGUID.UNASSIGNED_RAKNET_GUID}' equalAcrossIndex={guid == guidWithOtherIndex} unassignedEqual={guid == RakNetGUID.UNASSIGNED_RAKNET_GUID}");

if (guid.ToString() != "42")
    throw new InvalidOperationException($"Expected '42', got '{guid.ToString()}'.");
if (RakNetGUID.UNASSIGNED_RAKNET_GUID.ToString() != "UNASSIGNED_RAKNET_GUID")
    throw new InvalidOperationException("UNASSIGNED_RAKNET_GUID did not render its name.");
if (guid != guidWithOtherIndex)
    throw new InvalidOperationException("RakNetGUID equality should ignore SystemIndex.");
if (guid == RakNetGUID.UNASSIGNED_RAKNET_GUID)
    throw new InvalidOperationException("A G value of 42 compared equal to UNASSIGNED_RAKNET_GUID.");

var fromGuid = AddressOrGUID.From(guid);
var fromAddress = AddressOrGUID.From(loopback);
var unassignedAddressOrGuid = AddressOrGUID.UnassignedGuid;
Console.WriteLine($"AddressOrGUID: fromGuid='{fromGuid.ToString(true)}' fromAddress='{fromAddress.ToString(true)}' unassigned='{unassignedAddressOrGuid.ToString(true)}'");

if (fromGuid.ToString(true) != "42")
    throw new InvalidOperationException("AddressOrGUID did not prefer the GUID.");
if (fromAddress.ToString(true) != "127.0.0.1:27015")
    throw new InvalidOperationException("AddressOrGUID did not fall back to the SystemAddress.");
if (unassignedAddressOrGuid.ToString(true) != "0.0.0.0:0")
    throw new InvalidOperationException("AddressOrGUID.UnassignedGuid did not hold the unassigned address.");

// ---- SocketDescriptor ------------------------------------------------------

var portOnly = new SocketDescriptor(27015);
var named = new SocketDescriptor("192.168.1.10", 27016);
Console.WriteLine($"SocketDescriptor(27015): '{portOnly}' port={portOnly.Port} family={portOnly.SocketFamily} blocking={portOnly.BlockingSocket} hostLength={SocketDescriptor.HostAddressLength}");
Console.WriteLine($"SocketDescriptor(\"192.168.1.10\", 27016): '{named}' port={named.Port}");

if (portOnly.ToString() != "27015")
    throw new InvalidOperationException($"Expected '27015', got '{portOnly.ToString()}'.");
if (portOnly.SocketFamily != (short)AddressFamily.InterNetwork)
    throw new InvalidOperationException("The default descriptor is not IPv4.");
if (!portOnly.BlockingSocket)
    throw new InvalidOperationException("The default descriptor is not blocking.");
if (SocketDescriptor.HostAddressLength != 32)
    throw new InvalidOperationException("HostAddressLength is not 32.");
if (named.ToString() != "192.168.1.10:27016")
    throw new InvalidOperationException($"Expected '192.168.1.10:27016', got '{named.ToString()}'.");

try
{
    named.SetHostAddress(new string('a', SocketDescriptor.HostAddressLength));
    throw new InvalidOperationException("SetHostAddress accepted an address that fills the buffer.");
}
catch (ArgumentException ex)
{
    Console.WriteLine($"SetHostAddress(32 bytes) threw {ex.GetType().Name}: {ex.Message}");
}

// ---- Utility.Time ----------------------------------------------------------

var before = Time.RakNetTimeMs();
Thread.Sleep(20);
var after = Time.RakNetTimeMs();
var elapsedMs = after - before;
var seconds = Time.SecondsFromRakNetTimestamp(1500);
var nowSeconds = Time.TimestampNowSeconds();
Console.WriteLine($"Time: before={before} after={after} delta={elapsedMs}ms SecondsFromRakNetTimestamp(1500)={seconds} TimestampNowSeconds={nowSeconds:F3}");

if (after < before)
    throw new InvalidOperationException("RakNetTimeMs went backwards.");
if (elapsedMs < 15)
    throw new InvalidOperationException($"RakNetTimeMs advanced only {elapsedMs}ms across a 20ms sleep.");
if (seconds != 1.5)
    throw new InvalidOperationException($"Expected 1.5 seconds, got {seconds}.");
if (nowSeconds <= 0)
    throw new InvalidOperationException("TimestampNowSeconds returned a non-positive value.");

// ---- Utility.Stream --------------------------------------------------------

var payload = new byte[16];
if (!Utf8.TryGetBytes("hello raknet", payload, out var payloadLength))
    throw new InvalidOperationException("Utf8.TryGetBytes failed.");
payload = payload[..payloadLength];

Span<byte> buffer = stackalloc byte[64];
var writer = new RakNetStream(buffer);
writer.Write((byte)DefaultMessageIDTypes.UserPacketEnum);
writer.Write((ushort)0x1234);
writer.Write(-7);
writer.Write(payload);
var writtenLength = writer.Written().Length;
var remainingLength = writer.Remaining().Length;

var reader = new RakNetStream(buffer[..writtenLength]);
var stamped = reader.TryReadTimestampedMessageId(out var messageId, out var hostTimestamp);
var token = reader.Read<ushort>();
var number = reader.Read<int>();
var tail = reader.Remaining().ToArray();
Console.WriteLine($"Stream: one byte id={messageId} (UserPacketEnum={(byte)DefaultMessageIDTypes.UserPacketEnum}) token=0x{token:X4} number={number} written={writtenLength} remaining={remainingLength}");
Console.WriteLine($"Stream: tail bytes={Convert.ToHexString(tail)} equal={tail.AsSpan().SequenceEqual(payload)} stamped={stamped} timestamp={hostTimestamp}");

if (messageId != (byte)DefaultMessageIDTypes.UserPacketEnum)
    throw new InvalidOperationException("The message id did not round-trip.");
if (stamped)
    throw new InvalidOperationException("An unstamped message was reported as stamped.");
if (hostTimestamp != 0)
    throw new InvalidOperationException("An unstamped message reported a timestamp.");
if (token != 0x1234 || number != -7)
    throw new InvalidOperationException("The primitive payload did not round-trip.");
if (writtenLength != 1 + sizeof(ushort) + sizeof(int) + payload.Length)
    throw new InvalidOperationException($"Written length is {writtenLength}.");
if (remainingLength != buffer.Length - writtenLength)
    throw new InvalidOperationException("Remaining() did not report the rest of the buffer.");
if (!tail.AsSpan().SequenceEqual(payload))
    throw new InvalidOperationException("The span write did not round-trip.");

Span<byte> stampBuffer = stackalloc byte[32];
var stampWriter = new RakNetStream(stampBuffer);
stampWriter.WriteTimestampMessageId(123456789L, 99);
var stampReader = new RakNetStream(stampBuffer[..stampWriter.Written().Length]);
var readStamped = stampReader.TryReadTimestampedMessageId(out var innerId, out var readTimestamp);
Console.WriteLine($"Stream timestamp: firstByte={(byte)DefaultMessageIDTypes.Timestamp} stamped={readStamped} id={innerId} timestamp={readTimestamp} bytes={stampWriter.Written().Length}");

if (!readStamped || innerId != 99 || readTimestamp != 123456789L)
    throw new InvalidOperationException("The timestamped message did not round-trip.");
if (stampBuffer[0] != (byte)DefaultMessageIDTypes.Timestamp)
    throw new InvalidOperationException("WriteTimestampMessageId did not write the Timestamp id first.");

try
{
    var tiny = new RakNetStream(stackalloc byte[2]);
    tiny.Write(0x11223344);
    throw new InvalidOperationException("A write past the buffer did not throw.");
}
catch (ArgumentException ex)
{
    Console.WriteLine($"Stream overflow threw {ex.GetType().Name}: {ex.Message}");
}

try
{
    Span<byte> oversized = stackalloc byte[8];
    var small = new RakNetStream(stackalloc byte[2]);
    small.Write((ReadOnlySpan<byte>)oversized);
    throw new InvalidOperationException("A span write past the buffer did not throw.");
}
catch (ArgumentException ex)
{
    Console.WriteLine($"Stream span overflow threw {ex.GetType().Name}: {ex.Message}");
}

// ---- SetMaximumIncomingConnections defaults to 0 ---------------------------

const int GatedPort = 60490;
RakPeerInstance gatedServer = default;
var gatedPort = 0;

for (var candidate = GatedPort; candidate < GatedPort + 8; candidate++)
{
    var instance = RakNetLibrary.CreateInstance();
    var started = instance.Startup(4, new[] { new SocketDescriptor(candidate, AddressFamily.InterNetwork) });
    Console.WriteLine($"gated server Startup(port={candidate}) without SetMaximumIncomingConnections -> {started}");
    if (started == StartupResult.RaknetStarted)
    {
        gatedServer = instance;
        gatedPort = candidate;
        break;
    }

    instance.Dispose();
}

if (gatedServer.IsNull())
    throw new InvalidOperationException("Could not start the gated server on any candidate port.");

var gatedIncoming = gatedServer.GetMaximumIncomingConnections();
var gatedPeers = gatedServer.GetMaximumNumberOfPeers();
Console.WriteLine($"gated server: maxIncoming={gatedIncoming} maxPeers={gatedPeers} connections={gatedServer.NumberOfConnections()}");

if (gatedIncoming != 0)
    throw new InvalidOperationException($"GetMaximumIncomingConnections returned {gatedIncoming} before the limit was set.");
if (gatedPeers != 4)
    throw new InvalidOperationException($"GetMaximumNumberOfPeers returned {gatedPeers}.");
if (gatedServer.NumberOfConnections() != 0)
    throw new InvalidOperationException("The gated server already has connections.");

var gatedClient = RakNetLibrary.CreateInstance();
var gatedClientStartup = gatedClient.Startup(1, new[] { new SocketDescriptor() });
Console.WriteLine($"gated client Startup(port=0) -> {gatedClientStartup}");

if (gatedClientStartup != StartupResult.RaknetStarted)
    throw new InvalidOperationException($"The gated client failed to start: {gatedClientStartup}.");

var gatedAddress = MakeAddress((ushort)gatedPort);
var gatedRefusedBy = 0;
var gatedAccepted = false;

unsafe
{
    Span<byte> gatedHost = stackalloc byte[16];
    gatedHost.Clear();
    if (!Utf8.TryGetBytes("127.0.0.1", gatedHost, out _))
        throw new InvalidOperationException("Utf8.TryGetBytes failed for the gated host.");

    var gatedAttempt = gatedClient.Connect(gatedHost, (ushort)gatedPort, ReadOnlySpan<byte>.Empty, null);
    Console.WriteLine($"gated client Connect(\"127.0.0.1\", port={gatedPort}) -> {gatedAttempt}");

    if (gatedAttempt != ConnectionAttemptResult.ConnectionAttemptStarted)
        throw new InvalidOperationException($"The gated Connect returned {gatedAttempt}.");

    var refusalTimer = Stopwatch.StartNew();
    while (refusalTimer.Elapsed < TimeSpan.FromSeconds(15))
    {
        Packet* refusedPacket;
        while ((refusedPacket = gatedClient.Receive()) != null)
        {
            var refusedStream = new RakNetStream(new Span<byte>(refusedPacket->Data, (int)refusedPacket->Length));
            refusedStream.TryReadTimestampedMessageId(out var refusedId, out _);

            if (refusedId == (byte)DefaultMessageIDTypes.NoFreeIncomingConnections || refusedId == (byte)DefaultMessageIDTypes.ConnectionAttemptFailed)
            {
                gatedRefusedBy = refusedId;
                Console.WriteLine($"gated client received id={refusedId} ({Enum.GetName(typeof(DefaultMessageIDTypes), (DefaultMessageIDTypes)refusedId)})");
            }
            else if (refusedId == (byte)DefaultMessageIDTypes.ConnectionRequestAccepted)
            {
                gatedAccepted = true;
                Console.WriteLine($"gated client received id={refusedId} from a peer at its default incoming limit");
            }

            gatedClient.DeallocatePacket(refusedPacket);
        }

        if (gatedRefusedBy != 0 || gatedAccepted)
            break;

        Thread.Sleep(10);
    }
}

if (gatedAccepted)
    throw new InvalidOperationException("A peer that never called SetMaximumIncomingConnections accepted a connection.");
if (gatedClient.GetConnectionState(AddressOrGUID.From(gatedAddress)) == ConnectionState.IsConnected)
    throw new InvalidOperationException("GetConnectionState reports a connection to the default-limit peer.");
if (gatedServer.NumberOfConnections() != 0)
    throw new InvalidOperationException("The default-limit peer reports a connection.");

Console.WriteLine($"gated server: refused={gatedRefusedBy != 0} refusalId={gatedRefusedBy} state={gatedClient.GetConnectionState(AddressOrGUID.From(gatedAddress))} connections={gatedServer.NumberOfConnections()}");

gatedClient.CancelConnectionAttempt(gatedAddress);
gatedServer.Shutdown(0);
gatedClient.Shutdown(0);
Console.WriteLine($"gated peers after Shutdown: serverActive={gatedServer.IsActive()} clientActive={gatedClient.IsActive()}");

if (gatedServer.IsActive() || gatedClient.IsActive())
    throw new InvalidOperationException("Shutdown left a gated peer active.");

gatedServer.Dispose();
gatedClient.Dispose();

// ---- Startup, connect, send, receive ---------------------------------------

const int BasePort = 60481;
RakPeerInstance server = default;
var actualPort = 0;

for (var candidate = BasePort; candidate < BasePort + 8; candidate++)
{
    var instance = RakNetLibrary.CreateInstance();
    if (instance.IsNull())
        throw new InvalidOperationException("RakNetLibrary.CreateInstance returned a null instance.");

    var result = instance.Startup(8, new[] { new SocketDescriptor(candidate, AddressFamily.InterNetwork) });
    Console.WriteLine($"server Startup(port={candidate}) -> {result}");
    if (result == StartupResult.RaknetStarted)
    {
        server = instance;
        actualPort = candidate;
        break;
    }

    instance.Dispose();
}

if (server.IsNull())
    throw new InvalidOperationException("Could not start the RakNet server on any candidate port.");

if (!server.IsActive())
    throw new InvalidOperationException("The server reports inactive after a successful Startup.");

server.SetMaximumIncomingConnections(4);
var maxIncoming = server.GetMaximumIncomingConnections();
var maxPeers = server.GetMaximumNumberOfPeers();
Console.WriteLine($"server: active={server.IsActive()} maxIncoming={maxIncoming} maxPeers={maxPeers} connections={server.NumberOfConnections()} bound={server.GetMyBoundAddress().ToString(true)} guid={server.GetMyGUID()}");

if (maxIncoming != 4)
    throw new InvalidOperationException($"GetMaximumIncomingConnections returned {maxIncoming}.");
if (maxPeers != 8)
    throw new InvalidOperationException($"GetMaximumNumberOfPeers returned {maxPeers}.");
if (server.NumberOfConnections() != 0)
    throw new InvalidOperationException("The new server already has connections.");

var client = RakNetLibrary.CreateInstance();
if (client.IsNull())
    throw new InvalidOperationException("The client instance is null.");

var clientStartup = client.Startup(1, new[] { new SocketDescriptor() });
Console.WriteLine($"client Startup(port=0) -> {clientStartup} active={client.IsActive()}");

if (clientStartup != StartupResult.RaknetStarted)
{
    var retryPort = actualPort + 1;
    clientStartup = client.Startup(1, new[] { new SocketDescriptor(retryPort, AddressFamily.InterNetwork) });
    Console.WriteLine($"client Startup(port={retryPort}) -> {clientStartup}");
}

if (clientStartup != StartupResult.RaknetStarted)
    throw new InvalidOperationException($"The client failed to start: {clientStartup}.");

unsafe
{
    var serverAddress = MakeAddress((ushort)actualPort);
    Span<byte> host = stackalloc byte[16];
    host.Clear();
    if (!Utf8.TryGetBytes("127.0.0.1", host, out var hostLength))
        throw new InvalidOperationException("Utf8.TryGetBytes failed for the host.");

    var attempt = client.Connect(host, (ushort)actualPort, ReadOnlySpan<byte>.Empty, null);
    Console.WriteLine($"client Connect(\"127.0.0.1\", port={actualPort}, hostBytes={hostLength}) -> {attempt}");

    if (attempt != ConnectionAttemptResult.ConnectionAttemptStarted)
        throw new InvalidOperationException($"Connect returned {attempt}.");

    var stateWhilePending = client.GetConnectionState(AddressOrGUID.From(serverAddress));
    Console.WriteLine($"client state right after Connect: {stateWhilePending}");

    Packet* packet;
    var connectionTimer = Stopwatch.StartNew();
    var connectionAccepted = false;
    var serverGuidFromClient = RakNetGUID.UNASSIGNED_RAKNET_GUID;

    while (!connectionAccepted && connectionTimer.Elapsed < TimeSpan.FromSeconds(10))
    {
        while ((packet = client.Receive()) != null)
        {
            var packetStream = new RakNetStream(new Span<byte>(packet->Data, (int)packet->Length));
            var hasTimestamp = packetStream.TryReadTimestampedMessageId(out var id, out _);
            Console.WriteLine($"client received id={id} from '{packet->SystemAddress.ToString(true)}' length={packet->Length} bits={packet->BitSize} stamped={hasTimestamp} guid={packet->Guid}");

            if (id == (byte)DefaultMessageIDTypes.ConnectionRequestAccepted)
            {
                connectionAccepted = true;
                serverGuidFromClient = packet->Guid;

                if (packet->SystemAddress.ToString(true) != serverAddress.ToString(true))
                    throw new InvalidOperationException($"Connected to '{packet->SystemAddress.ToString(true)}' instead of '{serverAddress.ToString(true)}'.");
            }
            else if (id == (byte)DefaultMessageIDTypes.ConnectionAttemptFailed)
            {
                client.DeallocatePacket(packet);
                throw new InvalidOperationException("The connection attempt failed.");
            }

            client.DeallocatePacket(packet);
        }

        if (!connectionAccepted)
            Thread.Sleep(10);
    }

    if (!connectionAccepted)
        throw new InvalidOperationException("The client did not receive ID_CONNECTION_REQUEST_ACCEPTED within 10 seconds.");

    var connectedState = client.GetConnectionState(AddressOrGUID.From(serverAddress));
    Console.WriteLine($"client: state={connectedState} connections={client.NumberOfConnections()} serverGuid={serverGuidFromClient}");

    if (connectedState != ConnectionState.IsConnected)
        throw new InvalidOperationException($"GetConnectionState returned {connectedState} after the acceptance.");
    if (client.NumberOfConnections() != 1)
        throw new InvalidOperationException("The client does not report one connection.");
    if (server.GetMyGUID() != serverGuidFromClient)
        throw new InvalidOperationException("The GUID in the acceptance packet is not the server GUID.");

    var message = new byte[128];
    var messageStream = new RakNetStream(message);
    messageStream.Write((byte)DefaultMessageIDTypes.UserPacketEnum);
    messageStream.Write((ushort)0xBEEF);
    messageStream.Write(payload);
    var receipt = client.Send(messageStream.Written(), PacketPriority.HighPriority, PacketReliability.ReliableOrdered, 0, AddressOrGUID.From(serverAddress), false);
    Console.WriteLine($"client Send: receipt={receipt} bytes={messageStream.Written().Length}");

    if (receipt == 0)
        throw new InvalidOperationException("Send returned a zero receipt.");

    var messageTimer = Stopwatch.StartNew();
    var serverSawConnection = false;
    var serverSawMessage = false;
    var clientAddress = new SystemAddress();
    var echoReceipt = 0u;

    while ((!serverSawConnection || !serverSawMessage) && messageTimer.Elapsed < TimeSpan.FromSeconds(10))
    {
        while ((packet = server.Receive()) != null)
        {
            var packetStream = new RakNetStream(new Span<byte>(packet->Data, (int)packet->Length));
            packetStream.TryReadTimestampedMessageId(out var id, out _);

            if (id == (byte)DefaultMessageIDTypes.NewIncomingConnection)
            {
                serverSawConnection = true;
                clientAddress = packet->SystemAddress;
                Console.WriteLine($"server received id={id} from '{clientAddress.ToString(true)}' guid={packet->Guid} length={packet->Length}");
            }
            else if (id == (byte)DefaultMessageIDTypes.UserPacketEnum)
            {
                var echoToken = packetStream.Read<ushort>();
                var echoPayload = packetStream.Remaining().ToArray();
                Console.WriteLine($"server received user packet from '{packet->SystemAddress.ToString(true)}' token=0x{echoToken:X4} payload='{Encoding.UTF8.GetString(echoPayload)}' bytes={echoPayload.Length} equal={echoPayload.AsSpan().SequenceEqual(payload)}");

                if (echoToken != 0xBEEF)
                    throw new InvalidOperationException($"The user packet carried token 0x{echoToken:X4}.");
                if (!echoPayload.AsSpan().SequenceEqual(payload))
                    throw new InvalidOperationException("The user packet payload did not arrive intact.");

                serverSawMessage = true;

                var reply = new byte[128];
                var replyStream = new RakNetStream(reply);
                replyStream.Write((byte)DefaultMessageIDTypes.UserPacketEnum);
                replyStream.Write(echoToken);
                replyStream.Write(echoPayload);
                echoReceipt = server.Send(replyStream.Written(), PacketPriority.ImmediatePriority, PacketReliability.ReliableOrdered, 0, AddressOrGUID.From(packet->SystemAddress), false);
                Console.WriteLine($"server Send echo: receipt={echoReceipt} bytes={replyStream.Written().Length}");
            }

            server.DeallocatePacket(packet);
        }

        if (!serverSawConnection || !serverSawMessage)
            Thread.Sleep(10);
    }

    if (!serverSawConnection)
        throw new InvalidOperationException("The server did not report ID_NEW_INCOMING_CONNECTION.");
    if (!serverSawMessage)
        throw new InvalidOperationException("The server did not receive the user packet.");
    if (echoReceipt == 0)
        throw new InvalidOperationException("The echoed Send returned a zero receipt.");

    var serverState = server.GetConnectionState(AddressOrGUID.From(clientAddress));
    Console.WriteLine($"server: state={serverState} connections={server.NumberOfConnections()} clientAddress='{clientAddress.ToString(true)}'");

    if (serverState != ConnectionState.IsConnected)
        throw new InvalidOperationException($"The server reports {serverState} for the client.");
    if (server.NumberOfConnections() != 1)
        throw new InvalidOperationException("The server does not report one connection.");
    if (clientAddress.ToString() != "127.0.0.1")
        throw new InvalidOperationException($"The client is not on loopback: '{clientAddress.ToString()}'.");

    var echoTimer = Stopwatch.StartNew();
    var clientSawEcho = false;

    while (!clientSawEcho && echoTimer.Elapsed < TimeSpan.FromSeconds(10))
    {
        while ((packet = client.Receive()) != null)
        {
            var packetStream = new RakNetStream(new Span<byte>(packet->Data, (int)packet->Length));
            packetStream.TryReadTimestampedMessageId(out var id, out _);

            if (id == (byte)DefaultMessageIDTypes.UserPacketEnum)
            {
                var echoToken = packetStream.Read<ushort>();
                var echoPayload = packetStream.Remaining().ToArray();
                Console.WriteLine($"client received echo: token=0x{echoToken:X4} bytes={echoPayload.Length} equal={echoPayload.AsSpan().SequenceEqual(payload)} guid={packet->Guid}");

                if (echoToken != 0xBEEF || !echoPayload.AsSpan().SequenceEqual(payload))
                    throw new InvalidOperationException("The echoed payload did not match.");

                clientSawEcho = true;
            }

            client.DeallocatePacket(packet);
        }

        if (!clientSawEcho)
            Thread.Sleep(10);
    }

    if (!clientSawEcho)
        throw new InvalidOperationException("The client did not receive the echo within 10 seconds.");

    // ---- Send does not enforce the UserPacketEnum boundary -----------------

    var internalId = (byte)DefaultMessageIDTypes.ConnectedPing;
    var belowRangeId = (byte)((byte)DefaultMessageIDTypes.UserPacketEnum - 1);
    var internalReceipt = client.Send(new[] { internalId }, PacketPriority.HighPriority, PacketReliability.ReliableOrdered, 0, AddressOrGUID.From(serverAddress), false);
    var belowRangeReceipt = client.Send(new[] { belowRangeId }, PacketPriority.HighPriority, PacketReliability.ReliableOrdered, 0, AddressOrGUID.From(serverAddress), false);
    Console.WriteLine($"client Send(firstByte={internalId} ConnectedPing, 1 byte) -> receipt={internalReceipt}");
    Console.WriteLine($"client Send(firstByte={belowRangeId} Reserved9, below UserPacketEnum={(byte)DefaultMessageIDTypes.UserPacketEnum}) -> receipt={belowRangeReceipt}");

    if (internalReceipt == 0 || belowRangeReceipt == 0)
        throw new InvalidOperationException("Send returned a zero receipt for a one-byte buffer below UserPacketEnum, so it does validate the id.");

    var marker = new byte[64];
    var markerStream = new RakNetStream(marker);
    markerStream.Write((byte)DefaultMessageIDTypes.UserPacketEnum);
    markerStream.Write((ushort)0xF00D);
    markerStream.Write(payload);
    var markerReceipt = client.Send(markerStream.Written(), PacketPriority.HighPriority, PacketReliability.ReliableOrdered, 0, AddressOrGUID.From(serverAddress), false);
    Console.WriteLine($"client Send(firstByte={(byte)DefaultMessageIDTypes.UserPacketEnum}, marker) -> receipt={markerReceipt} bytes={markerStream.Written().Length}");

    if (markerReceipt == 0)
        throw new InvalidOperationException("The marker Send returned a zero receipt.");

    var boundaryTimer = Stopwatch.StartNew();
    var internalDelivered = false;
    var belowRangeDelivered = false;
    var markerDelivered = false;
    var drainUntil = TimeSpan.Zero;

    while (boundaryTimer.Elapsed < TimeSpan.FromSeconds(5))
    {
        while ((packet = server.Receive()) != null)
        {
            var boundaryStream = new RakNetStream(new Span<byte>(packet->Data, (int)packet->Length));
            boundaryStream.TryReadTimestampedMessageId(out var id, out _);

            if (id == internalId)
            {
                internalDelivered = true;
                Console.WriteLine($"server received a packet whose first byte is {id} (ConnectedPing)");
            }
            else if (id == belowRangeId)
            {
                belowRangeDelivered = true;
                Console.WriteLine($"server received a packet whose first byte is {id} (Reserved9), below UserPacketEnum");
            }
            else if (id == (byte)DefaultMessageIDTypes.UserPacketEnum)
            {
                var markerToken = boundaryStream.Read<ushort>();
                var markerPayload = boundaryStream.Remaining().ToArray();
                Console.WriteLine($"server received marker token=0x{markerToken:X4} bytes={markerPayload.Length} equal={markerPayload.AsSpan().SequenceEqual(payload)}");

                if (markerToken != 0xF00D || !markerPayload.AsSpan().SequenceEqual(payload))
                    throw new InvalidOperationException("The marker packet did not arrive intact.");
                markerDelivered = true;
            }

            server.DeallocatePacket(packet);
        }

        if (markerDelivered)
        {
            if (drainUntil == TimeSpan.Zero)
                drainUntil = boundaryTimer.Elapsed + TimeSpan.FromMilliseconds(300);
            else if (boundaryTimer.Elapsed >= drainUntil)
                break;
        }

        Thread.Sleep(10);
    }

    if (!markerDelivered)
        throw new InvalidOperationException("The marker packet was not delivered after the below-range Sends.");
    if (internalDelivered)
        throw new InvalidOperationException($"A first byte of {internalId} (ConnectedPing) was delivered to Receive instead of being handled by the engine.");
    if (!belowRangeDelivered)
        throw new InvalidOperationException($"A first byte of {belowRangeId} (Reserved9) was not delivered to Receive, so the engine filters reserved ids below UserPacketEnum.");

    // ---- ReliableOrdered delivers in send order -----------------------------

    const int OrderedPackets = 32;

    for (var sequence = 0; sequence < OrderedPackets; sequence++)
    {
        var orderedBuffer = new byte[16];
        var orderedStream = new RakNetStream(orderedBuffer);
        orderedStream.Write((byte)DefaultMessageIDTypes.UserPacketEnum);
        orderedStream.Write((ushort)sequence);
        orderedStream.Write(sequence);

        var orderedReceipt = client.Send(orderedStream.Written(), PacketPriority.HighPriority, PacketReliability.ReliableOrdered, 0, AddressOrGUID.From(serverAddress), false);
        if (orderedReceipt == 0)
            throw new InvalidOperationException($"The ordered Send for sequence {sequence} returned a zero receipt.");
    }

    var orderedSeen = new int[OrderedPackets];
    var orderedCount = 0;
    var orderedTimer = Stopwatch.StartNew();

    while (orderedCount < OrderedPackets && orderedTimer.Elapsed < TimeSpan.FromSeconds(10))
    {
        while ((packet = server.Receive()) != null)
        {
            var orderedReader = new RakNetStream(new Span<byte>(packet->Data, (int)packet->Length));
            orderedReader.TryReadTimestampedMessageId(out var id, out _);

            if (id == (byte)DefaultMessageIDTypes.UserPacketEnum)
            {
                var orderedSequence = orderedReader.Read<ushort>();
                var orderedMarker = orderedReader.Read<int>();

                if (orderedMarker != orderedSequence)
                    throw new InvalidOperationException($"Ordered packet {orderedSequence} carried marker {orderedMarker}.");

                orderedSeen[orderedCount++] = orderedSequence;
            }

            server.DeallocatePacket(packet);
        }

        if (orderedCount < OrderedPackets)
            Thread.Sleep(5);
    }

    if (orderedCount != OrderedPackets)
        throw new InvalidOperationException($"Only {orderedCount} of {OrderedPackets} reliable ordered packets arrived.");

    for (var index = 0; index < OrderedPackets; index++)
    {
        if (orderedSeen[index] != index)
            throw new InvalidOperationException($"Reliable ordered delivery put sequence {orderedSeen[index]} at index {index}.");
    }

    Console.WriteLine($"ReliableOrdered: sent={OrderedPackets} received={orderedCount} first={orderedSeen[0]} last={orderedSeen[OrderedPackets - 1]} inOrder=True");

    // ---- Ping, GetAveragePing, and the unconnected Ping reply ---------------

    var unknownAddress = MakeAddress(1);
    var unknownAverage = client.GetAveragePing(AddressOrGUID.From(unknownAddress));
    var unknownLast = client.GetLastPing(AddressOrGUID.From(unknownAddress));
    var unknownLowest = client.GetLowestPing(AddressOrGUID.From(unknownAddress));
    Console.WriteLine($"ping unknown target: average={unknownAverage} last={unknownLast} lowest={unknownLowest}");

    if (unknownAverage != -1 || unknownLast != -1 || unknownLowest != -1)
        throw new InvalidOperationException($"Ping queries for an unconnected address returned {unknownAverage}/{unknownLast}/{unknownLowest} instead of -1.");

    client.Ping(serverAddress);
    Console.WriteLine($"client Ping(connected '{serverAddress.ToString(true)}') sent");

    var pingTimer = Stopwatch.StartNew();
    var averagePing = -1;
    while (averagePing < 0 && pingTimer.Elapsed < TimeSpan.FromSeconds(5))
    {
        averagePing = client.GetAveragePing(AddressOrGUID.From(serverAddress));
        if (averagePing < 0)
            Thread.Sleep(10);
    }

    var lastPing = client.GetLastPing(AddressOrGUID.From(serverAddress));
    var lowestPing = client.GetLowestPing(AddressOrGUID.From(serverAddress));
    var clockDifferential = client.GetClockDifferential(AddressOrGUID.From(serverAddress));
    Console.WriteLine($"ping after connected Ping: average={averagePing} last={lastPing} lowest={lowestPing} clockDifferential={clockDifferential}");

    if (averagePing < 0)
        throw new InvalidOperationException($"GetAveragePing returned {averagePing} after Ping.");
    if (lastPing < 0)
        throw new InvalidOperationException($"GetLastPing returned {lastPing} after Ping.");
    if (lowestPing < 0 || lowestPing > lastPing)
        throw new InvalidOperationException($"GetLowestPing returned {lowestPing} while GetLastPing returned {lastPing}.");

    var pingHost = Utf8Z("127.0.0.1", 16);
    var unconnectedPingSent = client.Ping(pingHost, (ushort)actualPort, false);
    Console.WriteLine($"unconnected Ping(127.0.0.1:{actualPort}, onlyReplyOnAcceptingConnections=false) -> {unconnectedPingSent}");

    if (!unconnectedPingSent)
        throw new InvalidOperationException("The unconnected Ping overload returned false for 127.0.0.1.");

    var pongTimer = Stopwatch.StartNew();
    var sawPong = false;
    while (!sawPong && pongTimer.Elapsed < TimeSpan.FromSeconds(5))
    {
        while ((packet = client.Receive()) != null)
        {
            var pongStream = new RakNetStream(new Span<byte>(packet->Data, (int)packet->Length));
            pongStream.TryReadTimestampedMessageId(out var id, out _);

            if (id == (byte)DefaultMessageIDTypes.UnconnectedPong)
            {
                sawPong = true;
                Console.WriteLine($"ping: client received id={id} (UnconnectedPong) from '{packet->SystemAddress.ToString(true)}' length={packet->Length}");

                if (packet->Length != 5)
                    throw new InvalidOperationException($"The unconnected pong carried {packet->Length} bytes instead of the id plus a 4-byte timestamp.");
            }

            client.DeallocatePacket(packet);
        }

        if (!sawPong)
            Thread.Sleep(10);
    }

    if (!sawPong)
        throw new InvalidOperationException("The unconnected Ping returned true but no ID_UNCONNECTED_PONG arrived.");

    // ---- Ban list -----------------------------------------------------------

    var bannedAddress = Utf8Z("127.0.0.1");
    var otherAddress = Utf8Z("127.0.0.2");
    var wildcardAddress = Utf8Z("127.0.0.*");

    Console.WriteLine($"ban list initially: banned127001={server.IsBanned(bannedAddress)} connections={server.NumberOfConnections()}");

    if (server.IsBanned(bannedAddress))
        throw new InvalidOperationException("A fresh server already bans 127.0.0.1.");

    server.AddToBanList(bannedAddress);
    var exactBanned = server.IsBanned(bannedAddress);
    var otherBanned = server.IsBanned(otherAddress);
    Console.WriteLine($"after AddToBanList(127.0.0.1): banned127001={exactBanned} banned127002={otherBanned} connections={server.NumberOfConnections()}");

    if (!exactBanned)
        throw new InvalidOperationException("IsBanned did not report 127.0.0.1 after AddToBanList.");
    if (otherBanned)
        throw new InvalidOperationException("Banning 127.0.0.1 also banned 127.0.0.2, so the match is not exact.");
    if (server.NumberOfConnections() != 1)
        throw new InvalidOperationException($"AddToBanList changed the existing connection count to {server.NumberOfConnections()}.");

    server.AddToBanList(wildcardAddress);
    var wildcardBansExact = server.IsBanned(bannedAddress);
    var wildcardBansOther = server.IsBanned(otherAddress);
    Console.WriteLine($"after AddToBanList(127.0.0.*): banned127001={wildcardBansExact} banned127002={wildcardBansOther}");

    if (!wildcardBansExact || !wildcardBansOther)
        throw new InvalidOperationException("The 127.0.0.* ban entry did not match both addresses.");

    server.ClearBanList();
    var clearedExact = server.IsBanned(bannedAddress);
    var clearedOther = server.IsBanned(otherAddress);
    Console.WriteLine($"after ClearBanList: banned127001={clearedExact} banned127002={clearedOther}");

    if (clearedExact || clearedOther)
        throw new InvalidOperationException("ClearBanList left a banned address behind.");

    server.AddToBanList(bannedAddress);

    var bannedClient = RakNetLibrary.CreateInstance();
    var bannedStartup = bannedClient.Startup(1, new[] { new SocketDescriptor() });
    Console.WriteLine($"banned client Startup(port=0) -> {bannedStartup}");

    if (bannedStartup != StartupResult.RaknetStarted)
        throw new InvalidOperationException($"The banned client failed to start: {bannedStartup}.");

    var bannedAttempt = bannedClient.Connect(host, (ushort)actualPort, ReadOnlySpan<byte>.Empty, null);
    Console.WriteLine($"banned client Connect(port={actualPort}) -> {bannedAttempt}");

    if (bannedAttempt != ConnectionAttemptResult.ConnectionAttemptStarted)
        throw new InvalidOperationException($"The banned Connect returned {bannedAttempt}.");

    var banReply = 0;
    var banTimer = Stopwatch.StartNew();
    while (banReply == 0 && banTimer.Elapsed < TimeSpan.FromSeconds(10))
    {
        while ((packet = bannedClient.Receive()) != null)
        {
            var banStream = new RakNetStream(new Span<byte>(packet->Data, (int)packet->Length));
            banStream.TryReadTimestampedMessageId(out var id, out _);
            Console.WriteLine($"banned client received id={id} from '{packet->SystemAddress.ToString(true)}'");

            if (id == (byte)DefaultMessageIDTypes.ConnectionBanned
                || id == (byte)DefaultMessageIDTypes.ConnectionAttemptFailed
                || id == (byte)DefaultMessageIDTypes.ConnectionRequestAccepted)
                banReply = id;

            bannedClient.DeallocatePacket(packet);
        }

        if (banReply == 0)
            Thread.Sleep(10);
    }

    if (banReply != (byte)DefaultMessageIDTypes.ConnectionBanned)
        throw new InvalidOperationException($"A banned client received id={banReply} instead of ID_CONNECTION_BANNED.");
    if (bannedClient.GetConnectionState(AddressOrGUID.From(serverAddress)) == ConnectionState.IsConnected)
        throw new InvalidOperationException("The banned client reports IsConnected.");
    if (server.NumberOfConnections() != 1)
        throw new InvalidOperationException($"The banned attempt changed the server connection count to {server.NumberOfConnections()}.");

    server.RemoveFromBanList(bannedAddress);
    var bannedAfterRemove = server.IsBanned(bannedAddress);
    Console.WriteLine($"after RemoveFromBanList(127.0.0.1): banned127001={bannedAfterRemove}");

    if (bannedAfterRemove)
        throw new InvalidOperationException("RemoveFromBanList did not clear the ban.");

    var unbannedAttempt = bannedClient.Connect(host, (ushort)actualPort, ReadOnlySpan<byte>.Empty, null);
    Console.WriteLine($"unbanned client Connect(port={actualPort}) -> {unbannedAttempt}");

    if (unbannedAttempt != ConnectionAttemptResult.ConnectionAttemptStarted)
        throw new InvalidOperationException($"The unbanned Connect returned {unbannedAttempt}.");

    var unbannedAccepted = false;
    var serverSawUnbanned = false;
    var unbannedTimer = Stopwatch.StartNew();
    while ((!unbannedAccepted || !serverSawUnbanned) && unbannedTimer.Elapsed < TimeSpan.FromSeconds(10))
    {
        while ((packet = bannedClient.Receive()) != null)
        {
            var unbannedStream = new RakNetStream(new Span<byte>(packet->Data, (int)packet->Length));
            unbannedStream.TryReadTimestampedMessageId(out var id, out _);

            if (id == (byte)DefaultMessageIDTypes.ConnectionRequestAccepted)
                unbannedAccepted = true;
            else if (id == (byte)DefaultMessageIDTypes.ConnectionBanned || id == (byte)DefaultMessageIDTypes.ConnectionAttemptFailed)
            {
                bannedClient.DeallocatePacket(packet);
                throw new InvalidOperationException($"The unbanned client received id={id}.");
            }

            bannedClient.DeallocatePacket(packet);
        }

        while ((packet = server.Receive()) != null)
        {
            var unbannedStream = new RakNetStream(new Span<byte>(packet->Data, (int)packet->Length));
            unbannedStream.TryReadTimestampedMessageId(out var id, out _);

            if (id == (byte)DefaultMessageIDTypes.NewIncomingConnection)
                serverSawUnbanned = true;

            server.DeallocatePacket(packet);
        }

        if (!unbannedAccepted || !serverSawUnbanned)
            Thread.Sleep(10);
    }

    if (!unbannedAccepted || !serverSawUnbanned)
        throw new InvalidOperationException($"After RemoveFromBanList the client accepted={unbannedAccepted} and the server saw the peer={serverSawUnbanned}.");

    Console.WriteLine($"unbanned client connected: state={bannedClient.GetConnectionState(AddressOrGUID.From(serverAddress))} serverConnections={server.NumberOfConnections()}");

    bannedClient.CloseConnection(AddressOrGUID.From(serverAddress), true);

    var unbannedDisconnectTimer = Stopwatch.StartNew();
    var serverSawUnbannedDisconnect = false;
    while (!serverSawUnbannedDisconnect && unbannedDisconnectTimer.Elapsed < TimeSpan.FromSeconds(5))
    {
        while ((packet = server.Receive()) != null)
        {
            var unbannedStream = new RakNetStream(new Span<byte>(packet->Data, (int)packet->Length));
            unbannedStream.TryReadTimestampedMessageId(out var id, out _);

            if (id == (byte)DefaultMessageIDTypes.DisconnectionNotification)
                serverSawUnbannedDisconnect = true;

            server.DeallocatePacket(packet);
        }

        if (!serverSawUnbannedDisconnect)
            Thread.Sleep(10);
    }

    if (!serverSawUnbannedDisconnect)
        throw new InvalidOperationException("The server did not receive the unbanned client's disconnection notification.");

    bannedClient.Shutdown(0);
    bannedClient.Dispose();
    Console.WriteLine($"after banning tests: serverConnections={server.NumberOfConnections()} bannedClientNull={bannedClient.IsNull()}");

    // ---- Shutdown notification and thread stop ------------------------------

    var secondStartup = server.Startup(8, new[] { new SocketDescriptor(actualPort, AddressFamily.InterNetwork) });
    Console.WriteLine($"server second Startup while active -> {secondStartup}");

    client.CloseConnection(AddressOrGUID.From(serverAddress), true);
    Console.WriteLine("client CloseConnection(sendNotification=true) called");

    var disconnectTimer = Stopwatch.StartNew();
    var serverSawDisconnect = false;
    while (!serverSawDisconnect && disconnectTimer.Elapsed < TimeSpan.FromSeconds(5))
    {
        while ((packet = server.Receive()) != null)
        {
            var packetStream = new RakNetStream(new Span<byte>(packet->Data, (int)packet->Length));
            packetStream.TryReadTimestampedMessageId(out var id, out _);

            if (id == (byte)DefaultMessageIDTypes.DisconnectionNotification)
            {
                serverSawDisconnect = true;
                Console.WriteLine($"server received id={id} from '{packet->SystemAddress.ToString(true)}'");
            }

            server.DeallocatePacket(packet);
        }

        if (!serverSawDisconnect)
            Thread.Sleep(10);
    }

    if (!serverSawDisconnect)
        throw new InvalidOperationException("The server did not receive ID_DISCONNECTION_NOTIFICATION.");

    var finalState = client.GetConnectionState(AddressOrGUID.From(serverAddress));
    Console.WriteLine($"client final state={finalState} connections={client.NumberOfConnections()}");

    var reconnectAttempt = client.Connect(host, (ushort)actualPort, ReadOnlySpan<byte>.Empty, null);
    Console.WriteLine($"client reconnect Connect -> {reconnectAttempt}");

    if (reconnectAttempt != ConnectionAttemptResult.ConnectionAttemptStarted)
        throw new InvalidOperationException($"The reconnect attempt returned {reconnectAttempt}.");

    var reconnectTimer = Stopwatch.StartNew();
    var clientReconnected = false;
    var serverSawReconnect = false;
    while ((!clientReconnected || !serverSawReconnect) && reconnectTimer.Elapsed < TimeSpan.FromSeconds(10))
    {
        while ((packet = client.Receive()) != null)
        {
            var reconnectStream = new RakNetStream(new Span<byte>(packet->Data, (int)packet->Length));
            reconnectStream.TryReadTimestampedMessageId(out var id, out _);

            if (id == (byte)DefaultMessageIDTypes.ConnectionRequestAccepted)
                clientReconnected = true;
            else if (id == (byte)DefaultMessageIDTypes.ConnectionAttemptFailed)
            {
                client.DeallocatePacket(packet);
                throw new InvalidOperationException("The reconnect attempt failed.");
            }

            client.DeallocatePacket(packet);
        }

        while ((packet = server.Receive()) != null)
        {
            var reconnectStream = new RakNetStream(new Span<byte>(packet->Data, (int)packet->Length));
            reconnectStream.TryReadTimestampedMessageId(out var id, out _);

            if (id == (byte)DefaultMessageIDTypes.NewIncomingConnection)
                serverSawReconnect = true;

            server.DeallocatePacket(packet);
        }

        if (!clientReconnected || !serverSawReconnect)
            Thread.Sleep(10);
    }

    if (!clientReconnected)
        throw new InvalidOperationException("The client did not reconnect within 10 seconds.");
    if (!serverSawReconnect)
        throw new InvalidOperationException("The server did not report the second ID_NEW_INCOMING_CONNECTION.");

    var stateBeforeShutdown = client.GetConnectionState(AddressOrGUID.From(serverAddress));
    Console.WriteLine($"client reconnected: state={stateBeforeShutdown} connections={client.NumberOfConnections()}");

    if (stateBeforeShutdown != ConnectionState.IsConnected)
        throw new InvalidOperationException($"GetConnectionState returned {stateBeforeShutdown} before Shutdown.");

    server.Shutdown(500, 5, PacketPriority.HighPriority);
    Console.WriteLine($"server Shutdown(blockDuration=500, orderingChannel=5, HighPriority) -> active={server.IsActive()} connections={server.NumberOfConnections()}");

    var shutdownNoticeTimer = Stopwatch.StartNew();
    var clientSawShutdownNotice = false;
    while (!clientSawShutdownNotice && shutdownNoticeTimer.Elapsed < TimeSpan.FromSeconds(10))
    {
        while ((packet = client.Receive()) != null)
        {
            var noticeStream = new RakNetStream(new Span<byte>(packet->Data, (int)packet->Length));
            noticeStream.TryReadTimestampedMessageId(out var id, out _);

            if (id == (byte)DefaultMessageIDTypes.DisconnectionNotification)
            {
                clientSawShutdownNotice = true;
                Console.WriteLine($"client received id={id} after server Shutdown(500, 5)");
            }

            client.DeallocatePacket(packet);
        }

        if (!clientSawShutdownNotice)
            Thread.Sleep(10);
    }

    if (!clientSawShutdownNotice)
        throw new InvalidOperationException("Shutdown(blockDuration: 500) did not deliver ID_DISCONNECTION_NOTIFICATION.");

    if (server.IsActive())
        throw new InvalidOperationException("Shutdown left the server network thread active.");
    if (server.NumberOfConnections() != 0)
        throw new InvalidOperationException("Shutdown left a server connection behind.");

    var strayPacket = server.Receive();
    if (strayPacket != null)
    {
        server.DeallocatePacket(strayPacket);
        throw new InvalidOperationException("A shut-down server still returned a packet from Receive.");
    }

    var rebound = RakNetLibrary.CreateInstance();
    var reboundStartup = rebound.Startup(4, new[] { new SocketDescriptor(actualPort, AddressFamily.InterNetwork) });
    Console.WriteLine($"rebind port {actualPort} after Shutdown -> {reboundStartup}");

    if (reboundStartup != StartupResult.RaknetStarted)
        throw new InvalidOperationException("The server port stayed bound after Shutdown, so the network thread or its socket did not stop.");

    rebound.SetMaximumIncomingConnections(4);

    var silentClient = RakNetLibrary.CreateInstance();
    var silentStartup = silentClient.Startup(1, new[] { new SocketDescriptor() });
    Console.WriteLine($"silent client Startup(port=0) -> {silentStartup}");

    if (silentStartup != StartupResult.RaknetStarted)
        throw new InvalidOperationException($"The silent client failed to start: {silentStartup}.");

    var silentAttempt = silentClient.Connect(host, (ushort)actualPort, ReadOnlySpan<byte>.Empty, null);
    Console.WriteLine($"silent client Connect(port={actualPort}) -> {silentAttempt}");

    if (!WaitForAccepted(silentClient, 10))
        throw new InvalidOperationException("The silent client did not connect to the rebound server.");

    rebound.Shutdown(0, 0, PacketPriority.HighPriority);
    var silentSawNotice = WaitForDisconnectionNotification(silentClient, 1);
    var silentState = silentClient.GetConnectionState(AddressOrGUID.From(serverAddress));
    Console.WriteLine($"rebound server Shutdown(blockDuration=0, HighPriority) -> active={rebound.IsActive()} silentNotice={silentSawNotice} silentState={silentState}");

    if (silentSawNotice)
        throw new InvalidOperationException("Shutdown(blockDuration: 0) still sent ID_DISCONNECTION_NOTIFICATION.");
    if (silentState != ConnectionState.IsConnected)
        throw new InvalidOperationException($"The peer stopped reporting IsConnected ({silentState}) even though Shutdown sent no notification.");
    if (rebound.IsActive())
        throw new InvalidOperationException("The rebound server stayed active after Shutdown.");

    silentClient.Shutdown(0);
    Console.WriteLine($"silent client after Shutdown -> active={silentClient.IsActive()}");

    if (silentClient.IsActive())
        throw new InvalidOperationException("Shutdown left the silent client active.");

    silentClient.Dispose();
    rebound.Dispose();

    var priorityServer = RakNetLibrary.CreateInstance();
    var priorityStartup = priorityServer.Startup(4, new[] { new SocketDescriptor(actualPort, AddressFamily.InterNetwork) });
    Console.WriteLine($"priority server Startup(port={actualPort}) -> {priorityStartup}");

    if (priorityStartup != StartupResult.RaknetStarted)
        throw new InvalidOperationException($"The priority server failed to start: {priorityStartup}.");

    priorityServer.SetMaximumIncomingConnections(4);

    var priorityClient = RakNetLibrary.CreateInstance();
    var priorityClientStartup = priorityClient.Startup(1, new[] { new SocketDescriptor() });
    Console.WriteLine($"priority client Startup(port=0) -> {priorityClientStartup}");

    if (priorityClientStartup != StartupResult.RaknetStarted)
        throw new InvalidOperationException($"The priority client failed to start: {priorityClientStartup}.");

    var priorityAttempt = priorityClient.Connect(host, (ushort)actualPort, ReadOnlySpan<byte>.Empty, null);
    Console.WriteLine($"priority client Connect(port={actualPort}) -> {priorityAttempt}");

    if (!WaitForAccepted(priorityClient, 10))
        throw new InvalidOperationException("The priority client did not connect to the priority server.");

    priorityServer.Shutdown(500, 5, (PacketPriority)0);
    var priorityNotice = WaitForDisconnectionNotification(priorityClient, 2);
    Console.WriteLine($"priority server Shutdown(blockDuration=500, orderingChannel=5, priority=0) -> active={priorityServer.IsActive()} notice={priorityNotice}");

    if (!priorityNotice)
        throw new InvalidOperationException("Shutdown with disconnectionNotificationPriority 0 did not deliver ID_DISCONNECTION_NOTIFICATION, so the native comment holds.");
    if (priorityServer.IsActive())
        throw new InvalidOperationException("The priority server stayed active after Shutdown.");

    priorityClient.Shutdown(0);
    priorityClient.Dispose();
    priorityServer.Dispose();
}

client.Shutdown(0);
Console.WriteLine($"after Shutdown: serverActive={server.IsActive()} clientActive={client.IsActive()} serverConnections={server.NumberOfConnections()}");

if (server.IsActive() || client.IsActive())
    throw new InvalidOperationException("Shutdown left a peer active.");

server.Dispose();
client.Dispose();
Console.WriteLine($"after Dispose: serverNull={server.IsNull()} clientNull={client.IsNull()}");

if (!server.IsNull() || !client.IsNull())
    throw new InvalidOperationException("Dispose did not clear the instance handles.");

Console.WriteLine("DocsRakNet: all assertions passed.");

static SystemAddress MakeAddress(ushort port)
{
    var address = new SystemAddress();
    address.Address.Addr4.SinPort = BinaryPrimitives.ReverseEndianness(port);
    address.Address.Addr4.SinAddr.SUn.SAddr = BinaryPrimitives.ReverseEndianness(0x7F000001u);
    return address;
}

static byte[] Utf8Z(string text, int size = 32)
{
    var buffer = new byte[size];
    if (!Utf8.TryGetBytes(text, buffer, out var length))
        throw new InvalidOperationException($"Utf8.TryGetBytes failed for '{text}'.");
    if (length == buffer.Length)
        throw new InvalidOperationException($"'{text}' fills its buffer, so it is not zero-terminated.");

    return buffer;
}

static unsafe bool WaitForAccepted(RakPeerInstance peer, int timeoutSeconds)
{
    var timer = Stopwatch.StartNew();
    while (timer.Elapsed < TimeSpan.FromSeconds(timeoutSeconds))
    {
        Packet* received;
        while ((received = peer.Receive()) != null)
        {
            var stream = new RakNetStream(new Span<byte>(received->Data, (int)received->Length));
            stream.TryReadTimestampedMessageId(out var id, out _);
            peer.DeallocatePacket(received);

            if (id == (byte)DefaultMessageIDTypes.ConnectionRequestAccepted)
                return true;
        }

        Thread.Sleep(10);
    }

    return false;
}

static unsafe bool WaitForDisconnectionNotification(RakPeerInstance peer, int timeoutSeconds)
{
    var timer = Stopwatch.StartNew();
    while (timer.Elapsed < TimeSpan.FromSeconds(timeoutSeconds))
    {
        Packet* received;
        while ((received = peer.Receive()) != null)
        {
            var stream = new RakNetStream(new Span<byte>(received->Data, (int)received->Length));
            stream.TryReadTimestampedMessageId(out var id, out _);
            peer.DeallocatePacket(received);

            if (id == (byte)DefaultMessageIDTypes.DisconnectionNotification)
                return true;
        }

        Thread.Sleep(10);
    }

    return false;
}
