package com.controlify.app

import android.net.Uri
import java.util.UUID

data class Pairing(val agentId: String, val name: String, val hosts: List<String>, val port: Int, val fingerprint: String, val token: String) {
    companion object {
        fun parse(text: String): Pairing {
            val uri = Uri.parse(text.trim())
            require(uri.scheme == "controlify" && uri.host == "pair" && uri.getQueryParameter("v") == "1") { "Code d’appairage invalide" }
            fun value(key: String) = requireNotNull(uri.getQueryParameter(key)) { "Code d’appairage incomplet" }
            val id = UUID.fromString(value("id")).toString()
            val hosts = value("h").split(',').map(String::trim).filter(String::isNotEmpty)
            val port = value("p").toInt()
            val fingerprint = value("fp")
            val token = value("t")
            require(hosts.isNotEmpty() && port in 1..65535 && fingerprint.matches(Regex("[0-9a-f]{64}")) && token.matches(Regex("[A-Za-z0-9_-]{43}"))) { "Code d’appairage invalide" }
            return Pairing(id, uri.getQueryParameter("n") ?: id, hosts, port, fingerprint, token)
        }
    }
}

object SignedPayloads {
    fun auth(nonce: String, agentId: String, deviceId: String, fingerprint: String) =
        listOf("controlify-auth-v1", nonce, agentId, deviceId, fingerprint).joinToString("\n")
    fun pair(nonce: String, agentId: String, deviceId: String, fingerprint: String, secret: String) =
        listOf("controlify-pair-v1", nonce, agentId, deviceId, fingerprint, secret).joinToString("\n")
}
