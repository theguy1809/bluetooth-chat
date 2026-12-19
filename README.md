# Bluetooth Chat (.NET Framework 4.8, WinForms)

A multi-peer Bluetooth chat and small-file transfer app. Each instance can listen **and**
connect at the same time (mesh), so any number of peers (default max 8) can share a
**Public Room** and hold separate **1-on-1 private chats** over classic Bluetooth RFCOMM.

Runs on **Windows 10 and Windows 11**. The transport talks to Winsock directly
(`AF_BTH` / `BTPROTO_RFCOMM`) instead of using the legacy Bluetooth radio APIs, which are
unreliable on current Windows builds, and it does not depend on SDP records.

## 1. Requirements

- Windows 10 / 11 with a working Bluetooth adapter (classic RFCOMM, not BLE).
- Visual Studio 2022 (with ".NET desktop development") **or** the .NET SDK 8+ for `dotnet build`.
- .NET Framework 4.8 runtime (preinstalled on current Windows 10/11).
- Two machines (or two Bluetooth adapters) to test a real connection.

## 2. Packages

The project already declares these in `BluetoothChat.csproj`:

| Package | Version | Why |
|---|---|---|
| `InTheHand.Net.Bluetooth` | 4.1.40 | only for `BluetoothAddress` / `BluetoothEndPoint` types |
| `Newtonsoft.Json` | 13.0.3 | one-line JSON frame headers |
| `Microsoft.NETFramework.ReferenceAssemblies` | 1.0.3 | lets `dotnet build` target net48 without VS |

Restore/build from a terminal:

```powershell
dotnet restore
dotnet build -c Release
```

Manual NuGet commands (equivalent):

```powershell
dotnet add package InTheHand.Net.Bluetooth --version 4.1.40
dotnet add package Newtonsoft.Json --version 13.0.3
dotnet add package Microsoft.NETFramework.ReferenceAssemblies --version 1.0.3
```

> If you use the Visual Studio Package Manager Console instead:
> `Install-Package InTheHand.Net.Bluetooth -Version 4.1.40`

Run: `bin\Debug\net48\BluetoothChat.exe` (or F5 in Visual Studio).

## 3. Using it

1. **Pair the two PCs** — Windows requires a paired link for RFCOMM. You can pair
   without leaving the app: **Scan Devices** → select the other PC → **Pair Selected**,
   then confirm the code on both machines. If the other PC is not listed, make it
   discoverable first (open its Bluetooth settings, or tick *Allow Bluetooth devices to
   find this PC* under *More Bluetooth options*), then scan again. Pairing in Windows
   Settings works too.
2. Start the app on both PCs. The **Nickname** is prefilled with the computer name;
   edit it and press Enter (or leave the box) to broadcast the change.
3. On PC **A**: press **Listen**. Status shows the RFCOMM channel it bound
   (normally 15; it moves to 16–19 if 15 is taken).
4. On PC **B**: press **Scan Devices** — it lists the devices Windows already knows
   about immediately (paired or previously seen), then select the other PC and press
   **Connect to Selected** (double-click also works). The client tries channels 15–19,
   so the host's actual channel does not matter.
5. The peer appears under **Rooms and online peers** with an unread counter when a
   private message arrives. Click it to switch channels. The last 30 public lines are
   replayed to a peer that connects later (grey `(history)` prefix).
6. **This PC MAC** (the read-only bar under the top buttons) shows this machine's
   Bluetooth address; **Copy** puts it on the clipboard so the other PC can use
   **Join by MAC…**. Selecting a device in the list switches the bar to that device's
   address (label changes to **Selected MAC**); clearing the selection shows this PC
   again. The bar reads *(Bluetooth off)* until the adapter is usable — turn Bluetooth
   on and click **Listen** to refresh it.
7. Send text with **Enter**; **Shift+Enter** inserts a newline.
8. **Select File… → Send File** sends to the active channel (Public Room = broadcast to
   every connected peer, one at a time; private = that peer only).
9. **Disconnect Selected Peer** drops one connection; **Stop Listening** stops accepting
   new ones. Other peers are unaffected.

### Extra ways to join

- **Pair Selected** — starts the Windows pairing flow from inside the app
  (`BluetoothAuthenticateDeviceEx`), so you never open Settings. The other PC still has
  to confirm the code. On success it immediately tries to connect.
- **Join by MAC…** — type a peer's Bluetooth address (`AA:BB:CC:DD:EE:FF` or
  `AABBCCDDEEFF`) and connect directly. Useful when the list is empty or you already
  know the address. It only succeeds against another copy of this app (which listens on
  channels 15–19).
- **Auto-Join** — takes the same device list, tries up to 5 devices with an 8-second
  budget each until one answers, then stops. Press it again to abort after the current
  attempt.

