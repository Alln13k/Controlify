package com.controlify.app

import android.content.Context
import android.net.nsd.NsdManager
import android.net.nsd.NsdServiceInfo
import android.net.wifi.WifiManager
import android.os.Handler
import android.os.Looper
import java.util.UUID

class Discovery(context: Context, private val found: (Pairing) -> Unit, private val error: (String) -> Unit) {
    private val nsd = context.getSystemService(Context.NSD_SERVICE) as NsdManager
    private val wifi = context.applicationContext.getSystemService(Context.WIFI_SERVICE) as WifiManager
    private val lock = wifi.createMulticastLock("controlify-discovery")
    private val main = Handler(Looper.getMainLooper())
    private val queue = ArrayDeque<NsdServiceInfo>()
    private var resolving = false
    private var active = false
    private val listener = object : NsdManager.DiscoveryListener {
        override fun onDiscoveryStarted(type: String) {}
        override fun onDiscoveryStopped(type: String) {}
        override fun onStartDiscoveryFailed(type: String, code: Int) { main.post { stop(); error("Recherche impossible ($code)") } }
        override fun onStopDiscoveryFailed(type: String, code: Int) {}
        override fun onServiceLost(service: NsdServiceInfo) {}
        override fun onServiceFound(service: NsdServiceInfo) { main.post { if (active) { queue.add(service); resolveNext() } } }
    }
    fun start() {
        if (active) return
        active = true
        lock.acquire()
        try { nsd.discoverServices("_controlify._tcp.", NsdManager.PROTOCOL_DNS_SD, listener) }
        catch (_: Exception) { stop(); error("Recherche réseau impossible") }
    }
    fun stop() {
        if (!active) return
        active = false
        queue.clear()
        try { nsd.stopServiceDiscovery(listener) } catch (_: IllegalArgumentException) { }
        if (lock.isHeld) lock.release()
    }
    @Suppress("DEPRECATION")
    private fun resolveNext() {
        if (!active || resolving || queue.isEmpty()) return
        resolving = true
        try {
            nsd.resolveService(queue.removeFirst(), object : NsdManager.ResolveListener {
                override fun onResolveFailed(service: NsdServiceInfo, code: Int) { main.post { resolving = false; resolveNext() } }
                override fun onServiceResolved(service: NsdServiceInfo) {
                    main.post {
                        resolving = false
                        if (active) try {
                            val id = UUID.fromString(service.attributes["id"]?.toString(Charsets.UTF_8)).toString()
                            val fp = service.attributes["fp"]?.toString(Charsets.UTF_8).orEmpty()
                            val version = service.attributes["v"]?.toString(Charsets.UTF_8)
                            val host = service.host?.hostAddress.orEmpty()
                            if (version == "1" && fp.matches(Regex("[0-9a-f]{64}")) && host.isNotEmpty() && service.port in 1..65535)
                                found(Pairing(id, service.serviceName, listOf(host), service.port, fp, ""))
                        } catch (_: Exception) { }
                        resolveNext()
                    }
                }
            })
        } catch (_: Exception) { resolving = false; resolveNext() }
    }
}
