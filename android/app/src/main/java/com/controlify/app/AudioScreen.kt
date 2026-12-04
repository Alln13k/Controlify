package com.controlify.app

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalConfiguration
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import kotlinx.coroutines.delay

@Composable
fun AudioScreen(client: ControlifyClient) {
    val state = client.state
    PageHeading("Le son, à votre mesure.", "Volumes Windows synchronisés · Une application, un réglage.")
    if (!state.audioAvailable) {
        StudioPanel(Modifier.fillMaxWidth()) { Text("Module audio indisponible sur cet agent."); Text("Installez la même version sur le PC et la tablette.", color = Studio.Muted) }
        return
    }
    val audio = state.audio
    if (audio == null) { LinearProgressIndicator(Modifier.fillMaxWidth()); Text("Chargement du mixeur…"); return }
    StudioPanel(Modifier.fillMaxWidth()) {
        Eyebrow("Sortie principale")
        audio.master?.let { channel ->
            Spacer(Modifier.height(12.dp))
            Text(channel.name, fontSize = 24.sp, fontWeight = FontWeight.Light)
            Spacer(Modifier.height(12.dp))
            ChannelSlider(channel, { client.setAudio("master", channel, volume = it) }, { client.setAudio("master", channel, mute = it) })
        } ?: Text("Aucune sortie audio disponible", color = Studio.Muted)
    }
    Spacer(Modifier.height(14.dp))
    StudioPanel(Modifier.fillMaxWidth()) {
        Eyebrow("Microphone")
        audio.microphone?.let { channel ->
            Text(channel.name, fontSize = 18.sp)
            ChannelSlider(channel, { client.setAudio("microphone", channel, volume = it) }, { client.setAudio("microphone", channel, mute = it) })
        } ?: Text("Aucun microphone disponible", color = Studio.Muted)
    }
    Spacer(Modifier.height(28.dp)); Eyebrow("Sessions d’applications"); Spacer(Modifier.height(14.dp))
    if (audio.sessions.isEmpty()) Text("Les applications apparaîtront ici lorsqu’une session audio sera ouverte.", color = Studio.Muted)
    val columns = if (LocalConfiguration.current.screenWidthDp >= 840) 2 else 1
    audio.sessions.chunked(columns).forEach { row ->
        Row(Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.spacedBy(14.dp)) {
            row.forEach { channel ->
                key(channel.id) {
                    StudioPanel(Modifier.weight(1f)) {
                        Row(verticalAlignment = Alignment.CenterVertically) {
                            Surface(shape = CircleShape, color = Studio.Raised) { Text(channel.name.take(1).uppercase(), modifier = Modifier.padding(12.dp), color = Studio.Accent) }
                            Spacer(Modifier.width(10.dp)); Text(channel.name, modifier = Modifier.weight(1f), maxLines = 2, fontWeight = FontWeight.Medium)
                        }
                        Spacer(Modifier.height(12.dp))
                        ChannelSlider(channel, { client.setAudio("session", channel, volume = it) }, { client.setAudio("session", channel, mute = it) })
                    }
                }
            }
            if (row.size < columns) Spacer(Modifier.weight(1f))
        }
        Spacer(Modifier.height(14.dp))
    }
}

@Composable
fun ChannelSlider(channel: AudioChannel, setVolume: (Float) -> Unit, setMute: (Boolean) -> Unit) {
    var volume by remember(channel.id) { mutableFloatStateOf(channel.volume) }
    var dragging by remember(channel.id) { mutableStateOf(false) }
    var pending by remember(channel.id) { mutableStateOf(false) }
    LaunchedEffect(channel.volume, dragging) { if (!dragging && !pending) volume = channel.volume }
    LaunchedEffect(pending) { if (pending) { delay(1200); pending = false; if (!dragging) volume = channel.volume } }
    Row(verticalAlignment = Alignment.CenterVertically) {
        Text("${(volume * 100).toInt()}", fontSize = 32.sp, fontWeight = FontWeight.Light)
        Text(" %", color = Studio.Muted)
        Spacer(Modifier.weight(1f))
        FilterChip(selected = channel.mute, onClick = { setMute(!channel.mute) }, label = { Text(if (channel.mute) "Réactiver" else "Couper le son") })
    }
    Slider(value = volume, onValueChange = { dragging = true; pending = false; volume = it }, onValueChangeFinished = { setVolume(volume); pending = true; dragging = false }, modifier = Modifier.height(48.dp))
}
