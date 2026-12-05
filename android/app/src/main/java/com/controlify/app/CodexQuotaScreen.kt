package com.controlify.app

import androidx.compose.foundation.layout.*
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import org.json.JSONObject
import java.time.Instant
import java.time.ZoneId
import java.time.format.DateTimeFormatter

@Composable
fun CodexQuotaScreen(raw:String?) {
    val data=remember(raw){runCatching{JSONObject(raw ?: "{}").optJSONObject("codex")}.getOrNull()}
    PageHeading("Codex", "Quotas observés dans les sessions locales du PC")
    if(data?.optBoolean("available")!=true) {
        StudioPanel(Modifier.fillMaxWidth()) {Text("Quota indisponible",fontSize=22.sp);Text("Ouvrez une session Codex sur le PC. Les événements de quota doivent être présents dans ses journaux locaux. Vérifiez aussi que le nouvel agent est installé.",color=Studio.Muted)}
        return
    }
    Text("Dernière observation : ${data.optString("observedAt")}",color=Studio.Muted)
    Spacer(Modifier.height(16.dp))
    listOf("primary" to "Fenêtre principale","secondary" to "Fenêtre secondaire").forEach {(key,title)->
        data.optJSONObject(key)?.let { window ->
            StudioPanel(Modifier.fillMaxWidth()) {
                val used=window.optDouble("usedPercent",Double.NaN)
                Text(title,fontSize=20.sp)
                if(used.isFinite()) {Text("${(100-used).toInt()} % restants",fontSize=32.sp);LinearProgressIndicator(progress={(used/100).toFloat().coerceIn(0f,1f)},modifier=Modifier.fillMaxWidth());Text("${used.toInt()} % utilisés",color=Studio.Muted)}
                Text("Période : ${window.optInt("windowMinutes")} minutes",color=Studio.Muted)
                if(!window.isNull("resetsAt")) Text("Réinitialisation : "+runCatching{Instant.ofEpochSecond(window.getLong("resetsAt")).atZone(ZoneId.systemDefault()).format(DateTimeFormatter.ofPattern("dd/MM HH:mm"))}.getOrDefault("indisponible"),color=Studio.Muted)
            }
            Spacer(Modifier.height(14.dp))
        }
    }
    Text("Ces valeurs sont un relevé local, pas une interrogation en direct du compte. Elles peuvent dater d'une ancienne session.",color=Studio.Muted)
}
