package com.controlify.app

import android.content.Context
import android.os.Build
import android.os.Handler
import android.os.Looper
import android.security.keystore.KeyGenParameterSpec
import android.security.keystore.KeyProperties
import android.util.Base64
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import okhttp3.OkHttpClient
import okhttp3.Request
import okhttp3.WebSocket
import okhttp3.WebSocketListener
import org.json.JSONObject
import java.security.KeyPairGenerator
import java.security.KeyStore
import java.security.MessageDigest
import java.security.Signature
import java.security.cert.X509Certificate
import java.security.spec.ECGenParameterSpec
import java.util.UUID
import java.util.concurrent.TimeUnit
import javax.net.ssl.SSLContext
import javax.net.ssl.X509TrustManager

data class AudioChannel(val id: String, val name: String, val volume: Float, val mute: Boolean)
data class AudioState(val master: AudioChannel?, val microphone: AudioChannel?, val sessions: List<AudioChannel>)
data class ClientState(val status: String = "Prêt à associer", val connected: Boolean = false, val name: String = "", val cpu: Double? = null, val used: Long? = null, val total: Long? = null, val error: String? = null, val audioAvailable: Boolean = false, val audio: AudioState? = null, val os: String? = null, val cpuName: String? = null, val cores: Int? = null, val uptime: Long? = null, val cpuHistory: List<Double?> = emptyList())

/** Foreground connection. Pairing secrets are never persisted; the private key stays in Android Keystore. */
class ControlifyClient(context: Context) {
    private val prefs = context.getSharedPreferences("connection", Context.MODE_PRIVATE)
    private val handler = Handler(Looper.getMainLooper())
    private val keyStore = KeyStore.getInstance("AndroidKeyStore").apply { load(null) }
    private val alias = "controlify-device-v1"
    private val deviceId = prefs.getString("deviceId", null) ?: UUID.randomUUID().toString().also { prefs.edit().putString("deviceId", it).apply() }
    private var socket: WebSocket? = null
    private var transport: OkHttpClient? = null
    private var generation = 0
    private var hostIndex = 0
    private var commandId = 0L
    var resources by mutableStateOf<String?>(null)
        private set
    var state by mutableStateOf(ClientState())
        private set

    private fun key(): KeyStore.PrivateKeyEntry {
        if (!keyStore.containsAlias(alias)) {
            KeyPairGenerator.getInstance(KeyProperties.KEY_ALGORITHM_EC, "AndroidKeyStore").apply {
                initialize(KeyGenParameterSpec.Builder(alias, KeyProperties.PURPOSE_SIGN or KeyProperties.PURPOSE_VERIFY)
                    .setAlgorithmParameterSpec(ECGenParameterSpec("secp256r1"))
                    .setDigests(KeyProperties.DIGEST_SHA256).build())
                generateKeyPair()
            }
        }
        return keyStore.getEntry(alias, null) as KeyStore.PrivateKeyEntry
    }
    private fun encode(bytes: ByteArray) = Base64.encodeToString(bytes, Base64.URL_SAFE or Base64.NO_PADDING or Base64.NO_WRAP)
    private fun sign(payload: String): String = encode(Signature.getInstance("SHA256withECDSA").run {
        initSign(key().privateKey); update(payload.toByteArray(Charsets.UTF_8)); sign()
    })

