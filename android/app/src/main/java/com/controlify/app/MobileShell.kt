package com.controlify.app

import androidx.compose.animation.animateColorAsState
import androidx.compose.foundation.*
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.compose.ui.platform.LocalContext
import java.util.Locale
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch

private val sections = listOf("Accueil" to "⌂", "Stream Deck" to "▦", "Audio" to "≋", "Monitoring" to "⌁", "Média" to "♫", "AI Monitor" to "✧", "Nettoyage" to "◇")

@Composable
fun TabletScreen(client: ControlifyClient) {
    var page by rememberSaveable { mutableStateOf("Accueil") }
    var confirmForget by remember { mutableStateOf(false) }
    val state=client.state
    val appearancePrefs=LocalContext.current.getSharedPreferences("appearance",0)
    val context=LocalContext.current.applicationContext
    val updater=remember { AppUpdater(context) }
    val updateScope=rememberCoroutineScope()
    LaunchedEffect(updater) { while(true) {updater.check();delay(6*60*60*1000L)} }
    LaunchedEffect(Unit) { MobileAppearance.palette=worketPalettes.firstOrNull{it.id==appearancePrefs.getString("palette","graphite")} ?: worketPalettes.first();MobileAppearance.light=appearancePrefs.getBoolean("light",false) }
    Column(Modifier.fillMaxSize().background(Studio.Background).drawBehind {
        drawRect(Brush.radialGradient(listOf(MobileAppearance.palette.glow.copy(alpha=.18f),Color.Transparent),Offset(size.width*.12f,0f),size.width*.65f))
        drawRect(Brush.radialGradient(listOf(MobileAppearance.palette.cool.copy(alpha=.12f),Color.Transparent),Offset(size.width,size.height*.8f),size.width*.55f))
    }.safeDrawingPadding().padding(horizontal=18.dp,vertical=12.dp)) {
        Surface(shape=RoundedCornerShape(18.dp),color=Studio.Surface.copy(alpha=.88f),border=BorderStroke(1.dp,Studio.Border),shadowElevation=8.dp) {
            Row(Modifier.fillMaxWidth().height(54.dp).padding(horizontal=12.dp).horizontalScroll(rememberScrollState()),verticalAlignment=Alignment.CenterVertically,horizontalArrangement=Arrangement.spacedBy(4.dp)) {
                Text("◈",color=Studio.Accent,fontSize=22.sp)
                Column(Modifier.width(126.dp).padding(horizontal=8.dp)) {
                    Text("Controlify",fontWeight=FontWeight.SemiBold,fontSize=14.sp)
                    Text(if(state.connected) "● ${state.name}" else state.status,color=if(state.connected) Studio.Green else Studio.Muted,fontSize=10.sp,maxLines=1)
                }
                sections.forEach { (name,_) ->
                    val color by animateColorAsState(if(page==name) Studio.Accent.copy(alpha=.16f) else Color.Transparent,label="Sélection")
                    Surface(selected=page==name,onClick={page=name},shape=RoundedCornerShape(10.dp),color=color) {
                        Text(name,Modifier.padding(horizontal=11.dp,vertical=10.dp),fontSize=12.sp,color=if(page==name) Studio.Ink else Studio.Muted)
                    }
                }
                TextButton(onClick={page="Réglages"}) {Text("Réglages",fontSize=12.sp)}
            }
        }
        if(updater.available || page=="Réglages" || !state.connected) Row(Modifier.fillMaxWidth(),verticalAlignment=Alignment.CenterVertically) {
            Text(updater.status,color=Studio.Muted,fontSize=11.sp,modifier=Modifier.weight(1f))
            TextButton(enabled=!updater.busy,onClick={if(updater.available) updater.install() else updateScope.launch{updater.check()}}) {Text(if(updater.available) "Installer" else "Vérifier les mises à jour",fontSize=12.sp)}
        }
        Spacer(Modifier.height(12.dp))
        Surface(Modifier.weight(1f).fillMaxWidth(),shape=RoundedCornerShape(20.dp),color=Studio.Surface.copy(alpha=.4f),contentColor=Studio.Ink,border=BorderStroke(1.dp,Studio.Border)) {
        if(!state.connected) { Box(Modifier.fillMaxSize(),contentAlignment=Alignment.TopCenter) { Box(Modifier.widthIn(max=1000.dp)) { PairingScreen(client) } } }
        else key(page) {
            Column(Modifier.fillMaxSize().verticalScroll(rememberScrollState()),horizontalAlignment=Alignment.CenterHorizontally) {
                Column(Modifier.widthIn(max=1200.dp).fillMaxWidth().padding(24.dp)) {
                    when(page) {
                        "Accueil" -> CommandCenter(client,{page=it})
                        "Stream Deck" -> DeckScreen(client)
                        "Audio" -> MixerScreen(client)
                        "Monitoring" -> {
                            PageHeading("Au cœur de votre PC", "Mesures réelles · actualisation en continu")
                            CpuPanel(state)
                            Spacer(Modifier.height(18.dp)); ResourceScreen(client.resources)
                        }
                        "Média" -> {
                            PageHeading("Votre espace d'écoute", "Télécommande du lecteur Windows actif")
                            StudioPanel(Modifier.fillMaxWidth()) {
                                Text("♫",fontSize=70.sp,color=Studio.Accent)
                                Text("Informations du média indisponibles",fontSize=22.sp)
                                Text("Cet agent transmet les commandes multimédias, mais pas encore le titre et la pochette.",color=Studio.Muted)
                                Spacer(Modifier.height(24.dp)); MediaButtons(client)
                            }
                        }
                        "AI Monitor" -> CodexQuotaScreen(client.resources)
                        "Nettoyage" -> {
                            PageHeading("Maintenance", "Stockage et applications gourmandes")
                            ResourceScreen(client.resources)
                            Availability("Opérations de nettoyage", "La suppression de fichiers et la fermeture distante d'applications ne sont pas encore disponibles. Aucune opération n'est effectuée automatiquement.")
                        }
                        else -> {
                            PageHeading("Votre espace", "Connexion et application")
                            Text("Thèmes Worket",fontSize=20.sp)
                            Row(horizontalArrangement=Arrangement.spacedBy(8.dp)) {
                                listOf(false to "Sombre",true to "Clair").forEach {(light,label)->FilterChip(selected=MobileAppearance.light==light,onClick={MobileAppearance.light=light;appearancePrefs.edit().putBoolean("light",light).apply()},label={Text(label)})}
                            }
                            WorketThemePicker {palette->MobileAppearance.palette=palette;appearancePrefs.edit().putString("palette",palette.id).apply()}
                            Spacer(Modifier.height(24.dp))
                            StudioPanel(Modifier.fillMaxWidth()) {
                                Text(state.name,fontSize=24.sp)
                                Text("Version ${BuildConfig.VERSION_NAME} · réseau local chiffré",color=Studio.Muted)
                                TextButton(onClick={confirmForget=true}) {Text("Dissocier ce PC")}
                            }
                        }
                    }
                    state.error?.let { Spacer(Modifier.height(12.dp)); Text(it,color=MaterialTheme.colorScheme.error) }
                    client.controlFeedback?.let { Spacer(Modifier.height(10.dp)); Text(it,color=Studio.Accent,fontSize=13.sp) }
                    Spacer(Modifier.height(24.dp))
                }
            }
        }
        }
    }
    if(confirmForget) AlertDialog(onDismissRequest={confirmForget=false},title={Text("Dissocier ce PC ?")},text={Text("Une nouvelle association sera nécessaire pour le reconnecter.")},confirmButton={TextButton(onClick={confirmForget=false;client.forget()}) {Text("Dissocier")}},dismissButton={TextButton(onClick={confirmForget=false}) {Text("Annuler")}})
}

