package com.controlify.app

import android.os.Bundle
import android.view.WindowManager
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.foundation.*
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import java.util.Locale

class MainActivity : ComponentActivity() {
    private lateinit var client: ControlifyClient
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        window.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
        @Suppress("DEPRECATION")
        window.decorView.systemUiVisibility = android.view.View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY or android.view.View.SYSTEM_UI_FLAG_HIDE_NAVIGATION or android.view.View.SYSTEM_UI_FLAG_FULLSCREEN
        client = ControlifyClient(applicationContext)
        client.reconnectSaved()
        setContent { StudioTheme { ControlifyScreen(client) } }
    }
    override fun onDestroy() { client.stop(); super.onDestroy() }
}

private val pages = listOf("Accueil" to "⌂", "Audio" to "≋", "Stream Deck" to "▦", "Monitoring" to "⌁", "Média" to "▷", "AI Monitor" to "✧", "Nettoyage" to "◫", "Paramètres" to "⚙")

@Composable
private fun ControlifyScreen(client: ControlifyClient) {
    val state = client.state
    var page by remember { mutableStateOf("Accueil") }
    Column(Modifier.fillMaxSize().background(Studio.Background).safeDrawingPadding()) {
        Row(Modifier.fillMaxWidth().height(64.dp).padding(horizontal = 24.dp), verticalAlignment = Alignment.CenterVertically) {
            Text("◈", color = Studio.Accent, fontSize = 26.sp)
            Spacer(Modifier.width(10.dp))
            Text("CONTROLIFY", fontSize = 13.sp, fontWeight = FontWeight.SemiBold, letterSpacing = 2.sp)
            Spacer(Modifier.weight(1f))
            Text(if (state.connected) "●  ${state.name}" else state.status, color = if (state.connected) Studio.Green else Studio.Muted, fontSize = 13.sp)
        }
        HorizontalDivider(color = Studio.Border.copy(alpha = .5f))
        if (!state.connected) {
            PairingScreen(client)
        } else Row(Modifier.fillMaxSize()) {
            Column(Modifier.width(104.dp).fillMaxHeight().verticalScroll(rememberScrollState()).padding(vertical = 14.dp), horizontalAlignment = Alignment.CenterHorizontally) {
                pages.forEach { (name, symbol) ->
                    Surface(shape = RoundedCornerShape(18.dp), color = if (page == name) Studio.Raised else Color.Transparent,
                        modifier = Modifier.padding(vertical = 3.dp).width(92.dp).clickable { page = name }) {
                        Column(Modifier.padding(vertical = 10.dp), horizontalAlignment = Alignment.CenterHorizontally) {
                            Text(symbol, fontSize = 22.sp, color = if (page == name) Studio.Ink else Studio.Muted)
                            Text(name, fontSize = 10.sp, color = if (page == name) Studio.Ink else Studio.Muted)
                        }
                    }
                }
            }
            Column(Modifier.weight(1f).fillMaxHeight().verticalScroll(rememberScrollState()).padding(24.dp)) {
                when (page) {
                    "Accueil" -> HomeScreen(client) { page = "Audio" }
                    "Audio" -> AudioScreen(client)
                    "Monitoring" -> {
                        PageHeading("Au cœur du PC", "Mesures réelles. Un historique qui se construit au fil de la session.")
                        SystemOverview(state)
                        Spacer(Modifier.height(20.dp))
                        StudioPanel(Modifier.fillMaxWidth()) { Eyebrow("Processeur · 60 mesures"); Spacer(Modifier.height(12.dp)); CpuHistory(state.cpuHistory) }
                        Spacer(Modifier.height(16.dp)); ResourceScreen(client.resources)
                    }
                    "Paramètres" -> SettingsScreen(client)
                    else -> {
                        PageHeading(page, "Un espace réservé aux prochaines fonctions de Controlify.")
                        StudioPanel(Modifier.fillMaxWidth()) {
                            Text("Pas encore disponible", fontSize = 22.sp, fontWeight = FontWeight.Light)
                            Spacer(Modifier.height(12.dp))
                            Text("Ce module n’est pas encore implémenté. Les fonctions disponibles sont l’audio et le monitoring du PC.", color = Studio.Muted)
                            Spacer(Modifier.height(16.dp)); TextButton(onClick = { page = "Accueil" }) { Text("Revenir à l’accueil") }
                        }
                    }
                }
                state.error?.let { Spacer(Modifier.height(16.dp)); Text(it, color = MaterialTheme.colorScheme.error) }
            }
        }
    }
}

