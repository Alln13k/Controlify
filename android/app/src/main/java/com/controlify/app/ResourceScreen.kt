package com.controlify.app

import androidx.compose.foundation.layout.*
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.runtime.remember
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp
import org.json.JSONObject
import java.util.Locale

@Composable
fun ResourceScreen(raw: String?) {
    val data = remember(raw) { raw?.let { runCatching { JSONObject(it) }.getOrNull() } }
    if (data == null) { Text("Disques et processus : en attente ou indisponibles", color = Color(0xFF858F9D)); return }
    Spacer(Modifier.height(18.dp))
    Text("STOCKAGE LOCAL", color = Color(0xFF858F9D))
    val drives = data.optJSONArray("drives")
    for (i in 0 until (drives?.length() ?: 0)) {
        val drive = drives!!.getJSONObject(i)
        val total = drive.getLong("totalBytes"); val free = drive.getLong("availableBytes")
        Text("${drive.getString("name")} · ${gib(free)} Go disponibles / ${gib(total)} Go", color = Color(0xFFE8EBF0))
        if (total > 0) LinearProgressIndicator(progress = { (1.0 - free.toDouble() / total).toFloat().coerceIn(0f, 1f) }, modifier = Modifier.fillMaxWidth().padding(vertical = 8.dp))
    }
    Spacer(Modifier.height(18.dp))
    Text("PROCESSUS · MÉMOIRE RÉSIDENTE", color = Color(0xFF858F9D))
    val processes = data.optJSONArray("processes")
    for (i in 0 until (processes?.length() ?: 0)) {
        val process = processes!!.getJSONObject(i)
        Row(Modifier.fillMaxWidth().padding(vertical = 5.dp), horizontalArrangement = Arrangement.SpaceBetween) {
            Text("${process.getString("name")} · ${process.getInt("id")}", color = Color(0xFFE8EBF0), modifier = Modifier.weight(1f))
            Text("${process.getLong("workingSetBytes") / 1048576} Mo", color = Color(0xFF858F9D))
        }
    }
    Spacer(Modifier.height(16.dp))
}

private fun gib(bytes: Long) = String.format(Locale.getDefault(), "%.1f", bytes / 1073741824.0)