Both buttons stay enabled even if Bluetooth looks unavailable, so you can turn the
adapter on and retry without restarting; any real failure is reported in the status bar.

### Testing without a second PC

A Bluetooth radio cannot connect to itself, so a real RFCOMM session always needs two
devices. To exercise the app on one machine, click **Add Demo Peer**:

- it is a scripted peer injected into the real registry, read loop and router;
- public messages are echoed back as `Demo echo: …`;
- private messages get a `Demo reply: …` in the same private channel;
- sent files are acknowledged with `Demo peer received file …`;
- **Remove Demo Peer** disconnects it exactly like a Bluetooth peer.

This needs no adapter at all and still exercises framing, dedup, channel isolation,
unread badges and file progress. The one thing it cannot do is demonstrate the RFCOMM
transport or a second machine's Windows stack.

Received files land in:

```
%LOCALAPPDATA%\BluetoothChat\ReceivedFiles\
```

## 4. Project layout

```
Program.cs                     entry point, global exception dialogs
Forms/MainForm.cs              UI logic, channel buffers, unread badges, file picker
Forms/MainForm.Designer.cs     hand-written WinForms layout
Models/ChatMessage.cs          ChatMessage, TransferProgress, DiscoveredDevice
Core/AppSettings.cs            size limits, heartbeat intervals, paths
Core/BluetoothAddressUtil.cs   MAC normalisation ("00112233AABB") / formatting
Core/BtTransport.cs            native AF_BTH RFCOMM sockets, channel fallback
Core/BluetoothPairing.cs       in-app Windows pairing prompt (no Settings)
Core/PeerSession.cs            socket, stream, CTS, SemaphoreSlim write lock
Core/ChatServer.cs             listener, accept loop, read loops, registry, heartbeat
Core/MessageRouter.cs          handshake, routing, dedup, relay, send/receive
Core/FileTransferService.cs    chunked file IO with progress and cleanup
Core/FileNames.cs              sanitising, "name (1).ext" allocation
Core/BluetoothDiscovery.cs     known-device list from the Windows Bluetooth cache
Core/DemoPeer.cs               in-memory pipe + scripted peer (Add Demo Peer)
Protocol/Frame.cs              frame DTO (JSON property names on the wire)
Protocol/Protocol.cs           serialise/parse + frame factories
Protocol/FrameReader.cs        ReadHeaderLineAsync, ReadExactAsync, DiscardAsync
Protocol/DedupCache.cs         bounded message-id cache (loop prevention)
app.manifest                   Windows 10/11 compatibility + DPI awareness
```

UI never touches a socket; `ChatServer` never touches a control. All UI updates are
posted with `BeginInvoke` (`MainForm.Post`).

### Transport note

RFCOMM is used directly through Winsock (`socket(AF_BTH, SOCK_STREAM, BTPROTO_RFCOMM)`),
with `BluetoothEndPoint` only for addressing. The listener binds the first free channel
in **15–19** and callers try the same list, so no SDP record is needed and the app works
even where 32feet's radio/inquiry APIs throw or return nothing. Windows still requires
the two devices to be **paired**, and `BluetoothClient`/`BluetoothListener` are no longer
used.

## 5. Wire protocol

Every frame is **one UTF-8 JSON line terminated by `\n`**. A `FILE` frame is followed by
exactly `fileSize` raw bytes. There is no `StreamReader` anywhere, so text and binary can
safely share one stream.

```json
{"messageId":"9f2c...","payloadType":"TEXT","scope":"PUBLIC","senderId":"00112233AABB",
 "senderNickname":"Alice","targetId":"PUBLIC","timestampUtc":1765000000000,"text":"hi"}
```

```json
{"messageId":"c41d...","payloadType":"FILE","scope":"PRIVATE","senderId":"00112233AABB",
 "senderNickname":"Alice","targetId":"AABBCCDDEEFF","timestampUtc":1765000000123,
 "fileName":"notes.txt","fileSize":20480}
<exactly 20480 bytes>
```

`payloadType` values: `TEXT`, `FILE`, `HISTORY`, `HELLO`, `NICK`, `PING`, `PONG`.

### Handshake and nickname sync

- Both sides send `HELLO` immediately after the socket is up; the receiver stores the
  nickname and updates the peers list.
- Editing the nickname broadcasts `NICK` to all current peers. New peers learn it from
  the next `HELLO`.
- Frames carry `senderNickname` anyway, so a display name is always available.

### Late-joiner history

Each instance keeps the last 30 **public** text lines it has seen (sent or received).
When a peer's `HELLO` arrives, that snapshot is sent as `HISTORY` frames reusing the
original `messageId`. The receiver shows them with a grey `(history)` prefix, adds the
ids to `DedupCache` so the same line is never shown twice, and never re-relays or
re-remembers them. History is memory-only and public-room-only; private chats and files
are never replayed.