    fun pair(raw: String) {
        val pairing = try { Pairing.parse(raw) } catch (e: Exception) { state = state.copy(error = e.message ?: "Code invalide"); return }
        connect(pairing, true)
    }
    fun executeControl(action: String) {
        try {
            check(state.connected) { "Le PC est déconnecté." }
            check(controlsAvailable) { "Cet agent ne propose pas les raccourcis. Installez la nouvelle version Windows." }
            val ws = checkNotNull(socket) { "Connexion indisponible." }
            controlFeedback = "Commande envoyée…"
            send(ws, "control-${++commandId}", "controls.execute", JSONObject().put("action", action))
        }
        catch (e: Exception) { state = state.copy(error = e.message) }
    }
    var controlFeedback by mutableStateOf<String?>(null)
        private set
    var controlsAvailable by mutableStateOf(false)
        private set
    fun setAudio(target: String, channel: AudioChannel, volume: Float? = null, mute: Boolean? = null) {
        if (!state.connected || !state.audioAvailable) return
        val params = JSONObject().put("target", target)
        if (target == "session") params.put("sessionId", channel.id)
        volume?.let { params.put("volume", it.toDouble()) }
        mute?.let { params.put("mute", it) }
        try { socket?.let { send(it, "command-${++commandId}", "audio.set", params) } }
        catch (_: Exception) { state = state.copy(error = "Commande audio non envoyée") }
    }

    private fun parseAudio(data: JSONObject): AudioState {
        fun channel(value: JSONObject?, id: String): AudioChannel? {
            value ?: return null
            val volume = (value.opt("volume") as? Number)?.toFloat() ?: return null
            if (!volume.isFinite() || volume !in 0f..1f || value.opt("mute") !is Boolean) return null
            return AudioChannel(value.optString("id", id), value.optString("name", "Audio"), volume, value.getBoolean("mute"))
        }
        val sessions = data.optJSONArray("sessions")
        return AudioState(channel(data.optJSONObject("master"), "master"), channel(data.optJSONObject("microphone"), "microphone"),
            (0 until (sessions?.length() ?: 0)).mapNotNull { channel(sessions?.optJSONObject(it), "") })
    }
    fun pairManual(pairing: Pairing, code: String) {
        val normalized = code.filterNot { it == ' ' || it == '-' }
        if (!normalized.matches(Regex("[0-9]{6}"))) { state = state.copy(error = "Saisissez les six chiffres affichés sur le PC."); return }
        connect(pairing.copy(token = normalized), true)
    }
    fun reconnectSaved() {
        val raw = prefs.getString("agent", null) ?: return
        try {
            val data = JSONObject(raw)
            val hosts = data.getJSONArray("hosts")
            connect(Pairing(data.getString("id"), data.getString("name"), (0 until hosts.length()).map { hosts.getString(it) }, data.getInt("port"), data.getString("fp"), ""), false)
        } catch (_: Exception) { state = ClientState(error = "Appairage enregistré invalide") }
    }
    fun forget() {
        resources = null
        generation++
        socket?.cancel(); socket = null
        transport?.dispatcher?.executorService?.shutdown(); transport = null
        prefs.edit().remove("agent").apply()
        state = ClientState()
    }
    fun stop() { generation++; socket?.cancel(); socket = null; transport?.dispatcher?.executorService?.shutdown(); transport = null }

