package com.controlify.app

import androidx.compose.foundation.*
import androidx.compose.foundation.gestures.detectDragGestures
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp

@Composable
fun TabletScreen(client: ControlifyClient) {
    var page by remember { mutableStateOf("Audio") }
    val state = client.state
    val tabs = listOf("Audio", "Stream Deck", "Monitoring", "Média", "Réglages")
    Row(Modifier.fillMaxSize().background(Brush.linearGradient(listOf(Color(0xFF202632), Studio.Background))).safeDrawingPadding()) {
        Column(Modifier.width(180.dp).fillMaxHeight().background(Color.White.copy(alpha=.035f)).padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
            Text("◈ Controlify", color=Studio.Ink, fontWeight=FontWeight.Bold, fontSize=21.sp)
            Text("ESPACE DE CONTRÔLE", color=Studio.Muted, fontSize=9.sp, letterSpacing=1.sp)
            Spacer(Modifier.height(24.dp))
            tabs.forEach { tab ->
                Surface(onClick={ page=tab }, color=if(page==tab) Studio.Accent.copy(alpha=.17f) else Color.Transparent, shape=RoundedCornerShape(12.dp)) {
                    Text(tab, Modifier.fillMaxWidth().padding(14.dp), color=if(page==tab) Studio.Ink else Studio.Muted, fontSize=14.sp)
                }
            }
            Spacer(Modifier.weight(1f))
            Text(if(state.connected) "● ${state.name}" else state.status, color=if(state.connected) Studio.Green else Studio.Muted, fontSize=12.sp)
            Text("Connexion locale chiffrée", color=Studio.Muted, fontSize=10.sp)
        }
        val scroll = rememberScrollState()
        Column(Modifier.weight(1f).fillMaxHeight().then(if(state.connected) Modifier.verticalScroll(scroll) else Modifier).padding(26.dp)) {
            if (!state.connected) PairingScreen(client)
            else when(page) {
                "Audio" -> MixerScreen(client)
                "Stream Deck" -> DeckScreen(client)
                "Monitoring" -> {
                    PageHeading("Votre PC, en direct", "Mesures transmises par Windows")
                    Text("CPU  ${state.cpu?.let { "%.1f %%".format(it) } ?: "Indisponible"}", fontSize=30.sp)
                    CpuHistory(state.cpuHistory)
                    Spacer(Modifier.height(20.dp))
                    ResourceScreen(client.resources)
                }
                "Média" -> {
                    PageHeading("À l'écoute", "Contrôlez le lecteur multimédia actif sur Windows")
                    Row(horizontalArrangement=Arrangement.spacedBy(16.dp)) {
                        listOf("previous" to "Précédent", "playPause" to "Lecture / Pause", "next" to "Suivant").forEach { (action,label) ->
                            Button(onClick={client.executeControl(action)}) { Text(label) }
                        }
                    }
                    Spacer(Modifier.height(16.dp)); Text("Le titre et la pochette ne sont pas encore disponibles.", color=Studio.Muted)
                }
                else -> {
                    PageHeading("Votre connexion", state.name)
                    StudioPanel { Text("Les réglages audio et les raccourcis sont pilotés depuis cette tablette.")
                        Spacer(Modifier.height(14.dp)); Text("Version ${BuildConfig.VERSION_NAME}", color=Studio.Muted)
                        TextButton(onClick={client.forget()}) { Text("Dissocier ce PC") }
                    }
                }
            }
            state.error?.let { Spacer(Modifier.height(16.dp)); Text(it,color=MaterialTheme.colorScheme.error) }
        }
    }
}

@Composable
private fun MixerScreen(client: ControlifyClient) {
    PageHeading("Mixeur audio", "Un canal par application. Réglages synchronisés avec Windows.")
    val audio=client.state.audio
    if(audio==null) { Text("En attente des périphériques audio…",color=Studio.Muted); return }
    Row(Modifier.horizontalScroll(rememberScrollState()),horizontalArrangement=Arrangement.spacedBy(14.dp)) {
        audio.master?.let { MixerStrip(it,"SORTIE",{v->client.setAudio("master",it,volume=v)},{m->client.setAudio("master",it,mute=m)}) }
        audio.microphone?.let { MixerStrip(it,"MICRO",{v->client.setAudio("microphone",it,volume=v)},{m->client.setAudio("microphone",it,mute=m)}) }
        audio.sessions.forEach { channel -> key(channel.id) { MixerStrip(channel,"APPLICATION",{client.setAudio("session",channel,volume=it)},{client.setAudio("session",channel,mute=it)}) } }
    }
    if(audio.sessions.isEmpty()) { Spacer(Modifier.height(16.dp)); Text("Les applications apparaissent lorsqu'elles ouvrent une session audio.",color=Studio.Muted) }
}