### Routing

| Frame | Action on receipt |
|---|---|
| `PUBLIC` TEXT/FILE | render in Public Room, then relay to every peer **except the sender** |
| `PRIVATE` TEXT/FILE addressed to me | render in that peer's private channel |
| `PRIVATE` addressed elsewhere | dropped, never relayed |
| duplicate `messageId` | dropped (TEXT) / body drained and dropped (FILE) |

`DedupCache` keeps the last 1000 ids for 10 minutes. Because relays reuse the same
`messageId`, a mesh loop terminates after one hop per node. A `FILE` duplicate still has
its bytes on the wire, so they are read and discarded to keep the stream in sync.

### Heartbeat

- `PING` every 15 s per peer; any inbound frame refreshes `LastSeen`.
- The maintenance loop closes a peer after 45 s of silence.
- `NetworkStream.ReadAsync` on .NET Framework cannot be cancelled; closing the socket
  is what unblocks the read loop, which is why `ClosePeer` cancels the CTS and disposes
  the stream/client.

### Multi-peer safety

- `ConcurrentDictionary<string, PeerSession>` keyed by normalized MAC.
- One `SemaphoreSlim(1,1)` per peer. Text sends take it for a frame; file sends hold it
  for the header **and** every body chunk, so bytes can never interleave.
- A new connection from an already-connected MAC replaces the old session; the old one
  is closed without touching other peers.

## 6. File-transfer guarantees

- Maximum **10 MB**, checked on the sender and again on the receiver *before* any buffer
  allocation or disk write.
- 32 KB chunks; the sender holds the peer write lock for the whole transfer.
- Filename is reduced with `Path.GetFileName`, invalid/control characters are replaced,
  reserved DOS names are prefixed, and length is capped.
- Collisions become `name (1).ext`, `name (2).ext`, … using `FileMode.CreateNew`, so two
  simultaneous receives cannot overwrite each other.
- Any failure, cancellation or disconnect deletes the partial file in `finally`.
- Public files are sent to peers **sequentially**; transfers report aggregate progress.

## 7. Defaults (change in `Core/AppSettings.cs` and `Core/BtTransport.cs`)

| Setting | Value |
|---|---|
| RFCOMM channels | 15, 16, 17, 18, 19 (first free on listen; all tried on connect) |
| Max peers | 8 |
| Max file | 10 MB |
| Chunk | 32 KB |
| Ping / timeout | 15 s / 45 s |
| Connect timeout | 20 s |
| Dedup | 1000 ids, 10 min |

## 8. Troubleshooting

- **"Bluetooth not detected"** — turn Bluetooth on, then click **Listen** or **Scan**
  again; the buttons stay enabled on purpose. Check Device Manager for the adapter.
- **"Could not open an RFCOMM listener on channels 15, 16 …"** — every candidate channel
  is busy or the radio is off. Close other RFCOMM apps, or edit
  `BtTransport.ChannelCandidates`.
- **"No chat host answered on …"** — the other PC did not press **Listen**, is out of
  range, or is not paired. Press **Pair Selected** (or pair in Windows Settings); a
  pairing prompt may be hidden behind the app window.
- **Device list is empty** — Windows shows devices that are paired or previously seen.
  Pair the target in Settings → Bluetooth & devices, then press **Scan Devices** again.
- **"Malformed frame" / connection drops** — the peer sent a corrupt header; only that
  connection is closed.
- **File rejected** — over 10 MB, empty, locked by another program, or the peer exceeded
  the limit. The partial file is deleted automatically.

## 9. Known limitations (by design for v1)

- No application-layer encryption or authentication: security relies on Bluetooth
  pairing. `senderId`/`senderNickname` are advisory.
- Public file relay is flood-based, so a full mesh can carry duplicate file bytes that
  receivers discard (`AppSettings.RelayPublicFiles = false` disables file relay).
- History is in-memory only; closing the app clears it. Received files persist.
- No transfer resume: an interrupted file must be sent again.
- Windows still requires the two radios to be paired. **Pair Selected** removes the trip
  to Settings, but it cannot skip pairing itself.
- Fixed RFCOMM channels replace SDP, so both sides must run this app (not another
  Bluetooth terminal that looks up a service UUID).
- One adapter cannot connect to itself, so test with two machines. For a single-PC
  walkthrough use **Add Demo Peer** (no Bluetooth required).

## 10. Download and license

The ready-to-run package (`BluetoothChat-1.3-win.zip`) is attached to the
[Releases](../../releases) page. Both PCs must run the same version.

This project is released under the [MIT License](LICENSE).
