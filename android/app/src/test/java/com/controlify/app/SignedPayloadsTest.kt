package com.controlify.app

import org.junit.Assert.assertEquals
import org.junit.Test

class SignedPayloadsTest {
    @Test fun payloadsMatchSharedProtocolVectors() {
        val nonce = "q83vEjRWeJCrze8SNFZ4kKvN7xI0VniQq83vEjRWeJA"
        val agent = "6f1c2a9e-4b7d-4c1e-9a52-1d3b7e8f0a21"
        val device = "a3f0c8f2-1111-4c22-8d33-0123456789ab"
        val fingerprint = "9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08"
        val tail = "$nonce\n$agent\n$device\n$fingerprint"
        assertEquals("controlify-auth-v1\n$tail", SignedPayloads.auth(nonce, agent, device, fingerprint))
        assertEquals("controlify-pair-v1\n$tail\n482913", SignedPayloads.pair(nonce, agent, device, fingerprint, "482913"))
    }
}
