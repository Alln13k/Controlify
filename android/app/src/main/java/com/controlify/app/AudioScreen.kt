package com.controlify.app

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp

@Composable
fun AudioScreen(client: ControlifyClient) {
    val state = client.state
    Text("Audio", fontSize = 28.sp, color = Color(0xFFE8EBF0), fontWeight = FontWeight.Light)
    Text("Les changements sont synchronisés avec Windows.", color = Color(0xFF858F9D))
    Spacer(Modifier.height(18.dp))
    if (!state.audioAvailable) Text("Ce PC ne propose pas encore le module audio. Mettez l’agent à jour.")
    else {
        val audio = state.audio
        if (audio == null) Text("Chargement du mixeur…")
        else {
            audio.master?.let { AudioChannelCard("Sortie · ${it.name}", it, { v -> client.setAudio("master", it, volume = v) }, { m -> client.setAudio("master", it, mute = m) }) }
                ?: Text("Sortie audio indisponible")
            Spacer(Modifier.height(12.dp))
            audio.microphone?.let { AudioChannelCard("Microphone · ${it.name}", it, { v -> client.setAudio("microphone", it, volume = v) }, { m -> client.setAudio("microphone", it, mute = m) }) }
                ?: Text("Microphone indisponible")
            Spacer(Modifier.height(20.dp))
            Text("APPLICATIONS", color = Color(0xFF858F9D), letterSpacing = 2.sp, fontSize = 12.sp)
            if (audio.sessions.isEmpty()) Text("Aucune session audio disponible", color = Color(0xFF858F9D))
            audio.sessions.forEach { channel ->
                key(channel.id) {
                    Spacer(Modifier.height(10.dp))
                    AudioChannelCard(channel.name, channel, { v -> client.setAudio("session", channel, volume = v) }, { m -> client.setAudio("session", channel, mute = m) })
                }
            }
        }
        state.error?.let { Text(it, color = Color(0xFFFFB4AB)) }
    }
}

@Composable
private fun AudioChannelCard(title: String, channel: AudioChannel, setVolume: (Float) -> Unit, setMute: (Boolean) -> Unit) {
    var volume by remember(channel.id) { mutableFloatStateOf(channel.volume) }
    var dragging by remember(channel.id) { mutableStateOf(false) }
    LaunchedEffect(channel.volume, dragging) { if (!dragging) volume = channel.volume }
    Surface(shape = RoundedCornerShape(24.dp), color = Color(0xB3151A20), modifier = Modifier.fillMaxWidth()) {
        Column(Modifier.padding(20.dp)) {
            Row(Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                Text(title, modifier = Modifier.weight(1f), color = Color(0xFFE8EBF0))
                Text("${(volume * 100).toInt()} %", color = Color(0xFFB4C7F9))
            }
            Slider(value = volume, onValueChange = { dragging = true; volume = it }, onValueChangeFinished = { setVolume(volume); dragging = false })
            TextButton(onClick = { setMute(!channel.mute) }) { Text(if (channel.mute) "Réactiver le son" else "Couper le son") }
        }
    }
}
