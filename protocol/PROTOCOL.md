# Controlify Protocol — v1

Single source of truth for the wire contract between the Windows agent and
Android clients. Both sides test against `fixtures/`.

## Transport

- `wss://<host>:<port>/ws`, default port **47821**.
- TLS 1.2+. The agent presents a **self-signed ECDSA P-256 certificate**
  generated on first start. Clients never use system trust: they accept the
  server only if `SHA-256(cert DER)` equals the **pinned fingerprint**
  (64 lowercase hex chars) obtained during pairing. Host name is not checked.
- Frames: UTF-8 JSON text, one envelope per frame, max 1 MiB.
- Keep-alive: WebSocket ping every 15 s (both sides).

## Envelopes

| `t`     | Direction       | Shape |
|---------|-----------------|-------|
| `hello` | agent → client  | `{"t":"hello","v":1,"agent":AgentInfo,"nonce":B64U}` — first frame |
| `req`   | client → agent  | `{"t":"req","id":S,"m":Method,"p":{…}}` |
| `res`   | agent → client  | `{"t":"res","id":S,"ok":true,"r":{…}}` / `{"t":"res","id":S,"ok":false,"e":{"code":S,"msg":S}}` |
| `evt`   | agent → client  | `{"t":"evt","topic":S,"seq":N,"d":{…}}` |

`AgentInfo = {"id":S,"name":S,"version":S,"os":S}`. `id` is a stable UUID.
`B64U` = base64url without padding. Unknown fields must be ignored.

## Session lifecycle

1. Client connects (pinned TLS), receives `hello`.
2. Client must authenticate within **15 s** using `auth.device` (known device)
   or `pair.complete` (new device), else the agent closes with **4401**.
3. Before authentication only `agent.ping`, `auth.device` and `pair.complete`
   are accepted; anything else returns `unauthorized`.
4. A device connecting again replaces its previous session (old one closed **4409**).

### Signatures

Devices own an ECDSA P-256 key (Android Keystore). Signatures are
`SHA256withECDSA`, DER encoded, sent as B64U. The signed payload is the UTF-8
string (lines joined by `\n`, no trailing newline):

```
auth.device   : controlify-auth-v1 | nonce | agentId | deviceId | fingerprint
pair.complete : controlify-pair-v1 | nonce | agentId | deviceId | fingerprint | secret
```

`fingerprint` is the agent certificate fingerprint as seen by the client: it
binds the signature to the TLS channel.

## Pairing

The agent opens a **pairing window** (tray → "Associer un appareil") for 120 s
that holds two single-use secrets: a 32-byte `token` (QR) and a 6-digit `code`
(manual fallback). 5 failed attempts close the window.

QR payload:

```
controlify://pair?v=1&id=<agentId>&n=<name>&h=<ip1,ip2>&p=<port>&fp=<fingerprint>&t=<token>
```

Manual fallback: the client finds the agent via mDNS, connects, and shows the
**short fingerprint** (`A1B2-C3D4-E5F6`, first 6 bytes, uppercase) which the
user compares with the one displayed on the PC before typing the code.

## Methods

| Method | Auth | Params → Result |
|--------|------|-----------------|
| `agent.ping` | no | `{}` → `{"time":ISO8601}` |
| `pair.complete` | no | `{"secret","deviceId","deviceName","platform","publicKey","sig"}` → `Session` |
| `auth.device` | no | `{"deviceId","sig"}` → `Session` |
| `agent.capabilities` | yes | `{}` → `Capabilities` |
| `sub` | yes | `{"topic","intervalMs"?}` → `{"topic","intervalMs"}` |
| `unsub` | yes | `{"topic"}` → `{}` |
| `system.info` | yes | `{}` → `SystemInfo` |

`publicKey` = B64U of the X.509 SubjectPublicKeyInfo DER.

```
Session      = {"deviceId":S,"deviceName":S,"capabilities":Capabilities}
Capabilities = {"modules":[{"id":S,"version":N,"methods":[S],"topics":[S]}]}
SystemInfo   = {"machineName":S,"os":S,"cpuName":S|null,"logicalCores":N,
                "totalMemoryBytes":N|null,"uptimeSeconds":N}
```

## Topics

Subscriptions are per session. The agent only samples a topic while at least
one session is subscribed; the effective interval is clamped by the topic.
Clients re-subscribe after reconnecting.

| Topic | Interval (min/default) | Payload |
|-------|------------------------|---------|
| `system.metrics` | 500 / 1000 ms | `{"cpuPercent":N|null,"memory":{"usedBytes":N,"totalBytes":N}|null}` |

`null` means **unavailable** — clients display it as such, never as 0.

## Errors

`bad_request`, `unknown_method`, `unauthorized`, `unknown_topic`, `internal`,
`unavailable`, `pairing_closed`, `invalid_secret`, `too_many_attempts`,
`unknown_device`, `invalid_signature`.

## Close codes

`4401` auth timeout / unauthorized · `4403` device revoked ·
`4409` replaced by a newer session · `1001` agent shutting down.

## Discovery (mDNS)

Service `_controlify._tcp`, instance name = PC name, TXT:
`id=<agentId>`, `v=1`, `fp=<fingerprint>`. TXT data is a hint only: trust
always comes from the fingerprint pinned at pairing.

## Audio module (additive, v1)

The optional `audio` capability advertises methods `audio.state` and `audio.set`,
and topic `audio.state` (1000 ms). `audio.state` returns
`{master:Channel|null,microphone:Channel|null,sessions:[Channel]}` where
`Channel = {name,volume:0..1,mute:boolean}`; sessions also have an opaque `id`.
An unavailable endpoint is null. Sessions refer to the current default multimedia output.

`audio.set` accepts `{target:"master"|"microphone"|"session",sessionId?,volume?,mute?}`.
At least one change is required. `sessionId` is required for a session; clients must
use the exact current identifier. Volume is a finite number between 0 and 1 and
mute is a boolean. Invalid inputs return `bad_request`; disappeared devices or
sessions return `unavailable`. Commands require authentication through the existing dispatcher.
The result is the current full audio state. The topic reflects changes made in Windows.

## Resource monitoring (additive)

Authenticated `system.resources` returns `{drives:[{name,totalBytes,availableBytes}],processes:[{id,name,workingSetBytes}]}`.
Topic `system.resources` sends the same data every 5 seconds while subscribed.
Only ready fixed drives are returned; inaccessible entries are omitted. Processes
are the top 12 by resident memory, read-only. CPU per process is not measured.

## Versioning

`v` in `hello` is the protocol major. Additive changes (new methods, topics,
fields) do not bump it; clients rely on `Capabilities` to know what exists.