@Composable
private fun MixerStrip(channel: AudioChannel, category:String, setVolume:(Float)->Unit, setMute:(Boolean)->Unit) {
    var level by remember(channel.id) { mutableFloatStateOf(channel.volume) }
    var dragging by remember(channel.id) { mutableStateOf(false) }
    LaunchedEffect(channel.volume) { if(!dragging) level=channel.volume }
    StudioPanel(Modifier.width(156.dp)) {
        Text(category,color=Studio.Muted,fontSize=9.sp,letterSpacing=1.sp)
        Text(channel.name,Modifier.height(52.dp).padding(top=8.dp),maxLines=2,fontWeight=FontWeight.Medium)
        Text("${(level*100).toInt()} %",fontSize=28.sp,fontWeight=FontWeight.Light)
        Canvas(Modifier.fillMaxWidth().height(220.dp).pointerInput(channel.id) {
            detectDragGestures(onDragStart={dragging=true},onDragCancel={dragging=false;level=channel.volume},onDragEnd={setVolume(level);dragging=false}) { change,_ ->
                change.consume(); level=(1f-change.position.y/size.height).coerceIn(0f,1f)
            }
        }) {
            val x=size.width/2; val top=16.dp.toPx(); val height=size.height-2*top; val y=top+(1-level)*height
            drawRoundRect(Studio.Background,Offset(x-5.dp.toPx(),top),Size(10.dp.toPx(),height),CornerRadius(5.dp.toPx()))
            drawLine(Studio.Accent.copy(alpha=.7f),Offset(x,size.height-top),Offset(x,y),6.dp.toPx())
            drawRoundRect(Color(0xFFE1E5EC),Offset(x-23.dp.toPx(),y-10.dp.toPx()),Size(46.dp.toPx(),20.dp.toPx()),CornerRadius(5.dp.toPx()))
            drawLine(Studio.Muted,Offset(x-15.dp.toPx(),y),Offset(x+15.dp.toPx(),y),1.dp.toPx())
        }
        Row { TextButton(onClick={setVolume((level-.05f).coerceAtLeast(0f))}) {Text("−")}; TextButton(onClick={setVolume((level+.05f).coerceAtMost(1f))}) {Text("+")} }
        FilterChip(selected=channel.mute,onClick={setMute(!channel.mute)},label={Text(if(channel.mute) "Muet" else "Son actif")})
    }
}

private val deckActions=linkedMapOf("copy" to "Copier","paste" to "Coller","undo" to "Annuler","save" to "Enregistrer","desktop" to "Bureau","taskView" to "Fenêtres","screenshot" to "Capture","search" to "Rechercher","playPause" to "Lecture / Pause","next" to "Suivant","previous" to "Précédent")
@Composable
private fun DeckScreen(client:ControlifyClient) {
    val prefs=LocalContext.current.getSharedPreferences("deck",0)
    var page by remember {mutableIntStateOf(0)}
    var edit by remember {mutableStateOf(false)}
    var selected by remember {mutableIntStateOf(-1)}
    var revision by remember {mutableIntStateOf(0)}
    var label by remember {mutableStateOf("")}
    var action by remember {mutableStateOf("copy")}
    PageHeading("Stream Deck", "Vos raccourcis pour l'application au premier plan sur le PC")
    Row(horizontalArrangement=Arrangement.spacedBy(10.dp)) {
        repeat(3) { i -> FilterChip(selected=page==i,onClick={page=i},label={Text("Page ${i+1}")}) }
        FilterChip(selected=edit,onClick={edit=!edit},label={Text(if(edit) "Terminer" else "Configurer")})
    }
    Spacer(Modifier.height(18.dp))
    repeat(3) { row ->
        Row(Modifier.fillMaxWidth(),horizontalArrangement=Arrangement.spacedBy(14.dp)) {
            repeat(3) { col ->
                val slot=page*9+row*3+col
                val defaultAction=deckActions.keys.toList()[slot%deckActions.size]
                val savedAction=remember(slot,revision) {prefs.getString("action.$slot",defaultAction)!!}
                val savedLabel=remember(slot,revision) {prefs.getString("label.$slot",deckActions[savedAction]) ?: "Raccourci"}
                Surface(onClick={if(edit) {selected=slot;label=savedLabel;action=savedAction} else client.executeControl(savedAction)},modifier=Modifier.weight(1f).height(104.dp),shape=RoundedCornerShape(20.dp),color=Studio.Raised,border=BorderStroke(1.dp,Studio.Border)) {
                    Column(Modifier.padding(16.dp),verticalArrangement=Arrangement.SpaceBetween) {Text(if(edit) "MODIFIER" else "⌘",color=Studio.Accent,fontSize=12.sp);Text(savedLabel,fontWeight=FontWeight.Medium)}
                }
            }
        }
        Spacer(Modifier.height(14.dp))
    }
    if(selected>=0) AlertDialog(onDismissRequest={selected=-1},title={Text("Configurer le bouton")},text={
        Column(Modifier.verticalScroll(rememberScrollState())) {
            OutlinedTextField(label,{label=it.take(32)},label={Text("Nom")})
            deckActions.forEach {(id,name)-> FilterChip(selected=action==id,onClick={action=id},label={Text(name)})}
        }
    },confirmButton={TextButton(onClick={prefs.edit().putString("label.$selected",label.ifBlank{deckActions[action]}).putString("action.$selected",action).apply();revision++;selected=-1}){Text("Enregistrer")}},dismissButton={TextButton(onClick={selected=-1}){Text("Annuler")}})
}