@Composable
private fun Availability(title:String,description:String) { StudioPanel(Modifier.fillMaxWidth()) {Text(title,fontSize=22.sp);Spacer(Modifier.height(8.dp));Text(description,color=Studio.Muted)} }

@Composable
private fun CommandCenter(client:ControlifyClient, navigate:(String)->Unit) {
    val state=client.state
    Text("VOTRE ESPACE, EN DIRECT",color=Studio.Accent,fontSize=11.sp,letterSpacing=2.sp)
    Spacer(Modifier.height(8.dp))
    PageHeading(state.name,"Votre ordinateur à portée de main.")
    BoxWithConstraints(Modifier.fillMaxWidth()) {
        if(maxWidth>=740.dp) Row(horizontalArrangement=Arrangement.spacedBy(18.dp)) {
            Column(Modifier.weight(1.25f)) {CpuPanel(state)}
            Column(Modifier.weight(1f)) {MemoryPanel(state)}
        } else Column(verticalArrangement=Arrangement.spacedBy(18.dp)) {CpuPanel(state);MemoryPanel(state)}
    }
    Spacer(Modifier.height(18.dp))
    StudioPanel(Modifier.fillMaxWidth()) {
        Text("Contrôles rapides",fontSize=20.sp)
        state.audio?.master?.let {channel-> ChannelSlider(channel,{client.setAudio("master",channel,volume=it)},{client.setAudio("master",channel,mute=it)})}
        Row(Modifier.horizontalScroll(rememberScrollState()),horizontalArrangement=Arrangement.spacedBy(10.dp)) {
            state.audio?.microphone?.let {channel-> FilterChip(selected=channel.mute,onClick={client.setAudio("microphone",channel,mute=!channel.mute)},label={Text(if(channel.mute) "Micro coupé" else "Micro actif")})}
            TextButton(onClick={navigate("Audio")}) {Text("Ouvrir le mixeur")}
            TextButton(onClick={navigate("Stream Deck")}) {Text("Ouvrir le Stream Deck")}
        }
        MediaButtons(client)
    }
    Spacer(Modifier.height(18.dp))
    Text("GPU · températures · fréquences : non transmis par cet agent",color=Studio.Muted,fontSize=12.sp)
    state.uptime?.let {Text("Durée de fonctionnement à la connexion : ${it/3600} h ${(it%3600)/60} min",color=Studio.Muted,fontSize=12.sp)}
}

