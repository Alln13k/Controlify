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
internal fun MixerScreen(client: ControlifyClient) {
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
internal fun DeckScreen(client:ControlifyClient) {
    val prefs=LocalContext.current.getSharedPreferences("deck",0)
    var page by remember {mutableIntStateOf(0)}
    var edit by remember {mutableStateOf(false)}
    var selected by remember {mutableIntStateOf(-1)}
    var revision by remember {mutableIntStateOf(0)}
    var label by remember {mutableStateOf("")}
    var action by remember {mutableStateOf("copy")}
    PageHeading("Stream Deck", "Vos raccourcis pour l'application au premier plan sur le PC")
    if(!client.controlsAvailable) Text("Installez le nouvel agent Windows pour exécuter les raccourcis. Vous pouvez préparer vos boutons ici.",color=MaterialTheme.colorScheme.error)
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
                Surface(enabled=edit || client.controlsAvailable,onClick={if(edit) {selected=slot;label=savedLabel;action=savedAction} else client.executeControl(savedAction)},modifier=Modifier.weight(1f).height(104.dp),shape=RoundedCornerShape(18.dp),color=Studio.Surface,shadowElevation=6.dp,border=BorderStroke(1.dp,Studio.Border)) {
                    Column(Modifier.background(Brush.verticalGradient(listOf(Studio.Accent.copy(alpha=.08f),Color.Transparent))).padding(16.dp),verticalArrangement=Arrangement.SpaceBetween) {Text(if(edit) "MODIFIER" else savedAction.uppercase(),color=Studio.Accent,fontSize=10.sp);Text(savedLabel,fontWeight=FontWeight.Medium)}
                }
            }
        }
        Spacer(Modifier.height(14.dp))
    }
    if(selected>=0) AlertDialog(onDismissRequest={selected=-1},title={Text("Configurer le bouton")},text={
        Column(Modifier.verticalScroll(rememberScrollState())) {
            OutlinedTextField(label,{label=it.take(32)},label={Text("Nom")})
            TextButton(onClick={
                val other=(selected/9)*9+(selected+1)%9
                val defaultOther=deckActions.keys.toList()[other%deckActions.size]
                val otherAction=prefs.getString("action.$other",defaultOther)!!
                val otherLabel=prefs.getString("label.$other",deckActions[otherAction])
                prefs.edit().putString("action.$other",action).putString("label.$other",label).putString("action.$selected",otherAction).putString("label.$selected",otherLabel).apply()
                revision++;selected=-1
            }) {Text("Échanger avec le bouton suivant")}
            TextButton(onClick={prefs.edit().remove("action.$selected").remove("label.$selected").apply();revision++;selected=-1}) {Text("Réinitialiser ce bouton")}
            deckActions.forEach {(id,name)-> FilterChip(selected=action==id,onClick={action=id},label={Text(name)})}
        }
    },confirmButton={TextButton(onClick={prefs.edit().putString("label.$selected",label.ifBlank{deckActions[action]}).putString("action.$selected",action).apply();revision++;selected=-1}){Text("Enregistrer")}},dismissButton={TextButton(onClick={selected=-1}){Text("Annuler")}})
}
