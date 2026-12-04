package com.controlify.app

import android.os.Bundle
import android.view.WindowManager
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.compose.ui.platform.LocalContext
import androidx.activity.compose.rememberLauncherForActivityResult
import com.journeyapps.barcodescanner.ScanContract
import com.journeyapps.barcodescanner.ScanOptions
import java.util.Locale

private val Ink = Color(0xFFF3F4FA)
private val Muted = Color(0xFFA8B0C7)
private val Accent = Color(0xFFB4C7F9)

class MainActivity : ComponentActivity() {
    private lateinit var client: ControlifyClient
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        window.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
        @Suppress("DEPRECATION")
        window.decorView.systemUiVisibility = (android.view.View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY or android.view.View.SYSTEM_UI_FLAG_HIDE_NAVIGATION or android.view.View.SYSTEM_UI_FLAG_FULLSCREEN)
        client = ControlifyClient(applicationContext)
        client.reconnectSaved()
        setContent { ControlifyScreen(client) }
    }
    override fun onDestroy() { client.stop(); super.onDestroy() }
}

@Composable
private fun ControlifyScreen(client: ControlifyClient) {
    val state = client.state
    var page by remember { mutableStateOf("Accueil") }
    var code by remember { mutableStateOf("") }
    var manualCode by remember { mutableStateOf("") }
    var selected by remember { mutableStateOf<Pairing?>(null) }
    var confirmed by remember { mutableStateOf(false) }
    var discoveryMessage by remember { mutableStateOf("") }
    val context = LocalContext.current
    val computers = remember { mutableStateListOf<Pairing>() }
    val discovery = remember { Discovery(context, { device -> if (computers.none { it.agentId == device.agentId }) computers.add(device) }, { discoveryMessage = it }) }
    DisposableEffect(discovery) { onDispose { discovery.stop() } }
    val scanner = rememberLauncherForActivityResult(ScanContract()) { result -> result.contents?.let(client::pair) }
    MaterialTheme(colorScheme = darkColorScheme(primary = Accent, surface = Color(0xFF202839))) {
        Box(Modifier.fillMaxSize().background(Brush.linearGradient(listOf(Color(0xFF111723), Color(0xFF192337), Color(0xFF111622))))) {
            Row(Modifier.fillMaxSize().padding(horizontal = 38.dp, vertical = 24.dp), horizontalArrangement = Arrangement.spacedBy(30.dp)) {
                Column(Modifier.width(210.dp).fillMaxHeight(), verticalArrangement = Arrangement.SpaceBetween) {
                    Column {
                        Text("CONTROLIFY", color = Ink, fontSize = 18.sp, fontWeight = FontWeight.SemiBold, letterSpacing = 3.sp)
                        Spacer(Modifier.height(48.dp))
                        Text("Votre espace\nde contrôle", color = Ink, fontSize = 30.sp, lineHeight = 35.sp, fontWeight = FontWeight.Light)
                        Spacer(Modifier.height(16.dp))
                        Text("Connecté à votre PC,\nen toute simplicité.", color = Muted, lineHeight = 22.sp)
                        if (state.connected) {
                            Spacer(Modifier.height(24.dp))
                            listOf("Accueil", "Audio", "Monitoring PC", "Paramètres").forEach { label ->
                                TextButton(onClick = { page = label }, modifier = Modifier.fillMaxWidth()) {
                                    Text(label, color = if (page == label) Ink else Muted, fontWeight = if (page == label) FontWeight.Bold else FontWeight.Normal)
                                }
                            }
                        }
                    }
                    Text("RÉSEAU LOCAL  ·  PRIVÉ", color = Muted, fontSize = 10.sp, letterSpacing = 1.sp)
                }
                Column(Modifier.weight(1f).fillMaxHeight().verticalScroll(rememberScrollState()), verticalArrangement = Arrangement.Center) {
                    Text(if (state.connected) state.name else "Bienvenue", color = Ink, fontSize = 30.sp, fontWeight = FontWeight.Medium)
                    Spacer(Modifier.height(5.dp))
                    Text(state.status, color = if (state.connected) Accent else Muted)
                    Spacer(Modifier.height(22.dp))
                    if (state.connected) {
                        if (page == "Audio") {
                            AudioScreen(client)
                        } else if (page == "Paramètres") {
                            Text("Connexion locale chiffrée", color = Ink, fontSize = 22.sp)
                            Text("La dissociation efface la connexion de cette tablette. Révoquez son autorisation dans le client PC si nécessaire.", color = Muted)
                            TextButton(onClick = client::forget) { Text("Dissocier cette tablette") }
                        } else {
                        Text(page, color = Muted, fontSize = 14.sp)
                        Spacer(Modifier.height(12.dp))
                        Row(horizontalArrangement = Arrangement.spacedBy(16.dp), modifier = Modifier.fillMaxWidth()) {
                            MetricCard("PROCESSEUR", state.cpu?.let { String.format(Locale.getDefault(), "%.1f %%", it) } ?: "Indisponible", "Utilisation actuelle", Modifier.weight(1f))
                            val memory = if (state.used != null && state.total != null && state.total > 0) String.format(Locale.getDefault(), "%.1f / %.1f Go", state.used / 1073741824.0, state.total / 1073741824.0) else "Indisponible"
                            MetricCard("MÉMOIRE", memory, "Mémoire physique", Modifier.weight(1f))
                        }
                        Spacer(Modifier.height(18.dp))
                        if (page == "Monitoring PC") { CpuHistory(state.cpuHistory); ResourceScreen(client.resources) }
                        Text(state.cpuName ?: "Processeur : indisponible", color = Ink)
                        Text("${state.cores ?: "—"} cœurs logiques · ${state.os ?: "Système indisponible"}", color = Muted)
                        state.uptime?.let { Text("Temps de fonctionnement à la connexion : ${it / 3600} h ${(it % 3600) / 60} min", color = Muted) }
                        if (page == "Accueil" && state.audioAvailable) TextButton(onClick = { page = "Audio" }) { Text("Ouvrir le mixeur audio") }
                        state.error?.let { Text(it, color = Color(0xFFFFB4AB)) }
                        }
                    } else {
                        Surface(shape = RoundedCornerShape(24.dp), color = Color(0xA72A354A), modifier = Modifier.fillMaxWidth()) {
                            Column(Modifier.padding(24.dp)) {
                                Text("Associer votre PC", color = Ink, fontSize = 20.sp, fontWeight = FontWeight.Medium)
                                Spacer(Modifier.height(8.dp))
                                Text("Sur le PC, ouvrez Controlify puis affichez le QR code d’association.", color = Muted)
                                Spacer(Modifier.height(16.dp))
                                Row(horizontalArrangement = Arrangement.spacedBy(12.dp), verticalAlignment = Alignment.CenterVertically) {
                                    Button(onClick = { scanner.launch(ScanOptions().setDesiredBarcodeFormats(ScanOptions.QR_CODE).setPrompt("Scannez le code affiché sur votre PC").setBeepEnabled(false).setOrientationLocked(false)) }) { Text("Scanner le QR code") }
                                    Text("ou coller le lien complet", color = Muted)
                                }
                                Spacer(Modifier.height(12.dp))
                                OutlinedTextField(value = code, onValueChange = { code = it }, label = { Text("Lien d’association (pas le code à 6 chiffres)") }, singleLine = true, modifier = Modifier.fillMaxWidth())
                                TextButton(onClick = { client.pair(code) }, enabled = code.isNotBlank()) { Text("Associer") }
                                HorizontalDivider()
                                Spacer(Modifier.height(12.dp))
                                Text("Association avec le code à six chiffres", color = Ink, fontWeight = FontWeight.Medium)
                                TextButton(onClick = { computers.clear(); selected = null; confirmed = false; discoveryMessage = "Recherche des PC sur le réseau…"; discovery.stop(); discovery.start() }) { Text("Rechercher les PC") }
                                if (computers.isEmpty()) Text(discoveryMessage, color = Muted)
                                computers.forEach { pc ->
                                    TextButton(onClick = { selected = pc; confirmed = false; discovery.stop() }) { Text(pc.name) }
                                }
                                selected?.let { pc ->
                                    val short = pc.fingerprint.take(12).uppercase().chunked(4).joinToString("-")
                                    Text("Empreinte de ${pc.name} : $short", color = Ink)
                                    Row(verticalAlignment = Alignment.CenterVertically) {
                                        Checkbox(checked = confirmed, onCheckedChange = { confirmed = it })
                                        Text("Elle correspond à celle affichée sur le PC", color = Muted)
                                    }
                                    OutlinedTextField(value = manualCode, onValueChange = { manualCode = it.take(8) }, label = { Text("Code à six chiffres") }, singleLine = true)
                                    TextButton(onClick = { client.pairManual(pc, manualCode) }, enabled = confirmed) { Text("Associer avec le code") }
                                }
                                state.error?.let { Text(it, color = Color(0xFFFFB4AB)) }
                            }
                        }
                    }
                }
            }
        }
    }
}

@Composable
private fun MetricCard(title: String, value: String, subtitle: String, modifier: Modifier = Modifier) {
    Surface(modifier = modifier.height(170.dp), shape = RoundedCornerShape(24.dp), color = Color(0xA72A354A)) {
        Column(Modifier.padding(22.dp), verticalArrangement = Arrangement.SpaceBetween) {
            Text(title, color = Muted, fontSize = 11.sp, letterSpacing = 1.5.sp)
            Text(value, color = Ink, fontSize = 25.sp, fontWeight = FontWeight.Light)
            Text(subtitle, color = Muted, fontSize = 12.sp)
        }
    }
}
