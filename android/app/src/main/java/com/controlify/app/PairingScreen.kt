package com.controlify.app

import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.dp
import com.journeyapps.barcodescanner.ScanContract
import com.journeyapps.barcodescanner.ScanOptions

@Composable
fun PairingScreen(client: ControlifyClient) {
    var code by remember { mutableStateOf("") }
    var manualCode by remember { mutableStateOf("") }
    var selected by remember { mutableStateOf<Pairing?>(null) }
    var confirmed by remember { mutableStateOf(false) }
    var mode by remember { mutableStateOf("QR code") }
    var message by remember { mutableStateOf("Recherchez les PC sur le même réseau Wi-Fi.") }
    val context = LocalContext.current
    val computers = remember { mutableStateListOf<Pairing>() }
    val discovery = remember { Discovery(context, { device -> if (computers.none { it.agentId == device.agentId }) computers.add(device) }, { message = it }) }
    DisposableEffect(discovery) { onDispose { discovery.stop() } }
    val scanner = rememberLauncherForActivityResult(ScanContract()) { result -> result.contents?.let(client::pair) }
    Column(Modifier.fillMaxSize().verticalScroll(rememberScrollState()).padding(horizontal = 40.dp, vertical = 28.dp)) {
        PageHeading("Un lien direct avec votre PC.", "Pas de compte. Pas de cloud. Votre réseau, votre espace.")
        Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
            listOf("QR code", "Code manuel", "Lien").forEach { label -> FilterChip(selected = mode == label, onClick = { mode = label }, label = { Text(label) }) }
        }
        Spacer(Modifier.height(18.dp))
        StudioPanel(Modifier.fillMaxWidth()) {
            when (mode) {
                "QR code" -> {
                    PageHeading("Associer le PC", "Ouvrez la fenêtre d’association de Controlify sur votre ordinateur.")
                    Button(onClick = { scanner.launch(ScanOptions().setDesiredBarcodeFormats(ScanOptions.QR_CODE).setPrompt("Scannez le QR code affiché sur votre PC").setBeepEnabled(false).setOrientationLocked(false)) }) { Text("Ouvrir le scanner") }
                }
                "Lien" -> {
                    Text("Collez le lien complet controlify://pair…")
                    Spacer(Modifier.height(12.dp))
                    OutlinedTextField(code, { code = it }, label = { Text("Lien d’association") }, modifier = Modifier.fillMaxWidth(), singleLine = true)
                    Spacer(Modifier.height(12.dp)); Button(onClick = { client.pair(code) }, enabled = code.isNotBlank()) { Text("Associer") }
                }
                else -> {
                    Text(message, color = Studio.Muted)
                    TextButton(onClick = { computers.clear(); selected = null; confirmed = false; discovery.stop(); discovery.start(); message = "Recherche en cours… Si aucun PC n’apparaît, utilisez le QR code." }) { Text("Rechercher les PC") }
                    computers.forEach { pc -> TextButton(onClick = { selected = pc; confirmed = false; discovery.stop() }) { Text(pc.name) } }
                    selected?.let { pc ->
                        Eyebrow("Vérifier l’identité du PC")
                        Text(pc.fingerprint.take(12).uppercase().chunked(4).joinToString("-"), style = MaterialTheme.typography.headlineMedium)
                        Row {
                            Checkbox(confirmed, { confirmed = it })
                            Text("Cette empreinte correspond à celle affichée sur mon PC", modifier = Modifier.padding(top = 12.dp))
                        }
                        OutlinedTextField(manualCode, { manualCode = it.take(8) }, label = { Text("Code à six chiffres") }, singleLine = true)
                        Spacer(Modifier.height(12.dp)); Button(onClick = { client.pairManual(pc, manualCode) }, enabled = confirmed) { Text("Associer avec le code") }
                    }
                }
            }
            client.state.error?.let { Spacer(Modifier.height(12.dp)); Text(it, color = MaterialTheme.colorScheme.error) }
        }
    }
}