    private fun connect(pairing: Pairing, initial: Boolean) {
        resources = null
        generation++
        socket?.cancel()
        transport?.dispatcher?.executorService?.shutdown()
        hostIndex = 0
        open(pairing, initial, generation)
    }
    private fun open(pairing: Pairing, initial: Boolean, current: Int) {
        if (current != generation) return
        state = ClientState(status = if (initial) "Association en cours…" else "Connexion en cours…", name = pairing.name)
        val expected = pairing.fingerprint.chunked(2).map { it.toInt(16).toByte() }.toByteArray()
        val trust = object : X509TrustManager {
            override fun getAcceptedIssuers(): Array<X509Certificate> = emptyArray()
            override fun checkClientTrusted(chain: Array<out X509Certificate>?, authType: String?) = throw java.security.cert.CertificateException("Client certificate not supported")
            override fun checkServerTrusted(chain: Array<out X509Certificate>?, authType: String?) {
                if (chain.isNullOrEmpty() || !MessageDigest.isEqual(expected, MessageDigest.getInstance("SHA-256").digest(chain[0].encoded)))
                    throw java.security.cert.CertificateException("Empreinte du PC incorrecte")
            }
        }
        val ssl = SSLContext.getInstance("TLS").apply { init(null, arrayOf(trust), null) }
        val client = OkHttpClient.Builder().sslSocketFactory(ssl.socketFactory, trust)
            .hostnameVerifier { _, _ -> true } // Identity is the full pinned certificate hash, not the LAN hostname.
            .pingInterval(15, TimeUnit.SECONDS).connectTimeout(8, TimeUnit.SECONDS).build()
        transport?.dispatcher?.executorService?.shutdown()
        transport = client
        val host = pairing.hosts[hostIndex % pairing.hosts.size]
        val urlHost = if (host.contains(':')) "[$host]" else host
        val request = try { Request.Builder().url("wss://$urlHost:${pairing.port}/ws").build() } catch (_: IllegalArgumentException) {
            state = state.copy(status = "Connexion impossible", error = "Adresse du PC invalide"); return
        }
        socket = client.newWebSocket(request, object : WebSocketListener() {
            private var authenticated = false
            override fun onMessage(webSocket: WebSocket, text: String) {
                try {
                    val msg = JSONObject(text)
                    when (msg.optString("t")) {
                        "hello" -> {
                            require(msg.getInt("v") == 1 && msg.getJSONObject("agent").getString("id") == pairing.agentId) { "Identité du PC incorrecte" }
                            val nonce = msg.getString("nonce")
                            val params = JSONObject().put("deviceId", deviceId)
                            if (initial) {
                                params.put("secret", pairing.token).put("deviceName", Build.MODEL.take(64).ifBlank { "Android" })
                                    .put("platform", "android").put("publicKey", encode(key().certificate.publicKey.encoded))
                                    .put("sig", sign(SignedPayloads.pair(nonce, pairing.agentId, deviceId, pairing.fingerprint, pairing.token)))
                            } else params.put("sig", sign(SignedPayloads.auth(nonce, pairing.agentId, deviceId, pairing.fingerprint)))
                            send(webSocket, "auth", if (initial) "pair.complete" else "auth.device", params)
                        }
                        "res" -> if (msg.optString("id") == "auth") {
                            if (!msg.optBoolean("ok")) throw IllegalStateException(msg.optJSONObject("e")?.optString("msg") ?: "Authentification refusée")
                            authenticated = true
                            if (initial) {
                                val hosts = org.json.JSONArray(pairing.hosts)
                                prefs.edit().putString("agent", JSONObject().put("id", pairing.agentId).put("name", pairing.name).put("hosts", hosts).put("port", pairing.port).put("fp", pairing.fingerprint).toString()).apply()
                            }
                            send(webSocket, "metrics", "sub", JSONObject().put("topic", "system.metrics").put("intervalMs", 1000))
                            val modules = msg.getJSONObject("r").getJSONObject("capabilities").getJSONArray("modules")
                            val hasAudio = (0 until modules.length()).any { modules.getJSONObject(it).optString("id") == "audio" }
                            val hasControls = (0 until modules.length()).any { modules.getJSONObject(it).optString("id") == "controls" }
                            post(current) { controlsAvailable = hasControls }
                            post(current) { state = ClientState(status = "Connecté", connected = true, name = pairing.name, audioAvailable = hasAudio) }
                            send(webSocket, "info", "system.info", JSONObject())
                            if (hasAudio) send(webSocket, "audio-sub", "sub", JSONObject().put("topic", "audio.state"))
                            val hasResources = (0 until modules.length()).any { i ->
                                val topics = modules.getJSONObject(i).optJSONArray("topics")
                                (0 until (topics?.length() ?: 0)).any { topics?.optString(it) == "system.resources" }
                            }
                            if (hasResources) send(webSocket, "resources-sub", "sub", JSONObject().put("topic", "system.resources"))
                        } else if (msg.optString("id") == "metrics" && !msg.optBoolean("ok")) {
                            post(current) { state = state.copy(error = "Métriques indisponibles sur ce PC") }
                        } else if (msg.optString("id") == "info" && msg.optBoolean("ok")) {
                            val info = msg.getJSONObject("r")
                            post(current) { state = state.copy(os = info.optString("os"), cpuName = if (info.isNull("cpuName")) null else info.optString("cpuName"), cores = info.optInt("logicalCores"), uptime = info.optLong("uptimeSeconds")) }
                        } else if (msg.optString("id").startsWith("control-")) {
                            post(current) {
                                controlFeedback = if (msg.optBoolean("ok")) "Commande acceptée par Windows" else "Commande refusée"
                                state = state.copy(error = if (msg.optBoolean("ok")) null else msg.optJSONObject("e")?.optString("msg") ?: "Commande refusée")
                            }
                        } else if (msg.optString("id").startsWith("command-") || msg.optString("id") == "audio-sub") {
                            if (!msg.optBoolean("ok")) post(current) { state = state.copy(error = msg.optJSONObject("e")?.optString("msg") ?: "Commande refusée") }
                            else if (msg.optString("id").startsWith("command-")) {
                                val audio = parseAudio(msg.getJSONObject("r"))
                                post(current) { state = state.copy(audio = audio, error = null) }
                            }
                        }
                        "evt" -> if (authenticated && msg.optString("topic") == "system.metrics") {
                            val data = msg.getJSONObject("d"); val memory = data.optJSONObject("memory")
                            val cpu = (data.opt("cpuPercent") as? Number)?.toDouble()?.takeIf { it.isFinite() && it in 0.0..100.0 }
                            val used = (memory?.opt("usedBytes") as? Number)?.toLong()?.takeIf { it >= 0 }
                            val total = (memory?.opt("totalBytes") as? Number)?.toLong()?.takeIf { it > 0 }
                            post(current) { state = state.copy(cpu = cpu, used = used, total = total, cpuHistory = (state.cpuHistory + cpu).takeLast(60)) }
                        } else if (authenticated && msg.optString("topic") == "audio.state") {
                            val audio = parseAudio(msg.getJSONObject("d"))
                            post(current) { state = state.copy(audio = audio) }
                        } else if (authenticated && msg.optString("topic") == "system.resources") {
                            val data = msg.getJSONObject("d").toString()
                            post(current) { resources = data }
                        }
                    }
                } catch (e: Exception) {
                    webSocket.cancel()
                    post(current) { generation++; state = ClientState(status = "Connexion refusée", error = e.message ?: "Réponse invalide") }
                }
            }
            override fun onFailure(webSocket: WebSocket, t: Throwable, response: okhttp3.Response?) { retry(t.message ?: "Connexion interrompue") }
            override fun onClosed(webSocket: WebSocket, code: Int, reason: String) {
                if (code == 4403) post(current) { generation++; prefs.edit().remove("agent").apply(); state = ClientState(status = "Appareil révoqué", error = "Associez à nouveau cet appareil.") }
                else retry("Connexion interrompue")
            }
            override fun onClosing(webSocket: WebSocket, code: Int, reason: String) { webSocket.close(code, reason) }
            private fun retry(message: String) = post(current) {
                if (initial && !authenticated) {
                    hostIndex++
                    if (hostIndex >= pairing.hosts.size) { state = ClientState(status = "Association impossible", error = message); return@post }
                    open(pairing, true, current)
                } else {
                    state = ClientState(status = "Reconnexion…", name = pairing.name, error = message)
                    hostIndex++
                    handler.postDelayed({ open(pairing, false, current) }, 3000)
                }
            }
        })
    }
    private fun post(current: Int, action: () -> Unit) { handler.post { if (current == generation) action() } }
    private fun send(ws: WebSocket, id: String, method: String, params: JSONObject) {
        check(ws.send(JSONObject().put("t", "req").put("id", id).put("m", method).put("p", params).toString()))
    }
}