@Composable
private fun CpuPanel(state:ClientState) {
    StudioPanel(Modifier.fillMaxWidth()) {
        Text("PROCESSEUR",color=Studio.Accent,fontSize=11.sp,letterSpacing=1.5.sp)
        Text(state.cpu?.let{String.format(Locale.FRANCE,"%.1f %%",it)} ?: "Indisponible",fontSize=46.sp,fontWeight=FontWeight.Light)
        CpuHistory(state.cpuHistory)
        Text(state.cpuName ?: "Utilisation du CPU",color=Studio.Muted,maxLines=2)
    }
}

@Composable
private fun MemoryPanel(state:ClientState) {
    val used=state.used;val total=state.total
    val ratio=if(used!=null && total!=null && total>0) (used.toFloat()/total).coerceIn(0f,1f) else null
    StudioPanel(Modifier.fillMaxWidth()) {
        Row(verticalAlignment=Alignment.CenterVertically,horizontalArrangement=Arrangement.spacedBy(20.dp)) {
            Box(Modifier.size(110.dp),contentAlignment=Alignment.Center) {
                Canvas(Modifier.fillMaxSize()) {drawArc(Studio.Raised,-90f,360f,false,style=androidx.compose.ui.graphics.drawscope.Stroke(12.dp.toPx()));ratio?.let{drawArc(Color(0xFFAFA1FF),-90f,it*360f,false,style=androidx.compose.ui.graphics.drawscope.Stroke(12.dp.toPx(),cap=androidx.compose.ui.graphics.StrokeCap.Round))}}
                Text(ratio?.let{"${(it*100).toInt()} %"} ?: "—",fontSize=24.sp)
            }
            Column {Text("MÉMOIRE",color=Color(0xFFAFA1FF),fontSize=11.sp,letterSpacing=1.5.sp);Text(used?.let{String.format(Locale.FRANCE,"%.1f Go",it/1073741824.0)} ?: "Indisponible",fontSize=30.sp);Text(total?.let{String.format(Locale.FRANCE,"sur %.1f Go",it/1073741824.0)} ?: "Capacité indisponible",color=Studio.Muted)}
        }
    }
}

@Composable
private fun MediaButtons(client:ControlifyClient) {
    Row(Modifier.horizontalScroll(rememberScrollState()),horizontalArrangement=Arrangement.spacedBy(10.dp)) {
        listOf("previous" to "Précédent","playPause" to "Lecture / Pause","next" to "Suivant").forEach {(action,label)->OutlinedButton(onClick={client.executeControl(action)}) {Text(label)}}
    }
}
