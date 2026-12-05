package com.controlify.app

import android.annotation.SuppressLint
import android.app.AlertDialog
import android.os.Handler
import android.os.Looper
import android.webkit.*
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.viewinterop.AndroidView
import androidx.webkit.WebViewAssetLoader
import com.journeyapps.barcodescanner.ScanContract
import com.journeyapps.barcodescanner.ScanOptions
import org.json.JSONArray
import org.json.JSONObject

/** Local-only Worket frontend; the pinned WebSocket/Keystore implementation stays native. */
@SuppressLint("SetJavaScriptEnabled")
@Composable
fun WebInterface(client: ControlifyClient) {
    val context = LocalContext.current
    val main = remember { Handler(Looper.getMainLooper()) }
    var web by remember { mutableStateOf<WebView?>(null) }
    var ready by remember { mutableStateOf(false) }
    var bridgeError by remember { mutableStateOf<String?>(null) }
    val computers = remember { mutableStateListOf<Pairing>() }
    val discovery = remember { Discovery(context, { pc -> if (computers.none { it.agentId == pc.agentId }) computers.add(pc) }, { bridgeError = it }) }
    val scanner = rememberLauncherForActivityResult(ScanContract()) { result -> result.contents?.let(client::pair) }
    val state = client.state
    val resources = client.resources
    fun channel(c: AudioChannel?) = c?.let { JSONObject().put("id", it.id).put("name", it.name).put("volume", it.volume.toDouble()).put("mute", it.mute) }
    LaunchedEffect(state, resources, ready, computers.toList(), bridgeError) {
        if (ready) {
            val data = JSONObject().put("platform", "android").put("connected", state.connected).put("name", state.name).put("status", state.status).put("version", BuildConfig.VERSION_NAME)
                .put("cpu", state.cpu ?: JSONObject.NULL).put("used", state.used ?: JSONObject.NULL).put("total", state.total ?: JSONObject.NULL)
                .put("os", state.os ?: JSONObject.NULL).put("error", state.error ?: bridgeError ?: JSONObject.NULL)
            state.audio?.let { data.put("audio", JSONObject().put("master", channel(it.master) ?: JSONObject.NULL).put("microphone", channel(it.microphone) ?: JSONObject.NULL).put("sessions", JSONArray(it.sessions.map { c -> channel(c) }))) }
            resources?.let { data.put("resources", JSONObject(it)) }
            data.put("computers", JSONArray(computers.map { pc -> JSONObject().put("agentId", pc.agentId).put("name", pc.name).put("hosts", JSONArray(pc.hosts)).put("port", pc.port).put("fingerprint", pc.fingerprint) }))
            web?.evaluateJavascript("window.controlifyReceive?.($data);", null)
        }
    }
    DisposableEffect(Unit) { onDispose { discovery.stop(); web?.removeJavascriptInterface("ControlifyNative"); web?.destroy(); web = null } }
    AndroidView(modifier = Modifier.fillMaxSize(), factory = {
        WebView(context).apply {
            web = this
            settings.javaScriptEnabled = true; settings.domStorageEnabled = true
            settings.allowFileAccess = false; settings.allowContentAccess = false
            settings.mixedContentMode = WebSettings.MIXED_CONTENT_NEVER_ALLOW
            val assets = WebViewAssetLoader.Builder().addPathHandler("/", WebViewAssetLoader.AssetsPathHandler(context)).build()
            webViewClient = object : WebViewClient() {
                override fun shouldInterceptRequest(view: WebView, request: WebResourceRequest) = assets.shouldInterceptRequest(request.url)
                override fun shouldOverrideUrlLoading(view: WebView, request: WebResourceRequest) = request.url.scheme != "https" || request.url.host != "appassets.androidplatform.net"
                override fun onPageFinished(view: WebView, url: String) { ready = true }
            }
            webChromeClient = object : WebChromeClient() {
                override fun onJsConfirm(view: WebView, url: String, message: String, result: JsResult): Boolean {
                    AlertDialog.Builder(context).setMessage(message).setPositiveButton("Confirmer") { _, _ -> result.confirm() }.setNegativeButton("Annuler") { _, _ -> result.cancel() }.setOnCancelListener { result.cancel() }.show()
                    return true
                }
            }
            addJavascriptInterface(object {
                @JavascriptInterface fun postMessage(raw: String) {
                    main.post {
                        try {
                            val message = JSONObject(raw); val p = message.optJSONObject("payload") ?: JSONObject()
                            bridgeError = null
                            when (message.getString("action")) {
                                "ready" -> ready = true
                                "scan" -> scanner.launch(ScanOptions().setDesiredBarcodeFormats(ScanOptions.QR_CODE).setPrompt("Scannez le code affiché sur votre PC").setBeepEnabled(false).setOrientationLocked(false))
                                "pairUri" -> client.pair(p.getString("uri"))
                                "discover" -> { computers.clear(); discovery.stop(); discovery.start() }
                                "pairManual" -> { val pc = computers.firstOrNull { it.agentId == p.getString("id") } ?: error("PC introuvable. Relancez la recherche."); discovery.stop(); client.pairManual(pc, p.getString("code")) }
                                "forget" -> client.forget()
                                "audio" -> {
                                    val target = p.getString("target")
                                    val c = when (target) { "master" -> client.state.audio?.master; "microphone" -> client.state.audio?.microphone; "session" -> client.state.audio?.sessions?.firstOrNull { it.id == p.optString("sessionId") }; else -> null } ?: error("Périphérique ou session indisponible")
                                    val volume = if (p.has("volume")) p.getDouble("volume").toFloat().also { require(it.isFinite() && it in 0f..1f) } else null
                                    val mute = if (p.has("mute")) p.getBoolean("mute") else null
                                    client.setAudio(target, c, volume, mute)
                                }
                            }
                        } catch (e: Exception) { bridgeError = e.message ?: "Commande invalide" }
                    }
                }
            }, "ControlifyNative")
            loadUrl("https://appassets.androidplatform.net/index.html")
        }
    })
}