@Composable
private fun HomeScreen(client: ControlifyClient, openAudio: () -> Unit) {
    val state = client.state
    PageHeading("Votre PC, à portée de main.", "${state.name}  ·  Connexion locale sécurisée")
    SystemOverview(state)
    Spacer(Modifier.height(20.dp))
    StudioPanel(Modifier.fillMaxWidth()) {
        Row(Modifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
            Column(Modifier.weight(1f)) { Eyebrow("Ambiance sonore"); Spacer(Modifier.height(8.dp)); Text("L’essentiel, sans changer d’écran.", fontSize = 18.sp, fontWeight = FontWeight.Light) }
            TextButton(onClick = openAudio) { Text("Mixeur complet  →") }
        }
        val master = state.audio?.master
        if (master != null) { Spacer(Modifier.height(12.dp)); ChannelSlider(master, { client.setAudio("master", master, volume = it) }, { client.setAudio("master", master, mute = it) }) }
        else Text(if (state.audioAvailable) "Sortie audio en attente ou indisponible" else "Module audio indisponible sur cet agent", color = Studio.Muted)
        state.audio?.microphone?.let { mic ->
            TextButton(onClick = { client.setAudio("microphone", mic, mute = !mic.mute) }) { Text(if (mic.mute) "Microphone coupé · Réactiver" else "Microphone actif · Couper") }
        }
    }
    Spacer(Modifier.height(20.dp))
    Text(state.cpuName ?: "Nom du processeur indisponible", color = Studio.Muted, fontSize = 12.sp)
    Text(state.os ?: "Système indisponible", color = Studio.Muted, fontSize = 12.sp)
}

@Composable
private fun SystemOverview(state: ClientState) {
    Row(Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.spacedBy(16.dp)) {
        StudioPanel(Modifier.weight(1.2f)) {
            Eyebrow("Processeur")
            Spacer(Modifier.height(12.dp))
            Text(state.cpu?.let { String.format(Locale.getDefault(), "%.1f", it) } ?: "—", fontSize = 48.sp, fontWeight = FontWeight.Light)
            Text(if (state.cpu != null) "% d’utilisation" else "Indisponible", color = Studio.Muted, fontSize = 12.sp)
            Spacer(Modifier.height(12.dp)); CpuHistory(state.cpuHistory)
        }
        StudioPanel(Modifier.weight(1f)) {
            Eyebrow("Mémoire")
            Spacer(Modifier.height(24.dp))
            val fraction = if (state.used != null && state.total != null && state.total > 0) (state.used.toDouble() / state.total).toFloat().coerceIn(0f, 1f) else null
            Box(Modifier.fillMaxWidth().height(112.dp), contentAlignment = Alignment.Center) {
                CircularProgressIndicator(progress = { fraction ?: 0f }, modifier = Modifier.size(100.dp), strokeWidth = 6.dp, trackColor = Studio.Raised)
                Text(fraction?.let { "${(it * 100).toInt()} %" } ?: "—", fontSize = 24.sp, fontWeight = FontWeight.Light)
            }
            Spacer(Modifier.height(22.dp))
            Text(if (state.used != null && state.total != null) String.format(Locale.getDefault(), "%.1f / %.1f Go", state.used / 1073741824.0, state.total / 1073741824.0) else "Indisponible", fontSize = 15.sp)
            Text("Mémoire physique", fontSize = 12.sp, color = Studio.Muted)
        }
    }
}

@Composable
private fun SettingsScreen(client: ControlifyClient) {
    var confirm by remember { mutableStateOf(false) }
    PageHeading("Votre espace", "Les réglages de cette tablette.")
    StudioPanel(Modifier.fillMaxWidth()) {
        Eyebrow("Connexion")
        Spacer(Modifier.height(12.dp)); Text(client.state.name, fontSize = 24.sp, fontWeight = FontWeight.Light)
        Text("Liaison locale chiffrée · Identité du PC épinglée", color = Studio.Muted)
        Spacer(Modifier.height(20.dp))
        Text("La dissociation efface la connexion de cette tablette. L’autorisation côté PC se révoque depuis la liste des appareils de l’agent.", color = Studio.Muted)
        TextButton(onClick = { confirm = true }) { Text("Dissocier cette tablette", color = MaterialTheme.colorScheme.error) }
    }
    Spacer(Modifier.height(16.dp)); Text("Controlify ${BuildConfig.VERSION_NAME}", color = Studio.Muted)
    if (confirm) AlertDialog(onDismissRequest = { confirm = false }, title = { Text("Dissocier cette tablette ?") }, text = { Text("Vous devrez l’associer à nouveau pour contrôler le PC.") }, confirmButton = { TextButton(onClick = { confirm = false; client.forget() }) { Text("Dissocier") } }, dismissButton = { TextButton(onClick = { confirm = false }) { Text("Annuler") } })
}
